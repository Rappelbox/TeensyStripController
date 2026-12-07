using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using MatrixStudio.Core;
namespace MatrixStudio;
sealed partial class MainWindow
{
    StorageFolders? storage;
    readonly TextBlock storagePath=new(){TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center};
    static string LocalRoot=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TeensyMatrixStudio");
    static string LegacyWindowFile=>Path.Combine(LocalRoot,"window.json");
    StorageFolders GetStorage()
    {
        if(storage!=null)return storage;
        var portable=new StorageFolders(AppContext.BaseDirectory);
        try{portable.EnsureWritable();storage=portable;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            var local=new StorageFolders(LocalRoot);local.EnsureWritable();storage=local;
        }
        storagePath.Text=storage.Root;
        try{storage.MigrateLegacy(Path.Combine(storage.Root,"data"));}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){status.Text=T("MigrationWarning")+": "+e.Message;}
        return storage;
    }
    void InitializeStorage()
    {
        try{GetStorage();}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){status.Text=T("ConfigError")+": "+e.Message;}
    }
    void BuildFilePage(Panel page)
    {
        var p=new StackPanel();p.Children.Add(Heading("FilesSection"));p.Children.Add(Heading("FilesHelp"));
        var io=Columns(3);Put(io,fileKind,0);Put(io,ActionButton("Import",ImportConfiguration,true),1);Put(io,ActionButton("Export",ExportConfiguration,true),2);p.Children.Add(io);
        p.Children.Add(new TextBlock{Text=" ",Height=20});
        p.Children.Add(Heading("StorageLocation"));p.Children.Add(storagePath);
        var folders=new TextBlock{Text="MatrixStudio/\n  presets/\n  playlists/\n  projects/\n  settings/",FontFamily=new System.Windows.Media.FontFamily("Consolas"),TextAlignment=TextAlignment.Center,Margin=new Thickness(0,20,0,20)};
        p.Children.Add(folders);
        p.Children.Add(ActionButton("OpenDataFolder",()=>Process.Start(new ProcessStartInfo(GetStorage().Root){UseShellExecute=true})));
        page.Children.Add(Card(p,20));
    }
}
