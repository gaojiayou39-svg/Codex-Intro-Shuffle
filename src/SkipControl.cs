using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace StarTorch {
 public static class SkipControl {
  private static SolidColorBrush Brush(byte a, byte r, byte g, byte b) {
   var s=new SolidColorBrush(Color.FromArgb(a,r,g,b));s.Freeze();return s;
  }
  public static Button Attach(Window host,Grid root,Action finish) {
   // Keep the visible button 80 x 32 on the 1920 x 1080 film, regardless of desktop scaling.
   var reference=new Grid{Width=1920, Height=1080, ClipToBounds=true};
   var layer=new Viewbox{Stretch=Stretch.Uniform, StretchDirection=StretchDirection.Both, Child=reference};
   Panel.SetZIndex(layer,20);root.Children.Add(layer);
   var button=new Button{
    Width=96,Height=48,Margin=new Thickness(0,12,14,0),
    HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,
    FocusVisualStyle=null,Focusable=true,IsTabStop=true,Cursor=Cursors.Hand,
    ToolTip="跳过动画  (Esc)",OverridesDefaultStyle=true,SnapsToDevicePixels=true
   };
   AutomationProperties.SetName(button,"跳过");
   AutomationProperties.SetHelpText(button,"结束启动动画");
   AutomationProperties.SetAcceleratorKey(button,"Esc");
   ToolTipService.SetInitialShowDelay(button,600);
   // The wider transparent hit target leaves the image clear while keeping touch input easy.
   var target=new FrameworkElementFactory(typeof(Border));
   target.SetValue(Border.BackgroundProperty,Brushes.Transparent);
   var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
   presenter.SetValue(ContentPresenter.ContentSourceProperty,"Content");
   presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
   presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   target.AppendChild(presenter);
   button.Template=new ControlTemplate(typeof(Button)){VisualTree=target};
   var body=new Border{Width=80, Height=32, CornerRadius=new CornerRadius(16), BorderThickness=new Thickness(1),
    BorderBrush=Brush(117,255,241,231), Background=Brush(168,23,15,41)};
   var line=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   var label=new TextBlock{Text="跳过", FontSize=15,FontWeight=FontWeights.Medium, Foreground=Brush(255,255,249,246),
      VerticalAlignment=VerticalAlignment.Center,FontFamily=new FontFamily("Microsoft YaHei UI"),
      Margin=new Thickness(0,-1,0,0)};
   var symbol=new System.Windows.Shapes.Path{
     Data=Geometry.Parse("M 1,1 L 6,6 L 1,11 M 7,1 L 12,6 L 7,11"),
     Stroke=Brush(255,255,222,191), StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round,
     StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
     Width=14,Height=12,Margin=new Thickness(7,0,0,0),VerticalAlignment=VerticalAlignment.Center};
   line.Children.Add(label);line.Children.Add(symbol);body.Child=line;button.Content=body;
   reference.Children.Add(button);
   var settings=new Button{Template=button.Template,Width=110,Height=48,Margin=new Thickness(0,12,108,0),
    HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Cursor=Cursors.Hand,
    ToolTip="播放设置  (F2)    按住 Shift 双击快捷方式也可打开"};
   var pill=new Border{Width=99,Height=32,CornerRadius=body.CornerRadius,BorderThickness=body.BorderThickness,
    Background=body.Background,BorderBrush=body.BorderBrush,Child=new TextBlock{Text="播放设置",FontFamily=label.FontFamily,
     FontSize=15,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
   settings.Content=pill;
   AutomationProperties.SetName(settings,"播放设置");
   settings.MouseEnter+=delegate{pill.Background=Brush(237,52,32,65);};
   settings.MouseLeave+=delegate{pill.Background=Brush(168,23,15,41);};
   reference.Children.Add(settings);
   Action open=delegate{
    try{System.Diagnostics.Process.Start(System.Reflection.Assembly.GetExecutingAssembly().Location,"--settings");}
    catch(Exception e){MessageBox.Show(host,e.Message,"播放设置");}
   };
   settings.Click+=delegate{open();};
   host.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.F2){e.Handled=true;if(!e.IsRepeat)open();}};
   var slide=new TranslateTransform();symbol.RenderTransform=slide;
   Action refresh=delegate {
    bool accent=button.IsMouseOver||button.IsKeyboardFocusWithin;
    body.Background=accent?Brush(237,52,32,65):Brush(168,23,15,41);
    body.BorderBrush=accent?Brush(238,255,219,185):Brush(117,255,241,231);
    label.Foreground=accent?Brushes.White:Brush(255,255,249,246);
    var motion=new DoubleAnimation(accent?2.3:0,TimeSpan.FromMilliseconds(115));
    motion.EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut};
    slide.BeginAnimation(TranslateTransform.XProperty,motion);
   };
   button.MouseEnter+=delegate{refresh();};button.MouseLeave+=delegate{refresh();};
   button.GotKeyboardFocus+=delegate{refresh();};button.LostKeyboardFocus+=delegate{refresh();};
   button.PreviewMouseLeftButtonDown+=delegate{body.Opacity=.78;};
   button.PreviewMouseLeftButtonUp+=delegate{body.Opacity=1;};
   button.LostMouseCapture+=delegate{body.Opacity=1;};
   bool sent=false;
   Action request=delegate{if(sent)return;sent=true;finish();};
   button.Click+=delegate{request();};
   host.PreviewKeyDown+=delegate(object sender,KeyEventArgs args){
     if(args.Key==Key.Escape){args.Handled=true;request();}
   };
   return button;
  }
 }
}
