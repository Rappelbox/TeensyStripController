using System.Globalization;
namespace MatrixStudio.Core;
public static class ColorValue
{
    public static bool TryParse(string? value,out Rgb rgb)
    {
        rgb=default;
        if(value is null||value.Length!=7||value[0]!='#'||!uint.TryParse(value.AsSpan(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out uint n))return false;
        rgb=new((byte)(n>>16),(byte)(n>>8),(byte)n);return true;
    }
    public static string Hex(Rgb c)=>$"#{c.R:X2}{c.G:X2}{c.B:X2}";
    public static Rgb FromHsv(double h,double s,double v)
    {
        h=((h%360)+360)%360;s=Math.Clamp(s,0,1);v=Math.Clamp(v,0,1);
        double c=v*s,x=c*(1-Math.Abs(h/60%2-1)),m=v-c;
        (double r,double g,double b)=((int)(h/60)) switch{0=>(c,x,0d),1=>(x,c,0d),2=>(0d,c,x),3=>(0d,x,c),4=>(x,0d,c),_=>(c,0d,x)};
        return new((byte)Math.Round((r+m)*255),(byte)Math.Round((g+m)*255),(byte)Math.Round((b+m)*255));
    }
    public static (double H,double S,double V) ToHsv(Rgb rgb)
    {
        double r=rgb.R/255d,g=rgb.G/255d,b=rgb.B/255d,max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),d=max-min;
        double h=d==0?0:max==r?60*((g-b)/d%6):max==g?60*((b-r)/d+2):60*((r-g)/d+4);
        return ((h+360)%360,max==0?0:d/max,max);
    }
}
