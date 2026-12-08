using System.IO;
using System.Windows;
using System.Windows.Controls;
using MatrixStudio.Core;
namespace MatrixStudio;
sealed partial class MainWindow
{
    readonly TextBlock deviceStorageStatus=new(){TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center};
    bool deviceBusy;
    void BuildStandalone(Panel page)
    {
        var p=new StackPanel();p.Children.Add(Heading("StandaloneSection"));p.Children.Add(Heading("StandaloneHelp"));
        var actions=Columns(3);
        Put(actions,ActionButton("DeviceStatus",()=>_ = DeviceAction("status")),0);
        Put(actions,ActionButton("UploadPlaylist",()=>_ = DeviceAction("upload")),1);
        Put(actions,ActionButton("DevicePlay",()=>_ = DeviceAction("play")),2);
        p.Children.Add(actions);
        var row=Columns(2);row.Margin=new Thickness(0,20,0,20);Put(row,ActionButton("DeviceStop",()=>_ = DeviceAction("stop")),0);
        Put(row,ActionButton("SaveDevicePackage",SaveDevicePackage),1);p.Children.Add(row);
        p.Children.Add(deviceStorageStatus);var card=Card(p,20);card.Margin=new Thickness(0,20,0,0);page.Children.Add(card);
    }
    byte[] CompileDevice()
    {
        var scenes=entries.Select(FitScene).ToArray();
        return DevicePlaylist.Compile(scenes,profile,orders.SelectedItem as string??"GRB",(RepeatMode)Math.Max(0,repeatMode.SelectedIndex),
            s=>FontCatalog.IsPixel(s.Font)?FontCatalog.Build(s.Font,s.Text,s.Spacing):WindowsFont.Build(s.Text,s.Font,s.FontSize,s.Spacing,s.Bold,s.Italic));
    }
    void SaveDevicePackage()
    {
        var data=CompileDevice();string dir=Path.Combine(GetStorage().Root,"projects");
        var d=new Microsoft.Win32.SaveFileDialog{InitialDirectory=dir,Filter="Device playlist (*.tms-device)|*.tms-device",FileName="playlist.tms-device",DefaultExt=".tms-device"};
        if(d.ShowDialog(this)!=true)return;
        if(!string.Equals(Path.GetDirectoryName(Path.GetFullPath(d.FileName)),dir,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(T("UseExportFolder"));
        File.WriteAllBytes(d.FileName,data);deviceStorageStatus.Text=$"{data.Length:N0} / {DevicePlaylist.Limit:N0} B";
    }
    async Task DeviceAction(string action)
    {
        if(deviceBusy)return;
        if(session!=null||player.Active){deviceStorageStatus.Text=T("DisconnectFirst");return;}
        if(ports.SelectedItem is not string port){deviceStorageStatus.Text=T("SelectPort");return;}
        if(inputSession?.PortName==port){deviceStorageStatus.Text=T("InputPortConflict");return;}
        byte[]? data=null;
        try{
            if(action=="upload"){
                data=CompileDevice();
                if(MessageBox.Show(this,T("ConfirmUpload")+$"\n{data.Length:N0} / {DevicePlaylist.Limit:N0} B",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            }
            deviceBusy=true;connect.IsEnabled=false;tabs.IsEnabled=false;start.IsEnabled=false;
            deviceStorageStatus.Text=T("Working");var payload=data;
            var state=await Task.Run(()=>{
                using var transport=new SerialTransport(port,15000);
                var manager=new DeviceManagement(new Protocol(transport));manager.CheckVersion();
                if(action=="upload")return manager.Upload(payload!,percent=>Dispatcher.BeginInvoke(new Action(()=>deviceStorageStatus.Text=$"{T("Working")} {percent}%")));
                if(action=="play")manager.Play();else if(action=="stop")manager.Stop();
                return manager.Status();
            });
            deviceStorageStatus.Text=$"{T(state.Storage?"StorageReady":"StorageUnavailable")} | {T(state.HasPlaylist?"PlaylistStored":"NoStoredPlaylist")} | {state.Bytes:N0} B | CRC32 {state.Crc:X8} | {T(state.ExternalOverride?"ExternalActive":state.Playing?"Playing":"Paused")}";
        }catch(Exception e){deviceStorageStatus.Text=T("ConfigError")+": "+e.Message;}
        finally{deviceBusy=false;connect.IsEnabled=true;tabs.IsEnabled=true;start.IsEnabled=true;}
    }
}
