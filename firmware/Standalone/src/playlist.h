#pragma once
#include <stdint.h>
#include <stddef.h>
#include <math.h>
#include <string.h>
#include <stdlib.h>
namespace tms {
constexpr uint32_t MaxPackage=128*1024;
constexpr int MaxScenes=100, MaxPixels=1536;
struct RGB {uint8_t r,g,b;};
inline uint16_t u16(const uint8_t*p){return uint16_t(p[0])|(uint16_t(p[1])<<8);}
inline uint32_t u32(const uint8_t*p){return uint32_t(p[0])|(uint32_t(p[1])<<8)|(uint32_t(p[2])<<16)|(uint32_t(p[3])<<24);}
inline void put32(uint8_t*p,uint32_t v){for(int i=0;i<4;i++)p[i]=v>>(8*i);}
inline uint32_t crc32(const uint8_t*p,size_t n){uint32_t c=~0u;while(n--){c^=*p++;for(int i=0;i<8;i++)c=(c>>1)^(0xedb88320u&uint32_t(-int(c&1)));}return ~c;}
inline float clamp(float x,float a=0,float b=1){return x<a?a:x>b?b:x;}
inline float fract(float x){return x-floorf(x);}
inline float tri(float x){return 1-fabsf(2*fract(x)-1);}
inline float wave(float x){return (1+sinf(x*6.28318530718f))*.5f;}
inline float hash(int x,int y,int t){uint32_t h=uint32_t(x)*374761393u+uint32_t(y)*668265263u+uint32_t(t)*2246822519u;h=(h^(h>>13))*1274126177u;return (h^(h>>16))/4294967295.0f;}
inline RGB mix(RGB a,RGB b,float t){t=clamp(t);return RGB{uint8_t(lroundf(a.r+(b.r-a.r)*t)),uint8_t(lroundf(a.g+(b.g-a.g)*t)),uint8_t(lroundf(a.b+(b.b-a.b)*t))};}
inline RGB color(const uint8_t*p){return RGB{p[0],p[1],p[2]};}
struct Program {
 const uint8_t* bytes=nullptr;uint32_t size=0;uint32_t offsets[MaxScenes]{};
 uint8_t count=0,repeat=0,width=0,height=0,flags=0,order[3]{};
 bool load(const uint8_t*p,uint32_t n){
  if(n<12||n>MaxPackage||memcmp(p,"TMS2",4)||p[4]!=1||p[5]>1||p[6]>3||p[7]>2||p[8]<1||p[8]>100)return false;
  if(p[9]>2||p[10]>2||p[11]>2||p[9]==p[10]||p[9]==p[11]||p[10]==p[11]||(p[5]==0&&(p[6]&2)))return false;
  uint32_t pos=12;uint8_t h=p[5]?16:8;
  for(unsigned i=0;i<p[8];i++){
   if(n-pos<38)return false;
   const uint8_t*s=p+pos;uint32_t w=u16(s+32),mh=s[34],len=u32(s+0);
   if(!len||len>2147483647u||u16(s+4)>10000||s[6]>2||s[7]>4||s[8]>2||s[9]>4||s[10]>22||s[11]>100||s[12]>100||s[13]<2||s[13]>16||u16(s+14)<100||u16(s+14)>12000||u16(s+16)>300||s[30]>1||s[31]>1||w>8192||mh>h||((w==0)!=(mh==0))||s[35]||s[36]||s[37])return false;
   uint32_t mask=w*mh;if(mask>n-pos-38)return false;
   offsets[i]=pos;pos+=38+mask;
  }
  if(pos!=n)return false;
  bytes=p;size=n;count=p[8];repeat=p[7];width=p[5]?96:56;height=h;flags=p[6];memcpy(order,p+9,3);return true;
 }
 const uint8_t* scene(unsigned i)const{return bytes+offsets[i];}
 int physical(int x,int y)const{
  int pw=width==56?56:32,panel=x/pw,px=x%pw,py=y;
  if((flags&2)&&panel==1){px=pw-1-px;py=height-1-py;}
  return panel*512+((flags&1)?px*height+((px&1)?height-1-py:py):py*pw+((py&1)?pw-1-px:px));
 }
};
inline RGB background(const uint8_t*s,int x,int y,int w,int h,float t){
 if(!s[10]||!s[12])return RGB{};
 float u=x/float(w-1),v=y/float(h-1),a=0,intensity=1;
 int scale=s[13],bx=x/scale,by=y/scale,rx=x%scale,ry=y%scale;
 switch(s[10]){
 case 2:a=u;break;case 3:a=v;break;case 4:a=tri(u+t);break;case 5:a=tri(v+t);break;
 case 6:a=(bx+by)%2;break;case 7:a=by%2;break;case 8:a=bx%2;break;case 9:a=((x+y)/scale)%2;break;
 case 10:a=rx==scale/2&&ry==scale/2?0:1;break;case 11:a=rx==0||ry==0?0:1;break;
 case 12:a=abs(rx-scale/2)+abs(ry-scale/2)<=scale/2?0:1;break;
 case 13:a=((y+int(tri(x/float(scale*2))*scale))/scale)%2;break;
 case 14:a=ry==0||(x+(by%2)*scale)%(scale*2)==0?0:1;break;case 15:a=rx==scale/2||ry==scale/2?0:1;break;
 case 16:intensity=.05f+.95f*wave(t);break;case 17:a=wave(u*3+v-t);break;
 case 18:intensity=clamp(1-fabsf(u-tri(t))/fmaxf(.03f,scale/float(w)));break;
 case 19:{float dx=(x-(w-1)*.5f)/h,dy=(y-(h-1)*.5f)/h;a=wave(sqrtf(dx*dx+dy*dy)*2-t);break;}
 case 20:a=hash(x,y,0);intensity=hash(x,y,int(t*8))>.94f?.9f:.08f;break;
 case 21:a=(wave(u*3+t)+wave(v*2-t)+wave((u+v)*2+t*.7f))/3;break;
 case 22:a=clamp((1-v)*.8f+hash(x/(scale/2),y,int(t*12))*.35f);intensity=clamp((v+.1f)*(.5f+hash(x,y,int(t*12))*.7f));break;
 }
 return mix(RGB{},mix(color(s+24),color(s+27),a),s[12]*.01f*intensity);
}
inline void render(const Program&p,unsigned index,uint32_t ms,RGB*out){
 const uint8_t*s=p.scene(index);int w=p.width,h=p.height,mw=u16(s+32),mh=s[34];float sec=ms/1000.f,t=sec*u16(s+16)/100.f;
 if(s[31])t=fract(t);
 int left=s[8]==0?0:s[8]==2?w-mw:int(floorf((w-mw)*.5f)),top=int(floorf((h-mh)*.5f));float dist=sec*u16(s+14)/100.f;
 switch(s[7]){case 1:left=w-int(fmodf(dist,w+mw+1));break;case 2:left=-mw+int(fmodf(dist,w+mw+1));break;case 3:top=h-int(fmodf(dist,h+mh+1));break;case 4:top=-mh+int(fmodf(dist,h+mh+1));break;}
 static const RGB rainbow[]={{255,0,0},{255,255,0},{0,255,0},{0,255,255},{0,0,255},{255,0,255},{255,0,0}};
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){
  RGB c=background(s,x,y,w,h,t);int mx=x-left,my=y-top;
  if(!s[30]&&mx>=0&&mx<mw&&my>=0&&my<mh){
   float u=x/float(w-1);RGB a=color(s+18),b=color(s+21);
   switch(s[9]){case 1:a=mix(a,b,u);break;case 2:a=mix(a,b,y/float(h-1));break;case 3:{float n=fract(u+sec*.15f)*6;int i=int(n);a=mix(rainbow[i],rainbow[i+1],n-i);break;}case 4:a=mix(a,b,wave(u-sec*.3f));break;}
   c=mix(c,a,s[38+my*mw+mx]/255.f);
  }
  out[y*w+x]=RGB{uint8_t(c.r*s[11]/100),uint8_t(c.g*s[11]/100),uint8_t(c.b*s[11]/100)};
 }
}
struct Takeover {
 static constexpr uint32_t QuietMs=2000;
 bool active=false;uint32_t last=0;
 void touch(uint32_t now){active=true;last=now;}
 bool expire(uint32_t now){if(active&&uint32_t(now-last)>=QuietMs){active=false;return true;}return false;}
};
struct Player {
 Program program;uint8_t order[MaxScenes]{},pos=0;bool running=false;uint32_t elapsed=0,transition=0,last=0;
 RGB frame[MaxPixels]{},previous[MaxPixels]{};
 uint32_t rng=1234567;
 uint32_t rand(){rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;return rng;}
 void shuffle(){for(int i=program.count-1;i>0;i--){int j=rand()%(i+1);uint8_t x=order[i];order[i]=order[j];order[j]=x;}}
 void start(uint32_t now){pos=0;elapsed=transition=0;last=now;running=program.count>0;for(int i=0;i<program.count;i++)order[i]=i;if(program.repeat==2)shuffle();memset(frame,0,sizeof(frame));}
 void advance(uint32_t now,bool paused){
  uint32_t dt=now-last;last=now;if(!running||paused)return;
  elapsed+=dt;const uint8_t*s=program.scene(order[pos]);
  if(elapsed>=transition+u32(s)){
   render(program,order[pos],u32(s),previous);
   if(++pos>=program.count){if(program.repeat==0){running=false;memset(frame,0,sizeof(frame));return;}if(program.repeat==2){uint8_t lastIndex=order[program.count-1];shuffle();if(program.count>1&&order[0]==lastIndex){order[0]=order[1];order[1]=lastIndex;}}pos=0;}
   s=program.scene(order[pos]);transition=s[6]?u16(s+4):0;elapsed=0;
  }
 }
 void draw(){
  if(!running)return;
  const uint8_t*s=program.scene(order[pos]);render(program,order[pos],elapsed<transition?0:elapsed-transition,frame);
  if(transition&&elapsed<transition){float t=elapsed/float(transition);for(int i=0;i<program.width*program.height;i++)frame[i]=s[6]==2?(t<.5f?mix(previous[i],RGB{},t*2):mix(RGB{},frame[i],t*2-1)):mix(previous[i],frame[i],t);}
 }
};
}
