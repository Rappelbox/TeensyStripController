using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Displays separately supplied cabinet PNG artwork; port rectangles remain interactive.
// No labels are burned into control code: each image owns a known pixel-coordinate map.
public sealed class CabinetArtworkView : Control {
 public int Selected=0,Style=0;
 public Action<int> OnPortClick;
 public string ImageFile {get;private set;}
 Image artwork;
 RectangleF imageBox;
 readonly ToolTip hint=new ToolTip();
 int hovered=-1;
 static readonly string[] Names={"Matrix 1","Matrix 2","Matrix 3","Playfield left","Playfield right",
                                  "Speaker rings","Backbox (rear)","Undercab","Reserved 9","Reserved 10"};
 static RectangleF R(float x,float y,float w,float h){return new RectangleF(x,y,w,h);}
 // Four independently reviewed image coordinate sets, image canvas 836 x 941.
 static readonly RectangleF[][] Zones={
  new RectangleF[]{R(672,236,158,50),R(672,289,158,50),R(672,335,158,50),R(70,348,155,56),
   R(645,417,152,55),R(167,226,180,54),R(690,67,133,72),R(220,736,190,48),
   R(665,593,152,42),R(665,635,152,46)}, // F1 white
  new RectangleF[]{R(258,311,148,51),R(410,310,108,52),R(520,309,108,53),R(72,403,145,54),
   R(637,436,140,52),R(170,228,174,56),R(683,65,136,70),R(211,733,188,48),
   R(654,599,153,43),R(654,642,153,43)}, // F1 black
  new RectangleF[]{R(657,235,174,52),R(657,289,174,51),R(657,339,174,51),R(53,350,151,53),
   R(627,421,158,55),R(146,227,178,55),R(677,66,143,72),R(202,738,190,51),
   R(650,597,160,40),R(650,636,160,49)}, // F3 white
  new RectangleF[]{R(259,311,147,53),R(409,311,109,53),R(518,310,112,54),R(74,400,144,54),
   R(635,436,147,54),R(168,227,174,58),R(686,64,137,72),R(209,733,191,48),
   R(651,602,155,40),R(651,642,155,44)} // F3 black
 };
 public int SelectedAssetIndex{get;private set;}
 public bool IsTechnical{get{return artwork==null;}}
 public CabinetArtworkView(){
  SelectedAssetIndex=-1;
  SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|
           ControlStyles.ResizeRedraw,true);
  BackColor=Color.FromArgb(22,28,38);
 }
 public bool LoadAsset(int index,string baseFolder){
  if(index<0||index>=Files.Length)throw new ArgumentOutOfRangeException("index");
  string path=Path.Combine(baseFolder,Files[index]);
  if(!File.Exists(path))return false;
  using(var fs=File.OpenRead(path))using(var source=Image.FromStream(fs)){
   if(source.Width<400||source.Height<400||source.Width>8192||source.Height>8192)
    throw new InvalidDataException("Invalid cabinet image dimensions.");
   ReplaceImage(new Bitmap(source),path,index);
  }
  return true;
 }
 public static readonly string[] Files={
  "hohlkehle_weiss_F1_Dark_Metal_Blue.png",
  "hohlkehle_schwarz_F1_Dark_Metal_Blue.png",
  "hohlkehle_weiss_F3_Graphite_Amber.png",
  "hohlkehle_schwarz_F3_Graphite_Amber.png"
 };
 void ReplaceImage(Image image,string path,int index){
  Image old=artwork;artwork=image;ImageFile=path;SelectedAssetIndex=index;
  if(old!=null)old.Dispose();Invalidate();
 }
 public void SetCustomImage(Image image){ReplaceImage(image,null,0);}
 public void ClearCustomImage(){
  if(artwork!=null){artwork.Dispose();artwork=null;}ImageFile=null;SelectedAssetIndex=-1;Invalidate();
 }
 public void ShowTechnical(){ClearCustomImage();}
 RectangleF[] ActiveZones{get{return artwork==null?CabinetTechnicalDrawing.Zones:Zones[SelectedAssetIndex>=0?SelectedAssetIndex:0];}}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  float iw=artwork!=null?artwork.Width:836,ih=artwork!=null?artwork.Height:941;
  float sx=(ClientSize.Width-10)/iw,sy=(ClientSize.Height-10)/ih;
  float zoom=Math.Max(0.01f,Math.Min(sx,sy));
  imageBox=new RectangleF((ClientSize.Width-iw*zoom)/2f,(ClientSize.Height-ih*zoom)/2f,iw*zoom,ih*zoom);
  if(artwork!=null)g.DrawImage(artwork,imageBox);
  else{
   var old=g.Transform;
   try{
    g.TranslateTransform(imageBox.X,imageBox.Y);
    g.ScaleTransform(zoom,zoom);
    CabinetTechnicalDrawing.Draw(g,Selected,hovered);
   }finally{g.Transform=old;old.Dispose();}
   return;
  }
  // Highlight the exact same hotspot the user can click; no arbitrary floating number overlay.
  RectangleF original=ActiveZones[Selected];
  RectangleF current=new RectangleF(imageBox.X+original.X*zoom,imageBox.Y+original.Y*zoom,
                                     original.Width*zoom,original.Height*zoom);
  using(var fill=new SolidBrush(Color.FromArgb(52,255,194,44)))
  using(var border=new Pen(Color.Gold,Math.Max(2,3*zoom))){
   g.FillRectangle(fill,current);g.DrawRectangle(border,current.X,current.Y,current.Width,current.Height);
  }
  if(hovered>=0&&hovered!=Selected){
   original=ActiveZones[hovered];
   current=new RectangleF(imageBox.X+original.X*zoom,imageBox.Y+original.Y*zoom,
                          original.Width*zoom,original.Height*zoom);
   using(var border=new Pen(Color.Cyan,Math.Max(2,3*zoom)))
    g.DrawRectangle(border,current.X,current.Y,current.Width,current.Height);
  }
 }
 int Hit(Point pt){
  if(!imageBox.Contains(pt.X,pt.Y))return -1;
  float x=(pt.X-imageBox.X)/imageBox.Width*836f;
  float y=(pt.Y-imageBox.Y)/imageBox.Height*941f;
  for(int i=0;i<10;i++)if(ActiveZones[i].Contains(x,y))return i;
  return -1;
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);int current=Hit(e.Location);
  Cursor=current>=0?Cursors.Hand:Cursors.Default;
  if(current!=hovered){
   hovered=current;hint.SetToolTip(this,current>=0?"Port "+(current+1)+" – "+Names[current]:"");
   Invalidate();
  }
 }
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=-1;Cursor=Cursors.Default;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left)return;
  int i=Hit(e.Location);
  if(i>=0&&OnPortClick!=null)OnPortClick(i);
 }
 protected override void Dispose(bool disposing){
  if(disposing){ClearCustomImage();hint.Dispose();}
  base.Dispose(disposing);
 }
}
