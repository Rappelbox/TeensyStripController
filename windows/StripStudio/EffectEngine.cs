using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

[Serializable]
public class StudioEffect {
 public string Id {get;set;} public string Name {get;set;} public string Source {get;set;}
 public string Kind {get;set;} public bool Enabled {get;set;}
 public bool MatrixOnly {get;set;} public int Speed {get;set;} public int ColorR {get;set;}
 public int ColorG {get;set;} public int ColorB {get;set;}
 public int Density {get;set;} public int Scale {get;set;} public int MinDurationMs {get;set;} public int MaxDurationMs {get;set;}
 public bool Reverse {get;set;}
 public StudioEffect(){Enabled=true;Speed=100;ColorR=255;ColorG=40;ColorB=10;Density=10;Scale=100;MinDurationMs=60;MaxDurationMs=150;}
 public override string ToString(){return Name+" ("+Source+")";}

}
public sealed class EffectCatalog {
 readonly string folder;
 readonly List<StudioEffect> items = new List<StudioEffect>();
 public IEnumerable<StudioEffect> Items {get{return items.OrderBy(e=>e.Source=="DOF" ? 0:1).ThenBy(e=>e.Name);}}
 public EffectCatalog(string basePath){
  folder=Path.Combine(basePath,"Effects");Directory.CreateDirectory(folder);
  AddBuiltin("dof-color","DOF Color","Color",false);
  AddBuiltin("dof-shift","DOF Matrix Shift","Shift",false);
  AddBuiltin("dof-flicker","DOF Matrix Flicker","Flicker",false);
  AddBuiltin("dof-fade","DOF Fade On/Off","Fade",false);
  AddBuiltin("dof-chase","DOF Chase","Chase",false);
  AddBuiltin("dof-wave","DOF Wave","Wave",false);
  AddBuiltin("dof-plasma","DOF Matrix Plasma","Plasma",true);
  Load();
 }
 void AddBuiltin(string id,string name,string kind,bool matrix){
  var effect=new StudioEffect{Id=id,Name=name,Kind=kind,Source="DOF",MatrixOnly=matrix};
  if(kind=="Plasma")effect.Density=100;
  if(kind=="Shift")effect.Speed=200;
  items.Add(effect);
 }
 public void Load(){
  items.RemoveAll(e=>e.Source!="DOF");
  foreach(string file in Directory.GetFiles(folder,"*.effect.xml")){
   try {var effect=Read(file);if(!Valid(effect)||items.Any(e=>e.Id==effect.Id))continue;
    effect.Source="Custom";items.Add(effect);
   }catch{} 
  }
 }
 static bool Valid(StudioEffect e){
  return e!=null && !String.IsNullOrWhiteSpace(e.Id) && e.Id.Length<=80 &&
    e.Id.All(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'||c=='.') &&
    !String.IsNullOrWhiteSpace(e.Name) && e.Name.Length<=100 &&
    new[]{"Color","Shift","Flicker","Fade","Chase","Wave","Plasma"}.Contains(e.Kind) &&
    e.Speed>=1 && e.Speed<=10000 && e.Density>=0 && e.Density<=100 &&
    e.Scale>=1 && e.Scale<=1000 && e.MinDurationMs>=1 && e.MinDurationMs<=60000 &&
    e.MaxDurationMs>=e.MinDurationMs && e.MaxDurationMs<=60000 &&
    new[]{e.ColorR,e.ColorG,e.ColorB}.All(c=>c>=0&&c<=255);
 }
 public static StudioEffect Read(string file){
  using(var fs=File.OpenRead(file)){if(fs.Length>65536)throw new InvalidDataException("Effect file too large.");
   return (StudioEffect)new XmlSerializer(typeof(StudioEffect)).Deserialize(fs);}
 }
 public void Import(string path){
  var effect=Read(path);if(!Valid(effect))throw new InvalidDataException("Unsupported effect definition.");
  if(items.Any(x=>x.Id==effect.Id))throw new InvalidDataException("Effect ID already installed.");
  effect.Source="Custom";effect.Enabled=true;
  string to=Path.Combine(folder,effect.Id+".effect.xml");
  using(var fs=File.Create(to))new XmlSerializer(typeof(StudioEffect)).Serialize(fs,effect);
  Load();
 }
 public void Remove(StudioEffect effect){
  if(effect==null||effect.Source=="DOF")throw new InvalidOperationException("Built-in DOF effects cannot be removed.");
  string path=Path.Combine(folder,effect.Id+".effect.xml");if(File.Exists(path))File.Delete(path);Load();
 }
 public void Export(StudioEffect effect,string path){
  if(effect==null)throw new ArgumentNullException("effect");
  using(var fs=File.Create(path))new XmlSerializer(typeof(StudioEffect)).Serialize(fs,effect);
 }
}
public static class StudioEffectRenderer {
 static int Hash(int x,int y,int n){
  unchecked{uint z=(uint)(x*73856093 ^ y*19349663 ^ n*83492791);z^=z>>16;z*=0x7feb352d;z^=z>>15;z*=0x846ca68b;return (int)((z^(z>>16))&0x7fffffff);}
 }
 static Color Mix(Color a,double level){int k=(int)(Math.Max(0,Math.Min(1,level))*255);return Color.FromArgb(a.R*k/255,a.G*k/255,a.B*k/255);}
 public static void Draw(Bitmap frame,StudioEffect effect,long ms,bool vertical){
  if(effect==null||!effect.Enabled)return;
  int w=frame.Width,h=frame.Height;
  Color ink=Color.FromArgb(effect.ColorR,effect.ColorG,effect.ColorB);
  double time=ms*effect.Speed/100000.0;
  using(var g=Graphics.FromImage(frame))g.Clear(Color.Black);
  if(effect.Kind=="Color"){using(var g=Graphics.FromImage(frame))g.Clear(ink);return;}
  if(effect.Kind=="Plasma"){
   // Port of DOF MatrixPlasmaEffectBase's position function and RGBAMatrixPlasmaEffect's color interpolation.
   // Operates at DOF's 30 ms calculation interval, independent of the display refresh rate.
   double pt=(Math.Floor(ms/30.0)+1)*effect.Speed/2000.0;
   double unit=effect.Scale/100.0/Math.Max(w,h);
   double cs=Math.Cos(pt),sn=.5*Math.Sin(pt/1.1767),cn=.5*Math.Cos(pt/1.833371);
   double dens=effect.Density/28.0;
   for(int x=0;x<w;x++){
    double xx=unit*x;
    double wave1=Math.Sin(xx*Math.PI*dens+pt);
    double wave2=xx*Math.Sin(pt/2.567);
    for(int y=0;y<h;y++){
     double yy=unit*y;
     double value=wave1+Math.Sin(Math.PI*dens*(wave2+yy*cs)+pt);
     double cx=xx+sn,cy=yy+cn,dk=Math.PI*dens/2.0;
     value+=Math.Sin(Math.Sqrt(dk*dk*(cx*cx+cy*cy)+1)+pt);
     value=Math.Max(0,Math.Min(1,(value+3)/6.0));
     double blend=(Math.Sin(value*Math.PI*2+pt)+1)/2;
     int r=(int)(blend*0+(1-blend)*128);
     int g=(int)(blend*0+(1-blend)*128);
     int b=(int)(blend*255+(1-blend)*0);
     frame.SetPixel(x,y,Color.FromArgb(r,g,b));
    }
   }return;
  }
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int axis=vertical?y:x,span=vertical?h:w;double u=(double)axis/Math.Max(1,span);
   if(effect.Reverse)axis=span-1-axis;
   double level=0;
   switch(effect.Kind){
    case "Shift": {
     // DOF ShiftSpeed is percentage of the effect area per second.
     int distance=(int)(ms*effect.Speed*span/100000.0)%Math.Max(1,span);
     level=((axis-distance+span)%span)<Math.Max(1,span/4)?1:0;break;
    }
    case "Flicker":{
     // Stable, per-pixel intervals and a configurable density/duration (no random frame-to-frame noise).
     int duration=effect.MinDurationMs+Hash(x,y,0)%Math.Max(1,effect.MaxDurationMs-effect.MinDurationMs+1);
     int tick=(int)(ms/Math.Max(1,duration));
     level=Hash(x,y,tick)%100<effect.Density?1:0;break;
    }
    case "Fade":level=(1+Math.Sin(time*3))/2;break;
    case "Chase":level=((axis-(int)(time*16)%span+span)%span)<Math.Max(1,span/10)?1:.02;break;
    case "Wave":level=(1+Math.Sin(u*14-time*5))/2;break;
   }
   frame.SetPixel(x,y,Mix(ink,level));
  }
 }
}
