using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Threading;
using DragonCodexBoot;

public static class ShuffleTests {
 const string A="media/startup.mp4",B="media/xinyuehu.mp4",C="media/dania.mp4";
 static int assertions=0;
 static void Assert(bool test,string reason){
   if(!test)throw new Exception("Check failed: "+reason);
   assertions++;
 }
 static void WriteState(string root,string last,string[] rest){
   Directory.CreateDirectory(Path.Combine(root,"state"));
   File.WriteAllText(Path.Combine(root,"state","shuffle.json"),new JavaScriptSerializer().Serialize(
     new PlaybackState{Version=1,Pool=new[]{A,B},Last=last,Remaining=rest}));
 }
 static string Text(string path){return File.Exists(path)?File.ReadAllText(path):"";}
 static string Make(string root,string name){
    var dir=Path.Combine(root,name);Directory.CreateDirectory(Path.Combine(dir,"media"));return dir;
 }
 static void CheckList(string root,Config cfg){
    var baseDir=Make(root,"deck");
    string file=Path.Combine(baseDir,"state","shuffle.json");
    Assert(cfg.Playlist.Length==0,"automatic media discovery");
    Assert(!cfg.UsePrism,"clean install uses the stock app");
    Assert(Entry.ClockScale(cfg,14)==1 && Entry.ClockScale(cfg,7)==2 && Entry.ClockScale(cfg,28)==.5,"duration scaling");
    Assert(Entry.ClockScale(cfg,0)==1 && Entry.ClockScale(cfg,double.NaN)==1,"unknown duration");
    Directory.CreateDirectory(Path.Combine(baseDir,"media","nested"));
    File.WriteAllText(Path.Combine(baseDir,"media","nested","unused.mp4"),"ignored");
    File.WriteAllText(Path.Combine(baseDir,"media","unused.mp4.bak"),"ignored");
    File.WriteAllText(Path.Combine(baseDir,"unrelated.mp4"),"ignored");
    var ledger=new List<string>();
    Func<ShuffleDeck> read=delegate{return new ShuffleDeck(baseDir,cfg,ledger.Add);};
    var empty=read();Assert(empty.Current==null&&empty.Available==0,"no files");
    empty.MarkPlayed();Assert(!File.Exists(file),"no clip never writes state");
    File.WriteAllText(Path.Combine(baseDir,A),"A");
    Assert(read().Current==A,"one clip");
    File.WriteAllText(Path.Combine(baseDir,B),"");
    Assert(read().Current==A,"empty other");
    File.WriteAllText(Path.Combine(baseDir,B),"B");
    Assert(ShuffleDeck.ListClips(cfg,baseDir).SequenceEqual(new[]{A,B}),"only the expected two clips");
    var added=Path.Combine(baseDir,"media","第三部.MP4");
    File.WriteAllText(added,"C");
    Assert(read().Available==3,"Unicode and mixed-case discovery");
    File.Delete(added);
    Assert(read().Available==2,"rescan after removal");
    WriteState(baseDir,A,new string[0]);
    var history=new List<string>();
    for(int i=0;i<100;i++){
      string expected=i%2==0?B:A,prior=Text(file);
      var next=read();
      Assert(next.Current==expected&&next.Available==2,"new process order #"+i);
      Assert(read().Current==expected&&prior==Text(file),"read did not consume");
      history.Add(next.Current);
      next.MarkPlayed();string snap=Text(file);
      next.MarkPlayed();next.Reject();
      Assert(next.Committed&&snap==Text(file),"exactly once");
      var s=new JavaScriptSerializer().Deserialize<PlaybackState>(snap);
      Assert(s.Last==expected&&s.Remaining.Length==1-i%2,"remaining "+i);
    }
    Assert(history.Count(x=>x==A)==50&&history.Count(x=>x==B)==50,"pair counts");
    Assert(!Directory.EnumerateFiles(Path.GetDirectoryName(file),"*.tmp").Any(),"atomic storage");
    Console.WriteLine("100 launches: 50/50, zero adjacent repeats, reads and duplicate callbacks do not consume");
    WriteState(baseDir,A,new[]{B});
    var broken=read();broken.Reject();
    Assert(broken.Current==A,"decode fallback");
    broken.Reject();Assert(broken.Current==null&&!broken.Committed,"both unsupported");
    WriteState(baseDir,B,new[]{A});
    File.WriteAllText(Path.Combine(baseDir,A),"");
    var missing=read();Assert(missing.Current==B,"missing pending item");
    missing.MarkPlayed();
    File.WriteAllText(Path.Combine(baseDir,A),"A");
    Assert(read().Current==A,"repair reintegrates item");
    foreach(string state in new[]{"{bad", "null", "{}",new string('x',69000),
          "{\"Version\":1,\"Pool\":[\"media/startup.mp4\",\"media/xinyuehu.mp4\"],\"Last\":\"media/startup.mp4\",\"Remaining\":[\"../not-an-input.mp4\"]}"}){
       File.WriteAllText(file,state);
       var c=read();Assert(new[]{A,B}.Contains(c.Current),"damaged data");
       c.MarkPlayed();Assert(c.Current!=read().Current,"self-repair");
    }
    if(root.Length<218){
      var deep=Make(root,new string('d',220-root.Length));
      File.WriteAllText(Path.Combine(deep,A),"A");
      File.WriteAllText(Path.Combine(deep,B),"B");
      WriteState(deep,A,new string[0]);
      var deepDeck=new ShuffleDeck(deep,cfg,ledger.Add);
      Assert(deepDeck.Current==B,"long path restore");
      deepDeck.MarkPlayed();
      Assert(new ShuffleDeck(deep,cfg,ledger.Add).Current==A,"long path atomic save");
    }
    var denied=Make(root,"no-state-dir");
    File.WriteAllText(Path.Combine(denied,A),"ok");File.WriteAllText(Path.Combine(denied,"state"),"file in place of state dir");
    var noWrite=new ShuffleDeck(denied,cfg,ledger.Add);noWrite.MarkPlayed();
    Assert(noWrite.Current==A&&ledger.Any(x=>x.Contains("shuffle-save-failed")),"read-only storage fallback");
    var priorList=cfg.Playlist;
    try{
      cfg.Playlist=null;cfg.Video=A;Assert(read().Current==A,"previous config");cfg.Video=null;
      cfg.Playlist=new[]{A,"media/STARTUP.mp4",B};Assert(read().Available==2,"case-insensitive dedup");
      foreach(var bad in new[]{"media/../bad.mp4","media/c:out.mp4","file://evil","media/test.exe","other/test.mp4"}){
       cfg.Playlist=new[]{bad};bool err=false;
       try{read();}catch(ArgumentException){err=true;}
       Assert(err,"bad path "+bad);
      }
      cfg.Playlist=new[]{A,B,"media/third.mp4","media/fourth.mp4"};
      string prev=null;
      foreach(var item in cfg.Playlist)File.WriteAllText(Path.Combine(baseDir,item),item);
      for(int i=0;i<20;i++){
        var round=new HashSet<string>();
        for(int j=0;j<4;j++){
          var d=read();Assert(d.Current!=prev&&round.Add(d.Current),"distinct shuffled cycle");
          prev=d.Current;d.MarkPlayed();
        }
      }
    }finally{cfg.Playlist=priorList;}
    Console.WriteLine("Missing/invalid clips, repaired or non-writable state, single clip and larger bags OK");
 }
 static void CheckBundled(string source,string root,Config cfg){
    var clips=ShuffleDeck.ListClips(cfg,source);
    Assert(clips.Length==4 && new HashSet<string>(clips).SetEquals(new[]{A,B,C,"media/anna.mp4"}),"four bundled movies");
    string sample=Make(root,"three");
    foreach(var clip in clips)File.WriteAllText(Path.Combine(sample,clip),"fixture");
    // An existing installation can have an unfinished two-clip round.
    WriteState(sample,A,new[]{B});
    string last=A;
    for(int round=0;round<100;round++){
      var seen=new HashSet<string>();
      for(int i=0;i<4;i++){
        var deck=new ShuffleDeck(sample,cfg,null);
        Assert(deck.Available==4 && clips.Contains(deck.Current),"all four recognized");
        Assert(last!=deck.Current && seen.Add(deck.Current),"no repeat in or across rounds");
        last=deck.Current;
        deck.MarkPlayed();
      }
      Assert(seen.SetEquals(clips),"each movie once in round "+round);
    }
    var prefs=Preferences.Read(sample,cfg);
    prefs.Mode="order";prefs.Order=clips.Reverse().ToArray();prefs.Save(sample,cfg);
    foreach(string key in prefs.Order.Concat(prefs.Order)){
      var d=new ShuffleDeck(sample,cfg,null);
      Assert(d.Current==key,"ordered playback");d.MarkPlayed();
    }
    prefs.Mode="single";prefs.Single="media/anna.mp4";prefs.Save(sample,cfg);
    for(int n=0;n<5;n++){
      var d=new ShuffleDeck(sample,cfg,null);
      Assert(d.Current==prefs.Single,"single playback");d.MarkPlayed();
    }
    Console.WriteLine("Custom order, single playback, four bundled movies, upgrade and 100 shuffle rounds OK");
 }
 static void WaitUntil(Func<bool> predicate,int timeoutMs,string label){
    if(predicate())return;
    var frame=new DispatcherFrame();var watch=Stopwatch.StartNew();bool success=false;
    var ticker=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(32)};
    ticker.Tick+=delegate{
      success=predicate();if(success||watch.ElapsedMilliseconds>timeoutMs)frame.Continue=false;
    };
    ticker.Start();Dispatcher.PushFrame(frame);ticker.Stop();Assert(success,label);
 }
 static T Get<T>(object obj,string field){return (T)obj.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);}
 static void Trigger(Window owner,Button button,HwndSource hidden,bool key){
   if(key){
     var args=new KeyEventArgs(Keyboard.PrimaryDevice,hidden,Environment.TickCount,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent};
     owner.RaiseEvent(args);Assert(args.Handled,"Escape handled");
   }else button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
 }
 static void Layout(Grid grid,Button button,int width,int height){
   grid.Measure(new Size(width,height));grid.Arrange(new Rect(0,0,width,height));grid.UpdateLayout();button.ApplyTemplate();
   var tl=button.TranslatePoint(new Point(),grid);var br=button.TranslatePoint(new Point(button.ActualWidth,button.ActualHeight),grid);
   var hit=grid.InputHitTest(new Point((tl.X+br.X)*.5,(tl.Y+br.Y)*.5)) as DependencyObject;
   while(hit!=null&&hit!=button)hit=VisualTreeHelper.GetParent(hit);
   Assert(hit==button,"active skip area "+width);
   double fit=Math.Min(width/1920d,height/1080d);
   Assert(Math.Abs(br.X-((width+1920*fit)/2-14*fit))<2 && br.Y<=(height-1080*fit)/2+61*fit,"button clearance "+width);
 }
 static void Boot(string sample,Config cfg,string expected,bool key,bool early,bool failover){
    var w=new BootWindow(cfg,sample);
    int shown=0,closed=0;w.Loaded+=delegate{shown++;};w.Closed+=delegate{closed++;};
    var grid=(Grid)w.Content;w.Content=null;
    var layer=grid.Children.OfType<Viewbox>().Single();
    var button=((Grid)layer.Child).Children.OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="跳过");
    var media=grid.Children.OfType<MediaElement>().Single();
    media.IsMuted=true;media.Volume=0; // Never open a visible window or play system audio.
    Assert(AutomationProperties.GetName(button)=="跳过","installed skip control");
    var param=new HwndSourceParameters("Shuffle test",1920,1080);
    param.WindowStyle=unchecked((int)0x80000000);param.PositionX=-32000;param.PositionY=-32000;
    using(var hidden=new HwndSource(param)){
      hidden.RootVisual=grid;
      if(!early&&!failover){
       foreach(var size in new[]{new[]{1366,768},new[]{1920,1200},new[]{1280,720},new[]{1536,864},new[]{2560,1440},new[]{3440,1440},new[]{1920,1080}})
          Layout(grid,button,size[0],size[1]);
      }
      // Exercise the actual playback code only. Do not invoke BootWindow.Loaded
      // (which would start Prism) or the user-facing launcher in this test.
      Get<Stopwatch>(w,"wall").Start();
      typeof(BootWindow).GetMethod("StartAnimation",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,null);
      if(!early){
        WaitUntil(()=>closed>0 || (Get<bool>(w,"opened")&&media.Position.TotalSeconds>.12),17000,"movie started");
        Assert(closed==0 && media.NaturalVideoWidth==1920 && media.NaturalVideoHeight==1080 && media.HasAudio &&
           media.NaturalDuration.HasTimeSpan && Math.Abs(media.NaturalDuration.TimeSpan.TotalSeconds-14)<.08,"WPF clip dimensions and sound");
        Assert(media.Source.LocalPath==Path.GetFullPath(Path.Combine(sample,expected)),"source "+media.Source.LocalPath);
        media.Position=TimeSpan.FromSeconds(11.38);
        WaitUntil(()=>Get<bool>(w,"holding")&&Math.Abs(media.Position.TotalSeconds-11.3)<.10,5000,"standby at 11.3");
      }
      var deck=Get<ShuffleDeck>(w,"deck");
      Assert(deck.Current==expected,"selected "+deck.Current);
      Trigger(w,button,hidden,key);
      Assert(closed==1&&shown==0,"single invisible close");
      Assert(deck.Committed,"committed after skip");
      var state=Text(Path.Combine(sample,"state","shuffle.json"));
      Trigger(w,button,hidden,!key);Assert(closed==1&&state==Text(Path.Combine(sample,"state","shuffle.json")),"no extra consumption");
      hidden.RootVisual=null;
      try{media.Close();}catch{}
    }
    Console.WriteLine("Offscreen "+expected+" "+(early?"immediate skip":"WPF 1920x1080, A/V, 14s, hold at 11.3s")+", "+(key?"Esc":"button")+(failover?", decode fallback":"")+" OK");
 }
 [STAThread] public static int Main(string[] args){
   try{
    string source=Path.GetFullPath(args[0]),test=Path.GetFullPath(args[1]);
    var cfg=Entry.ReadConfig(source);
    var root=Path.Combine(test,"run-"+Path.GetRandomFileName());
    Console.WriteLine("Fixture: "+root);
    CheckList(root,cfg);
    CheckBundled(source,root,cfg);
    if(args.Length<3 || args[2]!="--media"){
      Console.WriteLine("Assertions: "+assertions+". Media integration tests skipped.");
      return 0;
    }
    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
    cfg.ProcessNames=new[]{"NoRealApp_StarTorchShuffle_783643"};cfg.Volume=0;
    var sample=Make(root,"isolated");
    foreach(var name in new[]{A,B})File.Copy(Path.Combine(source,name),Path.Combine(sample,name));
    WriteState(sample,A,new string[0]);
    Boot(sample,cfg,B,false,false,false);
    Boot(sample,cfg,A,true,false,false);
    Boot(sample,cfg,B,true,true,false);
    Boot(sample,cfg,A,false,true,false);
    File.WriteAllText(Path.Combine(sample,B),"test unsupported movie");
    Boot(sample,cfg,A,true,false,true);
    var log=Text(Path.Combine(sample,"logs","launcher.log"));
    Assert(log.Contains("media-failed:")&&!log.Contains("prism-helper")&&!log.Contains("app-launch-requested"),"isolated fallback");
    var single=Make(root,"dania");
    File.Copy(Path.Combine(source,C),Path.Combine(single,C));
    Boot(single,cfg,C,false,false,false);
    var anna=Make(root,"anna");
    File.Copy(Path.Combine(source,"media/anna.mp4"),Path.Combine(anna,"media/anna.mp4"));
    Boot(anna,cfg,"media/anna.mp4",true,false,false);
    app.Shutdown();
    Console.WriteLine("Assertions: "+assertions+". No real windows, live state or settings touched.");
    return 0;
   }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
