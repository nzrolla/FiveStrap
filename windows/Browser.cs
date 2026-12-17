using System;
using System.Linq;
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
#if TEST
 static void TestBrowser(){
  string link="roblox-player:1+launchmode:play+placelauncherurl:https%3A%2F%2Fwww.roblox.com%2Ftest%3Fa%3D1%26b%3D2";
  if(GameArgument(link)!="\""+link+"\""||!GameLink("roblox://experiences/start?placeId=123")||
     GameLink("roblox-studio:1")||GameLink("roblox:bad\" -x")||GameLink("roblox:bad\\")||GameLink("https://example.com"))throw new Exception("Browser validation failed");
  Console.WriteLine("Browser link forwarding and invalid argument rejection passed.");
 }
#endif
}
