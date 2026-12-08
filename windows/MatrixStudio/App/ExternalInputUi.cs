using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Windows;
using System.Windows.Controls;
using MatrixStudio.Core;
namespace MatrixStudio;
sealed class InputSession
{
    readonly CancellationTokenSource stop=new();readonly Task worker;
    public string PortName {get;}
    public InputDefinition Definition {get;}
    public Task Completion=>worker;
    public InputFrame? Latest;public long LastTicks;
    public InputSession(string port,InputDefinition definition,MatrixProfile profile)
    {
        PortName=port;Definition=definition;
        worker=Task.Run(()=>{
            using var serial=new SerialPort(port,definition.Baud){ReadTimeout=250,WriteTimeout=500,Handshake=Handshake.None,DtrEnable=true};
            serial.Open();var decoder=new InputDecoder(definition,profile);
            while(!stop.IsCancellationRequested)
            {
                try{int v=serial.ReadByte();if(v>=0)decoder.Feed((byte)v,frame=>{Volatile.Write(ref Latest,frame);Interlocked.Exchange(ref LastTicks,Stopwatch.GetTimestamp());},data=>serial.Write(data,0,data.Length));}
                catch(TimeoutException){decoder.ResetPartial();}
            }
        });
    }
    public InputFrame? Current()=>Stopwatch.GetElapsedTime(Interlocked.Read(ref LastTicks)).TotalMilliseconds<=Definition.TimeoutMs?Volatile.Read(ref Latest):null;
    public void Stop()=>stop.Cancel();
}
sealed partial class MainWindow
{
    InputSession? inputSession;
    bool inputMuted;
    readonly ComboBox inputPorts=new(),inputDefinitions=new();
    readonly Button inputConnect=new(),inputRefresh=new(),inputLoad=new();
    readonly TextBlock inputState=new(){TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap};
    readonly List<InputDefinition> definitions=[];
    string externalText="";
    TextMask? externalMask;
    double externalSince;
    void BuildExternal(Panel page)
    {
        var p=new StackPanel();p.Children.Add(Heading("InputSection"));p.Children.Add(Heading("InputHelp"));
        var row=Columns(2);var l=new StackPanel();Field(l,"InputPort",inputPorts);l.Children.Add(inputRefresh);Put(row,l,0);
        var rr=new StackPanel();Field(rr,"InputProtocol",inputDefinitions);rr.Children.Add(inputLoad);Put(row,rr,1);p.Children.Add(row);
        inputConnect.Margin=new Thickness(0,20,0,20);p.Children.Add(inputConnect);
        var mute=ActionButton("ResumeInput",()=>inputMuted=false);mute.Margin=new Thickness(0,0,0,20);p.Children.Add(mute);p.Children.Add(inputState);page.Children.Add(Card(p,20));
        playlistButtons[inputConnect]="InputConnect";playlistButtons[inputRefresh]="Refresh";playlistButtons[inputLoad]="ReloadProtocols";
        inputRefresh.Click+=(_,_)=>RefreshInputPorts();inputLoad.Click+=(_,_)=>Guard(LoadProtocols);
        inputConnect.Click+=(_,_)=>ToggleInput();
        if(!Directory.Exists(ProtocolFolder))return;
        try{LoadProtocols();}catch(Exception e){inputState.Text=e.Message;}
    }
    static string ProtocolFolder=>Path.Combine(AppContext.BaseDirectory,"protocols");
    void LoadProtocols()
    {
        var loaded=new List<InputDefinition>();foreach(string file in Directory.GetFiles(ProtocolFolder,"*.json").Order()){if(new FileInfo(file).Length>65536)throw new InvalidDataException("Protocol file too large: "+file);loaded.Add(InputDefinition.Load(File.ReadAllText(file)));}
        definitions.Clear();definitions.AddRange(loaded);inputDefinitions.Items.Clear();foreach(var d in definitions)inputDefinitions.Items.Add(d.Name);if(loaded.Count>0)inputDefinitions.SelectedIndex=0;
    }
    void RefreshInputPorts()
    {
        string? old=inputPorts.SelectedItem as string;inputPorts.Items.Clear();foreach(var p in SerialPort.GetPortNames().Order())inputPorts.Items.Add(p);if(old!=null&&inputPorts.Items.Contains(old))inputPorts.SelectedItem=old;else if(inputPorts.Items.Count>0)inputPorts.SelectedIndex=0;
    }
    async void ToggleInput()
    {
        if(inputSession is {} active){active.Stop();return;}
        if(inputPorts.SelectedItem is not string port||inputDefinitions.SelectedIndex<0){inputState.Text=T("SelectPort");return;}
        if(deviceBusy||(session!=null&&string.Equals(port,ports.SelectedItem as string,StringComparison.OrdinalIgnoreCase))){inputState.Text=T("InputPortConflict");return;}
        var s=new InputSession(port,definitions[inputDefinitions.SelectedIndex],profile);inputSession=s;inputMuted=false;UpdateProfileLock();
        inputPorts.IsEnabled=inputDefinitions.IsEnabled=inputRefresh.IsEnabled=inputLoad.IsEnabled=false;
        inputConnect.Content=T("InputDisconnect");
        try{await s.Completion;inputState.Text=T("Offline");}catch(Exception e){inputState.Text=T("Error")+": "+e.Message;}
        finally{inputSession=null;UpdateProfileLock();inputPorts.IsEnabled=inputDefinitions.IsEnabled=inputRefresh.IsEnabled=inputLoad.IsEnabled=true;inputConnect.Content=T("InputConnect");}
    }
    InputFrame? ExternalFrame()=>inputMuted?null:inputSession?.Current();
    Rgb[] ExternalText(string text,double now)
    {
        if(externalMask==null||text!=externalText){externalText=text;externalSince=now;externalMask=FontCatalog.Build("Pixel 5x8",text,1);}
        return TextEngine.Render(profile,externalMask,Motion.Left,Alignment.Center,now-externalSince,speed.Value,lastPrimary,lastSecondary,new Rgb[profile.Count],ColorEffect.Solid);
    }
}
