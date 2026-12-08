using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace MatrixStudio.Core;
public sealed record InputDefinition
{
    public int Version {get;init;}=1;
    public string Name {get;init;}="UTF-8 text";
    public string Format {get;init;}="text-line";
    public int Baud {get;init;}=115200;
    public string Terminator {get;init;}="LF";
    public string Prefix {get;init;}="";
    public string Delimiter {get;init;}=";";
    public int Field {get;init;}=0;
    public string JsonPath {get;init;}="text";
    public string ColorOrder {get;init;}="RGB";
    public string SyncHex {get;init;}="";
    public int TimeoutMs {get;init;}=2000;
    public int MaxLineBytes {get;init;}=4096;
    public static InputDefinition Load(string json)
    {
        var d=JsonSerializer.Deserialize<InputDefinition>(json,new JsonSerializerOptions{PropertyNameCaseInsensitive=true,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow})??throw new InvalidDataException("Empty protocol profile");
        if(d.Version!=1||string.IsNullOrWhiteSpace(d.Name)||d.Name.Length>128||d.Format is not ("text-line" or "delimited-line" or "json-line" or "rgb-frame" or "teensy-led")||d.Baud<1200||d.Baud>2000000||d.Terminator is not ("LF" or "CR")||d.Prefix==null||d.Prefix.Length>256||string.IsNullOrEmpty(d.Delimiter)||d.Delimiter.Length>16||d.Field<0||d.Field>64||string.IsNullOrEmpty(d.JsonPath)||d.JsonPath.Length>128||d.ColorOrder==null||d.ColorOrder.Length!=3||!d.ColorOrder.Order().SequenceEqual("BGR")||d.SyncHex==null||d.SyncHex.Length>32||d.TimeoutMs<100||d.TimeoutMs>60000||d.MaxLineBytes<1||d.MaxLineBytes>65536)throw new InvalidDataException("Invalid protocol profile");
        if(d.SyncHex.Length>0)Convert.FromHexString(d.SyncHex);
        return d;
    }
}
public sealed record InputFrame(string? Text,Rgb[]? Pixels);
public sealed class InputDecoder
{
    readonly InputDefinition d;readonly MatrixProfile profile;
    readonly List<byte> buffer=[];readonly byte[] sync;readonly int[] prefixTable;bool overflow;int synced;bool inFrame;bool discardLegacy;
    int stride=512;readonly Rgb[] physical=new Rgb[5120];byte command;int expected;bool expanded;
    public InputDecoder(InputDefinition definition,MatrixProfile matrix){d=definition;profile=matrix;sync=Convert.FromHexString(d.SyncHex);prefixTable=new int[sync.Length];for(int i=1,j=0;i<sync.Length;i++){while(j>0&&sync[i]!=sync[j])j=prefixTable[j-1];if(sync[i]==sync[j])j++;prefixTable[i]=j;}inFrame=sync.Length==0;}
    Rgb DecodeColor(byte r,byte g,byte b){byte[] v=[r,g,b];return new(v[d.ColorOrder.IndexOf('R')],v[d.ColorOrder.IndexOf('G')],v[d.ColorOrder.IndexOf('B')]);}
    public void Feed(byte value,Action<InputFrame> publish,Action<byte[]>? reply=null)
    {
        if(d.Format=="teensy-led"){Legacy(value,publish,reply);return;}
        if(d.Format=="rgb-frame")
        {
            if(!inFrame){while(synced>0&&value!=sync[synced])synced=prefixTable[synced-1];if(value==sync[synced])synced++;if(synced==sync.Length){inFrame=true;synced=0;}return;}
            buffer.Add(value);
            if(buffer.Count==profile.Count*3){var pixels=new Rgb[profile.Count];for(int i=0;i<pixels.Length;i++)pixels[i]=DecodeColor(buffer[3*i],buffer[3*i+1],buffer[3*i+2]);buffer.Clear();inFrame=sync.Length==0;publish(new(null,pixels));}
            return;
        }
        if(value!=(d.Terminator=="LF"?10:13)){if(buffer.Count<d.MaxLineBytes&&!overflow)buffer.Add(value);else{overflow=true;buffer.Clear();}return;}
        if(overflow){overflow=false;buffer.Clear();return;}
        try{
            string s=new UTF8Encoding(false,true).GetString(buffer.ToArray()).TrimEnd('\r','\n');
            if(!s.StartsWith(d.Prefix,StringComparison.Ordinal))return;s=s[d.Prefix.Length..];
            if(d.Format=="delimited-line"){var fields=s.Split(d.Delimiter,StringSplitOptions.None);if(d.Field>=fields.Length)return;s=fields[d.Field];}
            if(d.Format=="json-line"){using var doc=JsonDocument.Parse(s);var node=doc.RootElement;foreach(var field in d.JsonPath.Split('.')){if(node.ValueKind!=JsonValueKind.Object||!node.TryGetProperty(field,out var next))return;node=next;}s=node.ValueKind==JsonValueKind.String?node.GetString()??"":node.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False?node.ToString():"";}
            if(s.Length>512)s=s[..512];if(s.Length>0)publish(new(s,null));
        }catch(Exception e) when(e is DecoderFallbackException or JsonException){}finally{buffer.Clear();}
    }
    public void ResetPartial(){discardLegacy=false;buffer.Clear();command=0;expected=0;expanded=false;overflow=false;synced=0;inFrame=sync.Length==0;}
    void Legacy(byte value,Action<InputFrame> publish,Action<byte[]>? reply)
    {
        if(discardLegacy)return;
        if(command==0){command=value;expanded=false;expected=value switch{(byte)'L'=>2,(byte)'R'=>4,(byte)'F'=>7,_=>0};if(expected==0)Execute(publish,reply);return;}
        buffer.Add(value);if(!expanded&&command=='R'&&buffer.Count==4){expanded=true;int count=buffer[2]*256+buffer[3];if(count>5120){reply?.Invoke([(byte)'N']);ResetPartial();discardLegacy=true;return;}expected+=count*3;}
        if(buffer.Count==expected)Execute(publish,reply);
    }
    void Execute(Action<InputFrame> publish,Action<byte[]>? reply)
    {
        bool ok=true;
        switch(command){
            case (byte)'V':reply?.Invoke([1,5,(byte)'A']);ResetPartial();return;
            case (byte)'M':reply?.Invoke([2,0,(byte)'A']);ResetPartial();return;
            case (byte)'L':int n=buffer[0]*256+buffer[1];ok=n>=1&&n<=512;if(ok){stride=n;Array.Clear(physical);}break;
            case (byte)'C':Array.Clear(physical);break;
            case (byte)'F':case (byte)'R':
                int first=buffer[0]*256+buffer[1],count=buffer[2]*256+buffer[3];ok=count>0&&first+count<=stride*10;
                if(ok)for(int i=0;i<count;i++){int index=first+i,j=4+(command=='R'?3*i:0);physical[index/stride*512+index%stride]=DecodeColor(buffer[j],buffer[j+1],buffer[j+2]);}break;
            case (byte)'O':
                var pixels=new Rgb[profile.Count];for(int y=0;y<profile.Height;y++)for(int x=0;x<profile.Width;x++){int i=profile.Index(x,y);pixels[y*profile.Width+x]=i%profile.Stride<stride?physical[i/profile.Stride*512+i%profile.Stride]:default;}publish(new(null,pixels));break;
            default:ok=false;break;
        }
        reply?.Invoke([(byte)(ok?'A':'N')]);ResetPartial();
    }
}
