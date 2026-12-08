using System.Diagnostics;
using System.IO.Ports;
using MatrixStudio.Core;
namespace MatrixStudio;

sealed class SerialTransport : ITransport
{
    readonly SerialPort port;
    public SerialTransport(string name,int timeout=600)
    {
        port=new SerialPort(name,115200){ReadTimeout=timeout,WriteTimeout=Math.Max(timeout,800),DtrEnable=true,Handshake=Handshake.None};
        try { port.Open(); port.DiscardInBuffer(); } catch { port.Dispose(); throw; }
    }
    public void Write(byte[] data)=>port.Write(data,0,data.Length);
    public int ReadByte()=>port.ReadByte();
    public void Dispose()=>port.Dispose();
}

sealed class SerialSession
{
    readonly CancellationTokenSource stop=new();
    readonly Task worker;
    byte[]? latest;
    public string Version {get;private set;}="";
    public double Fps { get; private set; }
    public Task Completion=>worker;
    public SerialSession(string port, MatrixProfile profile, Action<string> ready)
    {
        worker=Task.Run(async ()=>{
            using var transport=new SerialTransport(port);
            var protocol=new Protocol(transport);
            Version=protocol.Initialize(profile.Stride);ready(Version);
            var clock=Stopwatch.StartNew();
            double due=0, measured=0; int frames=0;
            try
            {
                while(!stop.IsCancellationRequested)
                {
                    var ms=clock.Elapsed.TotalMilliseconds;
                    if(ms<due){await Task.Delay(1);continue;}
                    // No unbounded queue: stale frames are overwritten.
                    var frame=Volatile.Read(ref latest);
                    if(frame!=null){protocol.Show(frame);frames++;}
                    due+=1000.0/60;
                    if(due<clock.Elapsed.TotalMilliseconds-1000.0/60)due=clock.Elapsed.TotalMilliseconds;
                    if(ms-measured>=1000){Fps=frames*1000/(ms-measured);frames=0;measured=ms;}
                }
            }
            finally
            {
                // Best effort on orderly stop; do not send new commands after a protocol failure.
                if(stop.IsCancellationRequested)
                    protocol.Show(profile.Packet(new Rgb[profile.Count],0,"GRB"));
            }
        });
    }
    public void Submit(byte[] packet)=>Volatile.Write(ref latest,packet);
    public void Suspend()=>Volatile.Write(ref latest,null);
    public void Stop()=>stop.Cancel();
}
