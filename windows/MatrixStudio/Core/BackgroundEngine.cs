namespace MatrixStudio.Core;

public enum BackgroundEffect
{
    Off,Solid,GradientHorizontal,GradientVertical,LoopHorizontal,LoopVertical,
    Checkerboard,HorizontalStripes,VerticalStripes,DiagonalStripes,Dots,Grid,Diamonds,Zigzag,Bricks,Crosses,
    Breathe,Wave,Scanner,Ripple,Twinkle,Plasma,Fire
}
public readonly record struct BackgroundSettings(BackgroundEffect Effect,Rgb Primary,Rgb Secondary,int Brightness,double Speed,int Scale);
public static class BackgroundEngine
{
    static double Mod(double n,double m)=>((n%m)+m)%m;
    static double Triangle(double n)=>1-Math.Abs(2*Mod(n,1)-1);
    static double Sin(double n)=>(1+Math.Sin(n*Math.Tau))/2;
    static double Hash(int x,int y,int t)
    {
        unchecked{
            uint h=(uint)x*374761393u+(uint)y*668265263u+(uint)t*2246822519u;
            h=(h^(h>>13))*1274126177u;return (h^(h>>16))/4294967295.0;
        }
    }
    public static Rgb[] Render(MatrixProfile profile,BackgroundSettings s,double seconds)
    {
        var pixels=new Rgb[profile.Count];
        if(s.Effect==BackgroundEffect.Off||s.Brightness<=0)return pixels;
        double t=seconds*Math.Max(0,s.Speed),level=Math.Clamp(s.Brightness,0,100)/100.0;
        int scale=Math.Clamp(s.Scale,1,16),w=profile.Width,h=profile.Height;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            double u=x/(double)(w-1),v=y/(double)(h-1);
            int bx=x/scale,by=y/scale,rx=x%scale,ry=y%scale;
            double distance=Math.Sqrt(Math.Pow((x-(w-1)*.5)/h,2)+Math.Pow((y-(h-1)*.5)/h,2));
            double blend=s.Effect switch{
                BackgroundEffect.Solid=>0,
                BackgroundEffect.GradientHorizontal=>u,
                BackgroundEffect.GradientVertical=>v,
                BackgroundEffect.LoopHorizontal=>Triangle(u+t),
                BackgroundEffect.LoopVertical=>Triangle(v+t),
                BackgroundEffect.Checkerboard=>(bx+by)%2,
                BackgroundEffect.HorizontalStripes=>by%2,
                BackgroundEffect.VerticalStripes=>bx%2,
                BackgroundEffect.DiagonalStripes=>((x+y)/scale)%2,
                BackgroundEffect.Dots=>rx==scale/2&&ry==scale/2?0:1,
                BackgroundEffect.Grid=>rx==0||ry==0?0:1,
                BackgroundEffect.Diamonds=>((Math.Abs(rx-scale/2)+Math.Abs(ry-scale/2))<=scale/2)?0:1,
                BackgroundEffect.Zigzag=>((y+(int)(Triangle(x/(double)(scale*2))*scale))/scale)%2,
                BackgroundEffect.Bricks=>ry==0||(x+(by%2)*scale)%(scale*2)==0?0:1,
                BackgroundEffect.Crosses=>rx==scale/2||ry==scale/2?0:1,
                BackgroundEffect.Breathe=>0,
                BackgroundEffect.Wave=>Sin(u*3+v-t),
                BackgroundEffect.Scanner=>0,
                BackgroundEffect.Ripple=>Sin(distance*2-t),
                BackgroundEffect.Twinkle=>Hash(x,y,0),
                BackgroundEffect.Plasma=>(Sin(u*3+t)+Sin(v*2-t)+Sin((u+v)*2+t*.7))/3,
                BackgroundEffect.Fire=>Math.Clamp((1-v)*.8+Hash(x/Math.Max(1,scale/2),y,(int)(t*12))*.35,0,1),
                _=>0};
            double intensity=s.Effect switch{
                BackgroundEffect.Breathe=>.05+.95*Sin(t),
                BackgroundEffect.Scanner=>Math.Max(0,1-Math.Abs(u-Triangle(t))/Math.Max(.03,scale/(double)w)),
                BackgroundEffect.Twinkle=>Hash(x,y,(int)(t*8))>.94?.9:.08,
                BackgroundEffect.Fire=>Math.Clamp((v+.1)*(.5+Hash(x,y,(int)(t*12))*.7),0,1),
                _=>1};
            pixels[y*w+x]=TextEngine.Mix(default,TextEngine.Mix(s.Primary,s.Secondary,blend),level*intensity);
        }
        return pixels;
    }
}
