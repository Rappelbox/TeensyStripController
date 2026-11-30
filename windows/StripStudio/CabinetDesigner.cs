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
 static readonly string[] Arrangements={
 "LeftRightTopDown","LeftRightBottomUp","RightLeftTopDown","RightLeftBottomUp",
 "TopDownLeftRight","TopDownRightLeft","BottomUpLeftRight","BottomUpRightLeft",
 "LeftRightAlternateTopDown","LeftRightAlternateBottomUp","RightLeftAlternateTopDown","RightLeftAlternateBottomUp",
 "TopDownAlternateLeftRight","TopDownAlternateRightLeft","BottomUpAlternateLeftRight","BottomUpAlternateRightLeft"
 };
 sealed class PortConfig {
  public int Count,Width,Height;
  public string Order="GRB",Arrangement="LeftRightTopDown";
  public int RingCount=48;public bool ParallelRings;public string RingLeft="Forward",RingRight="Forward";
 }
 readonly PortConfig[] ports=new PortConfig[10];
 readonly CabinetView cabinet=new CabinetView();
 readonly NumericUpDown leds=new NumericUpDown(),width=new NumericUpDown(),height=new NumericUpDown();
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
 readonly Label chosen=new Label(),info=new Label();
 XmlDocument source;
 string sourcePath;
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
  cabinet.Dock=DockStyle.Fill;cabinet.OnPortClick=SelectPort;root.Controls.Add(cabinet,0,0);
  var right=new Panel{Dock=DockStyle.Fill,AutoScroll=true};root.Controls.Add(right,1,0);
  var settings=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(6)};
  right.Controls.Add(settings);
  chosen.Font=new Font(Font,FontStyle.Bold);chosen.AutoSize=true;settings.Controls.Add(chosen);
  Label(settings,"Click a numbered hotspot to configure its output.");
  Label(settings,"Ports 1–3 Matrix   |   4–5 Playfield   |   6 Speaker rings");
  Label(settings,"7 Backbox   |   8 Undercab   |   9–10 Reserved");
  Label(settings,"Cabinet name");cabName.Width=270;cabName.Text="My Virtual Pinball";settings.Controls.Add(cabName);
  Label(settings,"Teensy COM port (DOF)");comPort.Width=125;comPort.Text="COM3";settings.Controls.Add(comPort);
  Label(settings,"Cabinet drawing");SetupCombo(drawingStyle,new[]{"Technical shaded","Technical wireframe","Technical high contrast"},260);settings.Controls.Add(drawingStyle);
  drawingStyle.SelectedIndexChanged+=(s,e)=>{cabinet.Style=drawingStyle.SelectedIndex;cabinet.Invalidate();};
  Label(settings,"Existing Teensy controller");SetupCombo(controllerChoice,new[]{"GGS Teensy Controller"},270);settings.Controls.Add(controllerChoice);
  controllerChoice.SelectedIndexChanged+=(s,e)=>{if(!loading&&source!=null)LoadExistingController();};
  Label(settings,"Matrix preset");SetupCombo(port1Mode,new[]{"56 x 8 legacy","32 x 16 HD","16 x 16 HD","Custom dimensions"},270);settings.Controls.Add(port1Mode);
  Label(settings,"LED count (0 = unused)");SetupNum(leds,0,512,80);settings.Controls.Add(leds);
  Label(settings,"Matrix width (LEDs)");SetupNum(width,1,512,80);settings.Controls.Add(width);
  Label(settings,"Matrix height (LEDs)");SetupNum(height,1,512,80);settings.Controls.Add(height);
  Label(settings,"RGB channel sequence");SetupCombo(order,Orders,155);settings.Controls.Add(order);
  Label(settings,"LED direction / wiring order");SetupCombo(arrangement,Arrangements,260);settings.Controls.Add(arrangement);
  Label(settings,"Speaker rings (port 6)");
  ringPanel.Width=560;ringPanel.Height=460;settings.Controls.Add(ringPanel);
  var ringSettings=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};ringPanel.Controls.Add(ringSettings);
  ringEnabled.Text="Enable speaker rings";ringEnabled.AutoSize=true;ringSettings.Controls.Add(ringEnabled);
  Label(ringSettings,"Wiring");SetupCombo(ringWiring,new[]{"Serial (one after the other)","Parallel (same data)"},260);ringSettings.Controls.Add(ringWiring);
  Label(ringSettings,"LEDs per identical ring");SetupCombo(ringPreset,new[]{"48","57","60","Custom"},110);ringSettings.Controls.Add(ringPreset);
  SetupNum(ringCount,1,256,80);ringSettings.Controls.Add(ringCount);
  Label(ringSettings,"Left ring direction");SetupCombo(ringLeft,new[]{"Forward","Reverse"},125);ringSettings.Controls.Add(ringLeft);
  Label(ringSettings,"Right ring direction");SetupCombo(ringRight,new[]{"Forward","Reverse"},125);ringSettings.Controls.Add(ringRight);
  ringHelp.AutoSize=true;ringHelp.MaximumSize=new Size(540,0);ringHelp.ForeColor=Color.Maroon;ringSettings.Controls.Add(ringHelp);
  info.AutoSize=true;info.MaximumSize=new Size(540,0);info.ForeColor=Color.DarkSlateGray;settings.Controls.Add(info);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
  root.Controls.Add(bar,0,1);root.SetColumnSpan(bar,2);
  AddButton(bar,"Load drawing PNG",LoadDrawing);
  AddButton(bar,"Default drawing",delegate{cabinet.ClearCustomImage();});
  AddButton(bar,"Open existing cabinet.xml",OpenXml);
  AddButton(bar,"Export / merge cabinet.xml",ExportXml);
  AddButton(bar,"Save Strip Studio profile",ExportStudioProfile);
  AddButton(bar,"Test selected LEDs",StartHardwareTest);
  AddButton(bar,"Test RGB order",delegate{StartHardwareTest(true);});
  AddButton(bar,"Stop LED test",StopHardwareTest);
  AddButton(bar,"Validate",delegate{ApplyInputs();ValidateAll();MessageBox.Show(this,"Configuration valid. Save or merge your DOF cabinet.xml.","Validation");});
  FormClosing+=(s,e)=>{StopHardwareTest();cabinet.ClearCustomImage();};
  cabinet.Selected=0;
  selected=0;LoadInputs();
  // Scale all text, input sizes and buttons approximately 200% against the original 9pt UI.
  ScaleEditor(root);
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
   if(loading||selected>=3)return;
   loading=true;
   try{if(port1Mode.SelectedIndex==0){width.Value=56;height.Value=8;leds.Value=448;}
       else if(port1Mode.SelectedIndex==1){width.Value=32;height.Value=16;leds.Value=512;}
       else if(port1Mode.SelectedIndex==2){width.Value=16;height.Value=16;leds.Value=256;}}
   finally{loading=false;}ApplyInputs();
  };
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
 void SelectPort(int index){ApplyInputs();selected=index;cabinet.Selected=index;LoadInputs();cabinet.Invalidate();}
 void LoadInputs(){
  loading=true;
  try{
   var p=ports[selected];chosen.Text="PORT "+(selected+1)+"  |  "+Names[selected];
   leds.Value=Math.Max(0,Math.Min(512,p.Count));
   width.Value=Math.Max(1,Math.Min(512,p.Width));height.Value=Math.Max(1,Math.Min(512,p.Height));
   order.SelectedItem=p.Order;arrangement.SelectedItem=p.Arrangement;
   port1Mode.Enabled=selected<3;
   if(selected<3)port1Mode.SelectedIndex=p.Width==56&&p.Height==8?0:p.Width==32&&p.Height==16?1:p.Width==16&&p.Height==16?2:3;
   bool matrix=selected<3;
   width.Enabled=matrix;height.Enabled=matrix;
   info.Text=matrix?"Matrix: width x height must equal the LED count when active. The HD module dimensions are provisional and editable.":
     "Strip: LED count and RGB order. Arrangement chooses physical LED 1 and travel direction.";
   if(selected>=8)info.Text+=" These outputs are reserved until enabled.";
   ringPanel.Visible=selected==5;
   ringEnabled.Checked=p.Count>0;
   leds.Enabled=selected!=5;
   ringWiring.SelectedIndex=p.ParallelRings?1:0;
   ringCount.Value=Math.Max(1,Math.Min(256,p.RingCount));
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
  if(selected<3){p.Width=(int)width.Value;p.Height=(int)height.Value;}
  else if(selected==5){
   p.RingCount=(int)ringCount.Value;p.ParallelRings=ringWiring.SelectedIndex==1;
   p.RingLeft=ringLeft.Text;p.RingRight=p.ParallelRings?p.RingLeft:ringRight.Text;
   p.Count=ringEnabled.Checked?p.RingCount*(p.ParallelRings?1:2):0;
   if(p.Count>512){p.Count=0;loading=true;try{ringEnabled.Checked=false;}finally{loading=false;}info.Text="Speaker rings exceed 512 LEDs on this output. Choose a smaller ring count or parallel wiring.";}
   loading=true;try{leds.Value=p.Count;ringRight.Enabled=!p.ParallelRings;}finally{loading=false;}
   ringHelp.Text=p.ParallelRings?"Parallel wiring has identical data on both rings; independent software direction is unavailable.":"Both rings share port 6 sequentially; reverse can be set for each ring.";
   p.Width=p.Count;p.Height=1;
  }
  else{p.Width=p.Count>0?p.Count:1;p.Height=1;}
  cabinet.Invalidate();
 }
 void ValidateAll(){
  if(String.IsNullOrWhiteSpace(cabName.Text))throw new InvalidDataException("Enter a cabinet name.");
  if(!System.Text.RegularExpressions.Regex.IsMatch(comPort.Text.Trim(),@"^COM[1-9][0-9]*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new InvalidDataException("Enter a valid COM port such as COM3.");
  for(int i=0;i<10;i++){
   var p=ports[i];
   if(p.Count<0||p.Count>512)throw new InvalidDataException("Port "+(i+1)+" LED count must be between 0 and 512.");
   if(i==5&&p.Count>0&&p.RingCount*(p.ParallelRings?1:2)>512)
    throw new InvalidDataException("Speaker rings exceed the maximum 512 LEDs on port 6.");
   if(i<3&&p.Count>0&&p.Width*p.Height!=p.Count)
    throw new InvalidDataException("Port "+(i+1)+": width x height must equal the LED count.");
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
  int stride=Math.Max(1,ports.Max(p=>p.Count));
  for(int i=0;i<10;i++)Put(d,controller,"NumberOfLedsStrip"+(i+1),ports[i].Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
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
   if(i!=5&&importedToyNames[i].Count>1)
    throw new InvalidDataException("Port "+(i+1)+" has multiple pre-existing LED toys. Importing complex subdivisions requires explicit manual reconciliation; no existing toy was deleted.");
   if(i==5){
    // One mirrored toy in parallel; two non-overlapping toys in serial.
    AddToy(d,toys,6,"Speaker rings"+(p.ParallelRings?" parallel":" left"),p.RingCount,1,
       p.RingLeft=="Reverse"?"RightLeftTopDown":"LeftRightTopDown",p.Order,5*stride+1,
       importedToyNames[5].FirstOrDefault(n=>n.IndexOf("right",StringComparison.OrdinalIgnoreCase)<0));
    if(!p.ParallelRings)
     AddToy(d,toys,6,"Speaker rings right",p.RingCount,1,
       p.RingRight=="Reverse"?"RightLeftTopDown":"LeftRightTopDown",p.Order,5*stride+p.RingCount+1,
       importedToyNames[5].FirstOrDefault(n=>n.IndexOf("right",StringComparison.OrdinalIgnoreCase)>=0));
   }else{
    AddToy(d,toys,i+1,Names[i],p.Width,p.Height,p.Arrangement,p.Order,i*stride+1,
        importedToyNames[i].FirstOrDefault());
   }
  }
  return d;
 }

 void OpenXml(){
  using(var dlg=new OpenFileDialog{Filter="DOF cabinet XML|*.xml",Title="Open existing cabinet.xml"}){
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   var d=new XmlDocument{XmlResolver=null};d.Load(dlg.FileName);
   if(d.DocumentElement==null||d.DocumentElement.LocalName!="Cabinet")throw new InvalidDataException("Not a cabinet.xml.");
   source=d;sourcePath=dlg.FileName;
   var n=d.DocumentElement.SelectSingleNode("*[local-name()='Name']");if(n!=null)cabName.Text=n.InnerText;
   var ct=d.DocumentElement.SelectNodes("*[local-name()='OutputControllers']/*[local-name()='TeensyStripController']");
   loading=true;
   try{
    controllerChoice.Items.Clear();
    foreach(XmlNode node in ct){var nn=node.SelectSingleNode("*[local-name()='Name']");if(nn!=null&&!String.IsNullOrWhiteSpace(nn.InnerText))controllerChoice.Items.Add(nn.InnerText);}
    if(controllerChoice.Items.Count==0)controllerChoice.Items.Add(ControllerName);
    controllerChoice.SelectedIndex=0;
   }finally{loading=false;}
   LoadExistingController();
   MessageBox.Show(this,"Loaded cabinet.xml. You can edit the selected Teensy controller, including existing LED toys. Other controllers and toys are preserved.","Import");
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
  if(controller==null){LoadInputs();return;}
  foreach(XmlNode n in controller.ChildNodes){
   if(n.LocalName=="ComPortName")comPort.Text=n.InnerText;
   if(n.LocalName.StartsWith("NumberOfLedsStrip")){
    int index,count;
    if(int.TryParse(n.LocalName.Substring("NumberOfLedsStrip".Length),out index)&&index>=1&&index<=10&&int.TryParse(n.InnerText,out count))
     ports[index-1].Count=Math.Max(0,Math.Min(512,count));
   }
  }
  int stride=Math.Max(1,ports.Max(p=>p.Count));
  var toys=source.DocumentElement.SelectNodes("*[local-name()='Toys']/*[local-name()='LedStrip']");
  foreach(XmlNode toy in toys){
   var owner=toy.SelectSingleNode("*[local-name()='OutputControllerName']");
   if(owner==null||owner.InnerText!=selectedController)continue;
   var start=toy.SelectSingleNode("*[local-name()='FirstLedNumber']");
   int first;if(start==null||!int.TryParse(start.InnerText,out first)||first<1)continue;
   int index=(first-1)/stride;if(index<0||index>=10)continue;
   var name=toy.SelectSingleNode("*[local-name()='Name']");
   if(name!=null)importedToyNames[index].Add(name.InnerText);
   int w=0,h=0;
   var nx=toy.SelectSingleNode("*[local-name()='Width']");
   var ny=toy.SelectSingleNode("*[local-name()='Height']");
   if(nx!=null)int.TryParse(nx.InnerText,out w);if(ny!=null)int.TryParse(ny.InnerText,out h);
   var p=ports[index];
   if(index<3&&w>0&&h>0){p.Width=w;p.Height=h;}
   var rgb=toy.SelectSingleNode("*[local-name()='ColorOrder']");
   if(rgb!=null&&Orders.Contains(rgb.InnerText))p.Order=rgb.InnerText;
   var dir=toy.SelectSingleNode("*[local-name()='LedStripArrangement']");
   if(dir!=null&&Arrangements.Contains(dir.InnerText))p.Arrangement=dir.InnerText;
   if(index==5){
    p.RingCount=Math.Max(1,w*h);
    p.ParallelRings=!importedToyNames[index].Any(x=>x.ToLowerInvariant().Contains("right"));
    string ringDirection=dir!=null&&dir.InnerText.StartsWith("RightLeft")?"Reverse":"Forward";
    if(name!=null&&name.InnerText.ToLowerInvariant().Contains("right"))p.RingRight=ringDirection;
    else p.RingLeft=ringDirection;
   }
  }
  if(importedToyNames[5].Count>1){
   ports[5].ParallelRings=false;
   ports[5].RingCount=ports[5].Count/2;
  }
  LoadInputs();cabinet.Invalidate();
 }
 void ExportXml(){
  ApplyInputs();ValidateAll();
  var doc=Generate();
  using(var dlg=new SaveFileDialog{Filter="DOF cabinet XML|*.xml",FileName="cabinet.xml",Title="Export DOF cabinet XML"}){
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
    cabinet.SetCustomImage(new Bitmap(image));
   }
  }
 }
 void StartHardwareTest(){StartHardwareTest(false);}
 void StartHardwareTest(bool rgbTest){
  ApplyInputs();ValidateAll();
  if(ports[selected].Count<=0)throw new InvalidDataException("Enable this port and set an LED count first.");
  if(tester!=null)StopHardwareTest();
  if(MessageBox.Show(this,"Connect exclusively to "+comPort.Text.Trim().ToUpperInvariant()+
    " and run a low-brightness moving-pixel test on physical port "+(selected+1)+"?\n"+
    "Close DOF and disconnect Strip Studio from this COM port first.","LED hardware test",
    MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  var p=ports[selected];
  int stride=Math.Max(1,ports.Max(x=>x.Count));
  // The main studio is allowed to be connected. Transfer serial ownership before opening
  // a dedicated test link, then restore its connection when the test ends.
  bool wasConnected=false;
  try{
   if(releaseStudioPort!=null)wasConnected=releaseStudioPort();
   restoreAfterTest=wasConnected;
   tester=new CabinetHardwareTest(comPort.Text.Trim().ToUpperInvariant(),selected,stride,p.Count,p.Order,
                                  selected==5?p.RingCount:0,selected==5&&!p.ParallelRings,
                                  p.RingLeft,p.RingRight,rgbTest);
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
 void ExportStudioProfile(){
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
  using(var dlg=new SaveFileDialog{Filter="Strip Studio profile|*.xml",FileName="profile-cabinet.xml"}){
   if(dlg.ShowDialog()!=DialogResult.OK)return;
   using(var fs=File.Create(dlg.FileName))new System.Xml.Serialization.XmlSerializer(typeof(Port[])).Serialize(fs,config);
  }
 }
 sealed class CabinetView : Control {
  public int Selected;public int Style;public Action<int> OnPortClick;
  Image customDrawing;
  public void SetCustomImage(Image image){ClearCustomImage();customDrawing=image;Invalidate();}
  public void ClearCustomImage(){if(customDrawing!=null){customDrawing.Dispose();customDrawing=null;}Invalidate();}
  public CabinetView(){DoubleBuffered=true;BackColor=Color.FromArgb(21,27,37);}
  static void Polygon(Graphics g,Brush brush,params PointF[] pts){g.FillPolygon(brush,pts);}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   float sx=ClientSize.Width/580f,sy=ClientSize.Height/510f;float scale=Math.Min(sx,sy);
   g.TranslateTransform((ClientSize.Width-580*scale)/2,(ClientSize.Height-510*scale)/2);g.ScaleTransform(scale,scale);
   if(customDrawing!=null)g.DrawImage(customDrawing,0,0,580,510);
   else using(var side=new SolidBrush(Style==1?Color.FromArgb(21,27,37):Style==2?Color.FromArgb(8,8,8):Color.FromArgb(47,60,78)))
   using(var top=new SolidBrush(Style==1?Color.FromArgb(26,39,55):Style==2?Color.FromArgb(30,30,30):Color.FromArgb(85,101,123)))
   using(var glass=new SolidBrush(Style==1?Color.FromArgb(18,30,43):Style==2?Color.FromArgb(10,10,10):Color.FromArgb(16,30,44)))
   using(var trim=new Pen(Style==1?Color.Cyan:Style==2?Color.White:Color.FromArgb(150,160,178),Style==2?3:2)){
    // 45-degree cabinet: rear backbox, inclined playfield, body and undercab.
    Polygon(g,side,new PointF(204,45),new PointF(322,24),new PointF(366,56),new PointF(366,170),new PointF(204,196));
    Polygon(g,glass,new PointF(218,61),new PointF(323,43),new PointF(350,65),new PointF(350,157),new PointF(218,173));
    Polygon(g,side,new PointF(115,291),new PointF(348,216),new PointF(478,287),new PointF(459,399),new PointF(227,474),new PointF(115,405));
    Polygon(g,top,new PointF(115,291),new PointF(345,187),new PointF(478,287),new PointF(236,389));
    Polygon(g,glass,new PointF(145,293),new PointF(342,211),new PointF(446,286),new PointF(240,362));
    g.DrawPolygon(trim,new[]{new PointF(115,291),new PointF(345,187),new PointF(478,287),new PointF(236,389)});
    g.DrawLine(Pens.SteelBlue,160,290,242,350);g.DrawLine(Pens.SteelBlue,361,220,451,280);
    g.DrawLine(Pens.DimGray,245,389,240,452);g.DrawLine(Pens.DimGray,446,315,441,385);
    if(Style==1){
     using(var guide=new Pen(Color.FromArgb(100,50,190,220),1)){
      guide.DashStyle=DashStyle.Dash;
      for(int y=236;y<350;y+=15)g.DrawLine(guide,150,y,450,y);
      g.DrawLine(guide,115,405,478,287);
      g.DrawLine(guide,204,45,366,56);
     }
    }
    if(Style==2){
     using(var accent=new Pen(Color.Yellow,2)){
      g.DrawLine(accent,115,291,236,389);
      g.DrawLine(accent,345,187,478,287);
      g.DrawRectangle(accent,218,61,132,95);
     }
    }
   }
   using(var f=new Font("Segoe UI",10,FontStyle.Bold))
   using(var small=new Font("Segoe UI",8))
   using(var white=new SolidBrush(Color.White)){
    g.DrawString("VIRTUAL PINBALL CABINET  /  45°",f,white,16,12);
    for(int i=0;i<10;i++){
     var p=Points[i];bool active=i==Selected;
     using(var b=new SolidBrush(active?Color.Gold:Color.DeepSkyBlue))
      g.FillEllipse(b,p.X-13,p.Y-13,26,26);
     g.DrawEllipse(Pens.White,p.X-13,p.Y-13,26,26);
     g.DrawString((i+1).ToString(),small,Brushes.Black,p.X-(i==9?8:4),p.Y-7);
    }
    g.DrawString("9-10: reserved outputs",small,white,422,441);
    g.DrawString("Click any numbered point to edit its port.",small,white,16,484);
   }
  }
  static readonly PointF[] Points={
   new PointF(274,265),new PointF(302,248),new PointF(331,230),
   new PointF(153,304),new PointF(438,288),new PointF(249,376),
   new PointF(279,100),new PointF(350,416),new PointF(501,415),new PointF(538,415)
  };
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);float scale=Math.Min(ClientSize.Width/580f,ClientSize.Height/510f);
   var p=new PointF((e.X-(ClientSize.Width-580*scale)/2)/scale,(e.Y-(ClientSize.Height-510*scale)/2)/scale);
   for(int i=0;i<10;i++){float dx=p.X-Points[i].X,dy=p.Y-Points[i].Y;
    if(dx*dx+dy*dy<20*20){if(OnPortClick!=null)OnPortClick(i);return;}}
  }
 }
}
