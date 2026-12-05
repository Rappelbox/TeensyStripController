namespace MatrixStudio.Core;

public enum CycleSource { None, TextMotion, Foreground, Background }
public static class SceneTiming
{
    // One foreground motion takes precedence over concurrent color and background animations.
    public static CycleSource Source(Scene s)
    {
        if(!s.BackgroundOnly&&s.Text.Length>0)
        {
            if(s.Motion!=Motion.Static)return CycleSource.TextMotion;
            if(s.Foreground is ColorEffect.Rainbow or ColorEffect.AnimatedGradient)return CycleSource.Foreground;
        }
        if(s.BackgroundSpeed>0&&s.Background is (BackgroundEffect.LoopHorizontal or BackgroundEffect.LoopVertical or BackgroundEffect.Breathe or BackgroundEffect.Wave or BackgroundEffect.Scanner or BackgroundEffect.Ripple or BackgroundEffect.Twinkle or BackgroundEffect.Plasma or BackgroundEffect.Fire))return CycleSource.Background;
        return CycleSource.None;
    }
    public static double Period(Scene s,MatrixProfile profile,TextMask? mask=null)
    {
        return Source(s) switch{
            CycleSource.TextMotion when mask!=null=>(s.Motion is Motion.Left or Motion.Right?profile.Width+mask.Width+1:profile.Height+mask.Height+1)/s.TextSpeed,
            CycleSource.Foreground=>1/(s.Foreground==ColorEffect.Rainbow?.15:.3),
            CycleSource.Background=>(s.Background==BackgroundEffect.Plasma?10d:1d)/s.BackgroundSpeed,
            _=>throw new InvalidDataException("No measurable animation cycle")
        };
    }
    public static double Duration(Scene s,MatrixProfile profile,TextMask? mask=null)=>s.DurationMode==DurationMode.Time?s.Seconds:Period(s,profile,mask)*s.Cycles;
    public static double BackgroundPhase(Scene s,double elapsed)
    {
        double phase=elapsed*s.BackgroundSpeed;
        // A random effect has no natural repeat. In counted background playback use a
        // deterministic one-phase loop (8 twinkle or 12 fire steps) instead.
        if(s.DurationMode==DurationMode.Cycles&&Source(s)==CycleSource.Background&&s.Background is (BackgroundEffect.Twinkle or BackgroundEffect.Fire))
            phase-=Math.Floor(phase);
        return phase;
    }
}
public static class SceneTransition
{
    public static Rgb[] Scale(Rgb[] pixels,int brightness)
    {
        if(brightness<0||brightness>100)throw new ArgumentOutOfRangeException(nameof(brightness));
        return pixels.Select(c=>new Rgb((byte)(c.R*brightness/100),(byte)(c.G*brightness/100),(byte)(c.B*brightness/100))).ToArray();
    }
    public static Rgb[] Blend(Rgb[] outgoing,Rgb[] incoming,TransitionMode mode,double progress)
    {
        if(outgoing.Length!=incoming.Length)throw new ArgumentException("Frame size mismatch");
        progress=Math.Clamp(progress,0,1);
        if(mode==TransitionMode.Direct||progress>=1)return incoming;
        if(progress<=0)return outgoing;
        var result=new Rgb[incoming.Length];
        for(int i=0;i<result.Length;i++)result[i]=mode==TransitionMode.FadeBlack?
            progress<.5?TextEngine.Mix(outgoing[i],default,progress*2):TextEngine.Mix(default,incoming[i],progress*2-1):
            TextEngine.Mix(outgoing[i],incoming[i],progress);
        return result;
    }
}
