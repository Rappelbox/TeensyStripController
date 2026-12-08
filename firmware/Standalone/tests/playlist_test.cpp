#include <cstdlib>
#include <cassert>
#include "../src/playlist.h"
using namespace tms;
int main(){
 uint8_t b[12+38+1]={'T','M','S','2',1,0,1,1,1,1,0,2};
 auto*s=b+12;put32(s,2000);s[7]=0;s[8]=0;s[10]=1;s[11]=100;s[12]=100;s[13]=4;s[14]=100;s[18]=255;s[24]=17;s[32]=1;s[34]=1;s[38]=255;
 Program p;assert(p.load(b,sizeof(b)));assert(p.physical(0,0)==0&&p.physical(1,0)==15);RGB pixels[MaxPixels];render(p,0,0,pixels);assert(pixels[0].r==17&&pixels[3*56].r==255);
 assert(crc32((const uint8_t*)"123456789",9)==0xcbf43926u);
 Player pl;pl.program=p;pl.start(0);pl.advance(500,false);pl.advance(2500,true);assert(pl.elapsed==500);pl.advance(3000,false);assert(pl.elapsed==1000);
 assert(!p.load(b,sizeof(b)-1));b[5]=1;b[6]=3;assert(p.load(b,sizeof(b)));assert(p.physical(32,0)==1008); // physical rotated 32x16: 512 + 31*16 + 0
 Takeover t;t.touch(100);assert(!t.expire(2099));t.touch(2099);assert(!t.expire(4098)&&t.expire(4099)&&!t.active);
 t.touch(0xfffffff0u);assert(!t.expire(0xfffffff0u+1999u));assert(t.expire(0xfffffff0u+2000u));
 uint8_t two[12+2*39];memcpy(two,b,12);two[5]=0;two[6]=1;two[8]=2;memcpy(two+12,s,39);memcpy(two+51,s,39);
 two[51+6]=1;two[51+4]=0xe8;two[51+5]=3;
 assert(p.load(two,sizeof(two)));pl.program=p;pl.start(0);pl.advance(2000,false);assert(pl.pos==1&&pl.transition==1000);
 pl.advance(2300,false);pl.advance(4300,true);assert(pl.elapsed==300);pl.advance(4500,false);assert(pl.elapsed==500);
 for(int e=0;e<=22;e++){two[51+10]=e;assert(p.load(two,sizeof(two)));render(p,1,1234,pixels);}
 return 0;
}
