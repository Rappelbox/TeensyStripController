using System;
using System.IO;

// Source: DirectOutput/TeensyStripController 1.04 (73c4f13), GGS 1.05.
// The wire protocol advertises version through V and max LEDs through M.
public sealed class TeensyFirmware {
 public readonly int Major,Minor,PortCount,MaxLedsPerStrip;
 public string Version {get{return Major+"."+Minor;}}
 public string Display {get{return "firmware "+Version+" | "+PortCount+" ports | max "+MaxLedsPerStrip+" LEDs per port";}}
 TeensyFirmware(int major,int minor,int ports,int max){
  Major=major;Minor=minor;PortCount=ports;MaxLedsPerStrip=max;
 }
 public static TeensyFirmware Standard14 {get{return new TeensyFirmware(1,4,8,1100);}}
 public static TeensyFirmware Standard15 {get{return new TeensyFirmware(1,5,10,512);}}
 public static TeensyFirmware FromWire(int major,int minor,int max){
  if(major!=1||(minor!=4&&minor!=5))
   throw new IOException("Unsupported Teensy firmware "+major+"."+minor+". Only 1.4 and 1.5 are supported.");
  if(max<1||max>1100)
   throw new IOException("Invalid per-strip LED limit reported by firmware "+major+"."+minor+": "+max);
  return new TeensyFirmware(major,minor,minor==4?8:10,max);
 }
 public void Validate(int configuredLength,int highestOutput){
  if(configuredLength<1||configuredLength>MaxLedsPerStrip)
   throw new InvalidDataException("Firmware "+Version+" supports up to "+MaxLedsPerStrip+
     " LEDs per strip; configuration requires "+configuredLength+".");
  if(highestOutput<0||highestOutput>PortCount)
   throw new InvalidDataException("Firmware "+Version+" has only "+PortCount+
     " physical outputs; configuration uses output "+highestOutput+".");
 }
}
