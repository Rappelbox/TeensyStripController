using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MatrixStudio.Core;
using Matrix = MatrixStudio.Core.Matrix;
namespace MatrixStudio;

static class Program
{
    [STAThread] static void Main()=>new Application().Run(new MainWindow());
}
sealed class MainWindow : Window
{
    readonly ComboBox ports=new(), orders=new(), modes=new(), languages=new();
    readonly Button connect=new(), refresh=new();
    readonly TextBlock status=new(), fps=new(), title=new(), wiring=new(), brightnessLabel=new(), colorLabel=new(), modeLabel=new(), languageLabel=new();
    readonly Slider brightness=new(){Minimum=0,Maximum=100,Value=15,Width=180};
    readonly WriteableBitmap bitmap=new(Matrix.Width,Matrix.Height,96,96,PixelFormats.Bgr32,null);
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(1000.0/60)};
    readonly Dictionary<string,string> translations=new();
    SerialSession? session;
    bool ready, closing, allowingClose;
    public MainWindow()
    {
        Title="Teensy Matrix Studio 0.1.0"; Width=1000;Height=570;MinWidth=720;MinHeight=450;
        Background=new SolidColorBrush(Color.FromRgb(25,29,36)); Foreground=Brushes.White;
        var panel=new StackPanel{Margin=new Thickness(25)};
        Content=panel;title.FontSize=25;title.FontWeight=FontWeights.SemiBold;panel.Children.Add(title);
        wiring.Margin=new Thickness(0,8,0,20);panel.Children.Add(wiring);
        var image=new Image{Source=bitmap,Stretch=Stretch.Uniform,Height=130,HorizontalAlignment=HorizontalAlignment.Stretch};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
        panel.Children.Add(new Border{Background=Brushes.Black,Padding=new Thickness(10),Child=image});
        var connection=Row(panel);connection.Children.Add(ports);connection.Children.Add(refresh);connection.Children.Add(connect);
        ports.MinWidth=120;refresh.Click+=(_,_)=>RefreshPorts();connect.Click+=(_,_)=>Toggle();
        var controls=Row(panel); controls.Children.Add(modeLabel);controls.Children.Add(modes);
        controls.Children.Add(colorLabel);controls.Children.Add(orders);
        foreach(var s in new[]{"GRB","RGB","RBG","GBR","BRG","BGR"})orders.Items.Add(s);
        orders.SelectedIndex=0;
        var second=Row(panel);second.Children.Add(brightnessLabel);second.Children.Add(brightness);second.Children.Add(languageLabel);second.Children.Add(languages);
        languages.Items.Add("English");languages.Items.Add("Deutsch");
        languages.SelectionChanged+=(_,_)=>LoadLanguage(languages.SelectedIndex==1?"de":"en");
        languages.SelectedIndex=0;
        panel.Children.Add(status);panel.Children.Add(fps);
        RefreshPorts();timer.Tick+=(_,_)=>RenderFrame();timer.Start();
        Closing+=async (_,e)=>{
            if(allowingClose)return;
            e.Cancel=true;if(closing)return;closing=true;timer.Stop();
            if(session is {} s){s.Stop();try{await s.Completion;}catch{}}
            allowingClose=true;Close();
        };
    }
    static StackPanel Row(Panel parent)
    {
        var p=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,14,0,0)};
        p.Resources.Add(typeof(Control),new Style(typeof(Control)){Setters={new Setter(Control.MarginProperty,new Thickness(0,0,10,0)),new Setter(Control.PaddingProperty,new Thickness(8,4,8,4))}});
        parent.Children.Add(p);return p;
    }
    string T(string key)=>translations.TryGetValue(key,out var s)?s:key;
    void LoadLanguage(string lang)
    {
        translations.Clear();
        foreach(string name in new[]{"en",lang}.Distinct())
        {
            var path=Path.Combine(AppContext.BaseDirectory,"languages",name+".ini");
            if(!File.Exists(path))continue;
            foreach(string line in File.ReadLines(path))
            {
                int i=line.IndexOf('=');if(i>0&&!line.StartsWith(';'))translations[line[..i].Trim()]=line[(i+1)..].Trim();
            }
        }
        int index=Math.Max(0,modes.SelectedIndex);modes.Items.Clear();
        foreach(var k in new[]{"Black","Corners","Chase","Red","Green","Blue","White","Checker"})modes.Items.Add(T(k));
        modes.SelectedIndex=index;title.Text="Teensy Matrix Studio";wiring.Text=T("Wiring");
        refresh.Content=T("Refresh");connect.Content=T(session==null?"Connect":"Disconnect");
        modeLabel.Text=T("Test");colorLabel.Text=T("Order");brightnessLabel.Text=T("Brightness");languageLabel.Text=T("Language");
        status.Text=T(session==null?"Offline":ready?"Online":"Connecting");
    }
    void RefreshPorts()
    {
        var old=ports.SelectedItem as string;ports.Items.Clear();
        foreach(var p in SerialPort.GetPortNames().OrderBy(x=>x))ports.Items.Add(p);
        if(old!=null&&ports.Items.Contains(old))ports.SelectedItem=old;else if(ports.Items.Count>0)ports.SelectedIndex=0;
    }
    async void Toggle()
    {
        if(closing)return;
        if(session is {} current){connect.IsEnabled=false;current.Stop();return;}
        if(ports.SelectedItem is not string port){status.Text=T("SelectPort");return;}
        ready=false;status.Text=T("Connecting");connect.IsEnabled=false;ports.IsEnabled=false;refresh.IsEnabled=false;
        var s=new SerialSession(port,version=>Dispatcher.BeginInvoke(new Action(()=>{
            if(closing)return;ready=true;status.Text=T("Online")+" | "+port+" | FW "+version;connect.Content=T("Disconnect");connect.IsEnabled=true;
        })));
        session=s;
        try { await s.Completion;status.Text=T("Offline"); }
        catch(Exception ex){status.Text=T("Error")+": "+ex.Message;}
        finally {session=null;ready=false;ports.IsEnabled=true;refresh.IsEnabled=true;connect.Content=T("Connect");connect.IsEnabled=true;}
    }
    void RenderFrame()
    {
        var pixels=Matrix.TestFrame(Math.Max(0,modes.SelectedIndex),clock.Elapsed.TotalSeconds);
        int level=(int)brightness.Value;
        var bytes=new byte[Matrix.Count*4];
        for(int i=0;i<pixels.Length;i++){bytes[4*i]=(byte)(pixels[i].B*level/100);bytes[4*i+1]=(byte)(pixels[i].G*level/100);bytes[4*i+2]=(byte)(pixels[i].R*level/100);}
        bitmap.WritePixels(new Int32Rect(0,0,Matrix.Width,Matrix.Height),bytes,Matrix.Width*4,0);
        if(ready&&session is {} s)s.Submit(Matrix.Packet(pixels,level,orders.SelectedItem as string??"GRB"));
        fps.Text=ready&&session!=null?$"{session.Fps:F1} FPS (ACK)":T("Preview");
    }
}
