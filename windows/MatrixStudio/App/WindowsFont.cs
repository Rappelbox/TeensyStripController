using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MatrixStudio.Core;
namespace MatrixStudio;

static class WindowsFont
{
    public static TextMask Build(string text,string family,int size,int spacing,bool bold,bool italic)
    {
        var face=new Typeface(new FontFamily(family),italic?FontStyles.Italic:FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
        if(string.IsNullOrEmpty(text))return new(1,Math.Clamp(size,1,16),new byte[Math.Clamp(size,1,16)]);
        // Render at 4x resolution, then fit glyph ink to the chosen LED height.
        const double em=32;
        var runs=text.EnumerateRunes().Select(r=>new FormattedText(r.ToString(),CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,face,em,Brushes.White,1)).ToArray();
        double h=runs.Max(r=>r.Height)+8;
        double scale=size/h;
        double width=runs.Sum(r=>r.WidthIncludingTrailingWhitespace+spacing/scale)+8;
        int w=Math.Clamp((int)Math.Ceiling(width*scale),1,8192);
        int height=Math.Clamp(size,1,16);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale*4,scale*4));
            double x=4;
            foreach(var run in runs){dc.DrawText(run,new Point(x,4));x+=run.WidthIncludingTrailingWhitespace+spacing/scale;}
            dc.Pop();
        }
        var bmp=new RenderTargetBitmap(w*4,height*4,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var raw=new byte[w*height*16*4];bmp.CopyPixels(raw,w*16,0);
        var mask=new byte[w*height];
        for(int y=0;y<height;y++)for(int x=0;x<w;x++){
            int total=0;for(int dy=0;dy<4;dy++)for(int dx=0;dx<4;dx++)total+=raw[((y*4+dy)*w*4+x*4+dx)*4+3];
            mask[y*w+x]=(byte)(total/16);
        }
        return new(w,height,mask);
    }
}
