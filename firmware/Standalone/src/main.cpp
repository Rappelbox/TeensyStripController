#include <Arduino.h>
#include <OctoWS2811.h>
#include <LittleFS.h>
#include "playlist.h"
using namespace tms;
constexpr unsigned Ports=10,Stride=512,Pixels=Ports*Stride;
const uint8_t pins[Ports]={2,14,7,8,6,20,21,5,9,10};
DMAMEM int displayMemory[Stride*Ports*4/4];
int drawingMemory[Stride*Ports*4/4];
OctoWS2811 leds(Stride,displayMemory,drawingMemory,WS2811_RGB|WS2811_800kHz,Ports,pins);
LittleFS_Program fs;
DMAMEM uint8_t bank0[MaxPackage],bank1[MaxPackage];
uint8_t*active=bank0,*stage=bank1;
Player player;
uint32_t activeSize=0,generation=0,expected=0,received=0,expectedCrc=0,uploadAt=0,lastFrame=0;
Takeover takeover;
bool fsReady=false,uploading=false,manualStop=false;
int activeSlot=-1;uint16_t hostStride=512;
uint8_t hostPixels[Pixels*3]{};
const char* slots[]={"/playlist0.bin","/playlist1.bin"};
void ack(bool ok){Serial.write(ok?'A':'N');}
void black(){for(unsigned i=0;i<Pixels;i++)leds.setPixel(i,0);leds.show();}
void hostShow(){for(unsigned i=0;i<Pixels;i++)leds.setPixel(i,hostPixels[3*i],hostPixels[3*i+1],hostPixels[3*i+2]);leds.show();}
void hostActivity(){if(!takeover.active)player.advance(millis(),false);takeover.touch(millis());}
bool loadSlot(int slot,uint8_t*dst,uint32_t&size,uint32_t&gen){
 File f=fs.open(slots[slot],FILE_READ);if(!f)return false;
 uint8_t h[16];if(f.read(h,16)!=16||memcmp(h,"PLS2",4))return false;
 gen=u32(h+4);size=u32(h+8);if(size>MaxPackage||size<12||f.size()!=size+16||f.read(dst,size)!=size||crc32(dst,size)!=u32(h+12))return false;
 Program test;return test.load(dst,size);
}
void bootPlaylist(){
 if(!fsReady)return;
 uint32_t n,g;for(int i=0;i<2;i++)if(loadSlot(i,stage,n,g)&&(activeSlot<0||int32_t(g-generation)>0)){uint8_t*t=active;active=stage;stage=t;activeSize=n;generation=g;activeSlot=i;}
 if(activeSize&&player.program.load(active,activeSize))player.start(millis());
}
bool commit(){
 Program candidate;if(!uploading||received!=expected||crc32(stage,expected)!=expectedCrc||!candidate.load(stage,expected))return false;
 int slot=activeSlot==0?1:0;const char*tmp="/incoming.tmp";fs.remove(tmp);
 File f=fs.open(tmp,FILE_WRITE_BEGIN);if(!f)return false;
 uint8_t h[16];memcpy(h,"PLS2",4);put32(h+4,generation+1);put32(h+8,expected);put32(h+12,expectedCrc);
 bool ok=f.write(h,16)==16&&f.write(stage,expected)==expected;f.close();
 if(!ok){fs.remove(tmp);return false;}
 // Never remove the active valid slot. Inactive replacement can fail without losing it.
 fs.remove(slots[slot]);if(!fs.rename(tmp,slots[slot]))return false;
 uint32_t verifiedSize,verifiedGen;if(!loadSlot(slot,stage,verifiedSize,verifiedGen)||verifiedSize!=expected||verifiedGen!=generation+1){fs.remove(slots[slot]);return false;}
 uint8_t*t=active;active=stage;stage=t;activeSize=expected;generation++;activeSlot=slot;
 player.program=candidate;player.start(millis());manualStop=false;hostActivity();uploading=false;return true;
}
void setup(){Serial.begin(115200);leds.begin();black();fsReady=fs.begin(512*1024);bootPlaylist();}
uint8_t cmd=0,buf[Pixels*3+4];uint32_t have=0,want=0,byteAt=0;bool extended=false,discard=false;
uint16_t be16(const uint8_t*p){return uint16_t(p[0])*256+p[1];}
bool range(uint32_t start,uint32_t count){return count&&start+count<=uint32_t(hostStride)*Ports;}
unsigned physical(unsigned n){return (n/hostStride)*Stride+n%hostStride;}
void execute(){
 switch(cmd){
 case 'V':Serial.write(uint8_t(2));Serial.write(uint8_t(0));ack(true);break;
 case 'M':Serial.write(uint8_t(2));Serial.write(uint8_t(0));ack(true);break;
 case 'L':{unsigned n=be16(buf);if(n<1||n>512){ack(false);break;}hostActivity();hostStride=n;memset(hostPixels,0,sizeof(hostPixels));ack(true);break;}
 case 'R':case 'F':{unsigned start=be16(buf),n=be16(buf+2);if(!range(start,n)){ack(false);break;}hostActivity();for(unsigned i=0;i<n;i++)memcpy(hostPixels+3*physical(start+i),buf+4+(cmd=='R'?3*i:0),3);ack(true);break;}
 case 'C':hostActivity();memset(hostPixels,0,sizeof(hostPixels));ack(true);break;
 case 'O':hostActivity();hostShow();ack(true);break;
 case 'T':hostActivity();memset(hostPixels,0,sizeof(hostPixels));for(unsigned i=0;i<Ports;i++){hostPixels[3*i*Stride]=22;hostPixels[3*(i*Stride+1)+2]=22;}hostShow();ack(true);break;
 case 'q':{uint8_t s[12]={uint8_t(fsReady),uint8_t(activeSize!=0),uint8_t(takeover.active),uint8_t(player.running&&!manualStop),0,0,0,0,0,0,0,0};put32(s+4,activeSize);put32(s+8,activeSize?crc32(active,activeSize):0);Serial.write(s,12);ack(true);break;}
 case 'u':expected=u32(buf);expectedCrc=u32(buf+4);received=0;uploading=fsReady&&expected>=12&&expected<=MaxPackage;uploadAt=millis();ack(uploading);break;
 case 'd':{unsigned n=be16(buf);bool ok=uploading&&n&&n<=1024&&received+n<=expected;if(ok){memcpy(stage+received,buf+2,n);received+=n;uploadAt=millis();}ack(ok);break;}
 case 'k':{bool ok=commit();uploading=false;ack(ok);break;}
 case 'a':uploading=false;ack(true);break;
 case 'p':manualStop=false;if(activeSize){player.start(millis());takeover.active=false;ack(true);}else ack(false);break;
 case 's':manualStop=true;player.running=false;takeover.active=false;black();ack(true);break;
 default:ack(false);break;
 }
 cmd=0;have=want=0;extended=false;
}
void readSerial(){
 for(unsigned budget=0;budget<2048&&Serial.available();budget++){
  uint8_t v=Serial.read();byteAt=millis();if(discard)continue;
  if(!cmd){cmd=v;have=0;extended=false;switch(cmd){case 'L':case 'd':want=2;break;case 'F':want=7;break;case 'R':want=4;break;case 'u':want=8;break;default:want=0;break;}if(!want)execute();continue;}
  buf[have++]=v;
  if(!extended&&have==want&&(cmd=='R'||cmd=='d')){
   extended=true;uint32_t n=be16(buf+(cmd=='R'?2:0));uint32_t extra=cmd=='R'?3*n:n;
   if(extra>sizeof(buf)-have||(cmd=='d'&&extra>1024)){cmd=0;have=want=0;discard=true;ack(false);continue;}want+=extra;
  }
  if(have==want)execute();
 }
 if(discard&&millis()-byteAt>250)discard=false;
 if(cmd&&millis()-byteAt>250){cmd=0;have=want=0;ack(false);}
}
void loop(){
 readSerial();uint32_t now=millis();
 if(uploading&&now-uploadAt>5000)uploading=false;
 if(takeover.expire(now)){player.advance(now,true);if(activeSize&&!player.running)black();}
 player.advance(now,takeover.active||manualStop);
 uint32_t us=micros();if(!takeover.active&&!manualStop&&uint32_t(us-lastFrame)>=16667){
  lastFrame=us;if(player.running){player.draw();for(unsigned i=0;i<Pixels;i++)leds.setPixel(i,0);
   for(int y=0;y<player.program.height;y++)for(int x=0;x<player.program.width;x++){RGB c=player.frame[y*player.program.width+x];uint8_t a[]={c.r,c.g,c.b};const auto&o=player.program.order;leds.setPixel(player.program.physical(x,y),a[o[0]],a[o[1]],a[o[2]]);}
   leds.show();
  }else if(activeSize)black();
 }
}
