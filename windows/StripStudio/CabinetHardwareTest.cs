using System;
using System.IO;
using System.Windows.Forms;

// A low-brightness, single-pixel wiring test. Opens the serial interface exclusively.
// Uses the shared V/M/L/R/O protocol for Firmware 1.4 (8 ports) and 1.5 (10 ports).
public sealed class CabinetHardwareTest : IDisposable {
 readonly string comPort,order,leftDirection,rightDirection;
 readonly int selected,stride,count,ringCount;
 readonly bool serialRings,rgbTest;
 readonly int[] walk;
 readonly Link link=new Link();
 readonly Timer timer=new Timer();
 byte[] packet;
 int frame;
 bool started;
 public CabinetHardwareTest(string comPort,int selected,int stride,int count,string order,
                            int ringCount,bool serialRings,string leftDirection,string rightDirection,bool rgbTest,int[] walk){
  this.comPort=comPort;this.selected=selected;this.stride=stride;this.count=count;
  this.order=order;this.ringCount=ringCount;this.serialRings=serialRings;
  this.leftDirection=leftDirection;this.rightDirection=rightDirection;this.rgbTest=rgbTest;this.walk=walk;
  timer.Interval=90;timer.Tick+=(s,e)=>NextFrame();
 }
 public void Start(){
  if(started)throw new InvalidOperationException("Hardware test already active.");
  if(count<1||count>1100||stride<1||stride>1100||selected<0||selected>=10)
   throw new InvalidDataException("Invalid test configuration.");
  // Link.Connect checks firmware version, reports LED limit, and closes on errors.
  link.Connect(comPort,stride,selected+1);
  if(count>link.Firmware.MaxLedsPerStrip)throw new InvalidDataException("LED count exceeds detected firmware capacity.");
  int length=link.Firmware.PortCount*stride;
  packet=new byte[5+3*length];
  packet[0]=82;packet[3]=(byte)(length>>8);packet[4]=(byte)(length&255);
  frame=0;started=true;timer.Start();
  NextFrame();
 }
 void NextFrame(){
  if(!started)return;
  try{
   Array.Clear(packet,5,packet.Length-5);
   int pixel=frame++%count;
   if(walk!=null)pixel=walk[pixel];
   if(serialRings&&selected==5&&ringCount>0){
    int ring=pixel/ringCount;
    int pos=pixel%ringCount;
    string direction=ring==0?leftDirection:rightDirection;
    if(direction=="Reverse")pos=ringCount-1-pos;
    pixel=ring*ringCount+pos;
   }else if(selected==5&&leftDirection=="Reverse")pixel=count-1-pixel;
   // Other outputs are lit in physical data order to identify LED 1 and verify wiring.
   int location=5+3*(selected*stride+pixel);
   // Test one LED at reduced power: white chase or R/G/B cycling.
   if(rgbTest){
    int channel=(frame/11)%3;
    for(int k=0;k<3;k++)packet[location+k]=(byte)(order[k]=="RGB"[channel]?51:0);
   }else for(int k=0;k<3;k++)packet[location+k]=51;
   link.Show(packet);
  }catch(Exception ex){
   Dispose();
   MessageBox.Show("Hardware test stopped: "+ex.Message,"Cabinet LED test",MessageBoxButtons.OK,MessageBoxIcon.Warning);
  }
 }
 public void Dispose(){
  timer.Stop();started=false;
  try{if(link.Online)link.Black();}catch{}finally{link.Dispose();}
 }
}
