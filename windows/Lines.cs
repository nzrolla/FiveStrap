using System;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Net;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Windows.Media.Control;
using Shape=System.Windows.Shapes.Path;

public partial class Five {
 static DispatcherTimer clock;
 static bool expanded,allowed;
 static string trackKey="",song,performer,album,requested;
 static double length,anchor,speed;
 static Stopwatch running=new Stopwatch();
 static int revision,lastLine=-2;
 class Cue {public double At;public string Text;}
 static List<Cue> cues=new List<Cue>();
 static DoubleAnimation Move(double from,double to,int ms){
 return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
 }
 static void Reveal(FrameworkElement e,double distance){
 if(!SystemParameters.ClientAreaAnimation)return;
 var t=new TranslateTransform();e.RenderTransform=t;
 t.BeginAnimation(TranslateTransform.YProperty,Move(distance,0,220));
 e.BeginAnimation(UIElement.OpacityProperty,Move(.24,1,180));
 }
 static void Pulse(FrameworkElement e){
 if(!SystemParameters.ClientAreaAnimation)return;
 var t=new ScaleTransform();e.RenderTransformOrigin=new Point(.5,.5);e.RenderTransform=t;
 t.BeginAnimation(ScaleTransform.ScaleXProperty,Move(.82,1,170));t.BeginAnimation(ScaleTransform.ScaleYProperty,Move(.82,1,170));
 }
 static int activePage=-1;
 static void SwitchPage(Panel pane,int index,int selected){
 bool enter=index==selected;
 if(!win.IsVisible||activePage<0||activePage==selected||!SystemParameters.ClientAreaAnimation){
 pane.Visibility=enter?Visibility.Visible:Visibility.Collapsed;return;
 }
 pane.IsHitTestVisible=enter;Panel.SetZIndex(pane,enter?2:1);
 pane.BeginAnimation(UIElement.OpacityProperty,null);
 if(!enter&&index!=activePage){pane.Visibility=Visibility.Collapsed;return;}
 int dir=selected>activePage?1:-1;
 var move=new TranslateTransform();var zoom=new ScaleTransform();
 var transforms=new TransformGroup();transforms.Children.Add(zoom);transforms.Children.Add(move);
 pane.RenderTransformOrigin=new Point(.5,.5);pane.RenderTransform=transforms;
 zoom.BeginAnimation(ScaleTransform.ScaleXProperty,Move(enter?.975:1,enter?1:.985,enter?340:120));
 zoom.BeginAnimation(ScaleTransform.ScaleYProperty,Move(enter?.975:1,enter?1:.985,enter?340:120));
 pane.Visibility=Visibility.Visible;
 var fade=Move(enter?0:1,enter?1:0,enter?240:105);
 if(!enter)fade.Completed+=delegate{if(pane.RenderTransform==transforms&&activePage!=index)pane.Visibility=Visibility.Collapsed;};
 move.BeginAnimation(TranslateTransform.XProperty,Move(enter?dir*46:0,enter?0:-dir*19,enter?310:120));
 pane.BeginAnimation(UIElement.OpacityProperty,fade);
 }
 static void RollLine(string old){
 var outgoing=O<TextBlock>("Outgoing");outgoing.Text=old;
 var tr=new TranslateTransform();outgoing.RenderTransform=tr;
 tr.BeginAnimation(TranslateTransform.YProperty,Move(0,-21,245));
 outgoing.BeginAnimation(UIElement.OpacityProperty,Move(.95,0,170));
 var main=O<TextBlock>("Current");var group=new TransformGroup();
 var size=new ScaleTransform();var slide=new TranslateTransform();
 group.Children.Add(size);group.Children.Add(slide);main.RenderTransform=group;
 main.RenderTransformOrigin=new Point(0,.5);
 slide.BeginAnimation(TranslateTransform.YProperty,Move(19,0,350));
 size.BeginAnimation(ScaleTransform.ScaleXProperty,Move(.87,1,350));size.BeginAnimation(ScaleTransform.ScaleYProperty,Move(.87,1,350));
 main.BeginAnimation(UIElement.OpacityProperty,Move(.48,1,290));
 var color=new SolidColorBrush(Color.FromRgb(255,247,239));main.Foreground=color;
 color.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(Color.FromRgb(255,154,108),color.Color,TimeSpan.FromMilliseconds(570)));
 Reveal(O<TextBlock>("Following"),14);
 }
 static bool waveActive;
 static Border[] bars=new Border[70];
 static Brush played,waiting;
 static System.Windows.Shapes.Ellipse dot;
 static void BuildWaves(){
 var canvas=O<Canvas>("Waves");played=Ink("#FF8B39");waiting=Ink("#88533B");
 for(int i=0;i<bars.Length;i++){
 var b=bars[i]=new Border{Background=waiting,Width=2.6,Height=20,CornerRadius=new CornerRadius(1.3),RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,.2)};
 Canvas.SetLeft(b,i*4+.7);Canvas.SetTop(b,2);canvas.Children.Add(b);
 }
 dot=new System.Windows.Shapes.Ellipse{Width=7,Height=7,Fill=Ink("#FFF2DF"),Stroke=Ink("#FF7A1E"),StrokeThickness=1};
 Canvas.SetTop(dot,8.5);canvas.Children.Add(dot);DrawWaves(0);
 }
 static void DrawWaves(double ratio){
 double phase=waveActive&&SystemParameters.ClientAreaAnimation?running.Elapsed.TotalSeconds+anchor:0;
 for(int i=0;i<bars.Length;i++){
 var b=bars[i];b.Background=(i+.5)/bars.Length<ratio?played:waiting;
 double shape=.16+.84*Math.Pow(Math.Sin(.185*i+.25)*Math.Cos(.059*i-.6),2);
 double h=.1+shape*(.39+.43*Math.Abs(Math.Sin(phase*3.4+i*.77)));
 var t=(ScaleTransform)b.RenderTransform;
 double before=t.ScaleY;t.ScaleY=h;
 if(waveActive&&bar.IsVisible&&SystemParameters.ClientAreaAnimation)t.BeginAnimation(ScaleTransform.ScaleYProperty,Move(before,h,150));
 }
 Canvas.SetLeft(dot,Math.Max(0,Math.Min(273,ratio*280-3.5)));
 }
 static void SetupLines(){
 clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(125)};
 clock.Tick+=delegate{PaintTime();};
 O<Button>("AllowLookup").Click+=delegate{allowed=true;ChooseView();Lookup();};
 }
 static void ChooseView(){
 O<Grid>("Consent").Visibility=allowed?Visibility.Collapsed:Visibility.Visible;
 O<StackPanel>("Lines").Visibility=allowed?Visibility.Visible:Visibility.Collapsed;
 O<Button>("Lyrics").Background=expanded?Ink("#462B21"):Brushes.Transparent;O<Shape>("Mic").Stroke=Ink(expanded?"#FF703E":"#E7E7E1");
 O<Button>("Lyrics").ToolTip=expanded?"Hide lyrics":"Show lyrics here";
 }
 static void ToggleLines(){
 expanded=!expanded;ChooseView();
 double from=bar.Height,to=expanded?198:136;
 bar.BeginAnimation(FrameworkElement.HeightProperty,null);bar.Height=to;
 if(expanded){Position();Reveal(O<Border>("Drawer"),7);Lookup();}
 else {revision++;if(cues.Count==0)requested=null;}
 if(SystemParameters.ClientAreaAnimation)bar.BeginAnimation(FrameworkElement.HeightProperty,Move(from,to,240));
 }
 static void ResetTime(){
 if(trackKey=="")return;revision++;trackKey="";requested=null;speed=length=anchor=0;
 cues.Clear();TextLines("Waiting for Spotify","");PaintTime();
 }
 static void SyncTime(GlobalSystemMediaTransportControlsSessionTimelineProperties time,GlobalSystemMediaTransportControlsSessionPlaybackInfo info,GlobalSystemMediaTransportControlsSessionMediaProperties props){
 string key=props.Title+"\n"+props.Artist+"\n"+props.AlbumTitle;
 bool change=key!=trackKey;
 if(change){revision++;song=props.Title;performer=props.Artist;album=props.AlbumTitle;trackKey=key;requested=null;cues.Clear();lastLine=-2;TextLines("Finding lyrics…","");}
 length=Math.Max(0,(time.EndTime-time.StartTime).TotalSeconds);
 speed=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing?(info.PlaybackRate??1):0;
 double age=Math.Max(0,(DateTimeOffset.UtcNow-time.LastUpdatedTime).TotalSeconds);
 anchor=Math.Max(0,(time.Position-time.StartTime).TotalSeconds)+(age<Math.Max(600,length)?age*speed:0);
 running.Restart();PaintTime();Lookup();
 }
 static string Stamp(double seconds){
 int n=(int)Math.Max(0,seconds);return (n/60)+":"+(n%60).ToString("00");
 }
 static void PaintTime(){
 double pos=anchor+running.Elapsed.TotalSeconds*speed;if(length>0)pos=Math.Min(length,pos);
 O<TextBlock>("Elapsed").Text=Stamp(pos);O<TextBlock>("Total").Text=length>0?Stamp(length):"–:––";
 var scale=(ScaleTransform)O<Border>("Progress").RenderTransform;
 double ratio=length>0?Math.Min(1,pos/length):0;
 DrawWaves(ratio);double previous=scale.ScaleX;scale.ScaleX=ratio;
 if(SystemParameters.ClientAreaAnimation&&Math.Abs(previous-ratio)>.00001)
 scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(previous,ratio,TimeSpan.FromMilliseconds(125)){FillBehavior=FillBehavior.Stop});
 if(expanded&&allowed&&cues.Count>0)ShowAt(pos);
 }
 static void ShowAt(double pos){
 int index=cues.FindLastIndex(c=>c.At<=pos);
 if(index==lastLine)return;lastLine=index;
 string current=index<0?"♪":cues[index].Text;
 var next=cues.Skip(index+1).FirstOrDefault(c=>c.Text.Length>0);
 TextLines(current.Length==0?"♪":current,next==null?"":next.Text);
 }
 static void TextLines(string now,string next){
 var main=O<TextBlock>("Current");string old=main.Text;main.Text=now;main.ToolTip=now;O<TextBlock>("Following").Text=next;
 if(expanded&&bar.IsVisible&&SystemParameters.ClientAreaAnimation)RollLine(old);
 }
 static List<Cue> Parse(string input){
 var list=new List<Cue>();var regex=new Regex(@"\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]");
 foreach(string line in input.Split('\n')){
 var matches=regex.Matches(line);if(matches.Count==0)continue;
 string body=regex.Replace(line,"").Trim();
 foreach(Match m in matches){
 double at=int.Parse(m.Groups[1].Value)*60+int.Parse(m.Groups[2].Value)+int.Parse(m.Groups[3].Value.PadRight(3,'0'))/1000.0;
 list.Add(new Cue{At=at,Text=body});
 }
 }
 return list.OrderBy(c=>c.At).ToList();
 }
 class Record{public string syncedLyrics{get;set;}public bool instrumental{get;set;}}
 static Record Fetch(string url){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 var request=(HttpWebRequest)WebRequest.Create(url);
 request.UserAgent="FiveStrap/1.6 (Windows lyric overlay)";request.Timeout=8500;request.ReadWriteTimeout=8500;request.AllowAutoRedirect=false;
 try{using(var response=request.GetResponse())using(var reader=new StreamReader(response.GetResponseStream()))return new JavaScriptSerializer().Deserialize<Record>(reader.ReadToEnd());}
 catch(WebException ex){var response=ex.Response as HttpWebResponse;if(response!=null){var code=response.StatusCode;response.Dispose();if(code==HttpStatusCode.NotFound)return null;}throw;}
 }
 static async void Lookup(){
 if(!expanded||!allowed||!bar.IsVisible||requested==trackKey)return;if(trackKey==""||string.IsNullOrWhiteSpace(song)||string.IsNullOrWhiteSpace(performer)){TextLines("Waiting for track details","");return;}
 requested=trackKey;int id=++revision;
 TextLines("Finding lyrics…","LRCLIB");
 try{
 string url="https://lrclib.net/api/get?track_name="+Uri.EscapeDataString(song)+"&artist_name="+Uri.EscapeDataString(performer);
 if(length>0)url+="&duration="+Math.Round(length).ToString(CultureInfo.InvariantCulture);
 string full=url+(string.IsNullOrWhiteSpace(album)?"":"&album_name="+Uri.EscapeDataString(album));
 var hit=await Task.Run(()=>Fetch(full));
 if(id!=revision||closed)return;
 if(hit==null&&full!=url&&bar.IsVisible)hit=await Task.Run(()=>Fetch(url));
 if(id!=revision||closed)return;
 if(hit!=null&&hit.instrumental){TextLines("Instrumental","");return;}
 cues=Parse(hit==null?"":hit.syncedLyrics??"");lastLine=-2;
 if(cues.Count==0)TextLines("No synced lyrics found","LRCLIB");else PaintTime();
 }catch{if(id==revision&&!closed)TextLines("Couldn’t load lyrics","Close and reopen the mic to retry.");}
 }
#if TEST
 static void Snapshot(string name,int height){
 var v=(FrameworkElement)bar.Content;v.Measure(new Size(390,height));v.Arrange(new Rect(0,0,390,height));v.UpdateLayout();
 var b=new System.Windows.Media.Imaging.RenderTargetBitmap(390,height,96,96,PixelFormats.Pbgra32);b.Render(v);
 var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b));using(var stream=File.Create(name+".png"))enc.Save(stream);
 }
 static void CheckLines(){
 var sample=Parse("[00:02.90]First\n[00:04.12][00:12.100]Next\n[00:07.8]Third");
 if(sample.Count!=4||sample[2].At!=7.8||sample[3].At!=12.1)throw new Exception("Timestamp parse");
 expanded=true;allowed=true;ChooseView();cues=sample;ShowAt(4.15);
 if(O<TextBlock>("Current").Text!="Next"||O<TextBlock>("Following").Text!="Third")throw new Exception("Line selection");
 ShowAt(2.93);if(O<TextBlock>("Current").Text!="First")throw new Exception("Backward seek");
 length=221;anchor=87;PaintTime();if(O<TextBlock>("Elapsed").Text!="1:27"||O<TextBlock>("Total").Text!="3:41")throw new Exception("Clock");
 var scale=(ScaleTransform)O<Border>("Progress").RenderTransform;scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
 if(Math.Abs(scale.ScaleX-87.0/221)>.001)throw new Exception("Progress");
  expanded=false;allowed=false;ChooseView();Snapshot("collapsed",136);
 expanded=true;ChooseView();Snapshot("prompt",198);allowed=true;ChooseView();
 TextLines("Current lyric line","Next lyric line");
 Console.WriteLine("Line timing, seeking and progress passed.");
 }
#endif
}






