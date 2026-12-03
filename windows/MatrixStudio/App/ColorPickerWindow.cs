using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using MatrixStudio.Core;
namespace MatrixStudio;

sealed class ColorPickerWindow : Window
{
    readonly Slider hue=new(){Minimum=0,Maximum=360};
    readonly TextBox hex=new();
    readonly Border preview=new(){Height=46,CornerRadius=new CornerRadius(5)};
    readonly Canvas palette=new(){Height=220,ClipToBounds=true};
    readonly Ellipse marker=new(){Width=16,Height=16,Stroke=Brushes.White,StrokeThickness=2,Fill=Brushes.Transparent,IsHitTestVisible=false};
    readonly Button ok=new();
    double saturation,value;
    bool syncing;
    public Rgb Selected {get;private set;}
    public ColorPickerWindow(Rgb initial,Func<string,string> t)
    {
        Title=t("PickColor");Width=470;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        ControlTheme.Apply(this);var panel=new StackPanel{Margin=new Thickness(20)};Content=panel;
        panel.Children.Add(new TextBlock{Text=t("PickColor"),FontSize=18,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,0,0,20)});
        palette.Children.Add(marker);panel.Children.Add(palette);
        var hueStrip=new Border{Height=12,Margin=new Thickness(0,20,0,0),Background=new LinearGradientBrush(new GradientStopCollection{
            new(Colors.Red,0),new(Colors.Yellow,1d/6),new(Colors.Lime,2d/6),new(Colors.Cyan,.5),new(Colors.Blue,4d/6),new(Colors.Magenta,5d/6),new(Colors.Red,1)},0)};
        panel.Children.Add(hueStrip);hue.ToolTip=t("Hue");panel.Children.Add(hue);
        preview.Margin=new Thickness(0,20,0,20);panel.Children.Add(preview);
        hex.ToolTip="#RRGGBB";panel.Children.Add(hex);
        var buttons=new Grid{Margin=new Thickness(0,20,0,0)};
        buttons.ColumnDefinitions.Add(new ColumnDefinition());buttons.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});buttons.ColumnDefinitions.Add(new ColumnDefinition());
        ok.Content=t("ApplyColor");ok.IsDefault=true;ok.Click+=(_,_)=>{DialogResult=true;};
        var cancel=new Button{Content=t("Cancel"),IsCancel=true};Grid.SetColumn(cancel,2);buttons.Children.Add(ok);buttons.Children.Add(cancel);panel.Children.Add(buttons);
        palette.SizeChanged+=(_,_)=>DrawPalette();
        palette.MouseLeftButtonDown+=(_,e)=>{palette.CaptureMouse();Pick(e.GetPosition(palette));};
        palette.MouseMove+=(_,e)=>{if(palette.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)Pick(e.GetPosition(palette));};
        palette.MouseLeftButtonUp+=(_,e)=>{if(palette.IsMouseCaptured){Pick(e.GetPosition(palette));palette.ReleaseMouseCapture();}};
        hue.ValueChanged+=(_,_)=>{if(!syncing)FromPalette();};
        hex.TextChanged+=(_,_)=>{
            if(syncing)return;
            if(ColorValue.TryParse(hex.Text,out var parsed)){SetColor(parsed,false);ok.IsEnabled=true;hex.BorderBrush=ControlTheme.Brush("#52708A");}
            else {ok.IsEnabled=false;hex.BorderBrush=Brushes.OrangeRed;}
        };
        SetColor(initial,true);
    }
    void Pick(Point point)
    {
        if(palette.ActualWidth<=0||palette.ActualHeight<=0)return;
        saturation=Math.Clamp(point.X/palette.ActualWidth,0,1);value=1-Math.Clamp(point.Y/palette.ActualHeight,0,1);FromPalette();
    }
    void FromPalette()
    {
        syncing=true;Selected=ColorValue.FromHsv(hue.Value,saturation,value);hex.Text=ColorValue.Hex(Selected);
        syncing=false;ok.IsEnabled=true;hex.BorderBrush=ControlTheme.Brush("#52708A");DrawPalette();
    }
    void SetColor(Rgb rgb,bool updateHex)
    {
        syncing=true;Selected=rgb;var hsv=ColorValue.ToHsv(rgb);hue.Value=hsv.H;saturation=hsv.S;value=hsv.V;
        if(updateHex)hex.Text=ColorValue.Hex(rgb);syncing=false;DrawPalette();
    }
    void DrawPalette()
    {
        var pure=ColorValue.FromHsv(hue.Value,1,1);
        // Composite horizontal saturation and vertical value gradients in one DrawingBrush.
        var group=new DrawingGroup();
        group.Children.Add(new GeometryDrawing(new LinearGradientBrush(Colors.White,Color.FromRgb(pure.R,pure.G,pure.B),0),null,new RectangleGeometry(new Rect(0,0,1,1))));
        group.Children.Add(new GeometryDrawing(new LinearGradientBrush(Color.FromArgb(0,0,0,0),Colors.Black,90),null,new RectangleGeometry(new Rect(0,0,1,1))));
        palette.Background=new DrawingBrush(group){Stretch=Stretch.Fill};
        Canvas.SetLeft(marker,saturation*palette.ActualWidth-8);Canvas.SetTop(marker,(1-value)*palette.ActualHeight-8);
        preview.Background=new SolidColorBrush(Color.FromRgb(Selected.R,Selected.G,Selected.B));
    }
}
