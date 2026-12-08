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
    const double PlaylistRowHeight=26;
    readonly ListBox playlist=new(){Height=20*PlaylistRowHeight+2,MinHeight=20*PlaylistRowHeight+2,MaxHeight=20*PlaylistRowHeight+2,Padding=new Thickness(0),BorderThickness=new Thickness(1),Background=ControlTheme.Brush("#112031"),Foreground=Brushes.White,AllowDrop=true};
    readonly TextBox sceneName=new(){MaxLength=128},duration=new(){Text="10"};
    readonly ComboBox repeatMode=new(),fileKind=new(),durationMode=new(),transitionMode=new();
    readonly TextBox cycles=new(){Text="1"},transitionSeconds=new(){Text="1"};
    Rgb[]? lastOutput,transitionFrom;
    readonly Dictionary<Scene,TextMask> playlistMasks=new();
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
        var rowStyle=new Style(typeof(ListBoxItem));rowStyle.Setters.Add(new Setter(FrameworkElement.HeightProperty,PlaylistRowHeight));rowStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(6,0,6,0)));rowStyle.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center));rowStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0)));playlist.ItemContainerStyle=rowStyle;
        ScrollViewer.SetVerticalScrollBarVisibility(playlist,ScrollBarVisibility.Auto);ScrollViewer.SetHorizontalScrollBarVisibility(playlist,ScrollBarVisibility.Disabled);ScrollViewer.SetCanContentScroll(playlist,true);
        playlist.Margin=new Thickness(0,0,0,20);p.Children.Add(playlist);
        var fields=Columns(3);
        var a=new StackPanel();Field(a,"SceneName",sceneName,false);Put(fields,a,0);
        var b=new StackPanel();Field(b,"Duration",duration,false);Put(fields,b,1);
        var c=new StackPanel();Field(c,"RepeatMode",repeatMode,false);Put(fields,c,2);
        fields.Margin=new Thickness(0,0,0,20);p.Children.Add(fields);
        var timing=Columns(3);
        var tm=new StackPanel();Field(tm,"DurationMode",durationMode,false);Put(timing,tm,0);
        var cy=new StackPanel();Field(cy,"Cycles",cycles,false);Put(timing,cy,1);
        var tr=new StackPanel();Field(tr,"Transition",transitionMode,false);Put(timing,tr,2);
        timing.Margin=new Thickness(0,0,0,20);p.Children.Add(timing);
        var trans=new StackPanel();Field(trans,"TransitionSeconds",transitionSeconds);p.Children.Add(trans);
        durationMode.SelectionChanged+=(_,_)=>UpdateTimingFields();
        transitionMode.SelectionChanged+=(_,_)=>UpdateTimingFields();
        playlistEditors.AddRange(new UIElement[]{sceneName,duration,repeatMode,playlist,fileKind,durationMode,cycles,transitionMode,transitionSeconds});
        playlist.SelectionChanged+=(_,_)=>{if(playlist.SelectedIndex>=0&&playlist.SelectedIndex<entries.Count&&!player.Active){var s=entries[playlist.SelectedIndex];sceneName.Text=s.Name;SetTiming(s);}};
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
        playlistStatus.Margin=new Thickness(0,20,0,0);p.Children.Add(playlistStatus);
        var card=Card(p,20);card.Margin=new Thickness(0,0,0,20);parent.Children.Add(card);
    }
    void TranslatePlaylist()
    {
        Populate(durationMode,["ByTime","ByCycles"]);Populate(transitionMode,["Direct","Crossfade","FadeBlack"]);UpdateTimingFields();
        Populate(repeatMode,["Once","Loop","Shuffle"],1);Populate(fileKind,["PresetFile","PlaylistFile","ProjectFile"]);
        foreach(var b in playlistButtons)b.Key.Content=T(b.Value);
        RefreshList(playlist.SelectedIndex);
    }
    void RefreshList(int selected=-1)
    {
        playlist.Items.Clear();for(int i=0;i<entries.Count;i++)
        {
            var s=entries[i];playlist.Items.Add($"{i+1:00}  |  {s.Name}  |  {(s.BackgroundOnly?T("BackgroundOnly"):s.Text)}  |  {(s.DurationMode==DurationMode.Time?$"{s.Seconds:0.##} s":$"{s.Cycles} ×")}  |  {T(s.Transition.ToString())}");
        }
        if(selected>=0&&selected<entries.Count)playlist.SelectedIndex=selected;
    }
    void UpdateTimingFields(){duration.IsEnabled=!player.Active&&durationMode.SelectedIndex!=1;cycles.IsEnabled=!player.Active&&durationMode.SelectedIndex==1;transitionSeconds.IsEnabled=!player.Active&&transitionMode.SelectedIndex>0;}
    void SetTiming(Scene s){duration.Text=s.Seconds.ToString(CultureInfo.InvariantCulture);cycles.Text=s.Cycles.ToString(CultureInfo.InvariantCulture);durationMode.SelectedIndex=(int)s.DurationMode;transitionMode.SelectedIndex=(int)s.Transition;transitionSeconds.Text=s.TransitionSeconds.ToString(CultureInfo.InvariantCulture);UpdateTimingFields();}
    Scene CaptureScene()
    {
        var mode=(DurationMode)Math.Max(0,durationMode.SelectedIndex);
        var transition=(TransitionMode)Math.Max(0,transitionMode.SelectedIndex);
        double seconds=10,fade=1;int count=1;
        if(mode==DurationMode.Time&&!double.TryParse(duration.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out seconds))throw new InvalidDataException(T("InvalidDuration"));
        if(mode==DurationMode.Cycles&&!int.TryParse(cycles.Text,NumberStyles.Integer,CultureInfo.InvariantCulture,out count))throw new InvalidDataException(T("InvalidCycles"));
        if(transition!=TransitionMode.Direct&&!double.TryParse(transitionSeconds.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out fade))throw new InvalidDataException(T("InvalidTransition"));
        var s=new Scene{Name=string.IsNullOrWhiteSpace(sceneName.Text)?(sceneBackgroundOnly?T("BackgroundOnly"):message.Text[..Math.Min(message.Text.Length,128)]):sceneName.Text,
            Text=message.Text,Font=fonts.SelectedItem as string??"Pixel 5x7",FontSize=(int)size.Value,Spacing=(int)spacing.Value,Bold=bold.IsChecked==true,Italic=italic.IsChecked==true,
            Motion=(Motion)Math.Max(0,motion.SelectedIndex),Alignment=(Alignment)Math.Max(0,alignment.SelectedIndex),TextSpeed=speed.Value,
            Foreground=(ColorEffect)Math.Max(0,effects.SelectedIndex),Primary=primary.Text,Secondary=secondary.Text,BackgroundOnly=sceneBackgroundOnly,
            Background=(BackgroundEffect)Math.Max(0,backgrounds.SelectedIndex),BackgroundA=background.Text,BackgroundB=background2.Text,BackgroundBrightness=(int)backgroundLevel.Value,
            BackgroundSpeed=backgroundSpeed.Value,PatternSize=(int)patternScale.Value,MasterBrightness=(int)brightness.Value,Seconds=seconds,DurationMode=mode,Cycles=count,Transition=transition,TransitionSeconds=fade};
        if(s.DurationMode==DurationMode.Cycles&&SceneTiming.Source(s)==CycleSource.None)throw new InvalidDataException(T("NoCycle"));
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
            sceneName.Text=s.Name;SetTiming(s);message.Text=s.Text;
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
        if(!locked)UpdateTimingFields();
    }
    void PlayPlaylist()
    {
        if(player.Active||entries.Count==0)return;
        playlistMasks.Clear();
        var durations=entries.Distinct().ToDictionary(s=>s,ResolveDuration);
        player.Start(entries,(RepeatMode)Math.Max(0,repeatMode.SelectedIndex),clock.Elapsed.TotalSeconds,s=>durations[s]);
        SetPlaylistLock(true);ApplyPlayingScene();
    }
    double ResolveDuration(Scene raw)
    {
        var s=FitScene(raw);
        TextMask? textMask=null;
        if(!s.BackgroundOnly)
        {
            textMask=FontCatalog.IsPixel(s.Font)?FontCatalog.Build(s.Font,s.Text,s.Spacing):WindowsFont.Build(s.Text,s.Font,s.FontSize,s.Spacing,s.Bold,s.Italic);
            playlistMasks[raw]=textMask;
        }
        return SceneTiming.Duration(s,profile,textMask);
    }
    void ApplyPlayingScene()
    {
        if(!player.Active){StopPlaylist();return;}
        transitionFrom=player.TransitionDuration>0?lastOutput:null;
        ApplyScene(player.Current!,true);playlist.SelectedIndex=player.Index;playlist.ScrollIntoView(playlist.SelectedItem);
    }
    void StopPlaylist()
    {
        player.Stop();transitionFrom=null;playlistMasks.Clear();SetPlaylistLock(false);textRunning=false;modes.SelectedIndex=0;
    }
    void AdvancePlaylist(double now)
    {
        if(player.Tick(now))ApplyPlayingScene();
        if(!player.Active){globalPlayback.Text="";playlistStatus.Text=$"{entries.Count} / {ConfigurationCodec.MaxEntries} | "+(entries.Any(s=>s.DurationMode==DurationMode.Cycles)?T("MixedDuration"):$"{entries.Sum(s=>s.Seconds):0.##} s");return;}
        var current=player.Current!;
        string progress=player.IsTransitioning(now)?$"{T("Transition")} {player.TransitionProgress(now):P0}":
            current.DurationMode==DurationMode.Cycles?$"{Math.Min(current.Cycles,(int)Math.Floor(player.Elapsed(now)/player.ContentDuration*current.Cycles))}/{current.Cycles} × | {T("Cycle"+SceneTiming.Source(current))}":$"{player.Elapsed(now):0.0}/{player.ContentDuration:0.##} s";
        playlistStatus.Text=$"{T(player.Paused?"Paused":"Playing")} | {player.Index+1}/{entries.Count} | {progress}";globalPlayback.Text=playlistStatus.Text;
    }
    void ExportConfiguration()
    {
        int kind=Math.Max(0,fileKind.SelectedIndex);
        string ext=kind==0?"tms-preset":kind==1?"tms-playlist":"tms-project";
        var storage=GetStorage();string folder=storage.ExportFolder(kind);
        var d=new SaveFileDialog{Filter=$"Matrix Studio (*.{ext})|*.{ext}",DefaultExt=ext,AddExtension=true,InitialDirectory=folder,FileName=kind==0?"preset":kind==1?"playlist":"project",OverwritePrompt=true,RestoreDirectory=true};
        if(d.ShowDialog(this)!=true)return;
        if(!storage.IsExportPath(kind,d.FileName))throw new InvalidDataException(T("UseExportFolder")+"\n"+folder);
        var cfg=new Configuration{Kind=kind==0?"preset":kind==1?"playlist":"project",Current=kind==1?null:CaptureScene(),
            Entries=kind==0?[]:entries.ToArray(),Repeat=(RepeatMode)Math.Max(0,repeatMode.SelectedIndex),
            Device=kind==2?new DeviceProfile(profiles.SelectedIndex,profile.Columns,profile.RotateMiddle,orders.SelectedItem as string??"GRB"):null};
        StorageFolders.WriteAtomic(d.FileName,ConfigurationCodec.Encode(cfg));
        status.Text=T("Exported");
    }
    void ImportConfiguration()
    {
        var d=new OpenFileDialog{InitialDirectory=GetStorage().ExportFolder(Math.Max(0,fileKind.SelectedIndex)),RestoreDirectory=true,Filter="Matrix Studio (*.tms-preset;*.tms-playlist;*.tms-project)|*.tms-preset;*.tms-playlist;*.tms-project|JSON (*.json)|*.json"};
        if(d.ShowDialog(this)!=true)return;
        if(new FileInfo(d.FileName).Length>ConfigurationCodec.MaxBytes)throw new InvalidDataException(T("ConfigError"));
        var c=ConfigurationCodec.Decode(File.ReadAllText(d.FileName,new UTF8Encoding(false,true)));
        if(c.Device!=null&&(session!=null||inputSession!=null))throw new InvalidOperationException(T("DisconnectFirst"));
        if(c.Kind!="preset"&&entries.Count>0&&MessageBox.Show(this,T("ConfirmReplace"),Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        StopPlaylist();
        if(c.Device is {} device){profiles.SelectedIndex=device.Matrix;wiringModes.SelectedIndex=device.Columns?0:1;rotateMiddle.IsChecked=device.RotateMiddle;orders.SelectedItem=device.Order;}
        if(c.Kind!="preset"){entries.Clear();entries.AddRange(c.Entries);repeatMode.SelectedIndex=(int)c.Repeat;RefreshList();}
        if(c.Current!=null)ApplyScene(c.Current,false);
        status.Text=T("Imported");
    }
}
