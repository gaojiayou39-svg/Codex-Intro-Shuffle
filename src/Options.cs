using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DragonCodexBoot {
 public class Preferences {
  public string Mode{get;set;}
  public string[] Order{get;set;}
  public string Single{get;set;}
  public string Id{get;set;}
  public static Preferences Read(string root, Config c){
   var names=ShuffleDeck.ListClips(c,root);
   var f=Path.Combine(root,"state","playback.json");
   Preferences p=null;
   try{if(File.Exists(f)&&new FileInfo(f).Length<65536)p=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(f));}catch(Exception){}
   if(p==null)p=new Preferences();
   if(p.Mode!="order"&&p.Mode!="single")p.Mode="shuffle";
   p.Order=(p.Order??new string[0]).Where(x=>names.Contains(x)).Concat(names).Distinct().ToArray();
   if(!names.Contains(p.Single))p.Single=names.FirstOrDefault();
   return p;
  }
  public void Save(string root, Config c){
   var old=Read(root,c);
   if(old.Mode!=Mode||!old.Order.SequenceEqual(Order)||String.IsNullOrEmpty(Id))Id=Guid.NewGuid().ToString("N");
   string f=Path.Combine(root,"state","playback.json");
   Directory.CreateDirectory(Path.GetDirectoryName(f));
   string tmp=Path.Combine(Path.GetDirectoryName(f),Path.GetRandomFileName());bool created=false;
   try{
    using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     created=true;
     var data=System.Text.Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this));
     stream.Write(data,0,data.Length);stream.Flush(true);
    }
    if(File.Exists(f))File.Replace(tmp,f,null);else File.Move(tmp,f);
   }finally{if(created && File.Exists(tmp))File.Delete(tmp);}
  }
 }
 public class OptionsWindow:Window {
  static string LabelFor(string key){
   switch(Path.GetFileNameWithoutExtension(key)){
    case "startup":return "爱弥斯";case "xinyuehu":return "心月狐";case "dania":return "达妮娅";case "anna":return "安娜";
    default:return Path.GetFileNameWithoutExtension(key);
   }
  }
  static SolidColorBrush Ink(string color){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));}
  static Button Btn(string t){return new Button{Content=t,Width=88,Height=34,Margin=new Thickness(6,4,0,4),Background=Brushes.White,BorderBrush=Ink("#D2CBDE"),Cursor=System.Windows.Input.Cursors.Hand};}
  public OptionsWindow(string root,Config c){
   var p=Preferences.Read(root,c);
   Title="播放设置 · Codex Intro Shuffle";Width=468;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;
   WindowStartupLocation=WindowStartupLocation.CenterScreen;Topmost=true;FontFamily=new FontFamily("Microsoft YaHei UI");
   Background=Ink("#F8F7FC");Foreground=Ink("#29223B");FontSize=14;
   var panel=new StackPanel{Margin=new Thickness(26,22,26,20)};Content=panel;
   panel.Children.Add(new TextBlock{Text="启动动画",FontSize=23,FontWeight=FontWeights.Bold});
   panel.Children.Add(new TextBlock{Text="每次启动播放一部，保存后下次启动生效。",Foreground=Ink("#665D79"),Margin=new Thickness(0,6,0,18)});
   var modes=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};
   var radios=new[]{"洗牌播放","自定顺序","单部循环"}.Select(t=>new RadioButton{Content=t,GroupName="mode",Padding=new Thickness(4,0,0,0)}).ToArray();
   foreach(var r in radios)modes.Children.Add(r);
   panel.Children.Add(modes);
   var hint=new TextBlock{Margin=new Thickness(0,16,0,10),Foreground=Ink("#65449B")};panel.Children.Add(hint);
   var box=new DockPanel();panel.Children.Add(box);
   var side=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
   var up=Btn("上移");var down=Btn("下移");side.Children.Add(up);side.Children.Add(down);
   DockPanel.SetDock(side,Dock.Right);box.Children.Add(side);
   var list=new ListBox{BorderBrush=Ink("#DED8EB"),Padding=new Thickness(5),Height=166,HorizontalContentAlignment=HorizontalAlignment.Stretch};
   box.Children.Add(list);
   var seq=p.Order.ToList();
   Action<int> show=i=>{
    list.Items.Clear();
    for(int j=0;j<seq.Count;j++)list.Items.Add(new ListBoxItem{Content=(radios[1].IsChecked==true?(j+1).ToString("00")+"      ":"")+LabelFor(seq[j]),Padding=new Thickness(12,7,0,7)});
    list.SelectedIndex=i;if(i>=0)list.ScrollIntoView(list.SelectedItem);
   };
   list.SelectionChanged+=delegate{up.IsEnabled=list.SelectedIndex>0;down.IsEnabled=list.SelectedIndex>=0&&list.SelectedIndex<seq.Count-1;
    if(radios[2].IsChecked==true&&list.SelectedIndex>=0)p.Single=seq[list.SelectedIndex];};
   Action<int> move=d=>{int i=list.SelectedIndex;var x=seq[i];seq.RemoveAt(i);seq.Insert(i+d,x);show(i+d);};
   up.Click+=delegate{move(-1);};down.Click+=delegate{move(1);};
   foreach(var r in radios)r.Checked+=delegate{
    bool order=radios[1].IsChecked==true,single=radios[2].IsChecked==true;
    side.Visibility=order?Visibility.Visible:Visibility.Collapsed;
    hint.Text=order?"选中后上移或下移。调整后从第一部开始循环。":single?"选中一部，以后每次启动都播放它。":"每轮随机播放全部动画各一次，换轮时避免连播同一部。";
    list.IsEnabled=order||single;show(single?seq.IndexOf(p.Single):order && seq.Count>0?0:-1);
   };
   radios[p.Mode=="order"?1:p.Mode=="single"?2:0].IsChecked=true;
   var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,15,0,0)};
   panel.Children.Add(row);var cancel=Btn("取消");cancel.IsCancel=true;row.Children.Add(cancel);
   var save=Btn("保存");save.IsDefault=true;save.Background=Ink("#604397");save.Foreground=Brushes.White;row.Children.Add(save);
   save.Click+=delegate{
    p.Mode=radios[1].IsChecked==true?"order":radios[2].IsChecked==true?"single":"shuffle";p.Order=seq.ToArray();
    try{p.Save(root,c);Close();}catch(Exception e){MessageBox.Show(this,e.Message,"无法保存");}
   };
  }
 }
}
