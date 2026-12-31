using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Windows.Media.Control;

public partial class Five {
 const string DiscordApp="1588210124072292536";
 static string presenceId;
 static string PresenceFile {get{return PPath("discord.txt");}}
 static string PPath(string name){return System.IO.Path.Combine(root,name);}
 static bool Sharing {get{return !String.IsNullOrEmpty(presenceId);}}
 static readonly DispatcherTimer presenceTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 static bool rpcBusy;
 static int rpcGeneration;
 static DiscordLink rpc;
 static DateTime nextSend,heartbeat;
 static PresenceSong lastSong;
 static string sent,gameId,gameName,gameArt,gameUrl;
 static DateTime retryArt;
 static readonly Regex gameEvent=new Regex(@"\[FLog::Output\]\s*! Joining game '[^'\r\n]+' place ([0-9]{1,20})\b|\[FLog::(?:Network|SingleSurfaceApp)\].*(?:Disconnect reason received|leaveUGCGameInternal|returnToLuaApp)",RegexOptions.CultureInvariant);
 static string LastPlace(string lines,string previous){
  foreach(Match m in gameEvent.Matches(lines))previous=m.Groups[1].Value;
  return previous;
 }
 static string logName,lastPlace;
 static long rpcOffset;
 static string FindPlace(){
  var player=Process.GetProcessesByName("RobloxPlayerBeta").OrderByDescending(p=>p.StartTime).FirstOrDefault();
  if(player==null){logName=null;return "";}
  var file=new DirectoryInfo(System.IO.Path.Combine(local,"Roblox","logs")).GetFiles("*_Player_*.log")
   .Where(f=>!f.Name.Contains("CrashHandler")&&f.CreationTimeUtc>=player.StartTime.ToUniversalTime().AddSeconds(-10))
   .OrderByDescending(f=>f.LastWriteTimeUtc).FirstOrDefault();
  if(file==null)return "";
  if(file.FullName!=logName||rpcOffset>file.Length){rpcOffset=0;lastPlace="";logName=file.FullName;}
  using(var f=File.Open(logName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   f.Position=rpcOffset;
   using(var r=new StreamReader(f)){
    string line;
    while((line=r.ReadLine())!=null)lastPlace=LastPlace(line,lastPlace);
    rpcOffset=f.Position;
   }
  }
  return lastPlace;
 }
 static Dictionary<string,object> PublicInfo(string url,bool first){
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  var map=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(FetchUpdate(url,1048576)));
  return first?(Dictionary<string,object>)((System.Collections.ArrayList)map["data"])[0]:map;
 }
 static void ResolveGame(string place){
  if(gameId==place&&DateTime.UtcNow<retryArt)return;
  string universe=Convert.ToUInt64(PublicInfo("https://apis.roblox.com/universes/v1/places/"+place+"/universe",false)["universeId"]).ToString();
  var info=PublicInfo("https://games.roblox.com/v1/games?universeIds="+universe,true);
  gameName=(string)info["name"];
  gameUrl="https://www.roblox.com/games/"+Convert.ToUInt64(info["rootPlaceId"]);
  gameId=place;gameArt=null;retryArt=DateTime.UtcNow.AddSeconds(60);
  try{
   string image=(string)PublicInfo("https://thumbnails.roblox.com/v1/games/icons?universeIds="+universe+"&size=512x512&format=Png&isCircular=false",true)["imageUrl"];
   if(Regex.IsMatch(image,@"^https://[\w.-]+\.rbxcdn\.com/")){gameArt=image;retryArt=DateTime.UtcNow.AddHours(1);}
  }catch{}
 }
 static string ShortText(string value,int limit){
  value=(value??"").Trim();
  if(value.Length<=limit)return value;
  return value.Substring(0,limit-(Char.IsHighSurrogate(value[limit-2])?2:1))+"…";
 }
 sealed class PresenceSong{
  public string Label;
  public long Start,End;
 }
 static PresenceSong Listening(string title,string artist,double pos,double total,long now){
  string label="Listening to "+ShortText(title,47)+" — "+ShortText(artist,36);
  var music=new PresenceSong{Label=label};
  if(total>0){
   if(pos<total){
    music.Start=now-(long)Math.Max(0,pos);
    music.End=music.Start+(long)Math.Ceiling(total);
   }
  }
  return music;
 }
 static bool SameSong(PresenceSong a,PresenceSong b){
  if(a==null||b==null)return a==b;
  return a.Label==b.Label&&Math.Abs(a.Start-b.Start)<=1&&Math.Abs(a.End-b.End)<=1;
 }
 static async Task<PresenceSong> DiscordSong(){
  try{
   var session=await Spotify();
   if(session==null)return null;
   var props=await Result(session.TryGetMediaPropertiesAsync());
   var info=session.GetPlaybackInfo();
   if(info.PlaybackStatus!=GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing||String.IsNullOrWhiteSpace(props.Title))return null;
   var t=session.GetTimelineProperties();
   double age=(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds,total=(t.EndTime-t.StartTime).TotalSeconds;
   return Listening(props.Title,props.Artist,(t.Position-t.StartTime).TotalSeconds+(age>0&&age<Math.Max(600,total)?age*(info.PlaybackRate??1):0),total,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
  }catch{return null;}
 }
 static object Card(string name,string url,string image,PresenceSong music){
  var card=new Dictionary<string,object>{
   {"type",0},
   {"details","Playing "+ShortText(name,104)+" With FiveStrap"},
   {"buttons",new[]{new{label="Open Roblox game",url=url},new{label="Download",url="https://github.com/nzrolla/FiveStrap/releases/latest"}}}
  };
  if(image!=null)card["assets"]=new{
   large_image=image,large_text=ShortText(name,120),
   small_image="https://avatars.githubusercontent.com/u/9919?s=128",
   small_text="FiveStrap on GitHub",small_url="https://github.com/nzrolla/FiveStrap"
  };
  if(music!=null){
   card["state"]=ShortText(music.Label,128);
   if(music.Start>0&&music.End>music.Start){
    // Discord draws the native playback bar for a timed Listening activity.
    card["type"]=2;
    card["timestamps"]=new{start=music.Start,end=music.End};
   }
  }
  return card;
 }
 sealed class DiscordLink:IDisposable{
  NamedPipeClientStream pipe;
  readonly JavaScriptSerializer codec=new JavaScriptSerializer();
  public void Dispose(){if(pipe!=null)pipe.Dispose();}
  void Send(int code,byte[] body){
   var w=new BinaryWriter(pipe);
   w.Write(code);w.Write(body.Length);w.Write(body);w.Flush();
  }
  void Exchange(int op,object value,string nonce){
   using(var deadline=new System.Threading.Timer(_=>Dispose(),null,4000,-1)){
    Send(op,Bytes(codec.Serialize(value)));
    var r=new BinaryReader(pipe);
    while(true){
     int code=r.ReadInt32(),size=r.ReadInt32();
     if(size<0||size>1048576)throw new IOException();
     var body=r.ReadBytes(size);if(body.Length!=size)throw new IOException();
     if(code==3){Send(4,body);continue;}
     if(code!=1)throw new IOException();
     var reply=codec.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(body));
     object evt,id;reply.TryGetValue("evt",out evt);reply.TryGetValue("nonce",out id);
     if((string)evt=="ERROR")throw new InvalidDataException("Discord rejected the activity or Application ID");
     if(nonce==null?(string)evt=="READY":nonce==(string)id)return;
    }
   }
  }
  public void Connect(string id){
   for(int i=0;i<10;i++){
    pipe=new NamedPipeClientStream(".","discord-ipc-"+i,PipeDirection.InOut,PipeOptions.Asynchronous,System.Security.Principal.TokenImpersonationLevel.Identification);
    try{pipe.Connect(70);break;}catch(TimeoutException){pipe.Dispose();}
   }
   if(!pipe.IsConnected)throw new IOException();
   Exchange(0,new{v=1,client_id=id},null);
  }
  public void Publish(object card){
   string nonce=Guid.NewGuid().ToString("N");
   Exchange(1,new{cmd="SET_ACTIVITY",args=new{pid=Process.GetCurrentProcess().Id,activity=card},nonce=nonce},nonce);
  }
 }
 static void PresenceStatus(string line){C<TextBlock>("DiscordState").Text=line;}
 static void DropPresence(){
  rpcGeneration++;sent=null;
  var link=rpc;rpc=null;if(link!=null)link.Dispose();
 }
 static async void RefreshPresence(){
  if(!Sharing||rpcBusy||browserRelay||closed)return;
  rpcBusy=true;int gen=rpcGeneration;string id=presenceId;
  try{
   string place=await Task.Run((Func<string>)FindPlace);
   if(gen!=rpcGeneration)return;
   if(String.IsNullOrEmpty(place)){DropPresence();PresenceStatus("Waiting for a Roblox game");return;}
   if(sent==place&&DateTime.UtcNow<nextSend)return;
   if(sent!=null&&place!=sent){DropPresence();gen=rpcGeneration;}
   if(rpc==null){
    PresenceStatus("Connecting to Discord…");
    var link=new DiscordLink();rpc=link;
    await Task.Run(()=>link.Connect(id));
    if(gen!=rpcGeneration){link.Dispose();return;}
   }
   if(sent!=place)PresenceStatus("Reading game details…");
   await Task.Run(()=>ResolveGame(place));
   if(gen!=rpcGeneration)return;
   var track=DiscordSong();
   var songLine=await Task.WhenAny(track,Task.Delay(2500))==track?await track:null;
   if(sent==place&&SameSong(songLine,lastSong)&&DateTime.UtcNow<heartbeat)return;
   if(gen!=rpcGeneration||place!=await Task.Run((Func<string>)FindPlace)||gen!=rpcGeneration)return;
   var active=rpc;var card=Card(gameName,gameUrl,gameArt,songLine);
   await Task.Run(()=>active.Publish(card));
   if(gen!=rpcGeneration)return;
   sent=place;lastSong=songLine;nextSend=DateTime.UtcNow.AddSeconds(4);heartbeat=DateTime.UtcNow.AddSeconds(30);
   PresenceStatus("Sharing "+gameName);
  }catch(Exception ex){
   if(gen==rpcGeneration){bool connected=rpc!=null&&C<TextBlock>("DiscordState").Text.StartsWith("Reading");DropPresence();
    PresenceStatus(ex is InvalidDataException?ex.Message:connected?"Game or Discord unavailable · retrying":"Open Discord desktop · retrying");}
  }finally{rpcBusy=false;}
 }
#if TEST
 static void TestPresence(){
  if(LastPlace("[FLog::Output] ! Joining game 'private' place 1818 at example","")!="1818"||LastPlace("[FLog::Network] Disconnect reason received: 1","1818")!="")throw new Exception("Game log detection");
  string card=json.Serialize(Card("Crossroads","https://www.roblox.com/games/1818","https://tr.rbxcdn.com/test",Listening("Track","Artist",65,190,1700000065)));
  if(!card.Contains("Playing Crossroads With FiveStrap")||!card.Contains("Artist\"")||card.Contains("(3:10)")||!card.Contains("\"start\":1700000000")||!card.Contains("github.com/nzrolla/FiveStrap")||!card.Contains("large_image")||json.Serialize(Card("Test","url",null,null)).Contains("state"))throw new Exception("Activity mismatch");
  if(!card.Contains("\"type\":2")||!card.Contains("\"end\":1700000190")||
     !card.Contains("\"label\":\"Download\"")||!card.Contains("FiveStrap/releases/latest")||
     !card.Contains("avatars.githubusercontent.com/u/9919")||!card.Contains("\"small_url\""))
   throw new Exception("Discord bar or download missing");
  foreach(var inactive in new[]{null,Listening("Radio","Artist",0,0,1700000065),Listening("Track","Artist",190,190,1700000190)}){
   string game=json.Serialize(Card("Test","url",null,inactive));
   if(!game.Contains("\"type\":0")||game.Contains("timestamps")||!game.Contains("releases/latest"))throw new Exception("Invalid game fallback");
  }
  var originalSong=Listening("Track","Artist",65,190,1700000065);
  if(!SameSong(originalSong,Listening("Track","Artist",75,190,1700000075))||
     SameSong(originalSong,Listening("Track","Artist",20,190,1700000075))||
     SameSong(originalSong,Listening("Next","Artist",75,190,1700000075))||
     SameSong(originalSong,null)||json.Serialize(Card("Test","url",null,null)).Contains("timestamps"))
    throw new Exception("Live Spotify timer mismatch");
  Console.WriteLine("Game detection, disconnect, presence and Spotify timing passed.");
 }
#endif
 static void SetupDiscord(){
  var box=C<CheckBox>("DiscordOn");
  box.IsChecked=File.Exists(PresenceFile)&&File.ReadAllText(PresenceFile)==DiscordApp;
  Action change=delegate{
   DropPresence();presenceTimer.Stop();presenceId=null;
   if(box.IsChecked==true){presenceId=DiscordApp;PresenceStatus("Waiting for a Roblox game");if(!browserRelay){
    // Init runs before Application.Run installs the WPF synchronization context.
    // The first dispatcher tick starts the async poll on the UI thread.
    presenceTimer.Start();
    if(win.IsLoaded)RefreshPresence();
   }}
   else PresenceStatus("Share game, Spotify track and progress");
   C<CheckBox>("CloseAfter").Content=HasOverlay?"Minimise FiveStrap after launch":"Close FiveStrap after launch";
  };
  box.Click+=delegate{Safe(delegate{
   try{Write(PresenceFile,box.IsChecked==true?Bytes(DiscordApp):null);}catch{box.IsChecked=Sharing;throw;}
   change();
  });};
  presenceTimer.Tick+=delegate{RefreshPresence();};
  win.Closed+=delegate{presenceTimer.Stop();DropPresence();};
  change();
 }
}
