using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

// Separate, disableable quick-start window. Seven guided workflows reuse CabinetDesigner.
public enum CabinetWizardAction {
 ImportCabinet=0,NewCabinet=1,Matrix=2,Strips=3,Rings=4,PortTest=5,ReviewExport=6
}
public sealed class CabinetSetupWizard : Form {
 public CabinetWizardAction SelectedAction {get;private set;}
 public string SelectedFile {get;private set;}
 readonly CabinetWizardPreferences preferences;
 readonly CheckBox startup=new CheckBox();
 public CabinetSetupWizard(CabinetWizardPreferences preferences){
  this.preferences=preferences;
  Text="GGS | Cabinet Setup Assistant";
  Font=new Font("Segoe UI",13);StartPosition=FormStartPosition.CenterParent;
  Width=1050;Height=830;MinimumSize=new Size(780,600);
  AutoScaleMode=AutoScaleMode.Font;
  BackColor=Color.FromArgb(245,248,251);
  var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),RowCount=3,ColumnCount=1};
  root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  Controls.Add(root);
  var head=new Panel{Dock=DockStyle.Fill,Height=115};
  root.Controls.Add(head,0,0);
  var title=new Label{Text="Cabinet Setup Assistant",Font=new Font("Segoe UI",23,FontStyle.Bold),
       ForeColor=Color.FromArgb(14,32,63),AutoSize=true,Location=new Point(8,3)};
  head.Controls.Add(title);
  var intro=new Label{Text="Choose one guided task. You can reopen this assistant at any time from Strip Studio.",
    ForeColor=Color.FromArgb(55,75,95),AutoSize=true,Location=new Point(10,65),Font=new Font("Segoe UI",12)};
  head.Controls.Add(intro);
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};root.Controls.Add(scroll,0,1);
  var tasks=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,RowCount=4,Padding=new Padding(4)};
  tasks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  tasks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  for(int i=0;i<4;i++)tasks.RowStyles.Add(new RowStyle(SizeType.Absolute,128));
  scroll.Controls.Add(tasks);
  AddTask(tasks,0,0,"1  Import cabinet.xml",
   "Read an existing DOF configuration and prefill the editable ports, rings and matrix. Other DOF devices remain unchanged.",
   CabinetWizardAction.ImportCabinet);
  AddTask(tasks,1,0,"2  Create cabinet.xml",
   "Start with an editable 10-port cabinet. Export a separate DOF file when configuration is complete.",
   CabinetWizardAction.NewCabinet);
  AddTask(tasks,0,1,"3  Configure HD matrix",
   "Configure 56×8 or one logical 96×16 matrix across physical outputs 1–3.",
   CabinetWizardAction.Matrix);
  AddTask(tasks,1,1,"4  Configure playfield LEDs",
   "LED counts, exact DOF wiring directions and RGB sequences for playfield ports 4 and 5.",
   CabinetWizardAction.Strips);
  AddTask(tasks,0,2,"5  Configure speaker rings",
   "Choose 48 / 57 / 60 or custom LEDs and serial or parallel wiring on port 6.",
   CabinetWizardAction.Rings);
  AddTask(tasks,1,2,"6  Hardware port test",
   "Choose an output, test LED order and RGB channels. Existing Studio COM connections are handled automatically.",
   CabinetWizardAction.PortTest);
  AddTask(tasks,0,3,"7  Validate and export",
   "Review the DOF settings, save the XML with backup, or export the Studio port profile.",
   CabinetWizardAction.ReviewExport);
  var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Height=65};
  footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,70));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));
  root.Controls.Add(footer,0,2);
  startup.Text="Show assistant when Strip Studio starts";
  startup.AutoSize=true;startup.Checked=preferences.ShowAtStartup;startup.Anchor=AnchorStyles.Left;
  startup.Font=new Font("Segoe UI",12);startup.Margin=new Padding(8,5,0,5);
  startup.CheckedChanged+=(s,e)=>{preferences.ShowAtStartup=startup.Checked;preferences.Save();};
  footer.Controls.Add(startup,0,0);
  var close=new Button{Text="Close",Height=50,Width=155,Anchor=AnchorStyles.Right,DialogResult=DialogResult.Cancel};
  footer.Controls.Add(close,1,0);CancelButton=close;
 }
 void AddTask(TableLayoutPanel layout,int col,int row,string title,string description,CabinetWizardAction action){
  var card=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Margin=new Padding(7),Padding=new Padding(12)};
  var name=new Label{Text=title,Font=new Font("Segoe UI",14,FontStyle.Bold),
   ForeColor=Color.FromArgb(10,46,87),AutoSize=true,Location=new Point(10,9)};
  var body=new Label{Text=description,Font=new Font("Segoe UI",10.5f),
   ForeColor=Color.FromArgb(58,72,88),Location=new Point(12,44),AutoSize=false,Height=48,
   Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top};
  var go=new Button{Text="Open →",Font=new Font("Segoe UI",11,FontStyle.Bold),Height=36,Width=116,
   BackColor=Color.FromArgb(14,165,204),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,
   Anchor=AnchorStyles.Right|AnchorStyles.Bottom};
  go.FlatAppearance.BorderSize=0;
  card.Controls.Add(name);card.Controls.Add(body);card.Controls.Add(go);
  card.Resize+=(s,e)=>{body.Width=Math.Max(130,card.ClientSize.Width-24);
    go.Left=Math.Max(10,card.ClientSize.Width-go.Width-14);go.Top=Math.Max(58,card.ClientSize.Height-go.Height-8);};
  go.Click+=(s,e)=>Choose(action);
  layout.Controls.Add(card,col,row);
 }
 void Choose(CabinetWizardAction action){
  SelectedFile=null;
  if(action==CabinetWizardAction.ImportCabinet){
   using(var picker=new OpenFileDialog{Title="Import an existing DOF cabinet.xml",
    Filter="DOF cabinet XML|*.xml",CheckFileExists=true,InitialDirectory=PortableStorage.Cabinets}){
    if(picker.ShowDialog(this)!=DialogResult.OK)return;
    SelectedFile=picker.FileName;
   }
  }
  SelectedAction=action;
  DialogResult=DialogResult.OK;
  Close();
 }
}
