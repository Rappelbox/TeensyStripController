using System.Text;
namespace MatrixStudio.Core;

public sealed class TextMask
{
    readonly byte[] data;
    public int Width {get;}
    public int Height {get;}
    public TextMask(int width,int height,byte[] pixels)
    {
        if(width<1||height<1||pixels.Length!=width*height)throw new ArgumentException("Invalid text mask");
        Width=width;Height=height;data=(byte[])pixels.Clone();
    }
    public byte At(int x,int y)=>(uint)x<(uint)Width&&(uint)y<(uint)Height?data[y*Width+x]:(byte)0;
}
public enum Motion { Static, Left, Right, Up, Down }
public enum Alignment { Left, Center, Right }
public enum ColorEffect { Solid, Horizontal, Vertical, Rainbow, AnimatedGradient }

public static class TextEngine
{
    // Original compact 5x7 bitmap glyph definitions. Smaller faces are resampled.
    static readonly Dictionary<char,string> Glyphs=new()
    {
        ['0']="0E11131519110E",
        ['1']="040C040404040E",
        ['2']="0E11010204081F",
        ['3']="1E01010601111E",
        ['4']="02060A121F0202",
        ['5']="1F101E0101110E",
        ['6']="0608101E11110E",
        ['7']="1F010204080808",
        ['8']="0E11110E11110E",
        ['9']="0E11110F01020C",
        ['A']="0E11111F111111",
        ['B']="1E11111E11111E",
        ['C']="0E11101010110E",
        ['D']="1E11111111111E",
        ['E']="1F10101E10101F",
        ['F']="1F10101E101010",
        ['G']="0E11101711110F",
        ['H']="1111111F111111",
        ['I']="1F04040404041F",
        ['J']="0702020212120C",
        ['K']="11121418141211",
        ['L']="1010101010101F",
        ['M']="111B1515111111",
        ['N']="11191915131311",
        ['O']="0E11111111110E",
        ['P']="1E11111E101010",
        ['Q']="0E11111115120D",
        ['R']="1E11111E141211",
        ['S']="0F10100E01011E",
        ['T']="1F040404040404",
        ['U']="1111111111110E",
        ['V']="11111111110A04",
        ['W']="11111115151B11",
        ['X']="11110A040A1111",
        ['Y']="11110A04040404",
        ['Z']="1F01020408101F",
        ['Ä']="0A000E111F1111",
        ['Ö']="0A000E1111110E",
        ['Ü']="0A00111111110E",
        ['ß']="0C12121C12121C",
        [' ']="00000000000000",
        ['!']="04040404040004",
        ['?']="0E110102040004",
        ['.']="00000000000606",
        [',']="00000000000604",
        [':']="00060600060600",
        ['-']="0000001F000000",
        ['/']="01010204081010",
        ['+']="0004041F040400",
        ['%']="19190204081313",
        ['_']="0000000000001F",
        ['(']="02040808080402",
        [')']="08040202020408",
        ['=']="00001F001F0000",
        ['°']="06090906000000",
        ['Č']="0A040E1110100F",
        ['Š']="0A040F100E011E",
        ['Ž']="0A041F0204081F",
        ['É']="02041F101E101F",
        ['È']="08041F101E101F",
        ['Ê']="040A1F101E101F",
        ['À']="08040E111F1111",
        ['Á']="02040E111F1111",
        ['Ñ']="0D121119151311",
        ['Ç']="0E111010110E04",
        ['Ø']="0F13151519111E",
        ['€']="06081E081E0806",
        ['£']="0609081E08081F",
        ['¥']="110A041F041F04",
        ['©']="0E11171717110E",
        ['®']="0E111D151D110E",
    };
    public static TextMask ScaleMask(TextMask source,int factor)
    {
        if(factor<1||factor>2)throw new ArgumentOutOfRangeException(nameof(factor));
        int w=source.Width*factor,h=source.Height*factor;var data=new byte[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)data[y*w+x]=source.At(x/factor,y/factor);
        return new(w,h,data);
    }
    public static TextMask PixelFont(string text,int width,int height,int spacing)
    {
        if(width<3||width>5||height<5||height>7||spacing<0||spacing>8||text.Length>512)throw new ArgumentException("Invalid font settings");
        var chars=text.Normalize(NormalizationForm.FormC).EnumerateRunes().ToArray();
        int w=Math.Max(1,chars.Length*(width+spacing)-spacing);
        var pixels=new byte[w*height];
        for(int i=0;i<chars.Length;i++)
        {
            char c=chars[i].IsBmp?(char)chars[i].Value:'?';
            c=c=='ß'?'ß':char.ToUpperInvariant(c);
            string glyph=Glyphs.GetValueOrDefault(c,Glyphs['?']);
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                int sy=(int)Math.Round(y*6.0/(height-1)),sx=(int)Math.Round(x*4.0/(width-1));
                int bits=Convert.ToInt32(glyph.Substring(sy*2,2),16);
                if((bits&(1<<(4-sx)))!=0)pixels[y*w+i*(width+spacing)+x]=255;
            }
        }
        return new(w,height,pixels);
    }
    public static Rgb Mix(Rgb a,Rgb b,double t)
    {
        t=Math.Clamp(t,0,1);
        return new((byte)Math.Round(a.R+(b.R-a.R)*t),(byte)Math.Round(a.G+(b.G-a.G)*t),(byte)Math.Round(a.B+(b.B-a.B)*t));
    }
    static double Mod(double n,double m)=>((n%m)+m)%m;
    public static Rgb[] Render(TextMask mask,Motion motion,Alignment align,double seconds,double speed,Rgb a,Rgb b,Rgb background,ColorEffect effect)
    {
        var frame=Enumerable.Repeat(background,Matrix.Count).ToArray();
        return Render(MatrixProfile.Small,mask,motion,align,seconds,speed,a,b,frame,effect);
    }
    public static Rgb[] Render(MatrixProfile profile,TextMask mask,Motion motion,Alignment align,double seconds,double speed,Rgb a,Rgb b,Rgb[] background,ColorEffect effect)
    {
        if(background.Length!=profile.Count)throw new ArgumentException("Invalid background length");
        int left=align switch{Alignment.Left=>0,Alignment.Right=>profile.Width-mask.Width,_=>(int)Math.Floor((profile.Width-mask.Width)/2.0)};
        int top=(int)Math.Floor((profile.Height-mask.Height)/2.0);
        double distance=Math.Max(0,seconds)*Math.Max(0,speed);
        switch(motion)
        {
            case Motion.Left:left=profile.Width-(int)Mod(distance,profile.Width+mask.Width+1);break;
            case Motion.Right:left=-mask.Width+(int)Mod(distance,profile.Width+mask.Width+1);break;
            case Motion.Up:top=profile.Height-(int)Mod(distance,profile.Height+mask.Height+1);break;
            case Motion.Down:top=-mask.Height+(int)Mod(distance,profile.Height+mask.Height+1);break;
        }
        var result=new Rgb[profile.Count];
        for(int y=0;y<profile.Height;y++)
        for(int x=0;x<profile.Width;x++)
        {
            double u=x/(double)(profile.Width-1);
            Rgb color=effect switch{
                ColorEffect.Horizontal=>Mix(a,b,u),
                ColorEffect.Vertical=>Mix(a,b,y/(double)(profile.Height-1)),
                ColorEffect.AnimatedGradient=>Mix(a,b,(1+Math.Sin((u-seconds*.3)*Math.PI*2))/2),
                ColorEffect.Rainbow=>Rainbow(u+seconds*.15),
                _=>a
            };
            result[y*profile.Width+x]=Mix(background[y*profile.Width+x],color,mask.At(x-left,y-top)/255.0);
        }
        return result;
    }
    static readonly Rgb[] RainbowStops=[new(255,0,0),new(255,255,0),new(0,255,0),new(0,255,255),new(0,0,255),new(255,0,255),new(255,0,0)];
    static Rgb Rainbow(double h)
    {
        double n=Mod(h,1)*6;int i=(int)n;double t=n-i;
        return Mix(RainbowStops[i],RainbowStops[i+1],t);
    }
}
