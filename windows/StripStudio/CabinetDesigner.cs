using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Xml;
using System.Linq;
using System.Collections.Generic;

public sealed class CabinetDesigner : Form {
 const string ControllerName = "GGS Teensy Controller";
 static readonly string[] Names = {
  "Matrix 56x8 / HD Module 1","HD Matrix Module 2","HD Matrix Module 3",
  "Playfield strip left","Playfield strip right","Speaker rings","Backbox","Undercab","Unused output 9","Unused output 10"
 };
 static readonly string[] Orders={"RGB","RBG","GRB","GBR","BRG","BGR"};
 static readonly string[] Arrangements=DofLedMapping.Names;
 sealed class PortConfig {
  public int Count,Width,Height;
  public string Order="GRB",Arrangement="LeftRightTopDown";
  public int RingCount=48;public bool ParallelRings;public string RingLeft="Forward",RingRight="Forward";
 }
 readonly PortConfig[] ports=new PortConfig[10];
 readonly CabinetArtworkView cabinet=new CabinetArtworkView();
 readonly ComboBox cabinetArt=new ComboBox(),portPicker=new ComboBox(),firmwareMode=new ComboBox();
 readonly Label firmwareDescription=new Label();
 int pendingFocusPort=-1;
 readonly Label artworkHint=new Label();
 readonly TableLayoutPanel artworkArea=new TableLayoutPanel();
 readonly Panel editorScroll=new Panel();
 readonly NumericUpDown leds=new NumericUpDown(),width=new NumericUpDown(),height=new NumericUpDown(),matrixSegments=new NumericUpDown();
 readonly ComboBox order=new ComboBox(),arrangement=new ComboBox(),port1Mode=new ComboBox(),drawingStyle=new ComboBox();
 readonly ComboBox ringWiring=new ComboBox(),ringLeft=new ComboBox(),ringRight=new ComboBox(),ringPreset=new ComboBox(),controllerChoice=new ComboBox();
 readonly NumericUpDown ringCount=new NumericUpDown();
 readonly Label ringHelp=new Label();
 readonly CheckBox ringEnabled=new CheckBox();
 readonly Panel ringPanel=new Panel();
 CabinetHardwareTest tester;
 readonly Func<bool> releaseStudioPort;
 readonly Action<bool> restoreStudioPort;
 readonly Func<string> activeStudioPort;
 bool restoreAfterTest;
 readonly TextBox comPort=new TextBox(),cabName=new TextBox();
 readonly Label chosen=new Label(),info=new Label(),matrixSummary=new Label();
 XmlDocument source;
 string sourcePath;
 public bool HasImportedTeensyController {get;private set;}
 readonly List<string>[] importedToyNames=Enumerable.Range(0,10).Select(i=>new List<string>()).ToArray();
 string selectedController=ControllerName;
 int selected;
 bool loading;
 public CabinetDesigner(Func<bool> releaseStudioPort,Action<bool> restoreStudioPort,Func<string> activeStudioPort){
  this.releaseStudioPort=releaseStudioPort;this.restoreStudioPort=restoreStudioPort;this.activeStudioPort=activeStudioPort;
  Text="GGS | Interactive DOF Cabinet Configurator";Width=1520;Height=950;MinimumSize=new Size(1080,720);
  Font=new Font("Segoe UI",18);AutoScaleMode=AutoScaleMode.None;WindowState=FormWindowState.Maximized;
  for(int i=0;i<10;i++)ports[i]=new PortConfig();
  ports[0].Count=448;ports[0].Width=56;ports[0].Height=8;ports[0].Arrangement="LeftRightAlternateTopDown";
  for(int i=1;i<=2;i++){ports[i].Width=32;ports[i].Height=16;}
  for(int i=3;i<10;i++){ports[i].Width=1;ports[i].Height=1;}
  var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Padding=new Padding(8)};
  root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));
  root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
  root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  Controls.Add(root);
  artworkArea.Dock=DockStyle.Fill;artworkArea.ColumnCount=1;artworkArea.RowCount=2;
  artworkArea.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  artworkArea.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  root.Controls.Add(artworkArea,0,0);
  var imageHeader=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(8)};
  artworkArea.Controls.Add(imageHeader,0,0);
  var imageLabel=new Label{Text="Cabinet view",AutoSize=true,Margin=new Padding(6,10,8,2)};imageHeader.Controls.Add(imageLabel);
  cabinetArt.DropDownStyle=ComboBoxStyle.DropDownList;cabinetArt.Width=350;
  cabinetArt.Items.AddRange(new object[]{"F1 – White studio","F1 – Black studio","F3 – White studio","F3 – Black studio","Technical (built-in)","Custom image"});
  imageHeader.Controls.Add(cabinetArt);
  artworkHint.AutoSize=true;artworkHint.ForeColor=Color.DarkSlateGray;artworkHint.Margin=new Padding(10,10,2,2);
  imageHeader.Controls.Add(artworkHint);
  cabinet.Dock=DockStyle.Fill;artworkArea.Controls.Add(cabinet,0,1);
  cabinet.OnPortClick=SelectPort;
  cabinetArt.SelectedIndexChanged+=(sender,args)=>{
   if(cabinetArt.SelectedIndex<0||cabinetArt.SelectedIndex==5)return;
   SelectArtwork(cabinetArt.SelectedIndex);
  };
  cabinetArt.SelectedIndex=0;
  editorScroll.Dock=DockStyle.Fill;editorScroll.AutoScroll=true;root.Controls.Add(editorScroll,1,0);
  var settings=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(6)};
  editorScroll.Controls.Add(settings);
  chosen.Font=new Font(Font,FontStyle.Bold);chosen.AutoSize=true;settings.Controls.Add(chosen);
  Label(settings,"Select output");
  portPicker.DropDownStyle=ComboBoxStyle.DropDownList;portPicker.Width=370;
  for(int i=0;i<Names.Length;i++)portPicker.Items.Add("Port "+(i+1)+" – "+Names[i]);
  settings.Controls.Add(portPicker);
  portPicker.SelectedIndexChanged+=(sender,args)=>{if(!loading&&portPicker.SelectedIndex>=0&&portPicker.SelectedIndex!=selected)SelectPort(portPicker.SelectedIndex);};
  Label(settings,"Click a numbered hotspot to configure its output.");
  Label(settings,"Ports 1–3 Matrix   |   4–5 Playfield   |   6 Speaker rings");
  Label(settings,"7 Backbox   |   8 Undercab   |   9–10 Reserved");
  Label(settings,"Cabinet name");cabName.Width=270;cabName.Text="My Virtual Pinball";settings.Controls.Add(cabName);
  Label(settings,"Teensy COM port (DOF)");comPort.Width=125;comPort.Text="COM3";settings.Controls.Add(comPort);
  Label(settings,"Firmware / hardware layout");
  SetupCombo(firmwareMode,new[]{"Firmware 1.5  |  10 ports  |  512 LEDs/port","Firmware 1.4  |  8 ports  |  1100 LEDs/port"},480);
  settings.Controls.Add(firmwareMode);
  firmwareDescription.AutoSize=true;firmwareDescription.MaximumSize=new Size(540,0);
  firmwareDescription.ForeColor=Color.DarkSlateGray;settings.Controls.Add(firmwareDescription);
  firmwareMode.SelectedIndexChanged+=(s,e)=>UpdateFirmwareMode();
  // Legacy CAD styling remains available for external custom drawings.
  SetupCombo(drawingStyle,new[]{"Technical shaded","Technical wireframe","Technical high contrast"},260);
  drawingStyle.SelectedIndexChanged+=(s,e)=>{cabinet.Style=drawingStyle.SelectedIndex;cabinet.Invalidate();};
  Label(settings,"Existing Teensy controller");SetupCombo(controllerChoice,new[]{"GGS Teensy Controller"},270);settings.Controls.Add(controllerChoice);
  controllerChoice.SelectedIndexChanged+=(s,e)=>{if(!loading&&source!=null)LoadExistingController();};
  Label(settings,"Logical DOF matrix across ports 1–3");
  SetupCombo(port1Mode,new[]{"Legacy 56×8 (port 1)","HD 32×16 modules (96×16 with 3)","HD 16×16 modules","Custom matrix segments"},290);
  settings.Controls.Add(port1Mode);
  Label(settings,"Number of HD modules (left to right)");
  SetupNum(matrixSegments,1,3,95);matrixSegments.Value=3;settings.Controls.Add(matrixSegments);
  matrixSummary.AutoSize=true;matrixSummary.MaximumSize=new Size(540,0);matrixSummary.ForeColor=Color.DarkBlue;
  settings.Controls.Add(matrixSummary);
  Label(settings,"LED count (0 = unused)");SetupNum(leds,0,1100,90);settings.Controls.Add(leds);
  Label(settings,"Matrix width (LEDs)");SetupNum(width,1,512,80);settings.Controls.Add(width);
  Label(settings,"Matrix height (LEDs)");SetupNum(height,1,512,80);settings.Controls.Add(height);
  Label(settings,"RGB channel sequence");SetupCombo(order,Orders,155);settings.Controls.Add(order);
  Label(settings,"DOF direction / LED wiring order");SetupCombo(arrangement,Arrangements,330);settings.Controls.Add(arrangement);
  AddButton(settings,"Test this port now",StartHardwareTest);
  Label(settings,"Speaker rings (port 6)");
  ringPanel.Width=560;ringPanel.Height=460;settings.Controls.Add(ringPanel);
  var ringSettings=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};ringPanel.Controls.Add(ringSettings);
  ringEnabled.Text="Enable speaker rings";ringEnabled.AutoSize=true;ringSettings.Controls.Add(ringEnabled);
  Label(ringSettings,"Wiring");SetupCombo(ringWiring,new[]{"Serial (one after the other)","Parallel (same data)"},260);ringSettings.Controls.Add(ringWiring);
  Label(ringSettings,"LEDs per identical ring");SetupCombo(ringPreset,new[]{"48","57","60","Custom"},110);ringSettings.Controls.Add(ringPreset);
  SetupNum(ringCount,1,1100,95);ringSettings.Controls.Add(ringCount);
  Label(ringSettings,"Left ring direction");SetupCombo(ringLeft,new[]{"Forward","Reverse"},125);ringSettings.Controls.Add(ringLeft);
  Label(ringSettings,"Right ring direction");SetupCombo(ringRight,new[]{"Forward","Reverse"},125);ringSettings.Controls.Add(ringRight);
  ringHelp.AutoSize=true;ringHelp.MaximumSize=new Size(540,0);ringHelp.ForeColor=Color.Maroon;ringSettings.Controls.Add(ringHelp);
  info.AutoSize=true;info.MaximumSize=new Size(540,0);info.ForeColor=Color.DarkSlateGray;settings.Controls.Add(info);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
  root.Controls.Add(bar,0,1);root.SetColumnSpan(bar,2);
  AddButton(bar,"Load custom drawing",LoadDrawing);
  AddButton(bar,"Restore selected artwork",delegate{if(cabinetArt.SelectedIndex>=0&&cabinetArt.SelectedIndex<5)SelectArtwork(cabinetArt.SelectedIndex);});
  AddButton(bar,"Open existing cabinet.xml",OpenXml);
  AddButton(bar,"Export / merge cabinet.xml",ExportXml);
  AddButton(bar,"Save Strip Studio profile",ExportStudioProfile);
  AddButton(bar,"Test selected LEDs",StartHardwareTest);
  AddButton(bar,"Test RGB order",delegate{StartHardwareTest(true);});
  AddButton(bar,"Stop LED test",StopHardwareTest);
  AddButton(bar,"Validate",delegate{ApplyInputs();ValidateAll();MessageBox.Show(this,"Configuration valid. Save or merge your DOF cabinet.xml.","Validation");});
  FormClosing+=(s,e)=>{pendingFocusPort=-1;StopHardwareTest();cabinet.ClearCustomImage();};
  Shown+=(s,e)=>FocusSelectedPortIfReady();
  cabinet.Selected=0;
  selected=0;LoadInputs();
  // Scale all text, input sizes and buttons approximately 200% against the original 9pt UI.
  ScaleEditor(root);
  DetectMatrixPreset();
  UpdateFirmwareMode();
  var active=activeStudioPort==null?null:activeStudioPort();
  if(!String.IsNullOrWhiteSpace(active))comPort.Text=active;
  ringEnabled.CheckedChanged+=(s,e)=>ApplyInputs();
  ringPreset.SelectedIndexChanged+=(s,e)=>{
   if(loading||selected!=5)return;
   if(ringPreset.SelectedIndex<3)ringCount.Value=decimal.Parse(ringPreset.Text);
  };
  ringWiring.SelectedIndexChanged+=(s,e)=>ApplyInputs();
  ringLeft.SelectedIndexChanged+=(s,e)=>ApplyInputs();
  ringRight.SelectedIndexChanged+=(s,e)=>ApplyInputs();
  ringCount.ValueChanged+=(s,e)=>ApplyInputs();
  leds.ValueChanged+=(s,e)=>ApplyInputs();
  width.ValueChanged+=(s,e)=>ApplyInputs();
  height.ValueChanged+=(s,e)=>ApplyInputs();
  order.SelectedIndexChanged+=(s,e)=>ApplyInputs();
  arrangement.SelectedIndexChanged+=(s,e)=>ApplyInputs();
  port1Mode.SelectedIndexChanged+=(s,e)=>{
   if(!loading&&(port1Mode.SelectedIndex==1||port1Mode.SelectedIndex==2)&&
      ports[0].Count==448&&ports[1].Count==0&&ports[2].Count==0){
    loading=true;try{matrixSegments.Value=3;}finally{loading=false;}
   }
   ApplyMatrixPreset();
  };
  matrixSegments.ValueChanged+=(s,e)=>ApplyMatrixPreset();
 }
 static void Label(FlowLayoutPanel target,string text){target.Controls.Add(new Label{Text=text,AutoSize=true,Margin=new Padding(5,14,5,4)});}
 static void ScaleEditor(Control c){
  foreach(Control child in c.Controls){
   if(child is Button){child.Height=Math.Max(60,child.Height*2);child.Font=new Font("Segoe UI",18);}
   if(child is TextBox||child is NumericUpDown||child is ComboBox){
    child.Font=new Font("Segoe UI",18);
    child.Width=Math.Max(child.Width*2,185);
    child.Height=Math.Max(child.Height,43);
   }
   if(child is Label||child is CheckBox)child.Font=new Font("Segoe UI",18,child.Font.Style);
   ScaleEditor(child);
  }
 }
 static void SetupNum(NumericUpDown n,int min,int max,int w){n.Minimum=min;n.Maximum=max;n.Width=w;}
 static void SetupCombo(ComboBox c,string[] values,int w){c.DropDownStyle=ComboBoxStyle.DropDownList;c.Width=w;c.Items.AddRange(values);if(c.Items.Count>0)c.SelectedIndex=0;}
 void AddButton(FlowLayoutPanel row,string title,Action action){var b=new Button{Text=title,AutoSize=true,Height=34};row.Controls.Add(b);b.Click+=(s,e)=>{try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Cabinet Configurator",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};}
 void SelectArtwork(int index){
  if(index==4){
   cabinet.ShowTechnical();
   artworkHint.Text="Built-in technical cabinet: all ten port zones remain clickable.";
   artworkHint.ForeColor=Color.DarkGreen;
   return;
  }
  string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Assets","Cabinets");
  try{
   if(cabinet.LoadAsset(index,folder)){
    artworkHint.Text="Click a numbered port.";
    artworkHint.ForeColor=Color.DarkGreen;
   }else{
    artworkHint.Text="PNG missing: using the interactive technical fallback.";
    artworkHint.ForeColor=Color.DarkRed;
    cabinet.ClearCustomImage();
   }
  }catch(Exception ex){
   cabinet.ShowTechnical();
   artworkHint.Text="PNG unreadable: technical fallback active ("+ex.Message+").";
   artworkHint.ForeColor=Color.DarkRed;
  }
 }
 TeensyFirmware FirmwareProfile {get{return firmwareMode.SelectedIndex==1?TeensyFirmware.Standard14:TeensyFirmware.Standard15;}}
 void UpdateFirmwareMode(){
  if(firmwareMode.SelectedIndex<0)return;
  var fw=FirmwareProfile;
  firmwareDescription.Text=fw.Display+(fw.PortCount==8?" | Physical ports 9 and 10 cannot be used.":"");
  // Keep imported data untouched. Invalid configurations are reported at validate/export.
  leds.Maximum=Math.Max(fw.MaxLedsPerStrip,Math.Max(leds.Value,ports[selected].Count));
  ringCount.Maximum=Math.Max(fw.MaxLedsPerStrip,Math.Max(ringCount.Value,ports[5].RingCount));
  if(!loading)LoadInputs();
 }
 void FocusSelectedPortIfReady(){
  if(pendingFocusPort<0||pendingFocusPort!=selected||IsDisposed||Disposing||
     !IsHandleCreated||!Visible)return;
  Control input=selected==5?(Control)ringCount:(Control)leds;
  if(input.IsDisposed||!input.Visible||!input.CanFocus)return;
  input.Focus();
  editorScroll.ScrollControlIntoView(input);
  pendingFocusPort=-1;
 }
 void SelectPort(int index){
  if(index<0||index>=10)return;
  ApplyInputs();
  if(tester!=null)StopHardwareTest();
  selected=index;cabinet.Selected=index;LoadInputs();
  loading=true;try{portPicker.SelectedIndex=index;}finally{loading=false;}
  cabinet.Invalidate();
  // Focus the most relevant editable field and scroll it into view automatically.
  // This method may run from a setup wizard before ShowDialog creates the handle.
  // Never BeginInvoke on a handle-less or disposing form.
  pendingFocusPort=index;
  FocusSelectedPortIfReady();
 }
 void LoadInputs(){
  loading=true;
  try{
   var p=ports[selected];chosen.Text="PORT "+(selected+1)+"  |  "+Names[selected];
   if(portPicker.SelectedIndex!=selected)portPicker.SelectedIndex=selected;
   leds.Maximum=Math.Max(FirmwareProfile.MaxLedsPerStrip,Math.Max(leds.Value,p.Count));
   leds.Value=Math.Max(0,Math.Min(1100,p.Count));
   width.Value=Math.Max(1,Math.Min(512,p.Width));height.Value=Math.Max(1,Math.Min(512,p.Height));
   order.SelectedItem=p.Order;arrangement.SelectedItem=p.Arrangement;
   port1Mode.Enabled=true;
   bool matrix=selected<3,custom=matrix&&port1Mode.SelectedIndex==3;
   matrixSegments.Enabled=port1Mode.SelectedIndex==1||port1Mode.SelectedIndex==2;
   width.Enabled=custom;height.Enabled=custom;
   info.Text=matrix?"One logical DOF matrix: ports 1–3 carry consecutive LED segments. For 96×16, port 1 = 1–512, port 2 = 513–1024, port 3 = 1025–1536. RGB order and matrix wiring order are shared.":
     "Strip: LED count and RGB order. Arrangement chooses physical LED 1 and travel direction.";
   if(selected>=8)info.Text+=FirmwareProfile.PortCount==8?" Not available on firmware 1.4.":" These outputs are reserved until enabled.";
   ringPanel.Visible=selected==5;
   ringEnabled.Checked=p.Count>0;
   leds.Enabled=selected!=5&&(selected>=3||custom);
   UpdateMatrixSummary();
   ringWiring.SelectedIndex=p.ParallelRings?1:0;
   ringCount.Value=Math.Max(1,Math.Min((int)ringCount.Maximum,p.RingCount));
   ringPreset.SelectedIndex=p.RingCount==48?0:p.RingCount==57?1:p.RingCount==60?2:3;
   ringLeft.SelectedItem=p.RingLeft;ringRight.SelectedItem=p.RingRight;
   ringRight.Enabled=!p.ParallelRings;
   ringHelp.Text=p.ParallelRings?"Parallel wiring mirrors the same data. The right ring cannot use an independent software direction; reverse it physically if needed.":"Serial wiring permits independent logical start/reverse for the two rings.";
  }finally{loading=false;}
 }
 void ApplyInputs(){
  if(loading)return;
  var p=ports[selected];
  p.Count=(int)leds.Value;p.Order=order.Text;p.Arrangement=arrangement.Text;
  if(selected<3){
   // DOF exports one logical matrix. Every physical matrix output shares the same
   // LED color order and scan arrangement; there are no independently configured DOF matrix toys.
   if(port1Mode.SelectedIndex==3){p.Width=(int)width.Value;p.Height=(int)height.Value;}
   else{p.Count=ports[selected].Count;}
   for(int i=0;i<3;i++){ports[i].Order=p.Order;ports[i].Arrangement=p.Arrangement;}
   UpdateMatrixSummary();
  }
  else if(selected==5){
   p.RingCount=(int)ringCount.Value;p.ParallelRings=ringWiring.SelectedIndex==1;
   p.RingLeft=ringLeft.Text;p.RingRight=p.ParallelRings?p.RingLeft:ringRight.Text;
   p.Count=ringEnabled.Checked?p.RingCount*(p.ParallelRings?1:2):0;
   if(p.Count>FirmwareProfile.MaxLedsPerStrip){p.Count=0;loading=true;try{ringEnabled.Checked=false;}finally{loading=false;}info.Text="Speaker rings exceed the selected firmware LED limit. Choose a smaller ring count or parallel wiring.";}
   loading=true;try{leds.Value=p.Count;ringRight.Enabled=!p.ParallelRings;}finally{loading=false;}
   ringHelp.Text=p.ParallelRings?"Parallel wiring has identical data on both rings; independent software direction is unavailable.":"Both rings share port 6 sequentially; reverse can be set for each ring.";
   p.Width=p.Count;p.Height=1;
  }
  else{p.Width=p.Count>0?p.Count:1;p.Height=1;}
  cabinet.Invalidate();
 }
 void ApplyMatrixPreset(){
  if(loading||port1Mode.SelectedIndex<0)return;
  int mode=port1Mode.SelectedIndex;
  if(mode==3){LoadInputs();return;}
  int w=mode==0?56:mode==1?32:16;
  int h=mode==0?8:16;
  int count=mode==0?1:(int)matrixSegments.Value;
  string rgb=ports[0].Order,direction=ports[0].Arrangement;
  // A column-first scan keeps a 32x16 module's 512 LEDs contiguous in
  // a 96x16 global matrix (column-first: 32 columns x 16 rows = 512).
  // Physical panel orientation may require choosing another arrangement.
  if(mode!=0&&direction=="LeftRightAlternateTopDown")direction="TopDownAlternateLeftRight";
  for(int i=0;i<3;i++){
   ports[i].Width=i<count?w:1;
   ports[i].Height=i<count?h:1;
   ports[i].Count=i<count?w*h:0;
   ports[i].Order=rgb;ports[i].Arrangement=direction;
  }
  LoadInputs();cabinet.Invalidate();
 }
 void UpdateMatrixSummary(){
  int n=ports.Take(3).Count(p=>p.Count>0);
  int total=ports.Take(3).Sum(p=>p.Count);
  int widthAll=ports.Take(3).Where(p=>p.Count>0).Sum(p=>p.Width);
  var firstActive=ports.Take(3).FirstOrDefault(p=>p.Count>0);
  int heightAll=firstActive==null?0:firstActive.Height;
  var parts=new List<string>();
  int start=1;
  for(int i=0;i<3;i++){
   int c=ports[i].Count;
   parts.Add("P"+(i+1)+": "+(c>0?start+"–"+(start+c-1):"Off"));
   start+=c;
  }
  matrixSummary.Text="DOF matrix: "+widthAll+" × "+heightAll+" = "+total+" LEDs, "+n+" physical outputs. "+String.Join("  |  ",parts.ToArray());
 }
 void DetectMatrixPreset(){
  loading=true;
  try{
   int count=ports.Take(3).Count(p=>p.Count>0);
   bool legacy=count==1&&ports[0].Width==56&&ports[0].Height==8&&ports[0].Count==448;
   bool module32=count>0&&Enumerable.Range(0,count).All(i=>ports[i].Width==32&&ports[i].Height==16&&ports[i].Count==512);
   bool module16=count>0&&Enumerable.Range(0,count).All(i=>ports[i].Width==16&&ports[i].Height==16&&ports[i].Count==256);
   port1Mode.SelectedIndex=legacy?0:module32?1:module16?2:3;
   matrixSegments.Value=Math.Max(1,Math.Min(3,count));
  }finally{loading=false;}
  UpdateMatrixSummary();
 }
 void ValidateAll(){
  if(String.IsNullOrWhiteSpace(cabName.Text))throw new InvalidDataException("Enter a cabinet name.");
  for(int i=0;i<10;i++)if(!DofLedMapping.IsValid(ports[i].Arrangement))
   throw new InvalidDataException("Port "+(i+1)+" has an unsupported case-sensitive DOF LedStripArrangementEnum value: "+ports[i].Arrangement);
  if(!System.Text.RegularExpressions.Regex.IsMatch(comPort.Text.Trim(),@"^COM[1-9][0-9]*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new InvalidDataException("Enter a valid COM port such as COM3.");
  for(int i=0;i<10;i++){
   var p=ports[i];
   if(i>=FirmwareProfile.PortCount&&p.Count>0)
   throw new InvalidDataException("Port "+(i+1)+" does not exist on firmware "+FirmwareProfile.Version+".");
  if(p.Count<0||p.Count>FirmwareProfile.MaxLedsPerStrip)
   throw new InvalidDataException("Port "+(i+1)+" LED count must be between 0 and "+FirmwareProfile.MaxLedsPerStrip+".");
   if(i==5&&p.Count>0&&p.RingCount*(p.ParallelRings?1:2)>FirmwareProfile.MaxLedsPerStrip)
    throw new InvalidDataException("Speaker rings exceed the firmware LED limit on port 6.");
   if(i<3&&p.Count>0&&p.Width*p.Height!=p.Count)
    throw new InvalidDataException("Port "+(i+1)+": width x height must equal the LED count.");
  }
  int active=ports.Take(3).Count(p=>p.Count>0);
  for(int i=0;i<active;i++)if(ports[i].Count==0)
   throw new InvalidDataException("Matrix ports must be consecutive, starting from port 1.");
  if(active>0){
   var first=ports[0];
   for(int i=1;i<active;i++)
    if(ports[i].Height!=first.Height||ports[i].Order!=first.Order||ports[i].Arrangement!=first.Arrangement)
     throw new InvalidDataException("All physical matrix segments must have the same height, RGB order and DOF arrangement.");
   if(ports.Take(3).Sum(p=>p.Count)>1536)
    throw new InvalidDataException("A single HD matrix cannot exceed 1536 LEDs on ports 1–3.");
  }
 }
 static XmlElement Element(XmlDocument d,string name,string value){var e=d.CreateElement(name);e.InnerText=value;return e;}
 static void Field(XmlDocument d,XmlElement parent,string key,string value){parent.AppendChild(Element(d,key,value));}
 static void Put(XmlDocument d,XmlElement parent,string key,string value){
  var e=parent.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().FirstOrDefault(n=>n.LocalName==key);
  if(e==null)Field(d,parent,key,value);else e.InnerText=value;
 }
 void AddToy(XmlDocument d,XmlElement toys,int number,string label,int w,int h,string direction,string rgb,int first,string existingName){
  XmlElement e=null;
  // Preserve custom properties such as brightness and gamma on user-imported LedStrip toys.
  if(source!=null&&existingName!=null){
   var original=source.DocumentElement.SelectNodes("*[local-name()='Toys']/*[local-name()='LedStrip']");
   foreach(XmlNode node in original){
    var name=node.SelectSingleNode("*[local-name()='Name']");
    var owner=node.SelectSingleNode("*[local-name()='OutputControllerName']");
    if(name!=null&&owner!=null&&name.InnerText==existingName&&owner.InnerText==selectedController){
     e=(XmlElement)d.ImportNode(node,true);break;
    }
   }
  }
  if(e==null)e=d.CreateElement("LedStrip");
  toys.AppendChild(e);
  Put(d,e,"Name",existingName??("GGS Port "+number+" - "+label));
  Put(d,e,"Width",w.ToString());Put(d,e,"Height",h.ToString());
  Put(d,e,"LedStripArrangement",direction);Put(d,e,"ColorOrder",rgb);
  Put(d,e,"FirstLedNumber",first.ToString());Put(d,e,"OutputControllerName",selectedController);
 }
 static XmlElement RequiredChild(XmlDocument d,XmlElement parent,string name){foreach(XmlNode node in parent.ChildNodes)if(node is XmlElement&&node.LocalName==name)return (XmlElement)node;var e=d.CreateElement(name);parent.AppendChild(e);return e;}
 static XmlElement FindNamed(XmlElement parent,string type,string name){
  foreach(XmlNode n in parent.ChildNodes){var e=n as XmlElement;if(e!=null&&e.LocalName==type){var child=e.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().FirstOrDefault(c=>c.LocalName=="Name");if(child!=null&&child.InnerText==name)return e;}}
  return null;
 }
 // DOF's 1-based LED number equals 1 plus the lengths of ALL preceding ports.
 int PortStart(int index){int n=1;for(int i=0;i<index;i++)n+=ports[i].Count;return n;}
 XmlDocument Generate(){
  var d=new XmlDocument();d.PreserveWhitespace=true;
  if(source!=null)d.LoadXml(source.OuterXml);
  else d.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><Cabinet><Name>My Virtual Pinball</Name><OutputControllers/><Toys/><Colors/><Curves/><AutoConfigEnabled>true</AutoConfigEnabled></Cabinet>");
  var root=d.DocumentElement;if(root==null||root.LocalName!="Cabinet")throw new InvalidDataException("Only a DOF Cabinet XML document can be merged.");
  var name=RequiredChild(d,root,"Name");if(source==null)name.InnerText=cabName.Text;
  var controllers=RequiredChild(d,root,"OutputControllers");
  var toys=RequiredChild(d,root,"Toys");
  foreach(XmlNode node in controllers.ChildNodes){
   var other=node as XmlElement;if(other==null||other.LocalName!="TeensyStripController")continue;
   var otherName=other.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().FirstOrDefault(n=>n.LocalName=="Name");
   var otherPort=other.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().FirstOrDefault(n=>n.LocalName=="ComPortName");
   if(otherPort!=null&&otherPort.InnerText.Equals(comPort.Text.Trim(),StringComparison.OrdinalIgnoreCase)&&
       (otherName==null||otherName.InnerText!=selectedController))
    throw new InvalidDataException("A different TeensyStripController already uses this COM port. Reconcile its entry before exporting.");
  }
  XmlElement controller=FindNamed(controllers,"TeensyStripController",selectedController);
  if(controller==null){controller=d.CreateElement("TeensyStripController");controllers.AppendChild(controller);}
  // Update known settings without dropping vendor-specific or user-defined controller fields.
  Put(d,controller,"Name",selectedController);
  Put(d,controller,"ComPortName",comPort.Text.Trim().ToUpperInvariant());
  Put(d,controller,"ComPortBaudRate","115200");
  // DOF's source buffer is packed sequentially by configured LED counts, not by
  // the Teensy firmware's fixed 512-pixel target stride.
  for(int i=0;i<FirmwareProfile.PortCount;i++)
   Put(d,controller,"NumberOfLedsStrip"+(i+1),ports[i].Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
  if(FirmwareProfile.PortCount==8){
   // Older DOF controller schema has exactly eight output definitions.
   for(int i=9;i<=10;i++){
    var stale=controller.SelectSingleNode("*[local-name()='NumberOfLedsStrip"+i+"']");
    if(stale!=null)controller.RemoveChild(stale);
   }
  }
  for(int i=0;i<10;i++){
   // Backbox and Undercab are intentionally TWO separate DOF LedStrip toys on physical ports 7 and 8.
   // Their FirstLedNumber values cannot overlap, even where an external Config Tool combines the names.
   var oldManaged=toys.ChildNodes.Cast<XmlNode>().OfType<XmlElement>()
      .Where(e=>e.LocalName=="LedStrip"&&e.ChildNodes.Cast<XmlNode>().OfType<XmlElement>()
      .Any(n=>n.LocalName=="Name"&&n.InnerText.StartsWith("GGS Port "+(i+1)+" - ",StringComparison.Ordinal))).ToList();
   foreach(var old in oldManaged)toys.RemoveChild(old);
   // Explicitly adopted legacy toys are replaced, without modifying unrelated toys.
   foreach(var item in toys.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().ToList()){
    var nm=item.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().FirstOrDefault(n=>n.LocalName=="Name");
    var owner=item.ChildNodes.Cast<XmlNode>().OfType<XmlElement>().FirstOrDefault(n=>n.LocalName=="OutputControllerName");
    if(item.LocalName=="LedStrip"&&nm!=null&&owner!=null&&owner.InnerText==selectedController&&importedToyNames[i].Contains(nm.InnerText))toys.RemoveChild(item);
   }
   var p=ports[i];if(p.Count==0)continue;
   if(i<3){
    // All matrix output ports form ONE DOF LedStrip, never 3 independent toys.
    // 96x16 => one 1536-LED toy; DOF splits its buffer as 512/512/512.
    if(i>0)continue;
    if(importedToyNames.Take(3).Any(names=>names.Count>1))
     throw new InvalidDataException("Complex existing matrix LED toy subdivisions require manual reconciliation.");
    int mw=ports.Take(3).Where(x=>x.Count>0).Sum(x=>x.Width);
    AddToy(d,toys,1,"Matrix "+mw+"x"+ports[0].Height,mw,ports[0].Height,
      p.Arrangement,p.Order,PortStart(0),importedToyNames[0].FirstOrDefault());
    continue;
   }
   if(i!=5&&importedToyNames[i].Count>1)
    throw new InvalidDataException("Port "+(i+1)+" has multiple pre-existing LED toys. Importing complex subdivisions requires explicit manual reconciliation; no existing toy was deleted.");
   if(i==5){
    // One mirrored toy in parallel; two non-overlapping toys in serial.
    AddToy(d,toys,6,"Speaker rings"+(p.ParallelRings?" parallel":" left"),p.RingCount,1,
       p.RingLeft=="Reverse"?"RightLeftTopDown":"LeftRightTopDown",p.Order,PortStart(5),
       importedToyNames[5].FirstOrDefault(n=>n.IndexOf("right",StringComparison.OrdinalIgnoreCase)<0));
    if(!p.ParallelRings)
     AddToy(d,toys,6,"Speaker rings right",p.RingCount,1,
       p.RingRight=="Reverse"?"RightLeftTopDown":"LeftRightTopDown",p.Order,PortStart(5)+p.RingCount,
       importedToyNames[5].FirstOrDefault(n=>n.IndexOf("right",StringComparison.OrdinalIgnoreCase)>=0));
   }else{
    AddToy(d,toys,i+1,Names[i],p.Width,p.Height,p.Arrangement,p.Order,PortStart(i),
        importedToyNames[i].FirstOrDefault());
   }
  }
  return d;
 }

 void OpenXml(){
  using(var dlg=new OpenFileDialog{Filter="DOF cabinet XML|*.xml",Title="Open existing cabinet.xml",InitialDirectory=PortableStorage.Cabinets}){
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   LoadXmlFromPath(dlg.FileName);
  }
 }
 public void LoadXmlFromPath(string path){
  if(String.IsNullOrWhiteSpace(path)||!File.Exists(path))throw new FileNotFoundException("DOF cabinet.xml not found.",path);
  var d=new XmlDocument{XmlResolver=null};d.Load(path);
  if(d.DocumentElement==null||d.DocumentElement.LocalName!="Cabinet")throw new InvalidDataException("This is not a DOF cabinet.xml.");
  var controllerList=d.DocumentElement.SelectNodes("*[local-name()='OutputControllers']/*[local-name()='TeensyStripController']");
  HasImportedTeensyController=controllerList!=null&&controllerList.Count>0;
  // A real DOF cabinet may contain other controllers and no Teensy yet.
  // Import it intact and allow this configurator to add a new Teensy output.
  // Validate source before replacing any existing working editor state.
  string previous=sourcePath;
  source=d;sourcePath=path;
  var n=d.DocumentElement.SelectSingleNode("*[local-name()='Name']");if(n!=null)cabName.Text=n.InnerText;
  loading=true;
  try{
   controllerChoice.Items.Clear();
   foreach(XmlNode node in controllerList){
    var nn=node.SelectSingleNode("*[local-name()='Name']");
    if(nn!=null&&!String.IsNullOrWhiteSpace(nn.InnerText))controllerChoice.Items.Add(nn.InnerText);
   }
   if(controllerChoice.Items.Count==0)controllerChoice.Items.Add(ControllerName);
   controllerChoice.SelectedIndex=0;
  }finally{loading=false;}
  LoadExistingController();
  Text="GGS | Cabinet Configurator – "+Path.GetFileName(path);
 }
 public void PrepareWizardTask(CabinetWizardAction action){
  switch(action){
   case CabinetWizardAction.Matrix:
    loading=true;
    try{matrixSegments.Value=3;port1Mode.SelectedIndex=1;}finally{loading=false;}
    ApplyMatrixPreset();SelectPort(0);break;
   case CabinetWizardAction.Strips:SelectPort(3);break;
   case CabinetWizardAction.Rings:SelectPort(5);break;
   case CabinetWizardAction.PortTest:SelectPort(0);break;
   case CabinetWizardAction.ReviewExport:SelectPort(0);break;
   default:SelectPort(0);break;
  }
 }
 void LoadExistingController(){
  if(source==null)return;
  selectedController=controllerChoice.Text;
  for(int i=0;i<10;i++){ports[i]=new PortConfig();importedToyNames[i].Clear();}
  ports[0].Width=56;ports[0].Height=8;
  for(int i=1;i<3;i++){ports[i].Width=32;ports[i].Height=16;}
  var collection=source.DocumentElement.SelectSingleNode("*[local-name()='OutputControllers']") as XmlElement;
  var controller=collection==null?null:FindNamed(collection,"TeensyStripController",selectedController);
  // RequiredChild is not used to mutate the source here: the parent output collection exists for valid DOF configuration.
  if(controller==null){DetectMatrixPreset();LoadInputs();return;}
  foreach(XmlNode n in controller.ChildNodes){
   if(n.LocalName=="ComPortName")comPort.Text=n.InnerText;
   if(n.LocalName.StartsWith("NumberOfLedsStrip")){
    int index,count;
    if(int.TryParse(n.LocalName.Substring("NumberOfLedsStrip".Length),out index)&&index>=1&&index<=10&&int.TryParse(n.InnerText,out count))
     ports[index-1].Count=Math.Max(0,Math.Min(1100,count));
   }
  }
  int stride=Math.Max(1,ports.Max(p=>p.Count));
  int matrixTotal=ports.Take(3).Sum(p=>p.Count);
  bool foundMatrixToy=false;
  var toys=source.DocumentElement.SelectNodes("*[local-name()='Toys']/*[local-name()='LedStrip']");
  foreach(XmlNode toy in toys){
   var owner=toy.SelectSingleNode("*[local-name()='OutputControllerName']");
   if(owner==null||owner.InnerText!=selectedController)continue;
   var start=toy.SelectSingleNode("*[local-name()='FirstLedNumber']");
   int first;if(start==null||!int.TryParse(start.InnerText,out first)||first<1)continue;
   int w=0,h=0;
   var nx=toy.SelectSingleNode("*[local-name()='Width']");
   var ny=toy.SelectSingleNode("*[local-name()='Height']");
   if(nx!=null)int.TryParse(nx.InnerText,out w);if(ny!=null)int.TryParse(ny.InnerText,out h);
   var name=toy.SelectSingleNode("*[local-name()='Name']");
   var rgb=toy.SelectSingleNode("*[local-name()='ColorOrder']");
   var dir=toy.SelectSingleNode("*[local-name()='LedStripArrangement']");
   if(first==1&&matrixTotal>0&&w*h==matrixTotal&&h>0){
    // One logical DOF matrix toy may span three Teensy ports, e.g. 96x16=1536.
    foundMatrixToy=true;
    if(name!=null)importedToyNames[0].Add(name.InnerText);
    for(int k=0;k<3;k++){
     if(ports[k].Count==0)continue;
     if(ports[k].Count%h!=0)
      throw new InvalidDataException("Imported combined matrix height does not divide the port "+(k+1)+" LED count.");
     ports[k].Height=h;ports[k].Width=ports[k].Count/h;
     if(rgb!=null&&Orders.Contains(rgb.InnerText))ports[k].Order=rgb.InnerText;
     if(dir!=null&&Arrangements.Contains(dir.InnerText))ports[k].Arrangement=dir.InnerText;
    }
    continue;
   }
   int index=-1;
   for(int k=0;k<10;k++)
    if(ports[k].Count>0&&first>=PortStart(k)&&first<PortStart(k)+ports[k].Count){index=k;break;}
   if(index<0){
    // Migration fallback for files written by earlier GGS builds with
    // fixed-stride FirstLedNumber values instead of DOF's packed offsets.
    int candidate=(first-1)/stride;
    if(candidate>=0&&candidate<10&&ports[candidate].Count>0&&first==candidate*stride+1)
     index=candidate;
   }
   if(index<0)continue;
   if(name!=null)importedToyNames[index].Add(name.InnerText);
   var p=ports[index];
   if(index<3&&w>0&&h>0){p.Width=w;p.Height=h;}
   if(rgb!=null&&Orders.Contains(rgb.InnerText))p.Order=rgb.InnerText;
   if(dir!=null&&Arrangements.Contains(dir.InnerText))p.Arrangement=dir.InnerText;
   if(index==5){
    p.RingCount=Math.Max(1,w*h);
    p.ParallelRings=!importedToyNames[index].Any(x=>x.ToLowerInvariant().Contains("right"));
    string ringDirection=dir!=null&&dir.InnerText.StartsWith("RightLeft")?"Reverse":"Forward";
    if(name!=null&&name.InnerText.ToLowerInvariant().Contains("right"))p.RingRight=ringDirection;
    else p.RingLeft=ringDirection;
   }
  }
  if(!foundMatrixToy&&matrixTotal>0){
   // Infer a workable panel geometry where an older XML has controller
   // LED counts but no single, matching DOF matrix toy.
   for(int i=0;i<3;i++)if(ports[i].Count>0&&ports[i].Width*ports[i].Height!=ports[i].Count){
    int h=ports[i].Count%16==0?16:ports[i].Count%8==0?8:1;
    ports[i].Height=h;ports[i].Width=ports[i].Count/h;
   }
  }
  if(importedToyNames[5].Count>1){
   ports[5].ParallelRings=false;
   ports[5].RingCount=ports[5].Count/2;
  }
  DetectMatrixPreset();LoadInputs();cabinet.Invalidate();
 }
 void ExportXml(){
  ApplyInputs();ValidateAll();
  var doc=Generate();
  using(var dlg=new SaveFileDialog{Filter="DOF cabinet XML|*.xml",FileName="cabinet.xml",InitialDirectory=PortableStorage.Cabinets,Title="Export DOF cabinet XML"}){
   if(!String.IsNullOrWhiteSpace(sourcePath))dlg.FileName=sourcePath;
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   if(File.Exists(dlg.FileName)){
    if(MessageBox.Show(this,"Back up and overwrite this XML file? Existing non-GGS entries will be retained if you opened this file first.", "Confirm overwrite",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
    if(sourcePath==null||!String.Equals(Path.GetFullPath(dlg.FileName),Path.GetFullPath(sourcePath),StringComparison.OrdinalIgnoreCase))
     throw new InvalidDataException("Open the existing cabinet.xml first to merge. Overwriting an unopened XML file is not allowed.");
    var backup=dlg.FileName+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".bak";
    File.Copy(dlg.FileName,backup,false);
   }
   var temp=dlg.FileName+".ggs.tmp";
   try{doc.Save(temp);if(File.Exists(dlg.FileName))File.Replace(temp,dlg.FileName,null);else File.Move(temp,dlg.FileName);}
   finally{if(File.Exists(temp))File.Delete(temp);}
   source=doc;sourcePath=dlg.FileName;
   MessageBox.Show(this,"DOF cabinet configuration saved.\nNote: Validate against your installed DOF release before deploying.","Export");
  }
 }
 void LoadDrawing(){
  using(var dlg=new OpenFileDialog{Filter="Cabinet drawing|*.png;*.jpg;*.jpeg;*.bmp",Title="Load alternative 45-degree cabinet drawing"}){
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   if(new FileInfo(dlg.FileName).Length>8*1024*1024)throw new InvalidDataException("Drawing file must be smaller than 8 MB.");
   using(var stream=File.OpenRead(dlg.FileName))
   using(var image=Image.FromStream(stream)){
    if(image.Width>4096||image.Height>4096)throw new InvalidDataException("Drawing must not exceed 4096 pixels per side.");
    cabinet.SetCustomImage(new Bitmap(image));cabinetArt.SelectedIndex=5;
    artworkHint.Text="Custom image: uses the F1 hotspot layout; check accuracy before editing.";
    artworkHint.ForeColor=Color.DarkOrange;
   }
  }
 }
 void ValidateSelectedPort(){
  var p=ports[selected];
  if(selected>=FirmwareProfile.PortCount)
   throw new InvalidDataException("Output "+(selected+1)+" does not exist on Firmware "+FirmwareProfile.Version+".");
  if(p.Count<=0||p.Count>FirmwareProfile.MaxLedsPerStrip)
   throw new InvalidDataException("Choose 1–"+FirmwareProfile.MaxLedsPerStrip+" LEDs for the selected output.");
  if(!Orders.Contains(p.Order))throw new InvalidDataException("Invalid RGB channel sequence.");
  if(!DofLedMapping.IsValid(p.Arrangement))throw new InvalidDataException("Invalid case-sensitive DOF LED arrangement: "+p.Arrangement);
  if(selected<3){
   for(int i=0;i<3;i++){
    var seg=ports[i];
    if(seg.Count==0)continue;
    if(seg.Width*seg.Height!=seg.Count||seg.Height!=ports[0].Height)
     throw new InvalidDataException("Matrix port "+(i+1)+" has inconsistent dimensions.");
    if(seg.Order!=p.Order||seg.Arrangement!=p.Arrangement)
     throw new InvalidDataException("All physical segments of the logical DOF matrix must share RGB and direction.");
   }
  }
 }
 void StartHardwareTest(){StartHardwareTest(false);}
 void StartHardwareTest(bool rgbTest){
  ApplyInputs();ValidateSelectedPort();
  if(ports[selected].Count<=0)throw new InvalidDataException("Enable this port and set an LED count first.");
  if(tester!=null)StopHardwareTest();
  if(MessageBox.Show(this,"Connect exclusively to "+comPort.Text.Trim().ToUpperInvariant()+
    " and run a low-brightness moving-pixel test on physical port "+(selected+1)+"?\n"+
    "Strip Studio will automatically release and restore its own connection. Close external DOF or other software using the port.","LED hardware test",
    MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  var p=ports[selected];
  int stride=Math.Max(1,ports.Take(FirmwareProfile.PortCount).Max(x=>x.Count));
  int[] walk=null;
  if(selected>=3&&selected!=5){
   // For linear strips use the exact DOF LedStripArrangementEnum transform;
   // height 1 means LeftRight/RightLeft select physical direction.
   walk=new int[p.Count];
   for(int x=0;x<p.Count;x++)walk[x]=DofLedMapping.LedNumber(p.Count,1,x,0,p.Arrangement);
  }
  if(selected<3){
   // Test the user-selected physical output, but navigate it in the displayed
   // global DOF matrix order. A non-contiguous port/arrangement is rejected.
   var segments=ports.Take(3).ToArray();
   int globalWidth=segments.Where(x=>x.Count>0).Sum(x=>x.Width);
   int globalHeight=segments[0].Height;
   int offset=segments.Take(selected).Sum(x=>x.Width);
   int first=segments.Take(selected).Sum(x=>x.Count);
   walk=DofLedMapping.PortWalk(globalWidth,globalHeight,offset,p.Width,first,p.Count,p.Arrangement);
  }
  // The main studio is allowed to be connected. Transfer serial ownership before opening
  // a dedicated test link, then restore its connection when the test ends.
  bool wasConnected=false;
  try{
   if(releaseStudioPort!=null)wasConnected=releaseStudioPort();
   restoreAfterTest=wasConnected;
   tester=new CabinetHardwareTest(comPort.Text.Trim().ToUpperInvariant(),selected,stride,p.Count,p.Order,
                                  selected==5?p.RingCount:0,selected==5&&!p.ParallelRings,
                                  p.RingLeft,p.RingRight,rgbTest,walk);
   tester.Start();
  }catch{
   if(tester!=null){tester.Dispose();tester=null;}
   RestoreStudio();
   throw;
  }
 }
 void RestoreStudio(){
  bool reconnect=restoreAfterTest;restoreAfterTest=false;
  if(reconnect&&restoreStudioPort!=null)restoreStudioPort(true);
 }
 void StopHardwareTest(){
  try{if(tester!=null){tester.Dispose();tester=null;}}
  finally{RestoreStudio();}
 }
 public Port[] BuildStudioPorts(){
  ApplyInputs();ValidateAll();
  var config=new Port[10];
  for(int i=0;i<10;i++){
   var p=ports[i];bool matrix=i<3;
   config[i]=new Port{
    Number=i+1,Mode=p.Count==0?"Off":matrix?"Matrix":"Strip",Count=p.Count==0?1:p.Count,
    Order=p.Order,Target=matrix?"Backboard":Names[i],Width=matrix?p.Width:p.Count>0?p.Count:1,
    Height=matrix?p.Height:1,X=matrix?(i==0?0:ports.Take(i).Sum(x=>x.Count>0?x.Width:0)):0,Y=0,
    Start=p.Arrangement.StartsWith("RightLeft")?"Top right":p.Arrangement.StartsWith("BottomUp")?"Bottom left":"Top left",
    Scan=p.Arrangement.StartsWith("TopDown")||p.Arrangement.StartsWith("BottomUp")?"Columns":"Rows",
    Zigzag=p.Arrangement.Contains("Alternate")};
  }
  Studio.Validate(config);
  return config;
 }
 void ExportStudioProfile(){
  var config=BuildStudioPorts();
  using(var dlg=new SaveFileDialog{Filter="Strip Studio profile|*.xml",InitialDirectory=PortableStorage.Profiles,FileName="profile-cabinet.xml"}){
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   using(var fs=File.Create(dlg.FileName))new System.Xml.Serialization.XmlSerializer(typeof(Port[])).Serialize(fs,config);
  }
 }
 sealed class CabinetView : Control {
  public int Selected;public int Style;public Action<int> OnPortClick;
  Image customDrawing;
  public void SetCustomImage(Image image){ClearCustomImage();customDrawing=image;Invalidate();}
  public void ClearCustomImage(){if(customDrawing!=null){customDrawing.Dispose();customDrawing=null;}Invalidate();}
  public CabinetView(){DoubleBuffered=true;BackColor=Color.FromArgb(17,24,34);}
  static void Shape(Graphics g,Brush brush,params PointF[] points){g.FillPolygon(brush,points);}
  static void Outline(Graphics g,Pen pen,params PointF[] points){g.DrawPolygon(pen,points);}
  static void Segment(Graphics g,Pen pen,float x1,float y1,float x2,float y2){g.DrawLine(pen,x1,y1,x2,y2);}
  static void Ring(Graphics g,Color color,int x,int y,int radius){
   using(var p=new Pen(color,4))g.DrawEllipse(p,x-radius,y-radius,2*radius,2*radius);
  }
  static readonly PointF[] Points={
   new PointF(309,239),new PointF(335,255),new PointF(365,270),
   new PointF(158,337),new PointF(438,311),new PointF(238,172),
   new PointF(314,100),new PointF(344,442),new PointF(495,421),new PointF(537,458)
  };
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   float scale=Math.Min(ClientSize.Width/580f,ClientSize.Height/510f);
   g.TranslateTransform((ClientSize.Width-580*scale)/2,(ClientSize.Height-510*scale)/2);
   g.ScaleTransform(scale,scale);
   if(customDrawing!=null)g.DrawImage(customDrawing,0,0,580,510);
   else DrawVpin(g);
   using(var title=new Font("Segoe UI",15,FontStyle.Bold))
   using(var subtitle=new Font("Segoe UI",11,FontStyle.Regular))
   using(var pinfont=new Font("Segoe UI",14,FontStyle.Bold)){
    g.DrawString("VIRTUAL PINBALL CABINET",title,Brushes.White,12,8);
    g.DrawString("45° TECHNICAL VIEW · SELECT AN LED AREA",subtitle,Brushes.LightSkyBlue,12,34);
    for(int i=0;i<10;i++){
     var p=Points[i];bool active=i==Selected;
     using(var outer=new SolidBrush(active?Color.Gold:Color.DeepSkyBlue))
     using(var border=new Pen(active?Color.White:Color.FromArgb(200,13,39,58),3)){
      g.FillEllipse(outer,p.X-19,p.Y-19,38,38);
      g.DrawEllipse(border,p.X-19,p.Y-19,38,38);
     }
     var n=(i+1).ToString();
     SizeF sz=g.MeasureString(n,pinfont);
     g.DrawString(n,pinfont,Brushes.Black,p.X-sz.Width/2,p.Y-sz.Height/2-1);
    }
    g.DrawString("9–10 · RESERVED",subtitle,Brushes.LightGray,402,482);
   }
  }
  void DrawVpin(Graphics g){
   Color edge=Style==1?Color.FromArgb(38,225,249):Style==2?Color.White:Color.FromArgb(148,185,215);
   Color cab=Style==2?Color.FromArgb(35,42,50):Color.FromArgb(53,66,85);
   Color dark=Style==2?Color.FromArgb(12,18,24):Color.FromArgb(29,40,58);
   Color light=Style==2?Color.FromArgb(62,75,90):Color.FromArgb(96,114,139);
   using(var main=new SolidBrush(cab))
   using(var shadow=new SolidBrush(dark))
   using(var bright=new SolidBrush(light))
   using(var screen=new SolidBrush(Color.FromArgb(8,21,35)))
   using(var chrome=new Pen(edge,2.4f))
   using(var accent=new Pen(Style==2?Color.Yellow:Color.DeepSkyBlue,3)){
    // Body and four legs of a conventional full-sized virtual pinball cabinet.
    Shape(g,shadow,new PointF(157,360),new PointF(183,360),new PointF(183,477),new PointF(166,486),new PointF(159,477));
    Shape(g,main,new PointF(405,356),new PointF(428,351),new PointF(428,482),new PointF(409,490));
    Shape(g,main,new PointF(257,381),new PointF(275,388),new PointF(270,493),new PointF(252,498));
    Shape(g,shadow,new PointF(148,307),new PointF(279,392),new PointF(282,458),new PointF(147,390));
    Shape(g,main,new PointF(279,392),new PointF(465,294),new PointF(465,369),new PointF(282,458));
    Shape(g,bright,new PointF(146,309),new PointF(323,213),new PointF(465,294),new PointF(279,393));
    Shape(g,screen,new PointF(164,308),new PointF(324,233),new PointF(443,298),new PointF(280,373));
    Outline(g,chrome,new PointF(146,309),new PointF(323,213),new PointF(465,294),new PointF(279,393));
    Outline(g,chrome,new PointF(164,308),new PointF(324,233),new PointF(443,298),new PointF(280,373));
    // Playfield details: two flippers, targets and ball guides.
    Segment(g,accent,263,343,294,345);
    Segment(g,accent,318,351,295,345);
    for(int i=0;i<4;i++){
     using(var target=new SolidBrush(i%2==0?Color.OrangeRed:Color.SkyBlue))
      g.FillEllipse(target,290+i*20,271+i*11,9,13);
    }
    using(var rail=new Pen(Color.FromArgb(190,160,197,225),3)){
     Segment(g,rail,173,307,280,365);
     Segment(g,rail,327,236,437,295);
    }
    // Front apron with launch button, coin door, and side cabinet button.
    Shape(g,shadow,new PointF(279,396),new PointF(463,296),new PointF(465,331),new PointF(282,432));
    g.DrawRectangle(chrome,170,380,46,33);
    using(var coin=new Pen(Color.Silver,2)){g.DrawRectangle(coin,180,387,28,21);g.DrawRectangle(coin,189,391,10,7);}
    g.FillEllipse(Brushes.Red,154,351,12,12);
    g.FillEllipse(Brushes.Red,433,350,13,13);
    // Backbox: upright rectangular scoreboard attached to rear of cabinet.
    Shape(g,shadow,new PointF(220,59),new PointF(340,33),new PointF(379,54),new PointF(378,233),new PointF(220,225));
    Shape(g,bright,new PointF(207,59),new PointF(341,30),new PointF(367,49),new PointF(367,215),new PointF(207,240));
    Shape(g,main,new PointF(220,70),new PointF(342,48),new PointF(353,58),new PointF(353,193),new PointF(220,216));
    Shape(g,screen,new PointF(230,81),new PointF(335,63),new PointF(335,156),new PointF(230,175));
    Outline(g,chrome,new PointF(207,59),new PointF(341,30),new PointF(367,49),new PointF(367,215),new PointF(207,240));
    Outline(g,chrome,new PointF(230,81),new PointF(335,63),new PointF(335,156),new PointF(230,175));
    using(var grid=new Pen(Color.FromArgb(80,38,151,226),1)){
     for(int y=85;y<158;y+=11)Segment(g,grid,235,y,330,y-17);
     for(int x=240;x<338;x+=16)Segment(g,grid,x,83,x,164);
    }
    // Speaker grille and DMD at bottom of backbox.
    Ring(g,Color.Gray,242,196,12);
    Ring(g,Color.Gray,340,178,12);
    Shape(g,screen,new PointF(263,184),new PointF(322,172),new PointF(322,190),new PointF(263,202));
    using(var led=new SolidBrush(Color.Orange))
     for(int x=267;x<320;x+=7)for(int y=181;y<195;y+=6)g.FillRectangle(led,x,y,3,3);
    // Explicit, distinct physical LED zones: matrix, playfield rails, undercab and speakers.
    Segment(g,accent,167,318,250,366);
    Segment(g,accent,370,254,441,293);
    Segment(g,accent,302,444,400,397);
    if(Style==1){
     using(var dash=new Pen(Color.FromArgb(100,50,207,234),1)){
      dash.DashStyle=DashStyle.Dash;
      Segment(g,dash,104,271,104,436);
      Segment(g,dash,490,270,490,390);
      Segment(g,dash,130,440,280,505);
     }
    }
   }
  }
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);
   float scale=Math.Min(ClientSize.Width/580f,ClientSize.Height/510f);
   if(scale<=0)return;
   var p=new PointF((e.X-(ClientSize.Width-580*scale)/2)/scale,
                    (e.Y-(ClientSize.Height-510*scale)/2)/scale);
   for(int i=0;i<10;i++){
    float dx=p.X-Points[i].X,dy=p.Y-Points[i].Y;
    if(dx*dx+dy*dy<=24*24){if(OnPortClick!=null)OnPortClick(i);return;}
   }
  }
 }
}
