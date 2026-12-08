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
using System.Text;
namespace MatrixStudio;

static class Program
{
    [STAThread] static int Main(string[] args)
    {
        var app=new Application();
        if(args.Contains("--self-test"))
        {
            try { MainWindow.SelfTest(); return 0; }
            catch(Exception e){Console.Error.WriteLine(e);var log=Environment.GetEnvironmentVariable("MATRIX_STUDIO_TEST_LOG");if(!string.IsNullOrEmpty(log))File.WriteAllText(log,e.ToString());return 1;}
        }
        return app.Run(new MainWindow());
    }
}
sealed partial class MainWindow : Window
{
    readonly ComboBox ports=new(), orders=new(), modes=new(), languages=new(), fonts=new(), motion=new(), alignment=new(), effects=new(), profiles=new(), wiringModes=new(), backgrounds=new();
    readonly TextBox message=new(){Text="HELLO WORLD",MaxLength=512,MinWidth=0}, primary=new(){Text="#00C8FF",MinWidth=0}, secondary=new(){Text="#ED36AB",Width=90}, background=new(){Text="#000000",Width=90}, background2=new(){Text="#1648C8",Width=90};
    readonly Slider speed=new(){Minimum=1,Maximum=120,Value=25,MinWidth=0,TickFrequency=1,IsSnapToTickEnabled=true}, size=new(){Minimum=3,Maximum=8,Value=7,Width=90,TickFrequency=1,IsSnapToTickEnabled=true}, spacing=new(){Minimum=0,Maximum=8,Value=1,Width=90,TickFrequency=1,IsSnapToTickEnabled=true};
    readonly CheckBox bold=new(), italic=new(), rotateMiddle=new();
    readonly Slider backgroundLevel=new(){Minimum=0,Maximum=100,Value=30,MinWidth=0,TickFrequency=1,IsSnapToTickEnabled=true},
        backgroundSpeed=new(){Minimum=0,Maximum=3,Value=.5,MinWidth=0,TickFrequency=.1,IsSnapToTickEnabled=true},
        patternScale=new(){Minimum=2,Maximum=16,Value=4,MinWidth=0,TickFrequency=1,IsSnapToTickEnabled=true};
    readonly Image image=new(){Stretch=Stretch.Uniform,Height=160,HorizontalAlignment=HorizontalAlignment.Stretch};
    MatrixProfile profile=MatrixProfile.Small;
    Rgb lastBackground2=new(22,72,200);
    readonly TextBlock bgLevelValue=new(),masterValue=new(),speedValue=new(),scaleValue=new(),textSpeedValue=new(),fontSizeValue=new(),spacingValue=new(),connectionValue=new(),matrixValue=new(),controllerValue=new(),rateValue=new();
    bool loadingLanguage;
    double backgroundPhase,previousFrameTime;
    readonly Button start=new(), stopText=new();
    readonly Dictionary<string,TextBlock> labels=new();
    readonly Dictionary<TextBox,Button> swatches=new();
    readonly List<string> languageCodes=new();
    TextMask? mask; string maskKey=""; double startTime;
    bool textRunning;
    Rgb lastPrimary=new(0,200,255),lastSecondary=new(237,54,171),lastBackground=default;
    readonly Button connect=new(), refresh=new();
    readonly TextBlock status=new(), fps=new(), title=new(), wiring=new();
    readonly Slider brightness=new(){Minimum=0,Maximum=100,Value=15,MinWidth=0};
    WriteableBitmap bitmap=new(Matrix.Width,Matrix.Height,96,96,PixelFormats.Bgr32,null);
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(1000.0/60)};
    readonly Dictionary<string,string> translations=new();
    SerialSession? session;
    bool ready, closing, allowingClose;
    public MainWindow(bool selfTest=false)
    {
        Title="Teensy Matrix Studio 0.4.0"; Width=1440;Height=1000;MinWidth=980;MinHeight=620;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        ControlTheme.Apply(this);
        var panel=new Grid{Margin=new Thickness(20),MaxWidth=1580};
        panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(20)});
        panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(20)});
        panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        Content=panel;
        var top=new StackPanel();
        title.FontSize=22;title.FontWeight=FontWeights.SemiBold;title.TextAlignment=TextAlignment.Center;
        top.Children.Add(title);
        var metrics=Columns(4);metrics.Margin=new Thickness(0,20,0,20);
        Put(metrics,Metric("Profile",matrixValue),0);Put(metrics,Metric("Controller",controllerValue),1);
        Put(metrics,Metric("FrameRate",rateValue),2);Put(metrics,Metric("Connection",connectionValue),3);top.Children.Add(metrics);
        image.Source=bitmap;image.Height=80;image.MinHeight=42;
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
        var preview=new StackPanel{Margin=new Thickness(20,10,20,10)};
        preview.Children.Add(image);
        wiring.TextAlignment=TextAlignment.Center;wiring.TextWrapping=TextWrapping.Wrap;wiring.Margin=new Thickness(0,6,0,0);preview.Children.Add(wiring);
        top.Children.Add(Card(preview));
        connect.MinWidth=260;connect.HorizontalAlignment=HorizontalAlignment.Center;connect.Margin=new Thickness(0,20,0,0);
        top.Children.Add(connect);
        panel.Children.Add(top);
        Grid.SetRow(tabs,2);panel.Children.Add(tabs);
        // Keep one set of controls shared by all pages; switching tabs never changes a scene.
        var home=new StackPanel();
        var messagePanel=new StackPanel();Field(messagePanel,"Message",message,false);
        message.HorizontalContentAlignment=HorizontalAlignment.Center;message.FontSize=18;message.MinHeight=42;
        home.Children.Add(Card(messagePanel,20));
        var columns=Columns(3);columns.Margin=new Thickness(0,20,0,0);
        var textPanel=new StackPanel();textPanel.Children.Add(Heading("TextSection"));
        RefreshFonts();Field(textPanel,"Font",fonts);Field(textPanel,"Motion",motion);
        Field(textPanel,"Speed",SliderField(speed,textSpeedValue));Field(textPanel,"Alignment",alignment);
        Field(textPanel,"Spacing",SliderField(spacing,spacingValue));Field(textPanel,"Size",SliderField(size,fontSizeValue));
        var styles=Columns(2);Put(styles,bold,0);Put(styles,italic,1);textPanel.Children.Add(styles);
        var foreground=new StackPanel();foreground.Children.Add(Heading("ForegroundSection"));
        Field(foreground,"Effect",effects);Field(foreground,"Primary",ColorField(primary));Field(foreground,"Secondary",ColorField(secondary));
        Field(foreground,"Brightness",SliderField(brightness,masterValue),false);
        var bgPanel=new StackPanel();bgPanel.Children.Add(Heading("BackgroundSection"));
        Field(bgPanel,"Background",backgrounds);Field(bgPanel,"BgPrimary",ColorField(background));Field(bgPanel,"BgSecondary",ColorField(background2));
        Field(bgPanel,"BgSpeed",SliderField(backgroundSpeed,speedValue));Field(bgPanel,"PatternScale",SliderField(patternScale,scaleValue));
        Field(bgPanel,"BgBrightness",SliderField(backgroundLevel,bgLevelValue),false);
        Put(columns,Card(textPanel,20),0);Put(columns,Card(foreground,20),1);Put(columns,Card(bgPanel,20),2);home.Children.Add(columns);
        var animationActions=Columns(2);animationActions.Margin=new Thickness(0,20,0,0);
        Put(animationActions,ActionButton("BackgroundOnly",()=>modes.SelectedIndex=9,true),0);
        Put(animationActions,ActionButton("ResetEffects",ResetEffects,true),1);home.Children.Add(animationActions);
        AddTab("TabTextAnimations",home);
        var listPage=new StackPanel();BuildPlaylist(listPage);AddTab("TabPlaylists",listPage);
        var filePage=new StackPanel();BuildFilePage(filePage);AddTab("TabProjects",filePage);
        var devicePage=new StackPanel();
        var device=Columns(3);
        var d1=new StackPanel();Field(d1,"MatrixProfile",profiles);Field(d1,"WiringMode",wiringModes);d1.Children.Add(rotateMiddle);
        var d2=new StackPanel();Field(d2,"ComPort",ports);d2.Children.Add(refresh);
        var d3=new StackPanel();Field(d3,"Order",orders);Field(d3,"Language",languages,false);
        Put(device,Card(d1,20),0);Put(device,Card(d2,20),1);Put(device,Card(d3,20),2);devicePage.Children.Add(device);
        refresh.Click+=(_,_)=>RefreshPorts();connect.Click+=(_,_)=>Toggle();
        foreach(var s in new[]{"GRB","RGB","RBG","GBR","BRG","BGR"})orders.Items.Add(s);
        orders.SelectedIndex=0;
        var tests=new StackPanel();tests.Children.Add(Heading("HardwareTests"));Field(tests,"Test",modes,false);
        var testCard=Card(tests,20);testCard.Margin=new Thickness(0,20,0,0);devicePage.Children.Add(testCard);
        BuildStandalone(devicePage);AddTab("TabDevice",devicePage);
        var externalPage=new StackPanel();BuildExternal(externalPage);AddTab("TabExternal",externalPage);tabs.SelectedIndex=0;
        var footer=new StackPanel();
        var controls=Columns(2);Put(controls,start,0);Put(controls,stopText,1);
        start.Background=ControlTheme.Brush("#176C56");stopText.Background=ControlTheme.Brush("#39516A");footer.Children.Add(controls);
        status.TextAlignment=fps.TextAlignment=TextAlignment.Center;status.TextWrapping=TextWrapping.Wrap;
        var feedback=new Grid{Margin=new Thickness(0,6,0,0)};
        feedback.ColumnDefinitions.Add(new ColumnDefinition());feedback.ColumnDefinitions.Add(new ColumnDefinition());
        feedback.ColumnDefinitions.Add(new ColumnDefinition());
        feedback.Children.Add(status);Grid.SetColumn(fps,1);feedback.Children.Add(fps);
        globalPlayback.TextAlignment=TextAlignment.Center;globalPlayback.TextWrapping=TextWrapping.Wrap;Grid.SetColumn(globalPlayback,2);feedback.Children.Add(globalPlayback);
        footer.Children.Add(feedback);Grid.SetRow(footer,4);panel.Children.Add(footer);
        editorGroups.AddRange(new UIElement[]{home,devicePage,start});
        // Compact preview on short displays; tab headers and stop stay visible.
        SizeChanged+=(_,_)=>image.Height=Math.Clamp(ActualHeight-620,42,128);
        foreach(var field in new[]{primary,secondary,background,background2})field.ToolTip="#RRGGBB";
        start.Click+=(_,_)=>{inputMuted=false;sceneBackgroundOnly=false;textRunning=true;startTime=clock.Elapsed.TotalSeconds;modes.SelectedIndex=8;};
        stopText.Click+=(_,_)=>{inputMuted=true;if(player.Active)StopPlaylist();else{textRunning=false;modes.SelectedIndex=0;}};
        modes.SelectionChanged+=(_,_)=>{if(loadingLanguage||applyingScene)return;if(modes.SelectedIndex==8)sceneBackgroundOnly=false;else if(modes.SelectedIndex==9)sceneBackgroundOnly=true;if(modes.SelectedIndex==8&&!textRunning){textRunning=true;startTime=clock.Elapsed.TotalSeconds;}else if(modes.SelectedIndex>=0&&modes.SelectedIndex!=8)textRunning=false;};
        profiles.SelectionChanged+=(_,_)=>ChangeProfile();wiringModes.SelectionChanged+=(_,_)=>ChangeProfile();rotateMiddle.Checked+=(_,_)=>ChangeProfile();rotateMiddle.Unchecked+=(_,_)=>ChangeProfile();
        AddLanguage("en","English");AddLanguage("de","Deutsch");AddLanguage("sl","Slovenščina");
        var langDir=Path.Combine(AppContext.BaseDirectory,"languages");
        if(Directory.Exists(langDir))
            foreach(var path in Directory.GetFiles(langDir,"*.ini").Order())
            {
                var code=Path.GetFileNameWithoutExtension(path);
                if(!languageCodes.Contains(code,StringComparer.OrdinalIgnoreCase))
                {
                    var name=File.ReadLines(path,Encoding.UTF8).FirstOrDefault(l=>l.StartsWith("LanguageName=",StringComparison.Ordinal));
                    AddLanguage(code,name==null?code:name["LanguageName=".Length..]);
                }
            }
        languages.SelectionChanged+=(_,_)=>{if(languages.SelectedIndex>=0)LoadLanguage(languageCodes[languages.SelectedIndex]);};
        languages.SelectedIndex=0;
        if(!selfTest){InitializeStorage();RestoreWindowSettings();RefreshPorts();RefreshInputPorts();timer.Tick+=(_,_)=>RenderFrame();timer.Start();}
        Closing+=async (_,e)=>{
            if(allowingClose)return;
            if(deviceBusy){e.Cancel=true;return;}
            e.Cancel=true;if(closing)return;closing=true;timer.Stop();if(!selfTest)SaveWindowSettings();
            if(inputSession is {} ins){ins.Stop();try{await ins.Completion;}catch{}}
            if(session is {} s){s.Stop();try{await s.Completion;}catch{}}
            allowingClose=true;Close();
        };
    }
    void AddLanguage(string code,string display){languageCodes.Add(code);languages.Items.Add(display);}
    static Grid Columns(int count)
    {
        var g=new Grid();
        for(int i=0;i<count;i++){if(i>0)g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});}
        return g;
    }
    static void Put(Grid g,UIElement child,int column){Grid.SetColumn(child,column*2);g.Children.Add(child);}
    static Border Card(UIElement child,double padding=0)=>new(){Child=child,Background=ControlTheme.Brush("#1C2B3B"),BorderBrush=ControlTheme.Brush("#35485D"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(padding)};
    TextBlock Heading(string key)
    {
        var t=new TextBlock{FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=ControlTheme.Brush("#A8C9E6"),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,20)};
        labels[key]=t;return t;
    }
    Border Metric(string key,TextBlock value)
    {
        var panel=new StackPanel();
        panel.Children.Add(Heading(key));value.FontSize=18;value.FontWeight=FontWeights.SemiBold;value.TextAlignment=TextAlignment.Center;value.TextWrapping=TextWrapping.Wrap;
        panel.Children.Add(value);return Card(panel,20);
    }
    void Field(Panel panel,string key,UIElement field,bool bottom=true)
    {
        var label=new TextBlock{Foreground=ControlTheme.Brush("#B6C7D8"),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)};
        labels[key]=label;var group=new StackPanel{Margin=new Thickness(0,0,0,bottom?20:0)};
        group.Children.Add(label);group.Children.Add(field);panel.Children.Add(group);
    }
    static Grid SliderField(Slider slider,TextBlock value)
    {
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(60)});
        Grid.SetColumn(value,2);value.TextAlignment=TextAlignment.Center;value.VerticalAlignment=VerticalAlignment.Center;
        g.Children.Add(slider);g.Children.Add(value);return g;
    }
    Grid ColorField(TextBox hex)
    {
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(58)});
        var button=new Button{Content="…",MinHeight=34};Grid.SetColumn(button,2);g.Children.Add(hex);g.Children.Add(button);swatches.Add(hex,button);
        void Sync()
        {
            if(ColorValue.TryParse(hex.Text,out var color))
            {
                button.Background=new SolidColorBrush(Color.FromRgb(color.R,color.G,color.B));button.Foreground=ControlTheme.Contrast(color);
                hex.BorderBrush=ControlTheme.Brush("#52708A");
            }
            else hex.BorderBrush=Brushes.OrangeRed;
        }
        hex.TextChanged+=(_,_)=>Sync();Sync();
        button.Click+=(_,_)=>{
            Rgb initial=ColorValue.TryParse(hex.Text,out var rgb)?rgb:hex==primary?lastPrimary:hex==secondary?lastSecondary:hex==background?lastBackground:lastBackground2;
            var dialog=new ColorPickerWindow(initial,T){Owner=this};
            if(dialog.ShowDialog()==true)hex.Text=ColorValue.Hex(dialog.Selected);
        };
        return g;
    }
    internal static void SelfTest()
    {
        var window=new MainWindow(true);
        if(window.definitions.Count!=5)throw new Exception("Missing input protocol profiles");
        if(window.tabs.Items.Count!=5||window.tabs.SelectedIndex!=0)throw new Exception("Tab navigation");
        if(window.connect.Parent is not StackPanel header||!header.Children.Contains(window.connect)||header.Children.IndexOf(window.connect)!=header.Children.Count-1||window.connect.HorizontalAlignment!=HorizontalAlignment.Center)throw new Exception("Global centered connection");
        foreach(var language in new[]{0,1,2})
        {
            window.languages.SelectedIndex=language;
            if(window.labels.Values.Any(t=>string.IsNullOrWhiteSpace(t.Text)))throw new Exception("Missing UI label");
            if(window.translations.Count<80)throw new Exception("Incomplete language file");
            foreach(int profileIndex in new[]{0,1})
            {
                window.profiles.SelectedIndex=profileIndex;window.start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.RenderFrame();window.Measure(new Size(1440,1050));window.Arrange(new Rect(0,0,1440,1050));
                if(window.bitmap.PixelWidth!=window.profile.Width)throw new Exception("Preview dimensions");
                for(int tab=0;tab<5;tab++){window.tabs.SelectedIndex=tab;window.UpdateLayout();window.RenderFrame();if(!window.textRunning)throw new Exception("Tab changed playback");}
                window.tabs.SelectedIndex=0;
            }
        }
        window.primary.Text="#12AB34";
        if(window.swatches[window.primary].Background is not SolidColorBrush brush||brush.Color!=Color.FromRgb(18,171,52))throw new Exception("Swatch sync");
        window.primary.Text="#xyz";window.RenderFrame();
        var picker=new ColorPickerWindow(new Rgb(18,171,52),window.T);
        picker.Measure(new Size(480,600));picker.Arrange(new Rect(0,0,480,600));
        if(picker.Selected!=new Rgb(18,171,52))throw new Exception("Picker initial value");
        window.profiles.SelectedIndex=0;
        if(window.fonts.Items.Contains("Pixel 10x14")||!window.fonts.Items.Contains("Pixel 5x8")||!window.fonts.Items.Contains("Pixel 6x8"))throw new Exception("Small font filter");
        window.profiles.SelectedIndex=1;
        if(!window.fonts.Items.Contains("Pixel 10x14"))throw new Exception("Large font filter");
        window.primary.Text="#123456";
        var scene=window.CaptureScene() with{Text="ČAS",Font="Pixel 5x8",Seconds=2};
        window.entries.Add(scene);window.entries.Add(scene with{Text="NEXT",BackgroundOnly=true});
        window.PlayPlaylist();window.RenderFrame();
        if(!window.player.Active||window.message.Text!="ČAS")throw new Exception("Playlist start");
        window.AdvancePlaylist(window.clock.Elapsed.TotalSeconds+3);
        if(window.modes.SelectedIndex!=9)throw new Exception("Playlist background");
        window.StopPlaylist();
        window.ApplyScene(scene with{BackgroundOnly=true},false);
        if(window.modes.SelectedIndex!=0||!window.CaptureScene().BackgroundOnly)throw new Exception("Stopped import retains background-only mode");
        window.ApplyScene(scene with{DurationMode=DurationMode.Cycles,Cycles=3,Transition=TransitionMode.Crossfade,TransitionSeconds=2},false);
        var captured=window.CaptureScene();
        if(captured.Cycles!=3||captured.DurationMode!=DurationMode.Cycles||captured.Transition!=TransitionMode.Crossfade||captured.TransitionSeconds!=2)throw new Exception("Cycle/transition editor");
        window.entries.Clear();window.entries.Add(scene);window.entries.Add(scene with{Transition=TransitionMode.Crossfade,TransitionSeconds=2,BackgroundOnly=true,DurationMode=DurationMode.Time});
        window.PlayPlaylist();window.RenderFrame();
        window.AdvancePlaylist(window.clock.Elapsed.TotalSeconds+3);
        if(window.player.TransitionDuration!=2||window.transitionFrom==null)throw new Exception("Transition armed");
        window.tabs.SelectedIndex=0;window.stopText.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(window.player.Active||window.modes.SelectedIndex!=0)throw new Exception("Global stop");
        window.entries.Clear();for(int i=0;i<25;i++)window.entries.Add(scene with{Name="Scene "+i});
        window.RefreshList();window.tabs.SelectedIndex=1;window.Show();window.UpdateLayout();
        window.Dispatcher.Invoke(DispatcherPriority.Loaded,new Action(()=>{}));
        window.playlist.ApplyTemplate();window.playlist.UpdateLayout();
        if(window.playlist.Height!=20*PlaylistRowHeight+2||window.playlist.Items.Count!=25||ScrollViewer.GetVerticalScrollBarVisibility(window.playlist)!=ScrollBarVisibility.Auto)throw new Exception("Fixed playlist viewport");
        window.playlist.ScrollIntoView(window.playlist.Items[24]);window.Dispatcher.Invoke(DispatcherPriority.Loaded,new Action(()=>{}));window.playlist.UpdateLayout();
        if(window.playlist.ItemContainerGenerator.ContainerFromIndex(24) is not ListBoxItem row||Math.Abs(row.Height-PlaylistRowHeight)>.01)throw new Exception("Playlist row layout");
        window.allowingClose=true;window.Close();
        Console.WriteLine("OK_MATRIX_STUDIO_WPF_SMOKE");
    }
    void ChangeProfile()
    {
        if(loadingLanguage||session!=null||inputSession!=null)return;
        var selected=profiles.SelectedIndex==1?MatrixProfile.Large:MatrixProfile.Small;
        profile=selected with{Columns=wiringModes.SelectedIndex!=1,RotateMiddle=selected.Ports==3&&rotateMiddle.IsChecked==true};
        UpdateProfileLock();
        size.Maximum=profile.Height;mask=null;
        RefreshFonts();
        lastOutput=transitionFrom=null;
        bitmap=new WriteableBitmap(profile.Width,profile.Height,96,96,PixelFormats.Bgr32,null);image.Source=bitmap;
        UpdateWiring();
    }
    void UpdateProfileLock(){bool unlocked=session==null&&inputSession==null;profiles.IsEnabled=wiringModes.IsEnabled=unlocked;rotateMiddle.IsEnabled=unlocked&&profile.Ports==3;}
    void UpdateWiring()
    {
        wiring.Text=$"{profile.Width} × {profile.Height} | {profile.Count} LED | "+T(profile.Ports==3?"Ports123":"Port1")+" | "+T(profile.Columns?"Columns":"Rows");
    }
    void UpdateMetrics()
    {
        matrixValue.Text=$"{profile.Width} × {profile.Height}";
        controllerValue.Text="Teensy 4.0";
        rateValue.Text=ready&&session!=null?$"{session.Fps:F1} FPS":"—";
        connectionValue.Text=T(session==null?"Offline":ready?"Online":"Connecting");
        connectionValue.Foreground=ready?ControlTheme.Brush("#62D4A0"):ControlTheme.Brush("#B6C7D8");
        UpdateWiring();
    }
    void Populate(ComboBox box,string[] keys,int initial=0){int i=box.SelectedIndex;box.Items.Clear();foreach(var k in keys)box.Items.Add(T(k));box.SelectedIndex=i<0?initial:Math.Min(i,keys.Length-1);}
    void ReadColor(TextBox box,ref Rgb last)
    {
        if(ColorValue.TryParse(box.Text,out var color))last=color;
    }
    Rgb[] RenderText(double now,Rgb[] bg)
    {
        string family=fonts.SelectedItem as string??"Pixel 5x7";
        int gap=(int)spacing.Value;
        int h=(int)size.Value;
        bool isBold=bold.IsChecked==true,isItalic=italic.IsChecked==true;
        string key=System.Text.Json.JsonSerializer.Serialize(new object[]{message.Text,family,gap,h,isBold,isItalic});
        if(mask==null||key!=maskKey)
        {
            mask=player.Active&&player.Current is {} scene&&playlistMasks.TryGetValue(scene,out var prepared)?prepared:FontCatalog.IsPixel(family)?FontCatalog.Build(family,message.Text,gap):WindowsFont.Build(message.Text,family,h,gap,isBold,isItalic);
            maskKey=key;
        }
        ReadColor(primary,ref lastPrimary);ReadColor(secondary,ref lastSecondary);
        return TextEngine.Render(profile,mask,(Motion)Math.Max(0,motion.SelectedIndex),(Alignment)Math.Max(0,alignment.SelectedIndex),player.Active?player.Elapsed(now):now-startTime,speed.Value,lastPrimary,lastSecondary,bg,(ColorEffect)Math.Max(0,effects.SelectedIndex));
    }
    string T(string key)=>translations.TryGetValue(key,out var s)?s:key;
    void LoadLanguage(string lang)
    {
        loadingLanguage=true;translations.Clear();
        foreach(string name in new[]{"en",lang}.Distinct())
        {
            var path=Path.Combine(AppContext.BaseDirectory,"languages",name+".ini");
            if(!File.Exists(path))continue;
            foreach(string line in File.ReadLines(path,Encoding.UTF8))
            {
                int i=line.IndexOf('=');if(i>0&&!line.StartsWith(';'))translations[line[..i].Trim()]=line[(i+1)..].Trim();
            }
        }
        int index=Math.Max(0,modes.SelectedIndex);modes.Items.Clear();
        foreach(var k in new[]{"Black","Corners","Chase","Red","Green","Blue","White","Checker","TextOutput","BackgroundOnly"})modes.Items.Add(T(k));
        modes.SelectedIndex=index;
        Populate(motion,["Static","ScrollLeft","ScrollRight","ScrollUp","ScrollDown"],1);
        Populate(alignment,["Left","Center","Right"],1);
        Populate(effects,["Solid","Horizontal","Vertical","Rainbow","AnimatedGradient"]);
        Populate(profiles,["ProfileSmall","ProfileLarge"]);
        Populate(wiringModes,["Columns","Rows"]);
        Populate(backgrounds,Enum.GetNames<BackgroundEffect>().Select(n=>"Bg"+n).ToArray(),1);
        rotateMiddle.Content=T("RotateMiddle");
        foreach(var button in swatches.Values)button.ToolTip=T("PickColor");
        foreach(var pair in labels)pair.Value.Text=T(pair.Key);
        bold.Content=T("Bold");italic.Content=T("Italic");start.Content=T("StartText");stopText.Content=T("StopOutput");
        foreach(var tab in tabKeys)tab.Key.Header=T(tab.Value);
        title.Text="Teensy Matrix Studio";
        refresh.Content=T("Refresh");connect.Content=T(session==null?"Connect":"Disconnect");
        modes.ToolTip=T("Test");
        status.Text=T(session==null?"Offline":ready?"Online":"Connecting");
        loadingLanguage=false;ChangeProfile();UpdateMetrics();TranslatePlaylist();inputConnect.Content=T(inputSession==null?"InputConnect":"InputDisconnect");
    }
    void RefreshPorts()
    {
        var old=ports.SelectedItem as string??savedPort;ports.Items.Clear();
        foreach(var p in SerialPort.GetPortNames().OrderBy(x=>x))ports.Items.Add(p);
        if(old!=null&&ports.Items.Contains(old))ports.SelectedItem=old;else if(ports.Items.Count>0)ports.SelectedIndex=0;
    }
    async void Toggle()
    {
        if(closing||deviceBusy)return;
        if(session is {} current){connect.IsEnabled=false;current.Stop();return;}
        if(ports.SelectedItem is not string port){status.Text=T("SelectPort");return;}
        if(string.Equals(inputSession?.PortName,port,StringComparison.OrdinalIgnoreCase)){status.Text=T("InputPortConflict");return;}
        ready=false;status.Text=T("Connecting");connect.IsEnabled=false;ports.IsEnabled=false;refresh.IsEnabled=false;profiles.IsEnabled=wiringModes.IsEnabled=rotateMiddle.IsEnabled=false;
        var s=new SerialSession(port,profile,version=>Dispatcher.BeginInvoke(new Action(()=>{
            if(closing)return;ready=true;status.Text=T("Online")+" | "+port+" | FW "+version;connect.Content=T("Disconnect");connect.IsEnabled=true;
        })));
        session=s;
        try { await s.Completion;status.Text=T("Offline"); }
        catch(Exception ex){status.Text=T("Error")+": "+ex.Message;}
        finally {session=null;ready=false;ports.IsEnabled=true;refresh.IsEnabled=true;UpdateProfileLock();connect.Content=T("Connect");connect.IsEnabled=true;}
    }
    void RenderFrame()
    {
        double now=clock.Elapsed.TotalSeconds;
        AdvancePlaylist(now);
        bool windowsFont=!FontCatalog.IsPixel(fonts.SelectedItem as string??"Pixel 5x7");
        size.IsEnabled=bold.IsEnabled=italic.IsEnabled=windowsFont;
        if(player.Active)backgroundPhase=SceneTiming.BackgroundPhase(player.Current!,player.Elapsed(now));else backgroundPhase+=Math.Clamp(now-previousFrameTime,0,.2)*backgroundSpeed.Value;previousFrameTime=now;
        UpdateMetrics();textSpeedValue.Text=$"{speed.Value:F0}";fontSizeValue.Text=$"{size.Value:F0} px";spacingValue.Text=$"{spacing.Value:F0} px";
        bgLevelValue.Text=$"{backgroundLevel.Value:F0}%";masterValue.Text=$"{brightness.Value:F0}%";speedValue.Text=$"{backgroundSpeed.Value:F1}";scaleValue.Text=$"{patternScale.Value:F0}";
        int output=modes.SelectedIndex;
        var external=ExternalFrame();if(inputSession!=null)inputState.Text=T(external!=null?"ExternalActive":"InputWaiting");
        Rgb[] pixels;
        if(output==8||output==9)
        {
            ReadColor(background,ref lastBackground);ReadColor(background2,ref lastBackground2);
            var bg=BackgroundEngine.Render(profile,new((BackgroundEffect)Math.Max(0,backgrounds.SelectedIndex),lastBackground,lastBackground2,(int)backgroundLevel.Value,1,(int)patternScale.Value),backgroundPhase);
            if(external?.Pixels is {} input&&input.Length==profile.Count&&!player.Active)bg=input;
            pixels=output==8&&textRunning?RenderText(now,bg):bg;
        }
        else if(output==0&&external?.Pixels is {} input&&input.Length==profile.Count)pixels=input;
        else if(output==0&&external?.Text is {} incoming)pixels=ExternalText(incoming,now);
        else pixels=profile.TestFrame(Math.Max(0,output),now);
        pixels=SceneTransition.Scale(pixels,(int)brightness.Value);
        if(player.IsTransitioning(now)&&transitionFrom is {} previous&&previous.Length==pixels.Length)
            pixels=SceneTransition.Blend(previous,pixels,player.Current!.Transition,player.TransitionProgress(now));
        else transitionFrom=null;
        lastOutput=pixels;
        var bytes=new byte[profile.Count*4];
        for(int i=0;i<pixels.Length;i++){bytes[4*i]=pixels[i].B;bytes[4*i+1]=pixels[i].G;bytes[4*i+2]=pixels[i].R;}
        bitmap.WritePixels(new Int32Rect(0,0,profile.Width,profile.Height),bytes,profile.Width*4,0);
        if(ready&&session is {} s){if(s.Version=="2.0"&&output==0&&external==null)s.Suspend();else s.Submit(profile.Packet(pixels,100,orders.SelectedItem as string??"GRB"));}
        fps.Text=ready&&session!=null?$"{session.Fps:F1} FPS (ACK)":T("Preview");
    }
}
