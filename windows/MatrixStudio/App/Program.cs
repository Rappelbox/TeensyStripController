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
    readonly ComboBox ports=new(), orders=new(), modes=new(), languages=new(), fonts=new(), motion=new(), alignment=new(), effects=new();
    readonly TextBox message=new(){Text="HELLO WORLD",MaxLength=512,MinWidth=380}, primary=new(){Text="#00C8FF",Width=90}, secondary=new(){Text="#ED36AB",Width=90}, background=new(){Text="#000000",Width=90};
    readonly Slider speed=new(){Minimum=1,Maximum=120,Value=25,Width=125,TickFrequency=1,IsSnapToTickEnabled=true}, size=new(){Minimum=3,Maximum=8,Value=7,Width=90,TickFrequency=1,IsSnapToTickEnabled=true}, spacing=new(){Minimum=0,Maximum=8,Value=1,Width=90,TickFrequency=1,IsSnapToTickEnabled=true};
    readonly CheckBox bold=new(), italic=new();
    readonly Button start=new(), stopText=new();
    readonly Dictionary<string,TextBlock> labels=new();
    TextMask? mask; string maskKey=""; double startTime;
    bool textRunning;
    Rgb lastPrimary=new(0,200,255),lastSecondary=new(237,54,171),lastBackground=default;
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
        Title="Teensy Matrix Studio 0.2.0"; Width=1120;Height=780;MinWidth=760;MinHeight=520;
        Background=new SolidColorBrush(Color.FromRgb(25,29,36)); Foreground=Brushes.White;
        var panel=new StackPanel{Margin=new Thickness(25)};
        Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};title.FontSize=25;title.FontWeight=FontWeights.SemiBold;panel.Children.Add(title);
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
        var textRow=Row(panel);Add(textRow,"Message",message);textRow.Children.Add(start);textRow.Children.Add(stopText);
        var fontRow=Row(panel);Add(fontRow,"Font",fonts);fonts.MinWidth=190;
        foreach(var name in new[]{"Pixel 5x7","Pixel 4x6","Pixel 3x5"}.Concat(Fonts.SystemFontFamilies.Select(f=>f.Source).OrderBy(f=>f)))fonts.Items.Add(name);
        fonts.SelectedIndex=0;
        Add(fontRow,"Size",size);Add(fontRow,"Spacing",spacing);fontRow.Children.Add(bold);fontRow.Children.Add(italic);
        var movement=Row(panel);Add(movement,"Motion",motion);Add(movement,"Speed",speed);Add(movement,"Alignment",alignment);
        var colors=Row(panel);Add(colors,"Effect",effects);Add(colors,"Primary",primary);Add(colors,"Secondary",secondary);Add(colors,"Background",background);
        foreach(var field in new[]{primary,secondary,background})field.ToolTip="#RRGGBB";
        start.Click+=(_,_)=>{textRunning=true;startTime=clock.Elapsed.TotalSeconds;modes.SelectedIndex=8;};
        stopText.Click+=(_,_)=>{textRunning=false;modes.SelectedIndex=0;};
        modes.SelectionChanged+=(_,_)=>{if(modes.SelectedIndex==8&&!textRunning){textRunning=true;startTime=clock.Elapsed.TotalSeconds;}else if(modes.SelectedIndex>=0&&modes.SelectedIndex!=8)textRunning=false;};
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
    void Add(Panel row,string key,UIElement control){var label=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};labels[key]=label;row.Children.Add(label);row.Children.Add(control);}
    void Populate(ComboBox box,string[] keys,int initial=0){int i=box.SelectedIndex;box.Items.Clear();foreach(var k in keys)box.Items.Add(T(k));box.SelectedIndex=i<0?initial:Math.Min(i,keys.Length-1);}
    static bool ParseColor(string s,out Rgb rgb)
    {
        rgb=default;
        if(s.Length!=7||s[0]!='#'||!uint.TryParse(s.AsSpan(1),System.Globalization.NumberStyles.HexNumber,null,out uint n))return false;
        rgb=new((byte)(n>>16),(byte)(n>>8),(byte)n);return true;
    }
    void ReadColor(TextBox box,ref Rgb last)
    {
        if(ParseColor(box.Text,out var color)){last=color;box.BorderBrush=Brushes.Gray;}else box.BorderBrush=Brushes.OrangeRed;
    }
    Rgb[] RenderText(double now)
    {
        string family=fonts.SelectedItem as string??"Pixel 5x7";
        int gap=(int)spacing.Value;
        int h=(int)size.Value;
        bool isBold=bold.IsChecked==true,isItalic=italic.IsChecked==true;
        string key=System.Text.Json.JsonSerializer.Serialize(new object[]{message.Text,family,gap,h,isBold,isItalic});
        if(mask==null||key!=maskKey)
        {
            mask=fonts.SelectedIndex switch{0=>TextEngine.PixelFont(message.Text,5,7,gap),1=>TextEngine.PixelFont(message.Text,4,6,gap),2=>TextEngine.PixelFont(message.Text,3,5,gap),_=>WindowsFont.Build(message.Text,family,h,gap,isBold,isItalic)};
            maskKey=key;
        }
        ReadColor(primary,ref lastPrimary);ReadColor(secondary,ref lastSecondary);ReadColor(background,ref lastBackground);
        return TextEngine.Render(mask,(Motion)Math.Max(0,motion.SelectedIndex),(Alignment)Math.Max(0,alignment.SelectedIndex),now-startTime,speed.Value,lastPrimary,lastSecondary,lastBackground,(ColorEffect)Math.Max(0,effects.SelectedIndex));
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
        foreach(var k in new[]{"Black","Corners","Chase","Red","Green","Blue","White","Checker","TextOutput"})modes.Items.Add(T(k));
        modes.SelectedIndex=index;
        Populate(motion,["Static","ScrollLeft","ScrollRight","ScrollUp","ScrollDown"],1);
        Populate(alignment,["Left","Center","Right"],1);
        Populate(effects,["Solid","Horizontal","Vertical","Rainbow","AnimatedGradient"]);
        foreach(var pair in labels)pair.Value.Text=T(pair.Key);
        bold.Content=T("Bold");italic.Content=T("Italic");start.Content=T("StartText");stopText.Content=T("StopText");
        title.Text="Teensy Matrix Studio";wiring.Text=T("Wiring");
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
        double now=clock.Elapsed.TotalSeconds;
        bool windowsFont=fonts.SelectedIndex>=3;
        size.IsEnabled=bold.IsEnabled=italic.IsEnabled=windowsFont;
        var pixels=textRunning&&modes.SelectedIndex==8?RenderText(now):Matrix.TestFrame(Math.Max(0,modes.SelectedIndex),now);
        int level=(int)brightness.Value;
        var bytes=new byte[Matrix.Count*4];
        for(int i=0;i<pixels.Length;i++){bytes[4*i]=(byte)(pixels[i].B*level/100);bytes[4*i+1]=(byte)(pixels[i].G*level/100);bytes[4*i+2]=(byte)(pixels[i].R*level/100);}
        bitmap.WritePixels(new Int32Rect(0,0,Matrix.Width,Matrix.Height),bytes,Matrix.Width*4,0);
        if(ready&&session is {} s)s.Submit(Matrix.Packet(pixels,level,orders.SelectedItem as string??"GRB"));
        fps.Text=ready&&session!=null?$"{session.Fps:F1} FPS (ACK)":T("Preview");
    }
}
