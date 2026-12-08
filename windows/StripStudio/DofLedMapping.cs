using System;
using System.Collections.Generic;

// Exact, case-sensitive enum values and mapping formulas from Rappelbox/DirectOutput:
// DirectOutput/Cab/Toys/Layer/StripArrangementEnum.cs
// DirectOutput/Cab/Toys/Hardware/LedStrip.cs (LedNr switch).
public static class DofLedMapping {
 public static readonly string[] Names={
  "LeftRightTopDown","LeftRightBottomUp","RightLeftTopDown","RightLeftBottomUp",
  "TopDownLeftRight","TopDownRightLeft","BottomUpLeftRight","BottomUpRightLeft",
  "LeftRightAlternateTopDown","LeftRightAlternateBottomUp",
  "RightLeftAlternateTopDown","RightLeftAlternateBottomUp",
  "TopDownAlternateLeftRight","TopDownAlternateRightLeft",
  "BottomUpAlternateLeftRight","BottomUpAlternateRightLeft",
  "LeftRightAlternateTopDownSplitMatrix"
 };
 public static bool IsValid(string name){return Array.IndexOf(Names,name)>=0;}
 public static int LedNumber(int width,int height,int x,int y,string direction){
  if(width<1||height<1||x<0||x>=width||y<0||y>=height)
   throw new ArgumentOutOfRangeException("x/y","Matrix coordinate outside bounds.");
  // Exact case-sensitive comparison: do not normalize or autocorrect unknown names.
  switch(direction){
   case "LeftRightTopDown":return y*width+x;
   case "LeftRightBottomUp":return (height-1-y)*width+x;
   case "RightLeftTopDown":return y*width+(width-1-x);
   case "RightLeftBottomUp":return (height-1-y)*width+(width-1-x);
   case "TopDownLeftRight":return x*height+y;
   case "TopDownRightLeft":return (width-1-x)*height+y;
   case "BottomUpLeftRight":return x*height+(height-1-y);
   case "BottomUpRightLeft":return (width-1-x)*height+(height-1-y);
   case "LeftRightAlternateTopDown":return width*y+((y&1)==0?x:width-1-x);
   case "LeftRightAlternateBottomUp":{
    int line=height-1-y;return width*line+((line&1)==0?x:width-1-x);
   }
   case "RightLeftAlternateTopDown":return width*y+((y&1)==1?x:width-1-x);
   case "RightLeftAlternateBottomUp":{
    int line=height-1-y;return width*line+((line&1)==1?x:width-1-x);
   }
   case "TopDownAlternateLeftRight":return height*x+((x&1)==0?y:height-1-y);
   case "TopDownAlternateRightLeft":return height*(width-1-x)+((x&1)==1?y:height-1-y);
   case "BottomUpAlternateLeftRight":return height*x+((x&1)==1?y:height-1-y);
   case "BottomUpAlternateRightLeft":return height*(width-1-x)+((x&1)==0?y:height-1-y);
   case "LeftRightAlternateTopDownSplitMatrix":
    if(width%2!=0)throw new ArgumentException("SplitMatrix requires even width.");
    if(x>=width/2)return width*height/2+(width/2)*y+((y&1)==0?x-width/2:width-1-x);
    return (width/2)*y+((y&1)==0?x:width/2-1-x);
   default:throw new ArgumentException("Unknown DOF LedStripArrangementEnum (case-sensitive): "+direction);
  }
 }
 public static int[] PortWalk(int globalWidth,int globalHeight,int segmentX,int segmentWidth,
                               int segmentFirst,int segmentCount,string direction){
  if(globalHeight<1||segmentWidth<1||segmentX<0||segmentX+segmentWidth>globalWidth||
     segmentCount!=segmentWidth*globalHeight)
   throw new ArgumentException("Invalid matrix segment size.");
  var walk=new List<int>(segmentCount);
  // Logical sweep over physical segment from top-left, row by row. DOF mapping
  // maps each logical coordinate to its LED position in the global matrix.
  for(int y=0;y<globalHeight;y++)for(int x=segmentX;x<segmentX+segmentWidth;x++){
   int led=LedNumber(globalWidth,globalHeight,x,y,direction)-segmentFirst;
   if(led<0||led>=segmentCount)
    throw new ArgumentException("The selected DOF arrangement interleaves physical ports. "+
      "One contiguous output cannot represent this visual segment; use a compatible column-first layout.");
   walk.Add(led);
  }
  var seen=new bool[segmentCount];
  foreach(int i in walk){if(seen[i])throw new ArgumentException("DOF mapping contains duplicate LEDs.");seen[i]=true;}
  return walk.ToArray();
 }
}
