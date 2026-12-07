using System.IO;
using MatrixStudio.Core;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Runtime.InteropServices;
namespace MatrixStudio;
sealed partial class MainWindow
{
    sealed record WindowSettings(double Left,double Top,double Width,double Height,bool Maximized,string Language,string Port);
    string? savedPort;
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
    void RestoreWindowSettings()
    {
        try
        {
            string path=GetStorage().WindowFile;
            if(!File.Exists(path)){
                string[] previous=[Path.Combine(AppContext.BaseDirectory,"data","settings","window.json"),Path.Combine(LocalRoot,"settings","window.json"),Path.Combine(LocalRoot,"data","settings","window.json"),LegacyWindowFile];
                path=previous.FirstOrDefault(File.Exists)??path;
            }
            if(!File.Exists(path))return;
            var s=JsonSerializer.Deserialize<WindowSettings>(File.ReadAllText(path));
            if(s==null)return;
            int language=languageCodes.IndexOf(s.Language);if(language>=0)languages.SelectedIndex=language;
            savedPort=s.Port;
            if(!double.IsFinite(s.Left)||!double.IsFinite(s.Top)||!double.IsFinite(s.Width)||!double.IsFinite(s.Height)||s.Width<MinWidth||s.Height<MinHeight||s.Width>20000||s.Height>20000)return;
            var bounds=new Rect(s.Left,s.Top,s.Width,s.Height);
            var desktop=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
            var overlap=Rect.Intersect(bounds,desktop);
            if(overlap.IsEmpty||overlap.Width<100||overlap.Height<100){Width=Math.Min(s.Width,Math.Max(MinWidth,SystemParameters.WorkArea.Width));Height=Math.Min(s.Height,Math.Max(MinHeight,SystemParameters.WorkArea.Height));if(s.Maximized)WindowState=WindowState.Maximized;return;}
            WindowStartupLocation=WindowStartupLocation.Manual;Left=s.Left;Top=s.Top;Width=s.Width;Height=s.Height;
            Loaded+=(_,_)=>{
                if(MonitorFromWindow(new WindowInteropHelper(this).Handle,0)==IntPtr.Zero)
                {
                    var work=SystemParameters.WorkArea;Width=Math.Min(Width,Math.Max(MinWidth,work.Width));Height=Math.Min(Height,Math.Max(MinHeight,work.Height));
                    Left=work.Left;Top=work.Top;
                }
                if(s.Maximized)WindowState=WindowState.Maximized;
            };
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException){}
    }
    void SaveWindowSettings()
    {
        try
        {
            var r=RestoreBounds;
            if(r.IsEmpty||!double.IsFinite(r.Left)||!double.IsFinite(r.Top)||!double.IsFinite(r.Width)||!double.IsFinite(r.Height))return;
            var s=new WindowSettings(r.Left,r.Top,r.Width,r.Height,WindowState==WindowState.Maximized,
                languages.SelectedIndex>=0?languageCodes[languages.SelectedIndex]:"en",ports.SelectedItem as string??"");
            StorageFolders.WriteAtomic(GetStorage().WindowFile,JsonSerializer.Serialize(s));
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
    }
}
