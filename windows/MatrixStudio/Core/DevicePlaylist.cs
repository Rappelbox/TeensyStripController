using System.Buffers.Binary;
namespace MatrixStudio.Core;

public static class DevicePlaylist
{
    public const int Limit=128*1024;
    public static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        uint crc=0xffffffff;
        foreach(byte b in bytes){crc^=b;for(int i=0;i<8;i++)crc=(crc>>1)^(0xedb88320u&(uint)-(int)(crc&1));}
        return ~crc;
    }
    public static byte[] Compile(IReadOnlyList<Scene> scenes,MatrixProfile profile,string order,RepeatMode repeat,Func<Scene,TextMask?> masks)
    {
        if(scenes.Count<1||scenes.Count>100||!Enum.IsDefined(repeat)||order.Length!=3||!order.Order().SequenceEqual("BGR"))throw new InvalidDataException("Invalid playlist or matrix profile");
        if(profile.Width!=56&&profile.Width!=96)throw new InvalidDataException("Unsupported matrix");
        using var stream=new MemoryStream();using var w=new BinaryWriter(stream);
        w.Write("TMS2"u8);w.Write((byte)1);w.Write((byte)(profile.Width==96?1:0));w.Write((byte)((profile.Columns?1:0)|(profile.RotateMiddle?2:0)));w.Write((byte)repeat);w.Write((byte)scenes.Count);
        foreach(char c in order)w.Write((byte)"RGB".IndexOf(c));
        foreach(var scene in scenes)
        {
            ConfigurationCodec.ValidateScene(scene);
            var mask=scene.BackgroundOnly?null:masks(scene)??throw new InvalidDataException("Missing glyph mask");
            if(mask!=null&&(mask.Width>8192||mask.Height>profile.Height))throw new InvalidDataException("Glyph mask exceeds profile");
            double duration=SceneTiming.Duration(scene,profile,mask);
            if(!double.IsFinite(duration)||duration*1000>int.MaxValue)throw new InvalidDataException("Scene duration exceeds device limit");
            w.Write((uint)Math.Max(1,Math.Round(duration*1000)));w.Write((ushort)Math.Round(scene.TransitionSeconds*1000));
            w.Write((byte)scene.Transition);w.Write((byte)scene.Motion);w.Write((byte)scene.Alignment);w.Write((byte)scene.Foreground);w.Write((byte)scene.Background);
            w.Write((byte)scene.MasterBrightness);w.Write((byte)scene.BackgroundBrightness);w.Write((byte)scene.PatternSize);
            w.Write((ushort)Math.Round(scene.TextSpeed*100));w.Write((ushort)Math.Round(scene.BackgroundSpeed*100));
            foreach(string hex in new[]{scene.Primary,scene.Secondary,scene.BackgroundA,scene.BackgroundB}){ColorValue.TryParse(hex,out var c);w.Write(c.R);w.Write(c.G);w.Write(c.B);}
            w.Write((byte)(scene.BackgroundOnly?1:0));w.Write((byte)(scene.DurationMode==DurationMode.Cycles&&SceneTiming.Source(scene)==CycleSource.Background&&scene.Background is (BackgroundEffect.Fire or BackgroundEffect.Twinkle)?1:0));
            w.Write((ushort)(mask?.Width??0));w.Write((byte)(mask?.Height??0));w.Write(new byte[3]);
            if(mask!=null)for(int y=0;y<mask.Height;y++)for(int x=0;x<mask.Width;x++)w.Write(mask.At(x,y));
            if(stream.Length>Limit)throw new InvalidDataException("Playlist exceeds 128 KiB device limit; shorten text or reduce scenes.");
        }
        return stream.ToArray();
    }
}
public readonly record struct DeviceStatus(bool Storage,bool HasPlaylist,bool ExternalOverride,bool Playing,uint Bytes,uint Crc)
{
    public static DeviceStatus Parse(byte[] s)=>s.Length==12?new(s[0]!=0,s[1]!=0,s[2]!=0,s[3]!=0,BinaryPrimitives.ReadUInt32LittleEndian(s.AsSpan(4)),BinaryPrimitives.ReadUInt32LittleEndian(s.AsSpan(8))):throw new InvalidDataException("Invalid status");
}
public sealed class DeviceManagement(Protocol protocol)
{
    public void CheckVersion()
    {
        var v=protocol.Command([(byte)'V'],2);
        if(v[0]!=2||v[1]!=0)throw new IOException("Standalone firmware 2.0 required.");
    }
    public DeviceStatus Status()=>DeviceStatus.Parse(protocol.Command([(byte)'q'],12));
    public void Play()=>protocol.Command([(byte)'p']);
    public void Stop()=>protocol.Command([(byte)'s']);
    public DeviceStatus Upload(byte[] data,Action<int>? progress=null)
    {
        if(data.Length<12||data.Length>DevicePlaylist.Limit)throw new InvalidDataException("Invalid device package size");
        uint crc=DevicePlaylist.Crc32(data);
        var begin=new byte[9];begin[0]=(byte)'u';BinaryPrimitives.WriteUInt32LittleEndian(begin.AsSpan(1),(uint)data.Length);BinaryPrimitives.WriteUInt32LittleEndian(begin.AsSpan(5),crc);
        protocol.Command(begin);
        try{
            for(int i=0;i<data.Length;i+=1024){int count=Math.Min(1024,data.Length-i);var chunk=new byte[3+count];chunk[0]=(byte)'d';BinaryPrimitives.WriteUInt16BigEndian(chunk.AsSpan(1),(ushort)count);data.AsSpan(i,count).CopyTo(chunk.AsSpan(3));protocol.Command(chunk);progress?.Invoke((i+count)*100/data.Length);}
            protocol.Command([(byte)'k']);
            var state=Status();if(!state.HasPlaylist||state.Bytes!=data.Length||state.Crc!=crc)throw new IOException("Stored playlist verification failed");
            return state;
        }catch{try{protocol.Command([(byte)'a']);}catch{}throw;}
    }
}
