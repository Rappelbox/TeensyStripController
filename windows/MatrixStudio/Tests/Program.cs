using MatrixStudio.Core;
void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
Check(Matrix.Index(0,0)==0&&Matrix.Index(0,7)==7&&Matrix.Index(1,7)==8&&Matrix.Index(1,0)==15&&Matrix.Index(55,0)==447,"vertical serpentine");
var indices=Enumerable.Range(0,56).SelectMany(x=>Enumerable.Range(0,8).Select(y=>Matrix.Index(x,y))).Order();
Check(indices.SequenceEqual(Enumerable.Range(0,448)),"bijective mapping");
var pixels=new Rgb[448];pixels[0]=new(100,50,20);pixels[55]=new(10,20,30);
var packet=Matrix.Packet(pixels,50,"GRB");
Check(packet.Length==1349&&packet.Take(5).SequenceEqual(new byte[]{82,0,0,1,192}),"packet header");
Check(packet.Skip(5).Take(3).SequenceEqual(new byte[]{25,50,10})&&packet.TakeLast(3).SequenceEqual(new byte[]{10,5,15}),"GRB brightness and final LED");
Check(Matrix.Packet(pixels,0,"RGB").Skip(5).All(x=>x==0),"zero brightness");
using var mock=new Fake([1,5,65,2,0,65,65,65,65,65,65,65,65,65]);
var protocol=new Protocol(mock);Check(protocol.Initialize()=="1.5","firmware handshake");
protocol.Show(packet);
Check(mock.Writes.Select(x=>x[0]).SequenceEqual("VMLCOLCORO".Select(c=>(byte)c)),"command sequence");
using var nack=new Fake([78]);try{new Protocol(nack).Command([79]);throw new Exception("NACK accepted");}catch(System.IO.IOException){Console.WriteLine("OK NACK rejected");}
Console.WriteLine("OK_MATRIX_STUDIO_CORE_TESTS");
sealed class Fake(byte[] responses):ITransport
{
    readonly Queue<byte> queue=new(responses);
    public List<byte[]> Writes {get;}=[];
    public void Write(byte[] data)=>Writes.Add(data);
    public int ReadByte()=>queue.Dequeue();
    public void Dispose(){}
}
