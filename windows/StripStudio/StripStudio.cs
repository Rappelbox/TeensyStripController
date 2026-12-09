using System;
using System.IO;
using System.IO.Ports;
using System.Xml.Serialization;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;

public class Port {
 public int Number {get;set;} public string Mode {get;set;} public int Count {get;set;}
 public string Order {get;set;} public string Target {get;set;}
 public int Width {get;set;} public int Height {get;set;} public int X {get;set;} public int Y {get;set;}
 public string Start {get;set;} public string Scan {get;set;} public bool Zigzag {get;set;}
 public int Pixel(int index) {
  bool rows=Scan=="Rows"; int span=rows?Width:Height;
  int line=index/span, pos=index%span;
  if(Zigzag && line%2==1) pos=span-1-pos;
  int x=rows?pos:line,y=rows?line:pos;
  if(Start.EndsWith("right")) x=Width-1-x;
  if(Start.StartsWith("Bottom")) y=Height-1-y;
  return ((Y+y)<<16)|(X+x);
 }
 public static Port[] Default(){
  return Enumerable.Range(1,10).Select(i=>new Port{Number=i,Mode=i<=3?"Matrix":"Off",Count=i<=3?512:1,
  Order="GRB",Target=i<=3?"Backboard":"Strip "+i,Width=i<=3?32:1,Height=i<=3?16:1,X=i<=3?(i-1)*32:0,
  Start="Top left",Scan="Rows",Zigzag=true}).ToArray();
 }
}
class Link : IDisposable {
 SerialPort p;
 public TeensyFirmware Firmware {get;private set;}
 public bool Online {get{return p!=null;}}
 public void Connect(string name,int length,int highestOutput=0){
  try{
   p=new SerialPort(name,115200){ReadTimeout=1200,WriteTimeout=1800,DtrEnable=true,Handshake=Handshake.None};p.Open();p.DiscardInBuffer();
   byte[] v=Command(new byte[]{86},2);
   byte[] m=Command(new byte[]{77},2);
   Firmware=TeensyFirmware.FromWire(v[0],v[1],m[0]*256+m[1]);
   Firmware.Validate(length,highestOutput);
   Command(new byte[]{76,(byte)(length>>8),(byte)(length&255)},0);
   Black();
  }catch{Dispose();throw;}
 }
 byte[] Command(byte[] b,int count){
  p.Write(b,0,b.Length);byte[] result=new byte[count];
  for(int i=0;i<count;i++)result[i]=(byte)p.ReadByte();
  if(p.ReadByte()!=65)throw new IOException("Firmware did not acknowledge the command.");return result;
 }
 public void Show(byte[] packet){Command(packet,0);Command(new byte[]{79},0);}
 public void Black(){Command(new byte[]{67},0);Command(new byte[]{79},0);}
 public void Dispose(){var old=p;p=null;Firmware=null;if(old!=null)old.Dispose();}
}
class Preview:Control {
 public Bitmap Frame;public Preview(){DoubleBuffered=true;BackColor=Color.FromArgb(18,23,30);Dock=DockStyle.Fill;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Frame==null)return;
  float s=Math.Min((ClientSize.Width-12f)/Frame.Width,(ClientSize.Height-12f)/Frame.Height);if(s<=0)return;
  int w=(int)(Frame.Width*s),h=(int)(Frame.Height*s);
  e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
  e.Graphics.DrawImage(Frame,new Rectangle((Width-w)/2,(Height-h)/2,w,h));}
}
class Studio:Form {
 DataGridView grid=new DataGridView();ComboBox com=new ComboBox(),target=new ComboBox(),fit=new ComboBox(),motion=new ComboBox();
 NumericUpDown bright=new NumericUpDown(),speed=new NumericUpDown();TextBox words=new TextBox();
 Button conn,apply;Label status=new Label(),rate=new Label();Preview preview=new Preview();
 EffectCatalog effectCatalog;StudioEffect activeEffect;CheckedListBox effectList=new CheckedListBox();
 NumericUpDown effectSpeed=new NumericUpDown(),effectDensity=new NumericUpDown(),effectScale=new NumericUpDown();
 NumericUpDown effectMin=new NumericUpDown(),effectMax=new NumericUpDown();
 CheckBox effectReverse=new CheckBox();Button effectColor=new Button();
 bool loadingEffectSettings;
 Port[] ports;Link link=new Link();string mode="Stopped";Bitmap frame,textBitmap;Image media;int[] delays;int period,activeFrame=-1;
 string medium="";Color ink=Color.White;Stopwatch clock=new Stopwatch(),fps=new Stopwatch(),schedule=Stopwatch.StartNew();
 long due;int frames;int stride,lastPort;byte[] packet;string selected;Port[] group;int[][] offsets;bool changing;
 [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p);
 [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint p);
 static string ProfilePath {get{return PortableStorage.ProfilePath;}}
 static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
 static string[] Orders={"RGB","RBG","GRB","GBR","BRG","BGR"};
 public static void Validate(Port[] p){
  Check(p!=null&&p.Length==10,"A profile must contain ten ports.");
  var targets=new Dictionary<string,HashSet<int>>();var kinds=new Dictionary<string,string>();
  for(int i=0;i<p.Length;i++){Port a=p[i];Check(a!=null&&a.Number==i+1,"Invalid port number.");if(a.Mode=="Off")continue;
   Check(a.Mode=="Matrix"||a.Mode=="Strip","Unknown port type.");Check(a.Count>=1&&a.Count<=1100,"LED count must be 1 to 1100 (Firmware 1.4); Firmware 1.5 is limited to 512.");
   Check(Orders.Contains(a.Order)&&!String.IsNullOrWhiteSpace(a.Target),"Choose an RGB order and enter a target name.");
   Check(new[]{"Top left","Top right","Bottom left","Bottom right"}.Contains(a.Start),"Choose a start corner.");
   Check(a.Scan=="Rows"||a.Scan=="Columns","Choose a scan direction.");
   string k;if(kinds.TryGetValue(a.Target,out k)){Check(k=="Matrix"&&a.Mode=="Matrix","Each strip needs a unique target.");}else kinds[a.Target]=a.Mode;
   if(a.Mode=="Strip")continue;
   Check(a.Width>=1&&a.Width<=512&&a.Height>=1&&a.Height<=512&&a.Width*a.Height==a.Count,"Panel width x height must equal its LED count.");
   Check(a.X>=0&&a.Y>=0&&a.X<=5120-a.Width&&a.Y<=5120-a.Height,"Panel offsets are outside the canvas.");
   HashSet<int> cells;if(!targets.TryGetValue(a.Target,out cells))targets[a.Target]=cells=new HashSet<int>();
   for(int j=0;j<a.Count;j++)Check(cells.Add(a.Pixel(j)),"Overlapping panels in "+a.Target);
  }
  Check(kinds.Count>0,"Enable at least one port.");
  foreach(var g in p.Where(a=>a.Mode=="Matrix").GroupBy(a=>a.Target))Check(g.Max(a=>a.X+a.Width)*g.Max(a=>a.Y+a.Height)<=65536,"Matrix canvas exceeds 65536 pixels.");
 }
 static Port[] Read(string path){using(var f=File.OpenRead(path))return (Port[])new XmlSerializer(typeof(Port[])).Deserialize(f);}
 static void Save(string path,Port[] data){Directory.CreateDirectory(Path.GetDirectoryName(path));var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{using(var f=File.Create(tmp))new XmlSerializer(typeof(Port[])).Serialize(f,data);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
 void Safe(Action a){try{a();}catch(Exception ex){status.Text=ex.Message;MessageBox.Show(this,ex.Message,"Strip Studio",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 Button Btn(FlowLayoutPanel bar,string title,Action action){Button b=new Button{Text=title,AutoSize=true,Height=30};bar.Controls.Add(b);b.Click+=(s,e)=>Safe(action);return b;}
 void LabelAt(FlowLayoutPanel b,string t){b.Controls.Add(new Label{Text=t,AutoSize=true,Margin=new Padding(8,9,2,3)});}
 FlowLayoutPanel Bar(){return new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Padding=new Padding(3)};}
 void Combo(FlowLayoutPanel b,ComboBox c,string[] items,int w){c.DropDownStyle=ComboBoxStyle.DropDownList;c.Width=w;b.Controls.Add(c);c.Items.AddRange(items);if(items.Length>0)c.SelectedIndex=0;}
 void Choices(string name,params string[] values){var c=new DataGridViewComboBoxColumn{Name=name,DataPropertyName=name,HeaderText=name};c.Items.AddRange(values);grid.Columns.Add(c);}
 void Field(string name,bool read){grid.Columns.Add(new DataGridViewTextBoxColumn{Name=name,HeaderText=name,DataPropertyName=name,ReadOnly=read});}
 public Studio(){
  PortableStorage.Initialize();
  Text="GGS | Teensy Strip Studio 0.2.2";Width=1190;Height=690;MinimumSize=new Size(850,580);Font=new Font("Segoe UI",9);
  var outer=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};Controls.Add(outer);
  outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));outer.RowStyles.Add(new RowStyle(SizeType.Percent,100));outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  var top=Bar();outer.Controls.Add(top,0,0);LabelAt(top,"USB serial");Combo(top,com,new string[0],95);Btn(top,"Refresh",RefreshPorts);conn=Btn(top,"Connect",Connect);
  Btn(top,"All off",Stop);Btn(top,"Setup assistant",OpenCabinetWizard);LabelAt(top,"Brightness %");bright.Minimum=1;bright.Maximum=100;bright.Value=12;bright.Width=52;top.Controls.Add(bright);
  rate.AutoSize=true;rate.Margin=new Padding(12,8,2,3);top.Controls.Add(rate);
  var tabs=new TabControl{Dock=DockStyle.Fill};outer.Controls.Add(tabs,0,1);var playback=new TabPage("Playback & tests");var wiring=new TabPage("Port layout");tabs.TabPages.Add(playback);tabs.TabPages.Add(wiring);
  var effectsTab=new TabPage("DOF Effects");tabs.TabPages.Add(effectsTab);
  var ep=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3};ep.RowStyles.Add(new RowStyle(SizeType.AutoSize));ep.RowStyles.Add(new RowStyle(SizeType.Percent,100));ep.RowStyles.Add(new RowStyle(SizeType.AutoSize));effectsTab.Controls.Add(ep);
  var effectBar=Bar();ep.Controls.Add(effectBar,0,0);
  Btn(effectBar,"Play selected",delegate{if(activeEffect==null)throw new InvalidDataException("Choose an effect.");Start("Effect");});
  Btn(effectBar,"Install .effect.xml",InstallEffect);
  Btn(effectBar,"Export selected",ExportEffect);
  Btn(effectBar,"Remove custom",RemoveEffect);
  LabelAt(effectBar,"Built-in DOF-style effects are protected. Imported definitions are data only.");
  effectList.Dock=DockStyle.Fill;effectList.CheckOnClick=true;ep.Controls.Add(effectList,0,1);
  var settings=Bar();ep.Controls.Add(settings,0,2);
  AddEffectNumeric(settings,"DOF Speed",effectSpeed,1,10000,100);
  AddEffectNumeric(settings,"Density %",effectDensity,0,100,10);
  AddEffectNumeric(settings,"Plasma scale",effectScale,1,1000,100);
  AddEffectNumeric(settings,"Flicker min ms",effectMin,1,60000,60);
  AddEffectNumeric(settings,"Flicker max ms",effectMax,1,60000,150);
  effectReverse.Text="Reverse";effectReverse.AutoSize=true;effectReverse.Margin=new Padding(8,9,2,3);settings.Controls.Add(effectReverse);
  effectColor.Text="Effect color";effectColor.AutoSize=true;settings.Controls.Add(effectColor);
  effectColor.Click+=(sender,args)=>Safe(delegate{if(activeEffect==null)return;using(var dlg=new ColorDialog{Color=Color.FromArgb(activeEffect.ColorR,activeEffect.ColorG,activeEffect.ColorB)})if(dlg.ShowDialog()==DialogResult.OK){activeEffect.ColorR=dlg.Color.R;activeEffect.ColorG=dlg.Color.G;activeEffect.ColorB=dlg.Color.B;}}); 
  effectSpeed.ValueChanged+=(sender,args)=>EditEffectSettings();
  effectDensity.ValueChanged+=(sender,args)=>EditEffectSettings();
  effectScale.ValueChanged+=(sender,args)=>EditEffectSettings();
  effectMin.ValueChanged+=(sender,args)=>EditEffectSettings();
  effectMax.ValueChanged+=(sender,args)=>EditEffectSettings();
  effectReverse.CheckedChanged+=(sender,args)=>EditEffectSettings();
  effectList.SelectedIndexChanged+=(sender,args)=>{activeEffect=effectList.SelectedItem as StudioEffect;LoadEffectSettings();};
  effectList.ItemCheck+=(sender,args)=>{var a=effectList.Items[args.Index] as StudioEffect;if(a!=null)a.Enabled=args.NewValue==CheckState.Checked;};
  var layout=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=5,ColumnCount=1};playback.Controls.Add(layout);for(int i=0;i<4;i++)layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  var b=Bar();layout.Controls.Add(b,0,0);LabelAt(b,"Target");Combo(b,target,new string[0],155);target.SelectedIndexChanged+=(s,e)=>{if(!changing)Safe(delegate{Stop();SetTarget();});};LabelAt(b,"Motion");Combo(b,motion,new[]{"Horizontal","Vertical"},92);Btn(b,"Axis test",()=>Start("Axis test"));Btn(b,"Chase",()=>Start("Chase"));Btn(b,"Wave",()=>Start("Wave"));Btn(b,"LED 1 + 2",()=>Start("First LEDs"));Btn(b,"Wiring test",()=>Start("Wiring"));
  var t=Bar();layout.Controls.Add(t,0,1);LabelAt(t,"All ports");Btn(t,"All LEDs",()=>Start("All LEDs"));Btn(t,"RGB cycle",()=>Start("RGB cycle"));Btn(t,"Running test",()=>Start("Running test"));
  var tx=Bar();layout.Controls.Add(tx,0,2);LabelAt(tx,"Text");words.Text="GERMAN GAMING SUPPLIES";words.Width=215;words.MaxLength=256;tx.Controls.Add(words);Btn(tx,"Color",delegate{using(var d=new ColorDialog{Color=ink})if(d.ShowDialog()==DialogResult.OK)ink=d.Color;});LabelAt(tx,"px/s");speed.Minimum=1;speed.Maximum=300;speed.Value=25;speed.Width=55;tx.Controls.Add(speed);Btn(tx,"Still text",()=>Start("Still text"));Btn(tx,"Scroll text",()=>Start("Scroll text"));
  var mb=Bar();layout.Controls.Add(mb,0,3);LabelAt(mb,"Scaling");Combo(mb,fit,new[]{"Crop","Fit","Stretch"},90);Btn(mb,"Open image / GIF",OpenMedia);layout.Controls.Add(preview,0,4);
  var wg=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1};wiring.Controls.Add(wg);wg.RowStyles.Add(new RowStyle(SizeType.AutoSize));wg.RowStyles.Add(new RowStyle(SizeType.Percent,100));var wb=Bar();wg.Controls.Add(wb,0,0);
  apply=Btn(wb,"Apply & save",Apply);Btn(wb,"Setup assistant",OpenCabinetWizard);Btn(wb,"Cabinet XML Designer",delegate{using(var designer=new CabinetDesigner(CabinetReleasePort,CabinetRestorePort,delegate{return link.Online?com.Text:null;}))designer.ShowDialog(this);});Btn(wb,"Import profile",Import);Btn(wb,"Export profile",Export);LabelAt(wb,"Panel offsets are in pixels. For strips, a right-hand start reverses the direction.");
  grid.AutoGenerateColumns=false;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.RowHeadersVisible=false;grid.Dock=DockStyle.Fill;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.AllCells;wg.Controls.Add(grid,0,1);
  Field("Number",true);Choices("Mode","Off","Matrix","Strip");Field("Count",false);Choices("Order",Orders);Field("Target",false);foreach(string n in new[]{"Width","Height","X","Y"})Field(n,false);Choices("Start","Top left","Top right","Bottom left","Bottom right");Choices("Scan","Rows","Columns");grid.Columns["Scan"].HeaderText="Physical LED path";grid.Columns["Scan"].ToolTipText="Rows: LED 2 is beside LED 1. Columns: LED 2 is above or below LED 1.";grid.Columns.Add(new DataGridViewCheckBoxColumn{Name="Zigzag",DataPropertyName="Zigzag"});
  foreach(DataGridViewColumn col in grid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
  status.Dock=DockStyle.Fill;status.AutoSize=true;status.Padding=new Padding(8);outer.Controls.Add(status,0,2);
  ports=Port.Default();string notice="Offline preview";try{if(File.Exists(ProfilePath)){var saved=Read(ProfilePath);Validate(saved);ports=saved;}}catch(Exception e){notice="Default layout loaded: "+e.Message;}
  effectCatalog=new EffectCatalog(AppDomain.CurrentDomain.BaseDirectory);RefreshEffects();
  Bind();RefreshPorts();status.Text=notice;timeBeginPeriod(1);Application.Idle+=OnIdle;
  // Shown guarantees a created visible handle; no BeginInvoke on a handle-less Form.
  Shown+=(sender,args)=>{
   if(CabinetWizardPreferences.Read().ShowAtStartup&&!IsDisposed&&!Disposing)
    OpenCabinetWizard();
  };
  FormClosing+=(s,e)=>{Application.Idle-=OnIdle;try{Disconnect();}catch{}finally{timeEndPeriod(1);if(media!=null)media.Dispose();}};
 }
 void OpenCabinetWizard(){
  try{
   var preferences=CabinetWizardPreferences.Read();
   CabinetWizardAction action;
   string path;
   using(var wizard=new CabinetSetupWizard(preferences)){
    if(wizard.ShowDialog(this)!=DialogResult.OK)return;
    action=wizard.SelectedAction;path=wizard.SelectedFile;
   }
   using(var designer=new CabinetDesigner(CabinetReleasePort,CabinetRestorePort,delegate{return link.Online?com.Text:null;})){
    if(action==CabinetWizardAction.ImportCabinet){
     designer.LoadXmlFromPath(path);
     if(!designer.HasImportedTeensyController){
      MessageBox.Show(this,
       "The existing cabinet.xml is loaded, but no TeensyStripController was found. "+
       "You can add your Teensy Control Box in the Cabinet Configurator without losing the other DOF devices.",
       "DOF import",MessageBoxButtons.OK,MessageBoxIcon.Information);
     }else try{
      var imported=designer.BuildStudioPorts();
      if(MessageBox.Show(this,
        "The DOF cabinet.xml has been imported into the editor.\n\n"+
        "Also apply the detected LED assignments to Strip Studio now? "+
        "Your existing Studio profile will be replaced only if you choose Yes.\n\n"+
        "A backup of the existing profile will be created.",
        "Import DOF cabinet layout",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
       if(File.Exists(ProfilePath)){
        string backup=ProfilePath+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".bak";
        File.Copy(ProfilePath,backup,false);
       }
       Disconnect();
       Save(ProfilePath,imported);
       ports=imported;Bind();RefreshPorts();
       status.Text="Cabinet XML imported; Studio port profile updated.";
      }
     }catch(Exception ex){
      MessageBox.Show(this,"DOF data loaded into the Cabinet Configurator, but the Studio profile cannot be applied automatically:\n"+
        ex.Message+"\n\nYou can edit it in the Cabinet Configurator and export a Studio profile separately.",
        "Import needs review",MessageBoxButtons.OK,MessageBoxIcon.Information);
     }
    }else if(action!=CabinetWizardAction.NewCabinet){
     designer.PrepareWizardTask(action);
    }
    designer.ShowDialog(this);
   }
  }catch(Exception ex){Safe(delegate{throw new InvalidDataException("Setup assistant: "+ex.Message,ex);});}
 }
 void AddEffectNumeric(FlowLayoutPanel row,string label,NumericUpDown control,int min,int max,int value){
  LabelAt(row,label);control.Minimum=min;control.Maximum=max;control.Value=value;control.Width=70;row.Controls.Add(control);
 }
 void LoadEffectSettings(){
  loadingEffectSettings=true;
  try{
   if(activeEffect!=null){
    effectSpeed.Value=Math.Max(effectSpeed.Minimum,Math.Min(effectSpeed.Maximum,activeEffect.Speed));
    effectDensity.Value=Math.Max(effectDensity.Minimum,Math.Min(effectDensity.Maximum,activeEffect.Density));
    effectScale.Value=Math.Max(effectScale.Minimum,Math.Min(effectScale.Maximum,activeEffect.Scale));
    effectMin.Value=Math.Max(effectMin.Minimum,Math.Min(effectMin.Maximum,activeEffect.MinDurationMs));
    effectMax.Value=Math.Max(effectMax.Minimum,Math.Min(effectMax.Maximum,activeEffect.MaxDurationMs));
    effectReverse.Checked=activeEffect.Reverse;
   }
  }finally{loadingEffectSettings=false;}
 }
 void EditEffectSettings(){
  if(loadingEffectSettings||activeEffect==null)return;
  activeEffect.Speed=(int)effectSpeed.Value;activeEffect.Density=(int)effectDensity.Value;
  activeEffect.Scale=(int)effectScale.Value;
  activeEffect.MinDurationMs=(int)Math.Min(effectMin.Value,effectMax.Value);
  activeEffect.MaxDurationMs=(int)Math.Max(effectMin.Value,effectMax.Value);
  activeEffect.Reverse=effectReverse.Checked;
 }
 void RefreshEffects(){effectList.Items.Clear();foreach(var item in effectCatalog.Items)effectList.Items.Add(item,item.Enabled);effectList.DisplayMember="Name";if(effectList.Items.Count>0)effectList.SelectedIndex=0;}
 void InstallEffect(){using(var d=new OpenFileDialog{Filter="Effect definition|*.effect.xml"})if(d.ShowDialog()==DialogResult.OK){effectCatalog.Import(d.FileName);RefreshEffects();status.Text="Effect installed.";}}
 void ExportEffect(){if(activeEffect==null)throw new InvalidDataException("Select an effect.");using(var d=new SaveFileDialog{Filter="Effect definition|*.effect.xml",FileName=activeEffect.Id+".effect.xml"})if(d.ShowDialog()==DialogResult.OK){effectCatalog.Export(activeEffect,d.FileName);status.Text="Effect exported.";}}
 void RemoveEffect(){if(activeEffect==null)throw new InvalidDataException("Select an effect.");if(mode=="Effect")Stop();effectCatalog.Remove(activeEffect);RefreshEffects();status.Text="Custom effect removed.";}
 void RefreshPorts(){string old=com.Text;com.Items.Clear();com.Items.AddRange(SerialPort.GetPortNames().OrderBy(n=>n).ToArray());if(com.Items.Count>0)com.SelectedIndex=Math.Max(0,com.Items.IndexOf(old));}
 void Bind(){changing=true;grid.DataSource=ports.Select(p=>Clone(p)).ToList();target.Items.Clear();target.Items.AddRange(ports.Where(p=>p.Mode!="Off").Select(p=>p.Target).Distinct().ToArray());target.SelectedIndex=0;changing=false;SetTarget();}
 static Port Clone(Port a){return new Port{Number=a.Number,Mode=a.Mode,Count=a.Count,Order=a.Order,Target=a.Target,Width=a.Width,Height=a.Height,X=a.X,Y=a.Y,Start=a.Start,Scan=a.Scan,Zigzag=a.Zigzag};}
 void Apply(){Check(grid.EndEdit(),"Finish editing the current cell before applying.");BindingContext[grid.DataSource].EndCurrentEdit();var edited=((List<Port>)grid.DataSource).Select(p=>Clone(p)).ToArray();Validate(edited);Disconnect();Save(ProfilePath,edited);ports=edited;Bind();status.Text="Layout saved. Reconnect to apply it to the controller.";}
 void Import(){using(var d=new OpenFileDialog{Filter="Studio profile|*.xml"})if(d.ShowDialog()==DialogResult.OK){var data=Read(d.FileName);Validate(data);Disconnect();Save(ProfilePath,data);ports=data;Bind();status.Text="Profile imported.";}}
 void Export(){using(var d=new SaveFileDialog{Filter="Studio profile|*.xml",FileName="studio-profile.xml"})if(d.ShowDialog()==DialogResult.OK)Save(d.FileName,ports);}
 void SetTarget(){selected=target.Text;group=ports.Where(p=>p.Mode!="Off"&&p.Target==selected).ToArray();if(group.Length==0)return;
  bool strip=group[0].Mode=="Strip";motion.Enabled=!strip;if(strip)motion.SelectedIndex=0;int w=strip?group[0].Count:group.Max(p=>p.X+p.Width),h=strip?1:group.Max(p=>p.Y+p.Height);
  if(frame!=null)frame.Dispose();frame=new Bitmap(w,h,PixelFormat.Format32bppArgb);preview.Frame=frame;preview.Invalidate();
  stride=ports.Where(p=>p.Mode!="Off").Max(p=>p.Count);lastPort=ports.Where(p=>p.Mode!="Off").Max(p=>p.Number);
  int length=stride*lastPort;packet=new byte[5+3*length];packet[0]=82;packet[3]=(byte)(length>>8);packet[4]=(byte)length;
  offsets=new int[10][];foreach(var p in group){var arr=new int[p.Count];for(int j=0;j<arr.Length;j++){int xy=strip?(p.Start.EndsWith("right")?p.Count-1-j:j):p.Pixel(j);arr[j]=(xy>>16)*w+(xy&65535);}offsets[p.Number-1]=arr;}
 }
 void Connect(){
  if(link.Online){Disconnect();return;}
  Check(com.Text.Length>0,"Select a COM port.");
  Stop();
  // Validate reported maximum LED count and usable output count before any LED frame.
  int highest=ports.Where(p=>p.Mode!="Off").Max(p=>p.Number);
  link.Connect(com.Text,stride,highest);
  conn.Text="Disconnect";
  status.Text="Connected to "+com.Text+" | "+link.Firmware.Display;
 }
 void Disconnect(){try{Stop();}finally{link.Dispose();conn.Text="Connect";}}
 bool CabinetReleasePort(){
  bool connected=link.Online;
  if(connected)Disconnect();
  return connected;
 }
 void CabinetRestorePort(bool connected){
  if(connected&&!link.Online)Connect();
 }
 void Stop(){mode="Stopped";rate.Text="";if(frame!=null){using(var g=Graphics.FromImage(frame))g.Clear(Color.Black);preview.Invalidate();}status.Text="Stopped";
  if(link.Online)try{link.Black();}catch{link.Dispose();conn.Text="Connect";throw;}}
 void Start(string next){
  if(next.Contains("text")||next=="Media")Check(group[0].Mode=="Matrix","Select a matrix target for text, images or GIFs.");
  if(next.Contains("text")){Check(frame.Height==8||frame.Height==16,"Text requires an 8- or 16-pixel-high matrix.");Check(words.Text.Length>0,"Enter some text.");MakeText();}
  if(next=="Effect")Check(activeEffect!=null&&activeEffect.Enabled&&(!activeEffect.MatrixOnly||group[0].Mode=="Matrix"),"Select an enabled compatible effect.");
  mode=next;clock.Restart();fps.Restart();frames=0;due=0;activeFrame=-1;status.Text=(link.Online?"USB output":"Offline preview")+" | "+(next=="Media"?medium:next=="First LEDs"?"LED 1 = white, LED 2 = blue on each panel":next);}
 void MakeText(){if(textBitmap!=null)textBitmap.Dispose();using(var f=new Font("Consolas",frame.Height,FontStyle.Bold,GraphicsUnit.Pixel)){
  var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
  var size=TextRenderer.MeasureText(words.Text,f,new Size(32000,1000),flags);using(var tmp=new Bitmap(Math.Max(1,size.Width),Math.Max(1,size.Height))){
   using(var g=Graphics.FromImage(tmp)){g.Clear(Color.Black);TextRenderer.DrawText(g,words.Text,f,new Point(0,0),ink,Color.Black,flags);}
   textBitmap=new Bitmap(Math.Max(1,tmp.Width*frame.Height/tmp.Height),frame.Height);using(var g=Graphics.FromImage(textBitmap)){g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(tmp,new Rectangle(0,0,textBitmap.Width,textBitmap.Height));}
  }}}
 void OpenMedia(){Check(group[0].Mode=="Matrix","Select a matrix for images and GIFs.");using(var d=new OpenFileDialog{Filter="Images and animated GIFs|*.gif;*.png;*.jpg;*.jpeg;*.bmp"})if(d.ShowDialog()==DialogResult.OK){
  var img=Image.FromFile(d.FileName);int[] timing=null;int duration=0;
  try{if(img.FrameDimensionsList.Contains(FrameDimension.Time.Guid)){int count=img.GetFrameCount(FrameDimension.Time);byte[] dt=img.PropertyIdList.Contains(0x5100)?img.GetPropertyItem(0x5100).Value:new byte[0];timing=new int[count];for(int i=0;i<count;i++){int ms=4*i+4<=dt.Length?BitConverter.ToInt32(dt,4*i):10;duration=checked(duration+(ms>0?checked(ms*10):100));timing[i]=duration;}}}catch{img.Dispose();throw;}
  if(media!=null)media.Dispose();media=img;period=duration;delays=timing;medium=Path.GetFileName(d.FileName);Start("Media");}}
 void DrawMedia(Graphics g,long ms){if(delays!=null){int pos=(int)(ms%period);int ix=Array.BinarySearch(delays,pos+1);if(ix<0)ix=~ix;if(ix!=activeFrame){media.SelectActiveFrame(FrameDimension.Time,ix);activeFrame=ix;}}
  float sx=(float)frame.Width/media.Width,sy=(float)frame.Height/media.Height;float scale=fit.Text=="Crop"?Math.Max(sx,sy):Math.Min(sx,sy);
  int w=fit.Text=="Stretch"?frame.Width:Math.Max(1,(int)Math.Round(media.Width*scale)),h=fit.Text=="Stretch"?frame.Height:Math.Max(1,(int)Math.Round(media.Height*scale));
  g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(media,new Rectangle((frame.Width-w)/2,(frame.Height-h)/2,w,h));}
 static readonly Color[] primaries={Color.Red,Color.Lime,Color.Blue};
 static Color RGB(long t){return primaries[(int)((t/800)%3)];}
 int[] pixels;
 void Render(){long ms=clock.ElapsedMilliseconds;bool all=mode=="All LEDs"||mode=="RGB cycle"||mode=="Running test";bool wired=mode=="Wiring"||mode=="Running test";
  if(mode=="Effect")StudioEffectRenderer.Draw(frame,activeEffect,ms,motion.Enabled && motion.Text=="Vertical");
  else using(var g=Graphics.FromImage(frame)){g.Clear(Color.Black);
   if(mode=="Media")DrawMedia(g,ms);
   else if(mode.Contains("text")){int x=mode=="Still text"?0:frame.Width-(int)((ms*(int)speed.Value/1000)%(frame.Width+textBitmap.Width));g.DrawImageUnscaled(textBitmap,x,0);}
   else if(all&&!wired)g.Clear(mode=="All LEDs"?Color.White:RGB(ms));
   else if(mode=="Axis test"||mode=="Chase"||mode=="Wave"){
    bool vertical=motion.Enabled && motion.Text=="Vertical";
    int span=vertical?frame.Height:frame.Width;
    if(mode=="Axis test"){
     // One dot makes the movement axis visible regardless of bar orientation.
     foreach(var p in group){
      int w=p.Mode=="Matrix"?p.Width:p.Count,h=p.Mode=="Matrix"?p.Height:1;
      int left=p.Mode=="Matrix"?p.X:0,top=p.Mode=="Matrix"?p.Y:0;
      int x=vertical?w/2:(int)(ms/120%w),y=vertical?(int)(ms/120%h):h/2;
      g.FillRectangle(Brushes.White,left+x,top+y,1,1);
     }
    }else for(int i=0;i<span;i++){
     double v=mode=="Wave"?(1+Math.Sin(i*.21-ms*.006))*.5:((i-(int)(ms/30)%span+span)%span<3?1:0);
     using(var brush=new SolidBrush(Color.FromArgb((int)(v*60),(int)(v*170),(int)(v*255)))){
      if(vertical)g.FillRectangle(brush,0,i,frame.Width,1);
      else g.FillRectangle(brush,i,0,1,frame.Height);
     }
    }
   }
  }
  if(mode=="First LEDs")foreach(var p in group){
   var map=offsets[p.Number-1];
   for(int j=0;j<Math.Min(2,map.Length);j++)frame.SetPixel(map[j]%frame.Width,map[j]/frame.Width,j==0?Color.White:Color.Blue);
  }
  if(wired){foreach(var p in group){int index=(int)((ms/(mode=="Wiring"?220:15))%p.Count);int cell=offsets[p.Number-1][index];frame.SetPixel(cell%frame.Width,cell/frame.Width,Color.White);}}
  if(link.Online){if(pixels==null||pixels.Length!=frame.Width*frame.Height)pixels=new int[frame.Width*frame.Height];
   var bits=frame.LockBits(new Rectangle(Point.Empty,frame.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);try{Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);}finally{frame.UnlockBits(bits);}
   int globalColor=mode=="All LEDs"?0xffffff:RGB(ms).ToArgb();
   int power=(int)bright.Value;Array.Clear(packet,5,packet.Length-5);foreach(var p in ports){if(p.Mode=="Off")continue;var map=offsets[p.Number-1];if(!all&&map==null)continue;
    int ix=5+3*(p.Number-1)*stride;
    for(int j=0;j<p.Count;j++){int c=all?(wired?(j==(ms/15)%p.Count?0xffffff:0):globalColor):pixels[map[j]];
     for(int k=0;k<3;k++){int shift=p.Order[k]=='R'?16:p.Order[k]=='G'?8:0;packet[ix++]=(byte)(((c>>shift)&255)*power/100);}}
   }link.Show(packet);}
  if(frames%3==0)preview.Invalidate();frames++;if(fps.ElapsedMilliseconds>=1000){rate.Text=String.Format("{0:F1} {1} fps",frames*1000.0/fps.ElapsedMilliseconds,link.Online?"acknowledged":"preview");fps.Restart();frames=0;}
 }
 [StructLayout(LayoutKind.Sequential)]struct Msg{public IntPtr hwnd;public uint message;public UIntPtr w;public IntPtr l;public uint time;public Point pt;public uint priv;}
 [DllImport("user32.dll")]static extern bool PeekMessage(out Msg msg,IntPtr hwnd,uint min,uint max,uint remove);
 void OnIdle(object sender,EventArgs args){Msg msg;while(mode!="Stopped"&&!PeekMessage(out msg,IntPtr.Zero,0,0,0)){
  long now=schedule.ElapsedTicks;if(now<due){Thread.Sleep(1);continue;}long step=Stopwatch.Frequency/60;due=due==0||now-due>step?now+step:due+step;
  try{Render();}catch(Exception e){mode="Stopped";link.Dispose();conn.Text="Connect";rate.Text="";status.Text="Output stopped | "+e.Message;}}}
 [STAThread]static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Studio());}
}
