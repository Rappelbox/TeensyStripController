namespace MatrixStudio.Core;

public readonly record struct Rgb(byte R, byte G, byte B);

// Ports have a shared firmware stride. Logical pixels are row-major.
public sealed record MatrixProfile(int Width,int Height,int PanelWidth,int Ports,bool Columns=true,bool RotateMiddle=false)
{
    public static MatrixProfile Small {get;}=new(56,8,56,1);
    public static MatrixProfile Large {get;}=new(96,16,32,3);
    public int Count=>Width*Height;
    public int Stride=>PanelWidth*Height;
    public int Index(int x,int y)
    {
        if((uint)x>=(uint)Width||(uint)y>=(uint)Height)throw new ArgumentOutOfRangeException();
        int panel=x/PanelWidth,px=x%PanelWidth,py=y;
        if(RotateMiddle&&panel==1){px=PanelWidth-1-px;py=Height-1-py;}
        return panel*Stride+(Columns?px*Height+((px&1)==0?py:Height-1-py):py*PanelWidth+((py&1)==0?px:PanelWidth-1-px));
    }
    public byte[] Packet(Rgb[] pixels,int brightness,string order)
    {
        if(pixels.Length!=Count||brightness<0||brightness>100)throw new ArgumentException("Invalid frame or brightness");
        if(order.Length!=3||!order.Order().SequenceEqual("BGR"))throw new ArgumentException("Invalid color order");
        var packet=new byte[5+Count*3];
        packet[0]=(byte)'R';packet[3]=(byte)(Count>>8);packet[4]=(byte)(Count&255);
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
        {
            var c=pixels[y*Width+x];int i=5+Index(x,y)*3;
            for(int k=0;k<3;k++)packet[i+k]=(byte)((order[k] switch{'R'=>c.R,'G'=>c.G,_=>c.B})*brightness/100);
        }
        return packet;
    }
    public Rgb[] TestFrame(int mode,double seconds)
    {
        var p=new Rgb[Count];int step=(int)(seconds*30)%Count;
        for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
        {
            int n=Index(x,y),local=n%Stride;
            p[y*Width+x]=mode switch{
                1=>local==0?new(255,255,255):local==1?new(0,0,255):local==Stride-1?new(255,0,0):default,
                2=>n==step?new(255,255,255):default,
                3=>new(255,0,0),4=>new(0,255,0),5=>new(0,0,255),6=>new(255,255,255),
                7=>((x+y)&1)==0?new(255,255,255):default,_=>default};
        }
        return p;
    }
}
// Keep the original API for callers and regression tests.
public static class Matrix
{
    public const int Width=56,Height=8,Count=448;
    public static int Index(int x,int y)=>MatrixProfile.Small.Index(x,y);
    public static byte[] Packet(Rgb[] pixels,int brightness,string order)=>MatrixProfile.Small.Packet(pixels,brightness,order);
    public static Rgb[] TestFrame(int mode,double seconds)=>MatrixProfile.Small.TestFrame(mode,seconds);
}
public interface ITransport : IDisposable
{
    void Write(byte[] data);
    int ReadByte();
}
public sealed class Protocol(ITransport transport)
{
    public byte[] Command(byte[] packet, int replyLength=0)
    {
        transport.Write(packet);
        var data=new byte[replyLength];
        for(int i=0;i<replyLength;i++)
        {
            int b=transport.ReadByte(); if(b<0) throw new System.IO.IOException("End of stream");
            data[i]=(byte)b;
        }
        if(transport.ReadByte()!='A') throw new System.IO.IOException("Missing firmware ACK");
        return data;
    }
    public string Initialize(int stride=448)
    {
        if(stride!=448&&stride!=512)throw new ArgumentOutOfRangeException(nameof(stride));
        var v=Command([(byte)'V'],2);
        if(!((v[0]==1&&v[1]==5)||(v[0]==2&&v[1]==0))) throw new System.IO.IOException("Expected firmware 1.5 or 2.0");
        var m=Command([(byte)'M'],2);
        if(m[0]*256+m[1]!=512) throw new System.IO.IOException("Expected 512 LED limit");
        // Clear all outputs at the old maximum length before reconfiguring.
        Command([(byte)'L',2,0]); Command([(byte)'C']); Command([(byte)'O']);
        Command([(byte)'L',(byte)(stride>>8),(byte)(stride&255)]); Command([(byte)'C']); Command([(byte)'O']);
        return $"{v[0]}.{v[1]}";
    }
    public void Show(byte[] packet) { Command(packet); Command([(byte)'O']); }
}
