using System.Windows;
using System.Windows.Controls;
using MatrixStudio.Core;
namespace MatrixStudio;
sealed partial class MainWindow
{
    readonly TabControl tabs=new();
    readonly Dictionary<TabItem,string> tabKeys=new();
    readonly TextBlock globalPlayback=new();
    void AddTab(string key,Panel page)
    {
        var tab=new TabItem{Header=key,Content=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(0,0,0,0)}};
        tabKeys.Add(tab,key);tabs.Items.Add(tab);
    }
    void ResetEffects()
    {
        effects.SelectedIndex=(int)ColorEffect.Solid;
        backgrounds.SelectedIndex=(int)BackgroundEffect.Off;
        backgroundPhase=0;
    }
}
