using System;
using System.Windows.Forms;
using System.IO;
public static class FirmwareCompatibilitySmoke {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Reject(Action a){bool rejected=false;try{a();}catch(InvalidDataException){rejected=true;}Check(rejected,"Expected validation failure.");}
 [STAThread] public static int Main(){
  var legacy=TeensyFirmware.FromWire(1,4,1100);
  var modern=TeensyFirmware.FromWire(1,5,512);
  Check(legacy.PortCount==8&&legacy.MaxLedsPerStrip==1100,"1.4 detection");
  Check(modern.PortCount==10&&modern.MaxLedsPerStrip==512,"1.5 detection");
  legacy.Validate(1100,8);modern.Validate(512,10);
  Reject(()=>legacy.Validate(1101,8));
  Reject(()=>legacy.Validate(500,9));
  Reject(()=>modern.Validate(513,10));
  bool unknown=false;try{TeensyFirmware.FromWire(1,3,1100);}catch(IOException){unknown=true;}
  Check(unknown,"Unknown firmware must be rejected");
  // SelectPort runs before ShowDialog(): no handle is created yet.
  using(var designer=new CabinetDesigner(()=>false, connected=>{}, ()=>null)){
   Check(!designer.IsHandleCreated,"Form handle was created unexpectedly");
   designer.PrepareWizardTask(CabinetWizardAction.Strips);
   Check(!designer.IsDisposed,"Pre-show SelectPort failed");
  }
  Console.WriteLine("OK_FW14_FW15_CAPABILITIES_AND_PRE_SHOW_PORT_FOCUS");
  return 0;
 }
}
