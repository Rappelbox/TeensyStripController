using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace MatrixStudio.Core;

public sealed record Scene
{
    public string Name {get;init;}="Text";
    public string Text {get;init;}="HELLO WORLD";
    public string Font {get;init;}="Pixel 5x7";
    public int FontSize {get;init;}=7;
    public int Spacing {get;init;}=1;
    public bool Bold {get;init;}
    public bool Italic {get;init;}
    public Motion Motion {get;init;}=Motion.Left;
    public Alignment Alignment {get;init;}=Alignment.Center;
    public double TextSpeed {get;init;}=25;
    public ColorEffect Foreground {get;init;}
    public string Primary {get;init;}="#00C8FF";
    public string Secondary {get;init;}="#ED36AB";
    public bool BackgroundOnly {get;init;}
    public BackgroundEffect Background {get;init;}=BackgroundEffect.Solid;
    public string BackgroundA {get;init;}="#000000";
    public string BackgroundB {get;init;}="#1648C8";
    public int BackgroundBrightness {get;init;}=30;
    public double BackgroundSpeed {get;init;}=.5;
    public int PatternSize {get;init;}=4;
    public int MasterBrightness {get;init;}=15;
    public double Seconds {get;init;}=10;
}
public enum RepeatMode { Once, Loop, Shuffle }
public sealed record DeviceProfile(int Matrix=0,bool Columns=true,bool RotateMiddle=false,string Order="GRB");
public sealed record Configuration
{
    public int Version {get;init;}=1;
    public string Kind {get;init;}="preset";
    public Scene? Current {get;init;}
    public Scene[] Entries {get;init;}=[];
    public RepeatMode Repeat {get;init;}=RepeatMode.Loop;
    public DeviceProfile? Device {get;init;}
}
public static class FontCatalog
{
    static readonly (string Name,int Height)[] Builtins=[("Pixel 5x7",7),("Pixel 4x6",6),("Pixel 3x5",5),("Pixel 5x8",8),("Pixel 6x8",8),("Pixel 10x14",14)];
    public static IEnumerable<string> Names(int height)=>Builtins.Where(f=>f.Height<=height).Select(f=>f.Name);
    public static bool IsPixel(string name)=>Builtins.Any(f=>f.Name==name);
    public static bool Fits(string name,int size,int height)=>IsPixel(name)?Builtins.Any(f=>f.Name==name&&f.Height<=height):size>=3&&size<=height;
    public static TextMask Build(string name,string text,int gap)=>name switch{
        "Pixel 5x7"=>TextEngine.PixelFont(text,5,7,gap),"Pixel 4x6"=>TextEngine.PixelFont(text,4,6,gap),
        "Pixel 3x5"=>TextEngine.PixelFont(text,3,5,gap),"Pixel 5x8"=>TextEngine.PixelFont(text,5,8,gap),
        "Pixel 6x8"=>TextEngine.PixelFont(text,6,8,gap),"Pixel 10x14"=>TextEngine.ScaleMask(TextEngine.PixelFont(text,5,7,gap),2),
        _=>throw new ArgumentException("Unknown pixel font")};
}
public static class ConfigurationCodec
{
    public const int MaxBytes=2*1024*1024,MaxEntries=100;
    static readonly JsonSerializerOptions Options=new(){WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,Converters={new JsonStringEnumConverter(allowIntegerValues:false)}};
    public static void ValidateScene(Scene? s)
    {
        if(s==null||s.Name==null||s.Name.Length>128||s.Text==null||s.Text.Length>512||s.Font==null||s.Font.Length==0||s.Font.Length>256||
            s.FontSize<3||s.FontSize>16||s.Spacing<0||s.Spacing>8||!Enum.IsDefined(s.Motion)||!Enum.IsDefined(s.Alignment)||!Enum.IsDefined(s.Foreground)||!Enum.IsDefined(s.Background)||
            !double.IsFinite(s.TextSpeed)||s.TextSpeed<1||s.TextSpeed>120||!double.IsFinite(s.BackgroundSpeed)||s.BackgroundSpeed<0||s.BackgroundSpeed>3||
            !double.IsFinite(s.Seconds)||s.Seconds<1||s.Seconds>3600||s.PatternSize<2||s.PatternSize>16||s.BackgroundBrightness<0||s.BackgroundBrightness>100||s.MasterBrightness<0||s.MasterBrightness>100||
            !ColorValue.TryParse(s.Primary,out _)||!ColorValue.TryParse(s.Secondary,out _)||!ColorValue.TryParse(s.BackgroundA,out _)||!ColorValue.TryParse(s.BackgroundB,out _))
            throw new InvalidDataException("Invalid scene settings");
    }
    public static void Validate(Configuration c)
    {
        if(c.Version!=1||c.Entries==null||c.Entries.Length>MaxEntries||!Enum.IsDefined(c.Repeat))throw new InvalidDataException("Unsupported configuration");
        switch(c.Kind){
            case "preset":if(c.Current==null||c.Entries.Length!=0||c.Device!=null)throw new InvalidDataException("Invalid preset");break;
            case "playlist":if(c.Current!=null||c.Device!=null)throw new InvalidDataException("Invalid playlist");break;
            case "project":if(c.Current==null||c.Device==null)throw new InvalidDataException("Invalid project");break;
            default:throw new InvalidDataException("Unknown configuration type");
        }
        if(c.Device is {} d&&(d.Matrix<0||d.Matrix>1||d.Order==null||d.Order.Length!=3||!d.Order.Order().SequenceEqual("BGR")||(d.Matrix==0&&d.RotateMiddle)))throw new InvalidDataException("Invalid matrix settings");
        if(c.Current!=null)ValidateScene(c.Current);
        foreach(var s in c.Entries)ValidateScene(s);
    }
    public static string Encode(Configuration c){Validate(c);return JsonSerializer.Serialize(c,Options);}
    public static Configuration Decode(string json)
    {
        if(Encoding.UTF8.GetByteCount(json)>MaxBytes)throw new InvalidDataException("Configuration too large");
        using var doc=JsonDocument.Parse(json);
        if(doc.RootElement.ValueKind!=JsonValueKind.Object||!doc.RootElement.TryGetProperty("version",out _)||!doc.RootElement.TryGetProperty("kind",out _))throw new InvalidDataException("Missing configuration version/type");
        var c=JsonSerializer.Deserialize<Configuration>(json,Options)??throw new InvalidDataException("Empty configuration");
        Validate(c);return c;
    }
}
public sealed class PlaylistPlayer
{
    readonly Random random;
    Scene[] entries=[];
    int[] order=[];
    int position;
    double anchor,elapsed;
    RepeatMode repeat;
    public PlaylistPlayer(Random? random=null){this.random=random??new Random();}
    public bool Active {get;private set;}
    public bool Paused {get;private set;}
    public int Index=>Active?order[position]:-1;
    public Scene? Current=>Active?entries[Index]:null;
    public double Elapsed(double now)=>Active?Math.Max(0,elapsed+(Paused?0:now-anchor)):0;
    public void Start(IEnumerable<Scene> scenes,RepeatMode mode,double now)
    {
        entries=scenes.ToArray();foreach(var s in entries)ConfigurationCodec.ValidateScene(s);
        repeat=mode;order=Enumerable.Range(0,entries.Length).ToArray();
        if(mode==RepeatMode.Shuffle)random.Shuffle(order);
        position=0;elapsed=0;anchor=now;Paused=false;Active=entries.Length>0;
    }
    public void Stop(){Active=false;Paused=false;elapsed=0;}
    public void TogglePause(double now)
    {
        if(!Active)return;
        if(!Paused){elapsed=Elapsed(now);Paused=true;}else{anchor=now;Paused=false;}
    }
    public bool Tick(double now)
    {
        if(!Active||Paused||Elapsed(now)<Current!.Seconds)return false;
        Next(now);return true;
    }
    public void Next(double now)
    {
        if(!Active)return;
        if(++position>=order.Length)
        {
            if(repeat==RepeatMode.Once){Stop();return;}
            if(repeat==RepeatMode.Shuffle){int last=order[^1];random.Shuffle(order);if(order.Length>1&&order[0]==last)(order[0],order[1])=(order[1],order[0]);}
            position=0;
        }
        elapsed=0;anchor=now;
    }
    public void Previous(double now){if(!Active)return;position=Math.Max(0,position-1);elapsed=0;anchor=now;}
}
