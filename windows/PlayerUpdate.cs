using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public partial class Five {
 static bool NeedsPlayer(string mode,string current,string latest,bool running){
  if(running||(mode!="Newest"&&mode!="LIVE"))return false;
  Version v;
  if(!Version.TryParse(latest,out v)||v.Revision<0)return false;
  Version installed;
  return !Version.TryParse(current,out installed)||installed<v;
 }
 static bool Playing(){return Process.GetProcessesByName("RobloxPlayerBeta").Length!=0;}
 static void InstallPlayer(){
  string dir=Path.Combine(root,"PlayerUpdate-"+Guid.NewGuid().ToString("N"));
  string installer=Path.Combine(dir,"RobloxPlayerInstaller.exe");
  Directory.CreateDirectory(dir);
  try{
   var bytes=FetchUpdate("https://setup.rbxcdn.com/RobloxPlayerInstaller.exe",67108864);
   using(var dst=new FileStream(installer,FileMode.CreateNew,FileAccess.Write,FileShare.None))dst.Write(bytes,0,bytes.Length);
   using(var held=File.Open(installer,FileMode.Open,FileAccess.Read,FileShare.Read)){
    VerifyPublisher(installer);
    if(Playing())return;
    using(var proc=Process.Start(new ProcessStartInfo(installer,"-background"){UseShellExecute=false,WorkingDirectory=dir})){
     if(!proc.WaitForExit(240000))throw new IOException("Roblox is still updating. Wait for it to finish, then press Play again.");
    }
   }
  }finally{
   try{File.Delete(installer);Directory.Delete(dir);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
 static async Task<string> BrowserPlayer(TextBlock stage){
  string mode=choice;
  stage.Text="Checking Roblox LIVE…";
  try{
   var result=json.Deserialize<Dictionary<string,string>>(await LiveRequest());
   string id=result["clientVersionUpload"],ver=result["version"];
   Version parsed;
   if(!Regex.IsMatch(id??"",@"\Aversion-[0-9a-fA-F]+\z")||!Version.TryParse(ver,out parsed)||parsed.Revision<0)throw new InvalidDataException();
   liveId=id;liveVer=ver;Scan(mode);
  }catch{
   if(Target()!=null&&mode!="LIVE")return Target();
   throw new IOException("Could not check Roblox LIVE. Check your connection and retry.");
  }
  string file=Target();
  if(!NeedsPlayer(mode,file==null?null:VersionOf(file),liveVer,Playing()))return file;
  if(!C<CheckBox>("AutoPlayer").IsChecked.GetValueOrDefault())return file;
  var expected=liveVer;
  Directory.CreateDirectory(root);
  FileStream guard=null;
  try{
   for(int n=0;n<260&&guard==null;n++){
    try{guard=File.Open(Path.Combine(root,"player-update.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
    catch(IOException){stage.Text="Waiting for Roblox update…";}
    if(guard==null)await Task.Delay(1000);
   }
   if(guard==null)throw new IOException("Another update is still running. Retry shortly.");
   Scan(mode);file=Target();
   if(!NeedsPlayer(mode,file==null?null:VersionOf(file),expected,Playing()))return file;
   stage.Text="Installing Roblox update…";
   bool restore=schemes.All(s=>Owns(Registry.CurrentUser,s,BrowserCommand));
   try{
    await Task.Run((Action)InstallPlayer);
    for(int i=0;i<20;i++){
     Scan(mode);file=Target();
     if(file!=null&&new Version(VersionOf(file))>=new Version(expected))return file;
     await Task.Delay(500);
    }
    throw new IOException("Roblox did not finish updating. Use Get Roblox in Settings, then retry.");
   }finally{
    if(restore&&C<CheckBox>("BrowserPlay").IsChecked==true&&schemes.Any(s=>!Owns(Registry.CurrentUser,s,BrowserCommand)))SetBrowser(true);
   }
  }finally{if(guard!=null)guard.Dispose();}
 }
 static void SetupAutoPlayer(){
  var toggle=C<CheckBox>("AutoPlayer");
  string off=Path.Combine(root,"player-updates-off");
  toggle.IsChecked=!File.Exists(off);
  toggle.Click+=delegate{Safe(delegate{
   bool on=toggle.IsChecked==true;
   try{Directory.CreateDirectory(root);if(on)File.Delete(off);else File.WriteAllText(off,"off");}
   catch{toggle.IsChecked=!on;throw;}
   Tell(on?"Browser Play will update Automatic and LIVE builds.":"Automatic Roblox installs are off.");
  });};
 }
}
