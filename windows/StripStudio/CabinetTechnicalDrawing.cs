using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Fully built-in vector fallback for the cabinet selector; no PNG, no runtime dependency.
// Coordinates share the 836×941 artwork canvas with the optional photo renderings.
public static class CabinetTechnicalDrawing {
 public static readonly RectangleF[] Zones={
  new RectangleF(18,226,192,60),  // 1 matrix left
  new RectangleF(18,292,192,60),  // 2 matrix center
  new RectangleF(18,358,192,60),  // 3 matrix right
  new RectangleF(18,450,192,60),  // 4 playfield left
  new RectangleF(626,450,192,60), // 5 playfield right
  new RectangleF(18,135,192,60),  // 6 rings
  new RectangleF(626,135,192,60), // 7 rear backbox
  new RectangleF(626,530,192,60), // 8 undercab
  new RectangleF(626,656,192,60), // 9 reserved
  new RectangleF(626,722,192,60)  // 10 reserved
 };
 static readonly string[] Names={
  "Matrix 1","Matrix 2","Matrix 3","Playfield L","Playfield R",
  "Speaker rings","Backbox (rear)","Undercab","Reserved 9","Reserved 10"
 };
 static PointF P(float x,float y){return new PointF(x,y);}
 static void Poly(Graphics g,Brush brush,params PointF[] points){g.FillPolygon(brush,points);}
 static void Line(Graphics g,Pen pen,params PointF[] points){g.DrawLines(pen,points);}
 public static void Draw(Graphics g,int selected,int hovered){
  using(var baseBrush=new LinearGradientBrush(new Rectangle(0,0,836,941),
    Color.FromArgb(11,24,41),Color.FromArgb(29,43,59),LinearGradientMode.Vertical))
    g.FillRectangle(baseBrush,0,0,836,941);
  using(var title=new Font("Segoe UI",24,FontStyle.Bold))
  using(var subtitle=new Font("Segoe UI",13))
  using(var small=new Font("Segoe UI",11))
  using(var labels=new Font("Segoe UI",13,FontStyle.Bold))
  using(var num=new Font("Segoe UI",19,FontStyle.Bold))
  using(var trim=new Pen(Color.FromArgb(0,204,238),4))
  using(var edge=new Pen(Color.FromArgb(158,191,218),3))
  using(var trace=new Pen(Color.FromArgb(66,114,141),1))
  using(var cabinet=new SolidBrush(Color.FromArgb(44,61,83)))
  using(var cabinetSide=new SolidBrush(Color.FromArgb(26,42,61)))
  using(var top=new SolidBrush(Color.FromArgb(75,101,125)))
  using(var inset=new SolidBrush(Color.FromArgb(5,18,31)))
  using(var strip=new SolidBrush(Color.FromArgb(14,195,230))){
   g.DrawString("CABINET  /  TECHNICAL VIEW",title,Brushes.White,23,20);
   g.DrawString("Embedded fallback  •  10 interactive LED outputs",subtitle,Brushes.LightSkyBlue,25,60);
   // Deliberate 45-degree construction with a sloped playfield, independent backbox,
   // frontal coin door, four legs and one 96×16 matrix at the upper end.
   // Far legs behind cabinet:
   Poly(g,cabinetSide,P(554,556),P(574,559),P(585,789),P(568,796));
   Poly(g,cabinetSide,P(378,618),P(395,628),P(380,812),P(361,816));
   Poly(g,cabinet,P(267,599),P(293,605),P(275,824),P(247,826));
   Poly(g,cabinet,P(494,621),P(520,608),P(533,819),P(505,831));
   // Backbox, offset correctly behind rear playfield edge.
   Poly(g,cabinetSide,P(401,111),P(570,76),P(601,95),P(599,380),P(565,395),P(402,408));
   Poly(g,top,P(398,109),P(564,77),P(585,91),P(585,370),P(400,409));
   Poly(g,inset,P(417,134),P(550,108),P(555,267),P(419,291));
   Line(g,edge,P(398,109),P(564,77),P(585,91),P(585,370),P(400,409),P(398,109));
   using(var glass=new LinearGradientBrush(new Rectangle(419,128,140,165),
     Color.FromArgb(7,33,62),Color.FromArgb(16,87,130),LinearGradientMode.BackwardDiagonal))
      Poly(g,glass,P(427,143),P(539,120),P(543,257),P(429,280));
   // DMD and two speaker rings on the *front*, rear LED strip 7 is dashed/non-visible.
   g.FillRectangle(inset,448,307,76,36);
   using(var glow=new Pen(Color.FromArgb(13,206,239),5)){
    g.DrawEllipse(glow,407,310,40,40);
    g.DrawEllipse(glow,527,293,40,40);
   }
   using(var dash=new Pen(Color.FromArgb(250,176,77),3)){dash.DashStyle=DashStyle.Dash;
    Line(g,dash,P(592,110),P(608,121),P(608,381));}
   // Cabinet sloping body, from rear toward player.
   Poly(g,cabinetSide,P(244,539),P(422,397),P(591,424),P(519,640),P(491,681),P(245,645));
   Poly(g,cabinet,P(243,540),P(491,611),P(491,685),P(244,640));
   Poly(g,cabinetSide,P(491,611),P(592,420),P(593,539),P(491,684));
   Poly(g,top,P(238,516),P(429,365),P(599,412),P(490,611));
   Poly(g,inset,P(267,510),P(433,388),P(562,425),P(478,569));
   Line(g,edge,P(238,516),P(429,365),P(599,412),P(490,611),P(238,516));
   Line(g,trim,P(262,510),P(420,390));
   Line(g,trim,P(575,428),P(477,577));
   // Three adjacent matrix sections at the UPPER END of the PLAYFIELD.
   for(int m=0;m<3;m++){
    float mx=417+m*46;
    Poly(g,cabinetSide,P(mx,390+m*3),P(mx+38,399+m*3),
      P(mx+35,419+m*3),P(mx-3,410+m*3));
    for(int row=0;row<3;row++)for(int col=0;col<7;col++)
      g.FillRectangle(strip,(int)(mx+4+col*4.6),(int)(396+m*3+row*4.3),3,3);
   }
   // Simple playfield targets, ball path and flippers.
   using(var marker=new Pen(Color.FromArgb(221,83,142),4)){
    g.DrawEllipse(marker,380,475,29,25);
    g.DrawEllipse(marker,456,434,22,22);
    g.DrawEllipse(marker,448,510,24,24);
   }
   Line(g,trim,P(369,532),P(411,554));
   Line(g,trim,P(443,558),P(413,551));
   // Front apron + coin door details.
   g.FillRectangle(inset,308,575,90,66);
   g.DrawRectangle(edge,308,575,90,66);
   g.DrawRectangle(trim,338,588,26,22);
   g.DrawEllipse(trim,400,585,15,15);
   Line(g,trim,P(275,660),P(488,714));
   g.DrawString("TEENSY CONTROL BOX",small,Brushes.LightSkyBlue,310,674);
   // Technical height/axis traces and small compass.
   for(int i=0;i<6;i++)Line(g,trace,P(228,185+i*68),P(626,185+i*68));
   g.DrawString("PLAYFIELD / 96 × 16",subtitle,Brushes.LightSkyBlue,290,838);
   g.DrawString("P1  1–512    P2  513–1024    P3  1025–1536",small,Brushes.LightGray,290,871);
   g.DrawString("Port 7: rear wall, not visible from player perspective",small,Brushes.LightGray,235,907);
   // Stable clickable zones, not a single static illustration.
   for(int i=0;i<10;i++){
    var box=Zones[i];bool active=i==selected,over=i==hovered;
    using(var fill=new SolidBrush(active?Color.FromArgb(67,89,101):
      over?Color.FromArgb(37,84,107):Color.FromArgb(20,39,58)))
    using(var border=new Pen(active?Color.Gold:over?Color.Cyan:Color.FromArgb(113,169,196),active?3:2)){
     g.FillRectangle(fill,box);g.DrawRectangle(border,box.X,box.Y,box.Width,box.Height);
    }
    using(var badge=new SolidBrush(active?Color.Gold:Color.FromArgb(11,169,213))){
      g.FillRectangle(badge,box.X+7,box.Y+10,45,41);
    }
    g.DrawString((i+1).ToString(),num,Brushes.Black,box.X+14,box.Y+14);
    g.DrawString(Names[i],labels,Brushes.White,box.X+58,box.Y+12);
   }
   // Connector traces stop at clear, physically distinct cabinet targets.
   using(var connect=new Pen(Color.FromArgb(126,199,219),2)){
    Line(g,connect,P(210,257),P(440,408));
    Line(g,connect,P(210,322),P(487,408));
    Line(g,connect,P(210,388),P(538,420));
    Line(g,connect,P(210,480),P(288,493));
    Line(g,connect,P(626,480),P(542,516));
    Line(g,connect,P(210,165),P(415,330));
    Line(g,connect,P(626,165),P(600,265));
    Line(g,connect,P(626,560),P(507,707));
   }
  }
 }
}
