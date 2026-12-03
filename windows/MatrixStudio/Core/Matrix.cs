using System;
namespace MatrixStudio.Core;

public readonly record struct Rgb(byte R, byte G, byte B);
public static class Matrix
{
    public const int Width = 56, Height = 8, Count = Width * Height;
    public static int Index(int x, int y)
    {
        if ((uint)x >= Width || (uint)y >= Height) throw new ArgumentOutOfRangeException();
        return x * Height + ((x & 1) == 0 ? y : Height - 1 - y);
    }
    // Logical pixels are row-major; wire order is vertical serpentine.
    public static byte[] Packet(Rgb[] pixels, int brightness, string order)
    {
        if (pixels.Length != Count || brightness < 0 || brightness > 100)
            throw new ArgumentException("Invalid frame or brightness");
        if (order != "RGB" && order != "GRB" && order != "BRG" &&
            order != "BGR" && order != "RBG" && order != "GBR")
            throw new ArgumentException("Invalid color order");
        var packet = new byte[5 + Count * 3];
        packet[0] = (byte)'R';
        packet[3] = (byte)(Count >> 8); packet[4] = (byte)(Count & 255);
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var c = pixels[y * Width + x];
            int i = 5 + Index(x, y) * 3;
            for (int k = 0; k < 3; k++)
                packet[i+k] = (byte)((order[k] switch {'R'=>c.R,'G'=>c.G,_=>c.B}) * brightness / 100);
        }
        return packet;
    }
    public static Rgb[] TestFrame(int mode, double seconds)
    {
        var p = new Rgb[Count];
        int step = (int)(seconds * 30) % Count;
        for(int y=0;y<Height;y++)
        for(int x=0;x<Width;x++)
        {
            int n=Index(x,y);
            p[y*Width+x] = mode switch {
                1 => n==0 ? new(255,255,255) : n==1 ? new(0,0,255) : n==Count-1 ? new(255,0,0) : default,
                2 => n==step ? new(255,255,255) : default,
                3 => new(255,0,0), 4 => new(0,255,0), 5 => new(0,0,255),
                6 => new(255,255,255), 7 => ((x+y)&1)==0 ? new(255,255,255) : default,
                _ => default
            };
        }
        return p;
    }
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
    public string Initialize()
    {
        var v=Command([(byte)'V'],2);
        if(v[0]!=1 || v[1]!=5) throw new System.IO.IOException("Expected firmware 1.5");
        var m=Command([(byte)'M'],2);
        if(m[0]*256+m[1]!=512) throw new System.IO.IOException("Expected 512 LED limit");
        // Clear all outputs at the old maximum length before reconfiguring.
        Command([(byte)'L',2,0]); Command([(byte)'C']); Command([(byte)'O']);
        Command([(byte)'L',1,192]); Command([(byte)'C']); Command([(byte)'O']);
        return $"{v[0]}.{v[1]}";
    }
    public void Show(byte[] packet) { Command(packet); Command([(byte)'O']); }
}
