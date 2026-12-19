using System;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows.Controls;

public partial class Five {
 static readonly string[] schemes={"roblox-player","roblox"};
 static string HandlerCommand(string exe){return "\""+exe+"\" --browser \"%1\"";}
 static bool GameLink(string link){
  if(string.IsNullOrEmpty(link)||link.Length>30000||link.Any(c=>c<33||c>126||c=='"'||c=='\\'))return false;
  return link.StartsWith("roblox-player:1+",StringComparison.OrdinalIgnoreCase)||
         link.StartsWith("roblox:",StringComparison.OrdinalIgnoreCase)&&link.Length>7;
 }
 static string GameArgument(string link){
  if(!GameLink(link))throw new ArgumentException("Invalid Roblox link. Try Play again on roblox.com.");
  return "\""+link+"\"";
 }
 const string commandKey=@"\shell\open\command";
 const string classes=@"Software\Classes\";
 const string history=@"Software\FiveStrap\Browser\";
 static string ReadCommand(RegistryKey hive,string scheme){
  using(var key=hive.OpenSubKey(classes+scheme+commandKey))
   return key==null?null:key.GetValue("",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
 }
 static bool Owns(RegistryKey hive,string scheme,string cmd){
  return string.Equals(ReadCommand(hive,scheme),cmd,StringComparison.OrdinalIgnoreCase);
 }
 static void BindScheme(RegistryKey hive,string scheme,string cmd,bool enable){
  if(Owns(hive,scheme,cmd)==enable)return;
  using(var protocol=hive.CreateSubKey(classes+scheme))
  using(var key=protocol.CreateSubKey(@"shell\open\command"))
  using(var saved=hive.CreateSubKey(history+scheme)){
   if(enable){
    var old=ReadCommand(hive,scheme);
    saved.SetValue("Previous",old??"");
    saved.SetValue("Type",old==null?0:(int)key.GetValueKind(""));
    saved.SetValue("AddedProtocol",protocol.GetValue("URL Protocol")==null?1:0);
    if(protocol.GetValue("URL Protocol")==null)protocol.SetValue("URL Protocol","");
    key.SetValue("",cmd);
   }else{
    int kind=(int)saved.GetValue("Type",0);
    if(kind==0)key.DeleteValue("",false);
    else key.SetValue("",(string)saved.GetValue("Previous"),(RegistryValueKind)kind);
    if((int)saved.GetValue("AddedProtocol",0)==1)protocol.DeleteValue("URL Protocol",false);
   }
  }
 }
 [DllImport("shell32.dll")]static extern void SHChangeNotify(int evt,uint flags,IntPtr a,IntPtr b);
 static string BrowserCommand{get{return HandlerCommand(Assembly.GetExecutingAssembly().Location);}}
 public static void SetBrowser(bool enable){
  var hive=Registry.CurrentUser;var cmd=BrowserCommand;
  var changes=schemes.Where(s=>Owns(hive,s,cmd)!=enable).ToList();
  if(enable)foreach(var s in changes){
   using(var choiceKey=hive.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\"+s+@"\UserChoice")){
    var id=choiceKey==null?null:choiceKey.GetValue("ProgId") as string;
    if(!string.IsNullOrEmpty(id)&&!string.Equals(id,s,StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException("Choose Roblox for "+s+" in Windows Default apps, then retry.");
   }
  }
  int done=0;
  try{foreach(var s in changes){BindScheme(hive,s,cmd,enable);done++;}}
  catch{while(done>0)BindScheme(hive,changes[--done],cmd,!enable);throw;}
  SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
 }
 static void SetupBrowser(){
  var box=C<CheckBox>("BrowserPlay");
  Func<bool> active=()=>schemes.All(s=>Owns(Registry.CurrentUser,s,BrowserCommand));
  box.IsChecked=active();
  box.Click+=delegate{Safe(delegate{
   bool enable=box.IsChecked==true;
   try{SetBrowser(enable);Tell(enable?"Browser Play now opens FiveStrap. Keep this EXE in place.":"Previous browser launchers restored.");}
   finally{box.IsChecked=active();}
  });};
 }
 [StructLayout(LayoutKind.Sequential)] struct ScreenPoint { public int x,y; }
 [StructLayout(LayoutKind.Sequential)] struct MonitorData { public int size;public Bounds screen,work;public uint flags; }
 [DllImport("user32.dll")] static extern bool GetCursorPos(out ScreenPoint point);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(ScreenPoint point,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorData data);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
 [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint dx,out uint dy);
 static int LaunchOrigin(int start,int end,int length){return start+(end-start-length)/2;}
 static double LaunchScale(double width,double height){
  return Math.Max(1,Math.Min(1.5,Math.Sqrt(Math.Min(width/1920,height/1080))));
 }
 static IntPtr PointerDisplay(){
  ScreenPoint point;
  return GetCursorPos(out point)?MonitorFromPoint(point,2):IntPtr.Zero;
 }
 static void PlaceLaunch(Window w,IntPtr monitor,bool size){
  if(monitor==IntPtr.Zero)return;
  IntPtr previous=IntPtr.Zero;
  try{
   try{previous=SetThreadDpiAwarenessContext(new IntPtr(-3));}catch(EntryPointNotFoundException){}
   var data=new MonitorData{size=Marshal.SizeOf(typeof(MonitorData))};
   if(!GetMonitorInfo(monitor,ref data))return;
   var r=data.screen;
   if(size){
    uint x,y;
    double dpi=GetDpiForMonitor(monitor,0,out x,out y)==0&&x>0?x/96.0:1;
    double factor=LaunchScale((r.right-r.left)/dpi,(r.bottom-r.top)/dpi);
    w.Width=368*factor;w.Height=138*factor;return;
   }
   IntPtr h=new System.Windows.Interop.WindowInteropHelper(w).Handle;
   Bounds actual;
   if(h==IntPtr.Zero||!GetWindowRect(h,out actual))return;
   int left=LaunchOrigin(r.left,r.right,actual.right-actual.left);
   int top=LaunchOrigin(r.top,r.bottom,actual.bottom-actual.top);
   SetWindowPos(h,IntPtr.Zero,left,top,0,0,0x0015);
  }finally{if(previous!=IntPtr.Zero)SetThreadDpiAwarenessContext(previous);}
 }
 static Window CreateLaunch(){
  var w=(Window)XamlReader.Load(Res("Launch.xaml"));
  ((Image)w.FindName("Mark")).Source=C<Image>("Logo").Source;
  var display=PointerDisplay();
  PlaceLaunch(w,display,true);
  w.Loaded+=delegate{PlaceLaunch(w,display,false);};
  w.ContentRendered+=delegate{PlaceLaunch(w,display,false);};
  return w;
 }
 static async void OpenBrowserGame(string link){
  Window splash=null;
  try{
   splash=CreateLaunch();splash.Show();
   var stage=(TextBlock)splash.FindName("Stage");
   string file=await BrowserPlayer(stage);
   if(file==null)throw new Exception("Select an installed Roblox Player in Settings.");
   stage.Text="Checking Roblox Player…";
   await Task.Run(()=>Verify(file));
   if(File.Exists(xml)&&File.Exists(state)&&Process.GetProcessesByName("RobloxPlayerBeta").Length==0)ApplyTo(file);
   stage.Text="Opening your game…";
   using(var player=Process.Start(new ProcessStartInfo(file,GameArgument(link)){
    WorkingDirectory=System.IO.Path.GetDirectoryName(file),UseShellExecute=false})){
    for(int i=0;i<80&&splash.IsVisible;i++){
     await Task.Delay(200);player.Refresh();
     if(player.HasExited||player.MainWindowHandle!=IntPtr.Zero)break;
    }
   }
   splash.Close();splash=null;
   if(browserRelay||(cfg.Close&&!HasOverlay)){win.Close();return;}
   win.ShowInTaskbar=true;
   Tell("Sent browser game to Roblox.");
  }catch(Exception e){
   if(splash!=null)splash.Close();
   win.ShowInTaskbar=true;win.WindowState=WindowState.Normal;Page(2);
   Tell("Browser launch failed. "+e.Message);
  }
 }
#if TEST
 static void TestBrowser(){
  if(!NeedsPlayer("Newest","0.9.0.1","0.10.0.1",false)||!NeedsPlayer("LIVE",null,"0.10.0.1",false)||
   NeedsPlayer("Newest","0.10.0.1","0.10.0.1",false)||NeedsPlayer("Newest","0.11.0.1","0.10.0.1",false)||
   NeedsPlayer("Pinned",null,"0.10.0.1",false)||NeedsPlayer("Newest",null,"0.10.0.1",true))throw new Exception("Player update decision failed");
  Console.WriteLine("Browser update checks passed for old, missing, current, newer, pinned and running builds.");
  foreach(int height in new[]{1080,1440,2160}){
   int width=height*16/9;
   foreach(double dpi in new[]{1,1.25,1.5,2}){
    double k=LaunchScale(width/dpi,height/dpi)*dpi;
    foreach(int offset in new[]{-width,0,1920}){
     int sx=(int)Math.Round(368*k),sy=(int)Math.Round(138*k);
     int x=LaunchOrigin(offset,offset+width,sx),y=LaunchOrigin(-height,0,sy);
     if(Math.Abs(2*x+sx-2*offset-width)>1||Math.Abs(2*y+sy+height)>1)throw new Exception("Launch panel off center");
    }
   }
  }
  Console.WriteLine("1080p, 1440p and 4K centering passed at 100-200% scaling.");
  var preview=CreateLaunch();if(preview.FindName("Stage")==null)throw new Exception("Missing launch stage");
  preview.Close();
  string link="roblox-player:1+launchmode:play+placelauncherurl:https%3A%2F%2Fwww.roblox.com%2Ftest%3Fa%3D1%26b%3D2";
  if(GameArgument(link)!="\""+link+"\""||!GameLink("roblox://experiences/start?placeId=123")||
     GameLink("roblox-studio:1")||GameLink("roblox:bad\" -x")||GameLink("roblox:bad\\")||GameLink("https://example.com"))throw new Exception("Browser validation failed");
  Console.WriteLine("Browser link forwarding and invalid argument rejection passed.");
 }
#endif
}
