using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace DragonCodexBoot {
 // One bag per user installation. The player holds Local\DragonCodexBoot
 // throughout a real launch. Probes, background checks and duplicate clicks
 // never write the bag. Only an opened video or an explicit skip counts.
 public sealed class PlaybackState {
  public string Plan {get;set;}
  public int Version {get;set;}
  public string[] Pool {get;set;}
  public string Last {get;set;}
  public string[] Remaining {get;set;}
 }
 public sealed class ShuffleDeck {
  private static readonly StringComparer Names=StringComparer.OrdinalIgnoreCase;
  private readonly Random random=new Random();
  private readonly Action<string> log;
  private readonly string file;
  private readonly List<string> pool=new List<string>();
  private readonly List<string> bag=new List<string>();
  private string last,plan;
  private bool committed;
  public string Current {get {return bag.Count==0 ? null : bag[0];}}
  public int Available {get {return pool.Count;}}
  public bool Committed {get {return committed;}}
  public static string[] ListClips(Config c,string root) {
   var names=new List<string>();
   string[] candidates=c.Playlist;
   if(candidates==null || candidates.Length==0) {
    if(!String.IsNullOrWhiteSpace(c.Video))candidates=new[]{c.Video};
    else {
     // No playlist means direct children of media only. Never scan drives or read a URL.
     if(root==null)return new string[0];
     string dir=Path.Combine(root,"media");
     try {
      if(!Directory.Exists(dir))return new string[0];
      candidates=Directory.GetFiles(dir,"*",SearchOption.TopDirectoryOnly)
       .Where(p=>String.Equals(Path.GetExtension(p),".mp4",StringComparison.OrdinalIgnoreCase))
       .Select(p=>"media/"+Path.GetFileName(p)).OrderBy(p=>p,Names).ToArray();
     } catch(IOException){return new string[0];}
       catch(UnauthorizedAccessException){return new string[0];}
    }
   }
   foreach(string name in candidates) {
    string key=(name??"").Trim().Replace('\\','/');
    if(!key.StartsWith("media/",StringComparison.OrdinalIgnoreCase) ||
       !key.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase) ||
       key.Length<=10 || key.Substring(6).IndexOfAny(Path.GetInvalidFileNameChars())>=0)
       throw new ArgumentException("播放列表只支持 media 目录内的 MP4 文件。");
    if(!names.Contains(key,Names))names.Add(key);
   }
   return names.ToArray();
  }
  public ShuffleDeck(string root,Config c,Action<string> trace) {
   log=trace??delegate(string text){};
   file=Path.Combine(root,"state","shuffle.json");
   foreach(var key in ListClips(c,root)){
    try{
     var f=new FileInfo(Path.Combine(root,key));
     if(f.Exists && f.Length>0 && (f.Attributes & FileAttributes.ReparsePoint)==0) {pool.Add(key);continue;}
    } catch(IOException){} catch(UnauthorizedAccessException){}
    log("media-unavailable "+key);
   }
   if(pool.Count==0)return;
   var p=Preferences.Read(root,c);
   if(p.Mode!="shuffle"){
    plan=p.Id;
    file=Path.Combine(root,"state",p.Mode+".json");
    var seq=p.Order.Where(x=>pool.Contains(x,Names)).ToList();
    int start=0;
    if(p.Mode=="single")start=Math.Max(0,seq.IndexOf(p.Single));
    else try{
     if(File.Exists(file)&&new FileInfo(file).Length<65536){
      var prev=new JavaScriptSerializer().Deserialize<PlaybackState>(File.ReadAllText(file));
      if(prev!=null && prev.Plan==plan)start=seq.IndexOf(prev.Last)+1;
     }
    }catch(Exception){log("order reset");}
    bag.AddRange(seq.Skip(start));bag.AddRange(seq.Take(start));return;
   }
   Restore();
   Refill();
  }
  private void Restore() {
   try {
    if(!File.Exists(file))return;
    var info=new FileInfo(file);
    if(info.Length>65536)return;
    var saved=new JavaScriptSerializer().Deserialize<PlaybackState>(File.ReadAllText(file));
    if(saved==null || saved.Version!=1)return;
    // Persisted names are only keys. Playback always uses a path from the configuration.
    last=pool.Find(x=>Names.Equals(x,saved.Last));
    if(last==null || saved.Pool==null || saved.Remaining==null ||
       !pool.SequenceEqual(saved.Pool,Names) || saved.Remaining.Length>=pool.Count)return;
    var pending=new List<string>();
    foreach(string key in saved.Remaining){
     var canonical=pool.Find(x=>Names.Equals(x,key));
     if(canonical==null||Names.Equals(canonical,last)||pending.Contains(canonical,Names))return;
     pending.Add(canonical);
    }
    bag.AddRange(pending);
   } catch(Exception e){log("shuffle-read-reset "+e.GetType().Name);}
  }
  private void Swap(int i,int j) {
   string tmp=bag[i];bag[i]=bag[j];bag[j]=tmp;
  }
  private void Refill(){
   if(bag.Count>0 || pool.Count==0)return;
   bag.AddRange(pool);
   for(int i=bag.Count-1;i>0;i--)Swap(i,random.Next(i+1));
   if(bag.Count>1 && Names.Equals(bag[0],last))Swap(0,random.Next(1,bag.Count));
  }
  public void Reject(){
   if(committed||Current==null)return;
   pool.Remove(Current);
   bag.RemoveAt(0);
   Refill();
  }
  public void MarkPlayed(){
   if(committed || Current==null)return;
   committed=true;
   var state=new PlaybackState{Plan=plan,Version=1,Pool=pool.ToArray(),Last=Current,Remaining=bag.Skip(1).ToArray()};
   // Keep the temp name no longer than shuffle.json, even in deeply nested installs.
   string temp=Path.Combine(Path.GetDirectoryName(file),Path.ChangeExtension(Path.GetRandomFileName(),".tmp"));
   bool created=false;
   try{
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    var data=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(state));
    using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     created=true;
     stream.Write(data,0,data.Length);stream.Flush(true);
    }
    if(File.Exists(file))File.Replace(temp,file,null);
    else File.Move(temp,file);
    log("shuffle-played "+Current+" remaining="+state.Remaining.Length);
   } catch(Exception e){
    log("shuffle-save-failed "+e.GetType().Name);
    try{if(created && File.Exists(temp))File.Delete(temp);}catch{}
   }
  }
 }
}
