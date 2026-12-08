using MatrixStudio.Core;
void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
Check(Matrix.Index(0,0)==0&&Matrix.Index(0,7)==7&&Matrix.Index(1,7)==8&&Matrix.Index(1,0)==15&&Matrix.Index(55,0)==447,"vertical serpentine");
var indices=Enumerable.Range(0,56).SelectMany(x=>Enumerable.Range(0,8).Select(y=>Matrix.Index(x,y))).Order();
Check(indices.SequenceEqual(Enumerable.Range(0,448)),"bijective mapping");
var pixels=new Rgb[448];pixels[0]=new(100,50,20);pixels[55]=new(10,20,30);
var packet=Matrix.Packet(pixels,50,"GRB");
Check(packet.Length==1349&&packet.Take(5).SequenceEqual(new byte[]{82,0,0,1,192}),"packet header");
Check(packet.Skip(5).Take(3).SequenceEqual(new byte[]{25,50,10})&&packet.TakeLast(3).SequenceEqual(new byte[]{10,5,15}),"GRB brightness and final LED");
Check(Matrix.Packet(pixels,0,"RGB").Skip(5).All(x=>x==0),"zero brightness");
using var mock=new Fake([1,5,65,2,0,65,65,65,65,65,65,65,65,65]);
var protocol=new Protocol(mock);Check(protocol.Initialize()=="1.5","firmware handshake");
protocol.Show(packet);
Check(mock.Writes.Select(x=>x[0]).SequenceEqual("VMLCOLCORO".Select(c=>(byte)c)),"command sequence");
using var nack=new Fake([78]);try{new Protocol(nack).Command([79]);throw new Exception("NACK accepted");}catch(System.IO.IOException){Console.WriteLine("OK NACK rejected");}
var glyph=TextEngine.PixelFont("A",5,7,1);
Check(glyph.Width==5&&glyph.Height==7&&glyph.At(2,0)==255&&glyph.At(0,0)==0&&glyph.At(-1,0)==0,"pixel mask");
Check(TextEngine.PixelFont("ÄÖÜß",4,6,1).Width==19,"German glyphs and spacing");
Check(TextEngine.PixelFont("",3,5,1).Width==1,"empty text");
var red=new Rgb(255,0,0);var blue=new Rgb(0,0,255);var black=default(Rgb);
Check(TextEngine.Mix(red,blue,.5)==new Rgb(128,0,128),"color interpolation");
var single=new TextMask(1,1,[255]);
var staticFrame=TextEngine.Render(single,Motion.Static,Alignment.Left,0,25,red,blue,black,ColorEffect.Solid);
Check(staticFrame[3*56]==red&&staticFrame.Count(x=>x==red)==1,"static alignment");
var leftFrame=TextEngine.Render(single,Motion.Left,Alignment.Left,1,1,red,blue,black,ColorEffect.Solid);
Check(leftFrame[3*56+55]==red,"scroll left");
var rightFrame=TextEngine.Render(single,Motion.Right,Alignment.Left,1,1,red,blue,black,ColorEffect.Solid);
Check(rightFrame[3*56]==red,"scroll right");
var full=new TextMask(56,8,Enumerable.Repeat((byte)255,448).ToArray());
var gradient=TextEngine.Render(full,Motion.Static,Alignment.Left,0,25,red,blue,black,ColorEffect.Horizontal);
Check(gradient[0]==red&&gradient[55]==blue,"gradient endpoints");
foreach(var effect in Enum.GetValues<ColorEffect>())Check(TextEngine.Render(full,Motion.Static,Alignment.Left,1,25,red,blue,black,effect).Length==448,"effect "+effect);
var large=MatrixProfile.Large;
Check(large.Count==1536&&large.Stride==512&&large.Ports==3,"large profile");
Check(large.Index(0,0)==0&&large.Index(31,0)==511&&large.Index(32,0)==512&&large.Index(63,0)==1023&&large.Index(64,0)==1024&&large.Index(95,0)==1535,"large port boundaries");
foreach(var prof in new[]{MatrixProfile.Small,large,large with{Columns=false},large with{RotateMiddle=true},large with{Columns=false,RotateMiddle=true}})
    Check(Enumerable.Range(0,prof.Width).SelectMany(x=>Enumerable.Range(0,prof.Height).Select(y=>prof.Index(x,y))).Order().SequenceEqual(Enumerable.Range(0,prof.Count)),"mapping "+prof);
Check((large with{RotateMiddle=true}).Index(32,0)==1008,"middle panel rotation");
var lp=new Rgb[large.Count];lp[0]=red;lp[32]=blue;lp[64]=new(0,255,0);
var wire=large.Packet(lp,100,"RGB");
Check(wire.Length==4613&&wire.Take(5).SequenceEqual(new byte[]{82,0,0,6,0}),"large packet header");
Check(wire.Skip(5).Take(3).SequenceEqual(new byte[]{255,0,0})&&wire.Skip(5+512*3).Take(3).SequenceEqual(new byte[]{0,0,255})&&wire.Skip(5+1024*3).Take(3).SequenceEqual(new byte[]{0,255,0}),"port packet order");
using var largeMock=new Fake([1,5,65,2,0,65,65,65,65,65,65,65]);
new Protocol(largeMock).Initialize(512);
Check(largeMock.Writes[5].SequenceEqual(new byte[]{76,2,0}),"large stride handshake");
foreach(var prof in new[]{MatrixProfile.Small,large})
foreach(var effect in Enum.GetValues<BackgroundEffect>())
{
    var settings=new BackgroundSettings(effect,red,blue,40,1,4);
    var bg=BackgroundEngine.Render(prof,settings,.37);
    Check(bg.Length==prof.Count&&bg.All(c=>c.R<=102&&c.G<=102&&c.B<=102),"background "+prof.Width+" "+effect);
    Check(BackgroundEngine.Render(prof,settings with{Brightness=0},.37).All(c=>c==black),"background zero "+effect);
}
var grad=BackgroundEngine.Render(large,new(BackgroundEffect.GradientHorizontal,red,blue,100,1,4),0);
Check(grad[0]==red&&grad[95]==blue&&grad[31]!=grad[32],"continuous horizontal gradient across ports");
var vert=BackgroundEngine.Render(large,new(BackgroundEffect.GradientVertical,red,blue,100,1,4),0);
Check(vert[0]==red&&vert[15*96]==blue,"vertical gradient");
var loopSettings=new BackgroundSettings(BackgroundEffect.LoopHorizontal,red,blue,100,1,4);
Check(BackgroundEngine.Render(large,loopSettings,0).SequenceEqual(BackgroundEngine.Render(large,loopSettings,1)),"loop period");
var composed=TextEngine.Render(large,single,Motion.Static,Alignment.Left,0,25,red,blue,vert,ColorEffect.Solid);
Check(composed[7*96]==red&&composed[7*96+1]==vert[7*96+1],"text foreground independent of background");
Check(TextEngine.ScaleMask(glyph,2).Height==14,"large pixel font");
Check(TextEngine.PixelFont("é",5,7,1).Width==TextEngine.PixelFont("e\u0301",5,7,1).Width,"Unicode normalization");
Check(TextEngine.PixelFont("😀",5,7,1).Width==5,"one replacement per Unicode scalar");
Check(ColorValue.TryParse("#12ab34",out var parsed)&&parsed==new Rgb(18,171,52)&&ColorValue.Hex(parsed)=="#12AB34","HEX round trip");
foreach(var bad in new[]{"#GGGGGG","#12345","123456","#12345 ","#-12345"})Check(!ColorValue.TryParse(bad,out _),"invalid HEX "+bad);
foreach(var c in new[]{red,blue,black,new Rgb(255,255,255),new Rgb(18,171,52),new Rgb(17,17,17),new Rgb(80,0,130)})
{
    var hsv=ColorValue.ToHsv(c);Check(ColorValue.FromHsv(hsv.H,hsv.S,hsv.V)==c,"HSV round trip "+c);
}
foreach(var c in new[]{"Č","Š","Ž","č","š","ž"})
{
    var m=TextEngine.PixelFont(c,5,7,1);var question=TextEngine.PixelFont("?",5,7,1);
    Check(Enumerable.Range(0,35).Any(i=>m.At(i%5,i/5)!=question.At(i%5,i/5)),"Slovenian glyph "+c);
}
var keys=System.IO.File.ReadLines(System.IO.Path.Combine("languages","en.ini")).Where(l=>l.Contains('=')).Select(l=>l.Split('=',2)[0]).ToHashSet();
foreach(var lang in new[]{"de","sl"})
{
    var translated=System.IO.File.ReadLines(System.IO.Path.Combine("languages",lang+".ini"),System.Text.Encoding.UTF8).Where(l=>l.Contains('=')).Select(l=>l.Split('=',2)[0]).ToHashSet();
    Check(keys.SetEquals(translated),"language completeness "+lang);
}
Check(FontCatalog.Names(8).Contains("Pixel 5x8")&&FontCatalog.Names(8).Contains("Pixel 6x8")&&!FontCatalog.Names(8).Contains("Pixel 10x14"),"small font filter");
Check(FontCatalog.Names(16).Contains("Pixel 10x14"),"large font filter");
foreach(var name in FontCatalog.Names(8))Check(FontCatalog.Build(name,"ČAS",1).Height<=8,"font fits "+name);
Check(FontCatalog.Build("Pixel 5x8","A",0).Height==8&&FontCatalog.Build("Pixel 6x8","A",0).Width==6,"8 pixel fonts");
var scene=new Scene{Text="ČAS €",Font="Pixel 5x8",Seconds=2};
var scene2=scene with{Text="NEXT",BackgroundOnly=true,Seconds=3};
foreach(var cfg in new[]{new Configuration{Kind="preset",Current=scene},new Configuration{Kind="playlist",Entries=[scene,scene2]},new Configuration{Kind="project",Current=scene,Entries=[scene2],Device=new DeviceProfile(1)}})
{
    var decoded=ConfigurationCodec.Decode(ConfigurationCodec.Encode(cfg));
    Check(decoded.Kind==cfg.Kind&&decoded.Current==cfg.Current&&decoded.Entries.SequenceEqual(cfg.Entries)&&decoded.Device==cfg.Device,"configuration round trip "+cfg.Kind);
}
foreach(var bad in new[]{"{}", "{\"version\":3,\"kind\":\"playlist\"}","{\"version\":1,\"kind\":\"preset\"}"})
{try{ConfigurationCodec.Decode(bad);throw new Exception("Invalid config accepted");}catch(InvalidDataException){Console.WriteLine("OK invalid config rejected");}}
try{ConfigurationCodec.ValidateScene(scene with{Seconds=0});throw new Exception("Invalid duration accepted");}catch(InvalidDataException){Console.WriteLine("OK invalid duration rejected");}
var player=new PlaylistPlayer(new Random(5));
player.Start([scene,scene2],RepeatMode.Once,0);
Check(player.Index==0&&!player.Tick(1),"playlist initial");
player.TogglePause(1);Check(!player.Tick(10)&&player.Elapsed(10)==1,"playlist pause");
player.TogglePause(10);Check(player.Tick(11)&&player.Index==1,"playlist resume and advance");
Check(player.Tick(14)&&!player.Active,"playlist once ends");
player.Start([scene,scene2],RepeatMode.Loop,0);player.Next(1);player.Next(2);Check(player.Index==0,"playlist loop");
player.Start([scene,scene2],RepeatMode.Shuffle,0);int first=player.Index;player.Next(1);Check(player.Index!=first,"shuffle no repeat within pass");
var cycleScene=scene with{DurationMode=DurationMode.Cycles,Cycles=3,Motion=Motion.Left,TextSpeed=10};
var cm=FontCatalog.Build(cycleScene.Font,cycleScene.Text,cycleScene.Spacing);
Check(Math.Abs(SceneTiming.Duration(cycleScene,MatrixProfile.Small,cm)-3*(56+cm.Width+1)/10d)<1e-9,"horizontal cycle count");
Check(Math.Abs(SceneTiming.Duration(cycleScene with{Motion=Motion.Up},large,cm)-3*(16+cm.Height+1)/10d)<1e-9,"vertical cycle count");
var bgCycle=cycleScene with{BackgroundOnly=true,Background=BackgroundEffect.Plasma,BackgroundSpeed=.5};
Check(SceneTiming.Duration(bgCycle,large)==60,"plasma full period");
Check(SceneTiming.Source(bgCycle with{BackgroundSpeed=0})==CycleSource.None,"static background not cyclic");
Check(SceneTiming.BackgroundPhase(bgCycle with{Background=BackgroundEffect.Fire},2.5)==.25,"random effect deterministic phase loop");
Check(SceneTiming.Period(cycleScene with{Motion=Motion.Static,Foreground=ColorEffect.Rainbow},large)==1/.15,"foreground rainbow period");
Check(SceneTransition.Blend([red],[blue],TransitionMode.Crossfade,.5)[0]==new Rgb(128,0,128),"crossfade midpoint");
Check(SceneTransition.Blend([red],[blue],TransitionMode.FadeBlack,.5)[0]==black,"black fade midpoint");
Check(SceneTransition.Blend([red],[blue],TransitionMode.FadeBlack,0)[0]==red&&SceneTransition.Blend([red],[blue],TransitionMode.FadeBlack,1)[0]==blue,"fade endpoints");
Check(SceneTransition.Scale([red],15)[0]==new Rgb(38,0,0),"master brightness before blending");
var nextScene=scene2 with{Transition=TransitionMode.Crossfade,TransitionSeconds=2};
player.Start([scene,nextScene],RepeatMode.Once,0);
Check(player.Tick(2)&&player.Index==1&&player.IsTransitioning(2)&&player.Elapsed(3)==0,"transition separate from scene");
player.TogglePause(3);Check(player.TransitionProgress(20)==.5&&!player.Tick(20),"pause during transition");
player.TogglePause(20);Check(!player.Tick(21)&&!player.IsTransitioning(21)&&player.Elapsed(21)==0,"resume transition");
Check(!player.Tick(23.9)&&player.Tick(24)&&!player.Active,"full content duration after transition");
player.Start([cycleScene,nextScene],RepeatMode.Loop,0,s=>s==cycleScene?SceneTiming.Duration(s,MatrixProfile.Small,cm):s.Seconds);
Check(!player.Tick(player.ContentDuration-.01)&&player.Tick(player.ContentDuration),"cycle player boundary");
var newConfig=new Configuration{Kind="preset",Current=cycleScene with{Transition=TransitionMode.FadeBlack,TransitionSeconds=2}};
Check(ConfigurationCodec.Decode(ConfigurationCodec.Encode(newConfig)).Current==newConfig.Current,"new configuration roundtrip");
var oldConfig=ConfigurationCodec.Decode("{\"version\":1,\"kind\":\"preset\",\"current\":{\"text\":\"OLD\",\"seconds\":12}}");
Check(oldConfig.Version==2&&oldConfig.Current!.Seconds==12&&oldConfig.Current.DurationMode==DurationMode.Time&&oldConfig.Current.Transition==TransitionMode.Direct,"legacy configuration migration");
player.Start([scene with{Transition=TransitionMode.FadeBlack,TransitionSeconds=1},nextScene],RepeatMode.Loop,0);
Check(player.TransitionDuration==0,"no transition on first entry");
player.Next(2);Check(player.TransitionDuration==2,"manual next transition");
player.Next(3);Check(player.Index==0&&player.TransitionDuration==1,"loop wrap transition");
player.Next(4);player.Previous(5);Check(player.Index==0&&player.TransitionDuration==1,"manual previous transition");
try{ConfigurationCodec.ValidateScene(bgCycle with{BackgroundSpeed=0});throw new Exception("Static cycle accepted");}catch(InvalidDataException){Console.WriteLine("OK static cycle rejected");}
try{ConfigurationCodec.ValidateScene(scene with{TransitionSeconds=11});throw new Exception("Invalid transition accepted");}catch(InvalidDataException){Console.WriteLine("OK invalid transition rejected");}
string tempRoot=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"tms-"+Guid.NewGuid().ToString("N"));
try{
    var store=new StorageFolders(System.IO.Path.Combine(tempRoot,"data"));store.EnsureWritable();
    Check(System.IO.Directory.GetDirectories(store.Root).Length==4,"typed data folders");
    string preset=System.IO.Path.Combine(store.ExportFolder(0),"ČAS.tms-preset");
    Check(store.IsExportPath(0,preset)&&!store.IsExportPath(1,preset),"typed export paths");
    Check(!store.IsExportPath(0,System.IO.Path.Combine(store.Root,"outside.tms-preset"))&&!store.IsExportPath(0,System.IO.Path.Combine(store.ExportFolder(0),"wrong.json")),"reject wrong export folder or extension");
    StorageFolders.WriteAtomic(preset,"ČAS");StorageFolders.WriteAtomic(preset,"ÄÖÜ");
    Check(System.IO.File.ReadAllText(preset)=="ÄÖÜ"&&System.IO.Directory.GetFiles(store.ExportFolder(0)).Length==1,"UTF8 atomic export");
    StorageFolders.WriteAtomic(store.WindowFile,"{}");Check(System.IO.File.Exists(store.WindowFile),"window settings folder");
    var dest=new StorageFolders(tempRoot);dest.EnsureWritable();dest.MigrateLegacy(store.Root);
    string copied=System.IO.Path.Combine(dest.ExportFolder(0),"ČAS.tms-preset");
    Check(System.IO.File.ReadAllText(copied)=="ÄÖÜ"&&System.IO.File.Exists(dest.WindowFile)&&System.IO.File.Exists(preset),"legacy data copied, originals preserved");
    StorageFolders.WriteAtomic(copied,"NEW");dest.MigrateLegacy(store.Root);
    Check(System.IO.File.ReadAllText(copied)=="NEW"&&System.IO.File.ReadAllText(preset)=="ÄÖÜ","migration never overwrites");
}finally{if(System.IO.Directory.Exists(tempRoot))System.IO.Directory.Delete(tempRoot,true);}
var deviceBlob=DevicePlaylist.Compile([scene],MatrixProfile.Small,"GRB",RepeatMode.Loop,s=>FontCatalog.Build(s.Font,s.Text,s.Spacing));
Check(deviceBlob.AsSpan(0,4).SequenceEqual("TMS2"u8)&&deviceBlob[8]==1&&deviceBlob[9]==1,"device package header");
Check(DevicePlaylist.Crc32("123456789"u8)==0xcbf43926,"device CRC32");
Check(System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(deviceBlob.AsSpan(12))==2000,"device duration");
var decoder=new InputDecoder(InputDefinition.Load("{\"format\":\"json-line\",\"jsonPath\":\"status.text\"}"),MatrixProfile.Small);
InputFrame? incoming=null;foreach(byte v in System.Text.Encoding.UTF8.GetBytes("{\"status\":{\"text\":\"ČAS\"}}\n"))decoder.Feed(v,x=>incoming=x);
Check(incoming?.Text=="ČAS","JSON serial input UTF8");
decoder=new InputDecoder(InputDefinition.Load("{\"format\":\"teensy-led\",\"colorOrder\":\"GRB\"}"),MatrixProfile.Small);
incoming=null;var replies=new List<byte>();foreach(byte v in new byte[]{(byte)'L',1,192,(byte)'F',0,0,0,1,0,255,0,(byte)'O'})decoder.Feed(v,x=>incoming=x,x=>replies.AddRange(x));
Check(incoming?.Pixels?[0]==red&&replies.SequenceEqual(new byte[]{65,65,65}),"legacy serial frame and ACK");
using var v2Mock=new Fake([2,0,65,2,0,65,65,65,65,65,65,65]);Check(new Protocol(v2Mock).Initialize()=="2.0","firmware 2.0 handshake");
decoder=new InputDecoder(InputDefinition.Load("{\"format\":\"rgb-frame\",\"syncHex\":\"AAAA55\"}"),MatrixProfile.Small);incoming=null;
foreach(byte v in new byte[]{170,170,170,85}.Concat(Enumerable.Repeat((byte)77,448*3)))decoder.Feed(v,x=>incoming=x);
Check(incoming?.Pixels?[0]==new Rgb(77,77,77),"overlapping raw frame sync");
decoder=new InputDecoder(InputDefinition.Load("{\"format\":\"teensy-led\"}"),MatrixProfile.Small);replies.Clear();incoming=null;
foreach(byte v in new byte[]{(byte)'R',0,0,255,255,(byte)'O'})decoder.Feed(v,x=>incoming=x,x=>replies.AddRange(x));
Check(incoming==null&&replies.SequenceEqual(new byte[]{78}),"oversize legacy packet discarded");
decoder.ResetPartial();decoder.Feed((byte)'O',x=>incoming=x,x=>replies.AddRange(x));Check(incoming?.Pixels?.Length==448,"legacy parser resynchronizes after timeout");
Console.WriteLine("OK_MATRIX_STUDIO_CORE_TESTS");
sealed class Fake(byte[] responses):ITransport
{
    readonly Queue<byte> queue=new(responses);
    public List<byte[]> Writes {get;}=[];
    public void Write(byte[] data)=>Writes.Add(data);
    public int ReadByte()=>queue.Dequeue();
    public void Dispose(){}
}
