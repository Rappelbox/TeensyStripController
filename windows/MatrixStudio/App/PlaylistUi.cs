using System.IO;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using MatrixStudio.Core;
namespace MatrixStudio;

sealed partial class MainWindow
{
    readonly List<Scene> entries=[];
    readonly PlaylistPlayer player=new();
    readonly List<UIElement> editorGroups=[];
    readonly List<UIElement> playlistEditors=[];
    readonly Dictionary<Button,string> playlistButtons=new();
    readonly ListBox playlist=new(){MinHeight=125,MaxHeight=240,Background=ControlTheme.Brush("#112031"),Foreground=Brushes.White,AllowDrop=true};
    readonly TextBox sceneName=new(){MaxLength=128},duration=new(){Text="10"};
    readonly ComboBox repeatMode=new(),fileKind=new();
    readonly TextBlock playlistStatus=new(){TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap};
    string[]? systemFonts;
    Point dragStart;
    bool applyingScene,sceneBackgroundOnly;
    void RefreshFonts()
    {
        string old=fonts.SelectedItem as string??"Pixel 5x7";
        systemFonts??=Fonts.SystemFontFamilies.Select(x=>x.Source).Distinct().Order().ToArray();
        var available=FontCatalog.Names(profile.Height).Concat(systemFonts.Where(n=>!FontCatalog.IsPixel(n))).ToArray();
        if(fonts.Items.Cast<string>().SequenceEqual(available))return;
        fonts.Items.Clear();foreach(var n in available)fonts.Items.Add(n);
        fonts.SelectedItem=available.Contains(old)?old:"Pixel 5x7";
    }
    Button ActionButton(string key,Action action,bool edit=false)
    {
        var b=new Button();playlistButtons[b]=key;b.Click+=(_,_)=>Guard(action);
        if(edit)playlistEditors.Add(b);return b;
    }
    void Guard(Action action)
    {
        try{action();}catch(Exception e){MessageBox.Show(this,T("ConfigError")+"\n"+e.Message,Title,MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void BuildPlaylist(Panel parent)
    {
        var p=new StackPanel();p.Children.Add(Heading("PlaylistSection"));
        var fields=Columns(3);
        var a=new StackPanel();Field(a,"SceneName",sceneName,false);Put(fields,a,0);
        var b=new StackPanel();Field(b,"Duration",duration,false);Put(fields,b,1);
        var c=new StackPanel();Field(c,"RepeatMode",repeatMode,false);Put(fields,c,2);
        fields.Margin=new Thickness(0,0,0,20);p.Children.Add(fields);
        playlistEditors.AddRange(new UIElement[]{sceneName,duration,repeatMode,playlist,fileKind});
        playlist.Margin=new Thickness(0,0,0,20);p.Children.Add(playlist);
        playlist.SelectionChanged+=(_,_)=>{if(playlist.SelectedIndex>=0&&playlist.SelectedIndex<entries.Count&&!player.Active){var s=entries[playlist.SelectedIndex];sceneName.Text=s.Name;duration.Text=s.Seconds.ToString(CultureInfo.InvariantCulture);}};
        playlist.PreviewMouseLeftButtonDown+=(_,e)=>dragStart=e.GetPosition(playlist);
        playlist.PreviewMouseMove+=(_,e)=>{
            if(player.Active||e.LeftButton!=MouseButtonState.Pressed||playlist.SelectedIndex<0)return;
            var delta=e.GetPosition(playlist)-dragStart;
            if(Math.Abs(delta.Y)>SystemParameters.MinimumVerticalDragDistance&&playlist.InputHitTest(dragStart) is DependencyObject source&&ItemsControl.ContainerFromElement(playlist,source) is ListBoxItem)
                DragDrop.DoDragDrop(playlist,new DataObject("MatrixStudioSceneIndex",playlist.SelectedIndex),DragDropEffects.Move);
        };
        playlist.Drop+=(_,e)=>{
            if(player.Active||!e.Data.GetDataPresent("MatrixStudioSceneIndex"))return;
            if(e.Data.GetData("MatrixStudioSceneIndex") is not int from||from<0||from>=entries.Count)return;
            if(e.OriginalSource is DependencyObject dep&&ItemsControl.ContainerFromElement(playlist,dep) is ListBoxItem item)
                MoveEntry(from,playlist.ItemContainerGenerator.IndexFromContainer(item));
        };
        var edits=Columns(6);int i=0;
        foreach(var item in new (string,Action)[]{("AddScene",()=>AddScene()),("UpdateScene",()=>UpdateScene()),("LoadScene",()=>LoadSelectedScene()),("DuplicateScene",()=>DuplicateScene()),("DeleteScene",()=>DeleteScene()),("ClearList",()=>ClearList())})Put(edits,ActionButton(item.Item1,item.Item2,true),i++);
        edits.Margin=new Thickness(0,0,0,20);p.Children.Add(edits);
        var order=Columns(2);Put(order,ActionButton("MoveUp",()=>MoveEntry(playlist.SelectedIndex,playlist.SelectedIndex-1),true),0);Put(order,ActionButton("MoveDown",()=>MoveEntry(playlist.SelectedIndex,playlist.SelectedIndex+1),true),1);order.Margin=new Thickness(0,0,0,20);p.Children.Add(order);
        var playback=Columns(5);i=0;
        foreach(var item in new (string,Action)[]{("PlayList",PlayPlaylist),("PauseResume",()=>player.TogglePause(clock.Elapsed.TotalSeconds)),("StopList",StopPlaylist),("Previous",()=>{if(player.Active){player.Previous(clock.Elapsed.TotalSeconds);ApplyPlayingScene();}}),("Next",()=>{if(player.Active){player.Next(clock.Elapsed.TotalSeconds);ApplyPlayingScene();}})})Put(playback,ActionButton(item.Item1,item.Item2),i++);
        playback.Margin=new Thickness(0,0,0,20);p.Children.Add(playback);
        var io=Columns(3);Put(io,fileKind,0);Put(io,ActionButton("Import",ImportConfiguration,true),1);Put(io,ActionButton("Export",ExportConfiguration,true),2);p.Children.Add(io);
        playlistStatus.Margin=new Thickness(0,20,0,0);p.Children.Add(playlistStatus);
        var card=Card(p,20);card.Margin=new Thickness(0,0,0,20);parent.Children.Add(card);
    }
    void TranslatePlaylist()
    {
        Populate(repeatMode,["Once","Loop","Shuffle"],1);Populate(fileKind,["PresetFile","PlaylistFile","ProjectFile"]);
        foreach(var b in playlistButtons)b.Key.Content=T(b.Value);
        RefreshList(playlist.SelectedIndex);
    }
    void RefreshList(int selected=-1)
    {
        playlist.Items.Clear();for(int i=0;i<entries.Count;i++)
        {
            var s=entries[i];playlist.Items.Add($"{i+1:00}  |  {s.Name}  |  {(s.BackgroundOnly?T("BackgroundOnly"):s.Text)}  |  {s.Seconds:0.##} s");
        }
        if(selected>=0&&selected<entries.Count)playlist.SelectedIndex=selected;
    }
    Scene CaptureScene()
    {
        if(!double.TryParse(duration.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out double seconds))throw new InvalidDataException(T("InvalidDuration"));
        var s=new Scene{Name=string.IsNullOrWhiteSpace(sceneName.Text)?(sceneBackgroundOnly?T("BackgroundOnly"):message.Text[..Math.Min(message.Text.Length,128)]):sceneName.Text,
            Text=message.Text,Font=fonts.SelectedItem as string??"Pixel 5x7",FontSize=(int)size.Value,Spacing=(int)spacing.Value,Bold=bold.IsChecked==true,Italic=italic.IsChecked==true,
            Motion=(Motion)Math.Max(0,motion.SelectedIndex),Alignment=(Alignment)Math.Max(0,alignment.SelectedIndex),TextSpeed=speed.Value,
            Foreground=(ColorEffect)Math.Max(0,effects.SelectedIndex),Primary=primary.Text,Secondary=secondary.Text,BackgroundOnly=sceneBackgroundOnly,
            Background=(BackgroundEffect)Math.Max(0,backgrounds.SelectedIndex),BackgroundA=background.Text,BackgroundB=background2.Text,BackgroundBrightness=(int)backgroundLevel.Value,
            BackgroundSpeed=backgroundSpeed.Value,PatternSize=(int)patternScale.Value,MasterBrightness=(int)brightness.Value,Seconds=seconds};
        ConfigurationCodec.ValidateScene(s);return s;
    }
    Scene FitScene(Scene s)
    {
        // Keep the stored scene unchanged; use a compatible font on the selected hardware.
        if(!fonts.Items.Contains(s.Font))s=s with{Font=FontCatalog.IsPixel(s.Font)?"Pixel 5x8":"Pixel 5x7"};
        return s with{FontSize=Math.Min(s.FontSize,profile.Height)};
    }
    void ApplyScene(Scene raw,bool play)
    {
        var s=FitScene(raw);applyingScene=true;
        try{
            sceneName.Text=s.Name;duration.Text=s.Seconds.ToString(CultureInfo.InvariantCulture);message.Text=s.Text;
            fonts.SelectedItem=s.Font;size.Value=s.FontSize;spacing.Value=s.Spacing;bold.IsChecked=s.Bold;italic.IsChecked=s.Italic;
            motion.SelectedIndex=(int)s.Motion;alignment.SelectedIndex=(int)s.Alignment;speed.Value=s.TextSpeed;effects.SelectedIndex=(int)s.Foreground;
            primary.Text=s.Primary;secondary.Text=s.Secondary;background.Text=s.BackgroundA;background2.Text=s.BackgroundB;
            backgrounds.SelectedIndex=(int)s.Background;backgroundLevel.Value=s.BackgroundBrightness;backgroundSpeed.Value=s.BackgroundSpeed;patternScale.Value=s.PatternSize;brightness.Value=s.MasterBrightness;
            mask=null;startTime=clock.Elapsed.TotalSeconds;backgroundPhase=0;textRunning=play&&!s.BackgroundOnly;sceneBackgroundOnly=s.BackgroundOnly;
            modes.SelectedIndex=play?(s.BackgroundOnly?9:8):0;
        }finally{applyingScene=false;}
    }
    void AddScene(){if(entries.Count>=ConfigurationCodec.MaxEntries)throw new InvalidDataException(T("ListFull"));entries.Add(CaptureScene());RefreshList(entries.Count-1);}
    void UpdateScene(){int i=playlist.SelectedIndex;if(i<0)return;entries[i]=CaptureScene();RefreshList(i);}
    void LoadSelectedScene(){int i=playlist.SelectedIndex;if(i>=0)ApplyScene(entries[i],true);}
    void DuplicateScene(){int i=playlist.SelectedIndex;if(i<0)return;if(entries.Count>=ConfigurationCodec.MaxEntries)throw new InvalidDataException(T("ListFull"));entries.Insert(i+1,entries[i]);RefreshList(i+1);}
    void DeleteScene(){int i=playlist.SelectedIndex;if(i<0)return;entries.RemoveAt(i);RefreshList(Math.Min(i,entries.Count-1));}
    void ClearList(){if(entries.Count==0)return;if(MessageBox.Show(this,T("ConfirmClear"),Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes){entries.Clear();RefreshList();}}
    void MoveEntry(int from,int to){if(from<0||to<0||from>=entries.Count||to>=entries.Count||from==to)return;var s=entries[from];entries.RemoveAt(from);entries.Insert(to,s);RefreshList(to);}
    void SetPlaylistLock(bool locked)
    {
        foreach(var control in editorGroups)control.IsEnabled=!locked;
        foreach(var control in playlistEditors)control.IsEnabled=!locked;
    }
    void PlayPlaylist()
    {
        if(player.Active||entries.Count==0)return;
        player.Start(entries,(RepeatMode)Math.Max(0,repeatMode.SelectedIndex),clock.Elapsed.TotalSeconds);
        SetPlaylistLock(true);ApplyPlayingScene();
    }
    void ApplyPlayingScene()
    {
        if(!player.Active){StopPlaylist();return;}
        ApplyScene(player.Current!,true);playlist.SelectedIndex=player.Index;
    }
    void StopPlaylist()
    {
        player.Stop();SetPlaylistLock(false);textRunning=false;modes.SelectedIndex=0;
    }
    void AdvancePlaylist(double now)
    {
        if(player.Tick(now))ApplyPlayingScene();
        playlistStatus.Text=player.Active?$"{T(player.Paused?"Paused":"Playing")} | {player.Index+1}/{entries.Count} | {player.Elapsed(now):0.0}/{player.Current!.Seconds:0.##} s":$"{entries.Count} / {ConfigurationCodec.MaxEntries} | {entries.Sum(s=>s.Seconds):0.##} s";
    }
    void ExportConfiguration()
    {
        int kind=Math.Max(0,fileKind.SelectedIndex);
        string ext=kind==0?"tms-preset":kind==1?"tms-playlist":"tms-project";
        var d=new SaveFileDialog{Filter=$"Matrix Studio (*.{ext})|*.{ext}",DefaultExt=ext,AddExtension=true};
        if(d.ShowDialog(this)!=true)return;
        var cfg=new Configuration{Kind=kind==0?"preset":kind==1?"playlist":"project",Current=kind==1?null:CaptureScene(),
            Entries=kind==0?[]:entries.ToArray(),Repeat=(RepeatMode)Math.Max(0,repeatMode.SelectedIndex),
            Device=kind==2?new DeviceProfile(profiles.SelectedIndex,profile.Columns,profile.RotateMiddle,orders.SelectedItem as string??"GRB"):null};
        File.WriteAllText(d.FileName,ConfigurationCodec.Encode(cfg),new UTF8Encoding(false));
        status.Text=T("Exported");
    }
    void ImportConfiguration()
    {
        var d=new OpenFileDialog{Filter="Matrix Studio (*.tms-preset;*.tms-playlist;*.tms-project)|*.tms-preset;*.tms-playlist;*.tms-project|JSON (*.json)|*.json"};
        if(d.ShowDialog(this)!=true)return;
        if(new FileInfo(d.FileName).Length>ConfigurationCodec.MaxBytes)throw new InvalidDataException(T("ConfigError"));
        var c=ConfigurationCodec.Decode(File.ReadAllText(d.FileName,new UTF8Encoding(false,true)));
        if(c.Device!=null&&session!=null)throw new InvalidOperationException(T("DisconnectFirst"));
        if(c.Kind!="preset"&&entries.Count>0&&MessageBox.Show(this,T("ConfirmReplace"),Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        StopPlaylist();
        if(c.Device is {} device){profiles.SelectedIndex=device.Matrix;wiringModes.SelectedIndex=device.Columns?0:1;rotateMiddle.IsChecked=device.RotateMiddle;orders.SelectedItem=device.Order;}
        if(c.Kind!="preset"){entries.Clear();entries.AddRange(c.Entries);repeatMode.SelectedIndex=(int)c.Repeat;RefreshList();}
        if(c.Current!=null)ApplyScene(c.Current,false);
        status.Text=T("Imported");
    }
}
