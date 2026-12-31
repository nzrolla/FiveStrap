using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;

using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media;
using Windows.Media.Control;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Shape=System.Windows.Shapes.Path;
using RepeatMode=Windows.Media.MediaPlaybackAutoRepeatMode;

public partial class Five {
 public class Preferences {public bool Enabled,Counter;public double Fx=-1,Fy=-1;public double X=24,Y=24;}
 static Preferences prefs=new Preferences();
 static string OverlayFile {get{return Path.Combine(root,"overlay.json");}}
 static DispatcherTimer timer;
 static Window bar;
 static Manager manager;
 static bool working,command,dragging,closed;
 static DateTime notice;
 static Point start;
 static T O<T>(string name) where T:FrameworkElement{return (T)bar.FindName(name);}
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr handle,out int pid);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Bounds rect);



 struct Bounds {public int left,top,right,bottom;}
 static Task<T> Result<T>(Windows.Foundation.IAsyncOperation<T> op){
 var t=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
 op.Completed=(sender,status)=>{try{t.TrySetResult(sender.GetResults());}catch(Exception e){t.TrySetException(e);}};
 return t.Task;
 }
 static async Task<Session> Spotify(){
 if(manager==null)manager=await Result(Manager.RequestAsync());
 return manager.GetSessions().FirstOrDefault(s=>s.SourceAppUserModelId.Equals("Spotify.exe",StringComparison.OrdinalIgnoreCase)||s.SourceAppUserModelId.StartsWith("SpotifyAB.SpotifyMusic",StringComparison.OrdinalIgnoreCase)||s.SourceAppUserModelId.Equals("Spotify",StringComparison.OrdinalIgnoreCase)||s.SourceAppUserModelId.EndsWith(@"\Spotify.exe",StringComparison.OrdinalIgnoreCase));
 }
 static void SaveOverlay(){Write(OverlayFile,Bytes(json.Serialize(prefs)));}
 static IntPtr KeepFocus(IntPtr h,int message,IntPtr wp,IntPtr lp,ref bool handled){
 if(message==0x21){handled=true;return new IntPtr(3);}
 return IntPtr.Zero;
 }
 static ImageBrush Texture(string file,int width){
 var pic=new BitmapImage();pic.BeginInit();pic.StreamSource=Res(file);pic.DecodePixelWidth=width;pic.CacheOption=BitmapCacheOption.OnLoad;pic.EndInit();pic.Freeze();
 var brush=new ImageBrush(pic){Stretch=Stretch.Fill};brush.Freeze();return brush;
 }
 static void SetupOverlay(){
 if(File.Exists(OverlayFile))prefs=json.Deserialize<Preferences>(File.ReadAllText(OverlayFile))??new Preferences();
 bar=(Window)XamlReader.Load(Res("Overlay.xaml"));
 bar.SourceInitialized+=delegate{var h=new WindowInteropHelper(bar).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000080);HwndSource.FromHwnd(h).AddHook(KeepFocus);};
 var sky=Texture("Sunset.png",900).Clone();sky.Stretch=Stretch.UniformToFill;sky.AlignmentY=AlignmentY.Center;
 O<Border>("WavePlate").Background=sky;BuildWaves();SetupCounter();SetupLines();var grip=O<Grid>("Grip");
 grip.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(bar);dragging=grip.CaptureMouse();};
 grip.MouseMove+=(s,e)=>{if(!dragging)return;var pt=e.GetPosition(bar);prefs.X+=pt.X-start.X;prefs.Y+=pt.Y-start.Y;bar.Left+=pt.X-start.X;bar.Top+=pt.Y-start.Y;Position();};
 grip.LostMouseCapture+=delegate{dragging=false;};
 grip.MouseLeftButtonUp+=delegate{if(!dragging)return;grip.ReleaseMouseCapture();Safe(SaveOverlay);};
 foreach(string action in new[]{"Toggle","Previous","Next","Repeat","Lyrics"}){var key=action;O<Button>(key).Click+=delegate{ControlSpotify(key);};}
 timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(700)};timer.Tick+=delegate{RefreshOverlay();};
 var check=C<CheckBox>("Music");check.IsChecked=prefs.Enabled;
 check.Click+=delegate{bool old=prefs.Enabled;Safe(()=>{prefs.Enabled=check.IsChecked==true;try{SaveOverlay();}catch{prefs.Enabled=old;check.IsChecked=old;throw;}EnableOverlay();Tell(prefs.Enabled?"Spotify overlay saved. Switch to Roblox to see it.":"Spotify overlay disabled.");});};
 win.Closed+=delegate{closed=true;timer.Stop();clock.Stop();bar.Close();};
 EnableOverlay();
 }
 static void EnableOverlay(){
 C<CheckBox>("CloseAfter").Content=HasOverlay?"Minimise FiveStrap after launch":"Close FiveStrap after launch";
 if(prefs.Enabled&&!browserRelay){timer.Start();if(win.IsLoaded)RefreshOverlay();}else{timer.Stop();clock.Stop();if(bar.IsVisible)bar.Hide();allowed=false;ChooseView();ResetTime();manager=null;}
 }
 static bool Position(){
 IntPtr h=GetForegroundWindow();int pid;GetWindowThreadProcessId(h,out pid);
 if(pid<=0)return false;
 using(var p=Process.GetProcessById(pid)){if(!p.ProcessName.Equals("RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase))return false;}
 Bounds r;if(!GetWindowRect(h,out r))return false;
 var source=PresentationSource.FromVisual(win);if(source==null)return false;
 var m=source.CompositionTarget.TransformFromDevice;
 var a=m.Transform(new Point(r.left,r.top));var b=m.Transform(new Point(r.right,r.bottom));
 if(b.X-a.X<bar.Width||b.Y-a.Y<bar.Height)return false;
 if(dragging){prefs.X=Math.Max(0,Math.Min(bar.Left-a.X,b.X-a.X-bar.Width));prefs.Y=Math.Max(0,Math.Min(bar.Top-a.Y,b.Y-a.Y-bar.Height));}
 bar.Left=a.X+Math.Max(0,Math.Min(prefs.X,b.X-a.X-bar.Width));bar.Top=a.Y+Math.Max(0,Math.Min(prefs.Y,b.Y-a.Y-bar.Height));
 return true;
 }
 static void Message(string msg){notice=DateTime.UtcNow.AddSeconds(4);O<TextBlock>("Artist").Text=msg;O<TextBlock>("Artist").ToolTip=msg;}
 static void Update(string title,string artist,bool playing,bool loop,bool connected){
 waveActive=playing&&connected;
 if(O<TextBlock>("Track").Text!=title && bar.IsVisible)Reveal(O<StackPanel>("Metadata"),4);O<TextBlock>("Track").Text=title;if(!connected)ResetTime();
 if(DateTime.UtcNow>=notice){O<TextBlock>("Artist").Text=artist;O<TextBlock>("Artist").ToolTip=artist;}
 O<Grid>("Grip").ToolTip=title+"\n"+artist+"\nDrag to move · Right-click to hide · Ctrl + Shift + F7 to toggle";
 O<Shape>("ToggleIcon").Data=Geometry.Parse(playing?"M2,1 H6 V17 H2 Z M10,1 H14 V17 H10 Z":"M2,1 L15,9 2,17 Z");
 O<Shape>("RepeatIcon").Stroke=Ink(loop?"#FF703E":"#E7E7E1");
 O<Button>("Repeat").ToolTip=loop?"Turn off track loop":"Loop this track";
 O<Button>("Toggle").ToolTip=playing?"Pause":"Play";
 foreach(string key in new[]{"Toggle","Repeat","Previous","Next","Lyrics"})O<Button>(key).IsEnabled=connected||(key=="Lyrics"&&expanded);
 }
 static async void RefreshOverlay(){
 if(closed||!prefs.Enabled||(hidden&MusicBit)!=0)return;
 try{if(!Position()){clock.Stop();if(bar.IsVisible)bar.Hide();return;}
 if(!bar.IsVisible){Update("Spotify","Connecting…",false,false,false);bar.Show();Reveal((FrameworkElement)bar.Content,5);clock.Start();}}catch{bar.Hide();return;}
 if(working||command)return;working=true;
 try{
 var s=await Spotify();if(s==null){Update("Spotify","Play a track in Spotify",false,false,false);return;}
 var props=await Result(s.TryGetMediaPropertiesAsync());var info=s.GetPlaybackInfo();
 SyncTime(s.GetTimelineProperties(),info,props);
 Update(string.IsNullOrEmpty(props.Title)?"Spotify":props.Title,props.Artist,info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,info.AutoRepeatMode==RepeatMode.Track,true);
 }catch{manager=null;Update("Spotify","Media session unavailable",false,false,false);}finally{working=false;}
 }
 static async void ControlSpotify(string key){
 Pulse(O<Button>(key));if(key=="Lyrics"){ToggleLines();return;}if(command)return;command=true;
 try{
 var s=await Spotify();if(s==null){Message("Open Spotify first");return;}
 
 bool ok=false;
 if(key=="Toggle")ok=await Result(s.TryTogglePlayPauseAsync());
 if(key=="Previous")ok=await Result(s.TrySkipPreviousAsync());
 if(key=="Next")ok=await Result(s.TrySkipNextAsync());
 if(key=="Repeat")ok=await Result(s.TryChangeAutoRepeatModeAsync(s.GetPlaybackInfo().AutoRepeatMode==RepeatMode.Track?RepeatMode.None:RepeatMode.Track));
 if(!ok)Message("Unavailable in Spotify");
 }catch{Message("Spotify control unavailable");}finally{command=false;RefreshOverlay();}
 }
#if TEST
 static void TestOverlay(){
  bool handled=false;
 if(KeepFocus(IntPtr.Zero,0x21,IntPtr.Zero,IntPtr.Zero,ref handled).ToInt32()!=3||!handled||bar.ShowActivated||!bar.Topmost)throw new Exception("Activation guard failed");
 Update("Spotify","Idle",false,false,false);
 if(O<Button>("Next").IsEnabled)throw new Exception("Inactive controls");
 Update("Track title","Artist",true,true,true);
 if(!O<Button>("Next").IsEnabled||O<Button>("Toggle").ToolTip.ToString()!="Pause")throw new Exception("Playing controls");
 Console.WriteLine("Overlay state and focus guard passed.");
 CheckLines();var v=(FrameworkElement)bar.Content;v.Measure(new Size(390,198));v.Arrange(new Rect(0,0,390,198));v.UpdateLayout();
 var b=new System.Windows.Media.Imaging.RenderTargetBitmap(390,198,96,96,PixelFormats.Pbgra32);b.Render(v);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(b));using(var stream=File.Create("overlay-preview.png"))enc.Save(stream);
 prefs.Enabled=true;SaveOverlay();if(!json.Deserialize<Preferences>(File.ReadAllText(OverlayFile)).Enabled)throw new Exception("Save failed");prefs.Enabled=false;
 allowed=false;expanded=false;if(Environment.GetEnvironmentVariable("CHECK_MEDIA")=="yes")Task.Run(async ()=>{var s=await Spotify();if(s==null)throw new Exception("Session not recognised");var data=await Result(s.TryGetMediaPropertiesAsync());Console.WriteLine("Spotify title available: "+!string.IsNullOrEmpty(data.Title));}).GetAwaiter().GetResult();
 }
#endif
}








