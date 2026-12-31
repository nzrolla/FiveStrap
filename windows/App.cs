using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Net;
using System.Xml;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Security.Cryptography.X509Certificates;
using System.Runtime.InteropServices;
using P=System.IO.Path;
using Path=System.Windows.Shapes.Path;
[assembly:AssemblyTitle("FiveStrap")]
[assembly:AssemblyVersion("1.6.13.0")]
public class Config {
 public string Choice="Newest"; public int Api; public bool Close,Alt;
 public bool[] Toggles=new bool[9];
 public Dictionary<string,Dictionary<string,object>> Originals=new Dictionary<string,Dictionary<string,object>>();
 public string Quality; public Dictionary<string,object> Custom=new Dictionary<string,object>();
}
public partial class Five {
 static Window win;
 static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),root=P.Combine(local,"FiveStrap"),xml=P.Combine(local,@"Roblox\GlobalBasicSettings_13.xml");
 static string state {get{return P.Combine(root,"profile.json");}}
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static Config cfg;
 static List<string> paths=new List<string>();
 static string liveId="",liveVer="";
 static string[] names={"Set level 1 once on Apply","Lowest textures","Disable MSAA","Remove grass","Reduce grass motion","Simplify distant geometry","Plain grey sky","Pause voxel lighting","Allow DPI scaling"};
 static string[] render={"Auto","D3D11","Vulkan","OpenGL"};
 static CheckBox[] boxes=new CheckBox[9];
 static int api;
 static T C<T>(string name) where T:FrameworkElement{return (T)win.FindName(name);}
 static TextBox fps{get{return C<TextBox>("Fps");}}
 static ComboBox combo{get{return C<ComboBox>("Versions");}}
 static string choice{get{return combo.SelectedIndex<0?"Newest":paths[combo.SelectedIndex];}}
 static Brush Ink(string color){return (Brush)new BrushConverter().ConvertFromString(color);}
 static void Tell(string msg){C<TextBlock>("Status").Text=msg;C<TextBlock>("Status").ToolTip=msg;}
 static void Safe(Action a){try{a();}catch(Exception ex){Tell(ex.Message);MessageBox.Show(win,ex.Message,"FiveStrap",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 static void Click(string name,Action a){C<Button>(name).Click+=delegate{Safe(a);};}
 static void Paint(Button b,bool active){
 b.BorderBrush=Brushes.Transparent;b.Background=active?Ink("#FF793B"):Ink("#1B1D22");b.Foreground=Ink(active?"#1C100B":"#CDD1D9");
 }
 static void Page(int i){
 string[] pages={"Dashboard","Options","Settings"},nav={"Home","Tune","Prefs"};
 for(int k=0;k<3;k++){
 SwitchPage(C<Panel>(pages[k]),k,i);
 C<Button>(nav[k]).Foreground=Ink(k==i?"#FF823A":"#B8BDC6");
 }
 var cursor=C<Border>("CursorTab");var tr=(TranslateTransform)cursor.RenderTransform;
 double prev=tr.X;tr.X=i*152;
 if(win.IsVisible&&activePage!=i&&SystemParameters.ClientAreaAnimation)tr.BeginAnimation(TranslateTransform.XProperty,Move(prev,i*152,300));
 activePage=i;
 }
 static Stream Res(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 static void Buttons(string panel,string[] labels,Action<int> action){
 for(int i=0;i<labels.Length;i++){int j=i;var b=new Button{Content=labels[i],Padding=new Thickness(4,8,4,8),FontFamily=new FontFamily("Segoe UI"),FontWeight=FontWeights.SemiBold,FontSize=14,Margin=new Thickness(3,0,3,0)};b.Click+=delegate{action(j);};C<Panel>(panel).Children.Add(b);}
 }
 static readonly int[] capStops={1,60,120,180,240,360,500,1000,2000,3500,5000};
 static double CapPosition(int fpsValue){
  int n=Math.Max(1,Math.Min(5000,fpsValue)),i=0;
  while(capStops[i+1]<n)i++;
  return (i+(n-capStops[i])/(double)(capStops[i+1]-capStops[i]))/10;
 }
 static int CapAt(double fraction){
  double t=Math.Max(0,Math.Min(1,fraction))*10;
  int i=Math.Min(9,(int)t);
  return (int)Math.Round(capStops[i]+(t-i)*(capStops[i+1]-capStops[i]));
 }
 static void Sync(){
 var scale=C<Canvas>("Scale");scale.Children.Clear();
 int val;int.TryParse(fps.Text,out val);
 var hot=Ink("#FF772D");var dim=Ink("#555C65");
 for(int j=0;j<=100;j+=10){
 double x=6+j*8.6;
 if(j%10==0){var t=new TextBlock{Text=capStops[j/10].ToString(),Style=(Style)win.Resources["label"]};Canvas.SetLeft(t,j==0?0:j==100?842:x-10);Canvas.SetTop(t,36);scale.Children.Add(t);}
 }
 double pos=6+CapPosition(val)*860;
 scale.Children.Add(new Line{X1=6,X2=866,Y1=20,Y2=20,StrokeThickness=5,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Stroke=dim});
 scale.Children.Add(new Line{X1=6,X2=pos,Y1=20,Y2=20,StrokeThickness=5,StrokeStartLineCap=PenLineCap.Round,Stroke=hot});
 var thumb=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(4),BorderBrush=hot,Background=Brushes.White};
 Canvas.SetLeft(thumb,pos-10);Canvas.SetTop(thumb,10);scale.Children.Add(thumb); int count=boxes.Skip(1).Count(b=>b.IsChecked==true);
 C<Button>("CustomFlags").Content=custom.Count==0?"Custom FastFlags":"Custom FastFlags ("+custom.Count+")";
 C<TextBlock>("Profile").Text=custom.Count>0?"Custom graphics":count==8?"Lowest graphics":count==0&&api==0&&boxes[0].IsChecked!=true?"Standard graphics":"Custom graphics";
 var actual=Flags();var selected=render.Skip(1).FirstOrDefault(r=>actual.ContainsKey(rendererPrefix+r)&&(bool)actual[rendererPrefix+r]);C<TextBlock>("Summary").Text=actual.Count+" flags selected     /     Renderer  "+(selected??"Auto");
 int i=0;foreach(Button b in C<Panel>("Apis").Children)Paint(b,i++==api);
 foreach(Button b in C<Panel>("Caps").Children)Paint(b,b.Content.ToString()==fps.Text);
 }
 static void Preset(int n){if(n==0)custom.Clear();api=0;if(n==0)C<CheckBox>("Alt").IsChecked=false;for(int i=0;i<9;i++)boxes[i].IsChecked=n==2||(n==1&&(i==2||i==3||i==4));Sync();Tell(n==2?"Level 1 will apply once. You can change it in Roblox.":"Preset selected. Apply or launch to save changes.");}
 static Dictionary<string,object> Flags(){
 var d=new Dictionary<string,object>();var t=boxes.Select(b=>b.IsChecked==true).ToArray();
 // Overall quality belongs to Roblox. Never force FRM quality via FastFlags.
 if(t[1]){d["DFFlagTextureQualityOverrideEnabled"]=true;d["DFIntTextureQualityOverride"]=0;}
 if(t[2])d["FIntDebugForceMSAASamples"]=1;
 if(t[3]){d["FIntFRMMinGrassDistance"]=0;d["FIntFRMMaxGrassDistance"]=0;}
 if(t[4])d["FIntGrassMovementReducedMotionFactor"]=0;
 if(t[5])foreach(string s in new[]{"","L12","L23","L34"})d["DFIntCSGLevelOfDetailSwitchingDistance"+s]=0;
 if(t[6])d["FFlagDebugSkyGray"]=true;
 if(t[7])d["DFFlagDebugPauseVoxelizer"]=true;
 if(t[8])d["DFFlagDisableDPIScale"]=false;
 if(C<CheckBox>("Alt").IsChecked==true)d["FFlagHandleAltEnterFullscreenManually"]=false;
 if(api>0)for(int i=1;i<=3;i++)d["FFlagDebugGraphicsPrefer"+render[i]]=i==api;
 Merge(d);
 return d;
 }
 static string VersionOf(string path){var v=FileVersionInfo.GetVersionInfo(path);var full=(v.FileVersion??"").Replace(", ",".").Replace(",",".");Version parsed;if(Version.TryParse(full,out parsed))return parsed.ToString();return v.FileMajorPart+"."+v.FileMinorPart+"."+v.FileBuildPart+"."+v.FilePrivatePart;}
 static void Scan(string select){
 var files=new List<string>();
 foreach(string dir in new[]{P.Combine(local,@"Roblox\Versions"),P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Roblox\Versions"),P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Roblox\Versions"),P.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"weblauncher\core\roblox"),P.Combine(local,@"Bloxstrap\Versions"),P.Combine(local,@"Voidstrap\RblxVersions"),P.Combine(local,@"Fishstrap\Versions"),P.Combine(local,@"RollaHub\HubClient")}){
 if(Directory.Exists(dir))foreach(string folder in Directory.GetDirectories(dir,"version-*")){var f=P.Combine(folder,"RobloxPlayerBeta.exe");if(File.Exists(f))files.Add(f);}
 }
 if(select!="Newest"&&select!="LIVE"&&File.Exists(select))files.Add(select);
 if(cfg.Choice!="Newest"&&cfg.Choice!="LIVE"&&File.Exists(cfg.Choice))files.Add(cfg.Choice);
 combo.Items.Clear();paths.Clear();paths.Add("Newest");paths.Add("LIVE");
 combo.Items.Add("Automatic   /   Newest installed");combo.Items.Add("LIVE   /   Current official Windows release");
 foreach(var f in files.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(x=>new Version(VersionOf(x)))){
 paths.Add(f);combo.Items.Add(VersionOf(f)+"    /    "+new DirectoryInfo(P.GetDirectoryName(f)).Name);
 }
 if(!paths.Contains(select)){paths.Add(select);combo.Items.Add("Missing   /   "+select);}
 combo.SelectedIndex=paths.IndexOf(select);Info();
 }
 static string Target(){
 if(choice=="Newest")return paths.Skip(2).FirstOrDefault(File.Exists);
 if(choice=="LIVE")return paths.Skip(2).FirstOrDefault(x=>File.Exists(x)&&VersionOf(x)==liveVer&&new DirectoryInfo(P.GetDirectoryName(x)).Name==liveId);
 return File.Exists(choice)?choice:null;
 }
 static string playerStatus="";
 static Task<string> liveRequest;
 static Task<string> LiveRequest(){
  if(liveRequest==null||liveRequest.IsCompleted)liveRequest=Task.Run((Func<string>)LiveData);
  return liveRequest;
 }
 static string PlayerStatus(string installed,string latest){
  Version localVersion,release;
  if(!Version.TryParse(latest,out release))return "LIVE check unavailable";
  if(!Version.TryParse(installed,out localVersion))return "LIVE "+latest+" available";
  return localVersion==release?"Up to date on LIVE":localVersion<release?"Update available  ·  LIVE "+latest:"Newer than LIVE "+latest;
 }
 static async void CheckPlayer(){
  playerStatus="Checking Roblox LIVE…";Info();
  try{
   var data=await LiveRequest();
   var result=json.Deserialize<Dictionary<string,string>>(data);
   var version=result["version"];var id=result["clientVersionUpload"];
   if(string.IsNullOrEmpty(id)||string.IsNullOrEmpty(version))throw new InvalidDataException();
   liveVer=version;liveId=id;playerStatus=null;
  }catch{playerStatus="LIVE check unavailable";}
  Info();
 }
 static void Info(){
 string f=Target();bool live=choice=="LIVE";
 C<TextBlock>("Build").Text=(live?"LIVE   /   ":"")+(f!=null?VersionOf(f):live?(liveId==""?"Check required":liveVer):"Player missing");
 string msg=f??(live&&liveId==""?"Check LIVE to match the official release to an installed build.":"Install Roblox or browse to RobloxPlayerBeta.exe.");
 string status=playerStatus??PlayerStatus(f==null?null:VersionOf(f),liveVer);
 C<TextBlock>("Location").Text=string.IsNullOrEmpty(status)?(f==null?msg:new DirectoryInfo(P.GetDirectoryName(f)).Name):status;C<TextBlock>("Location").ToolTip=msg;C<TextBlock>("Details").Text=msg;
 }
 static string LiveData(){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;var r=WebRequest.Create("https://clientsettings.roblox.com/v2/client-version/WindowsPlayer/channel/LIVE");r.Timeout=9000;using(var resp=r.GetResponse())using(var sr=new StreamReader(resp.GetResponseStream()))return sr.ReadToEnd();}
 static async void Check(Action next){
 win.IsEnabled=false;Tell("Checking the Roblox LIVE channel…");
 try{
 var data=await LiveRequest();
 var result=json.Deserialize<Dictionary<string,string>>(data);
 liveId=result["clientVersionUpload"];liveVer=result["version"];
 playerStatus=null;Scan("LIVE");Tell("LIVE   /   "+liveVer+(Target()==null?" is missing. Update via Get Roblox.":" is installed."));
 }catch(Exception e){liveId=liveVer="";playerStatus="LIVE check unavailable";Info();Tell("LIVE check failed. Choose an installed build or retry. "+e.Message);return;}
 finally{win.IsEnabled=true;}
 if(next!=null)Safe(next);
 }
 const int SettingsLimit=4*1024*1024;
 static string settingsWarning;
 static byte[] ReadPlayerSettings(string path){
 using(var f=File.OpenRead(path)){
 if(f.Length>SettingsLimit)throw new InvalidDataException("Roblox settings are unusually large. Restore a smaller backup or let Roblox recreate the file.");
 using(var r=new BinaryReader(f))return r.ReadBytes((int)f.Length);
 }
 }
 static XmlReader Reader(string text){
 return XmlReader.Create(new StringReader(text),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=SettingsLimit});
 }
 static XmlDocument ParsePlayer(string text){
 var doc=new XmlDocument{XmlResolver=null,PreserveWhitespace=true};
 try{using(var r=Reader(text))doc.Load(r);}
 catch(XmlException e){throw new InvalidDataException("Roblox settings are incomplete. Restore a backup in Settings or let Roblox recreate the file.",e);}
 return doc;
 }
 static string SettingsText(byte[] data){
 try{return new System.Text.UTF8Encoding(false,true).GetString(data).TrimStart('\uFEFF');}
 catch(System.Text.DecoderFallbackException e){throw new InvalidDataException("Roblox settings need UTF-8 encoding.",e);}
 }
 static XmlDocument ReadXml(){
 if(!File.Exists(xml))throw new Exception("Open Roblox once, then close it to initialise Player settings.");
 return ParsePlayer(SettingsText(ReadPlayerSettings(xml)));
 }
 // Roblox uses decimal references for individual UTF-8 bytes. Serializing a DOM
 // converts them to characters that Player encodes again on every save.
 static byte[] PatchPlayer(byte[] data,Dictionary<string,string> edits){
 string text=SettingsText(data);
 var before=ParsePlayer(text);
 var lines=new List<int>{0};
 for(int i=0;i<text.Length;i++){
 if(text[i]=='\r'&&i+1<text.Length&&text[i+1]=='\n')i++;
 if(text[i]=='\r'||text[i]=='\n')lines.Add(i+1);
 }
 var output=new System.Text.StringBuilder();
 int cursor=0,properties=-1;
 var seen=new HashSet<string>();
 using(var reader=Reader(text)){
 while(reader.Read()){
 if(reader.NodeType==XmlNodeType.EndElement&&reader.Depth==properties)properties=-1;
 if(reader.NodeType!=XmlNodeType.Element)continue;
 if(reader.Name=="Properties"&&!reader.IsEmptyElement){properties=reader.Depth;continue;}
 if(properties<0||reader.Depth!=properties+1)continue;
 string key=reader.GetAttribute("name"),value;
 if(key==null||!edits.TryGetValue(key,out value)||!seen.Add(key))continue;
 if(Node(before,key).InnerText==value)continue;
 if(reader.IsEmptyElement||!reader.Read()||reader.NodeType!=XmlNodeType.Text)throw new InvalidDataException("Unsupported Player preference: "+key);
 var info=(IXmlLineInfo)reader;
 int start=lines[info.LineNumber-1]+info.LinePosition-1;
 int end=text.IndexOf('<',start);
 if(end<start||!reader.Read()||reader.NodeType!=XmlNodeType.EndElement)throw new InvalidDataException("Invalid Player preference: "+key);
 output.Append(text,cursor,start-cursor).Append(value);
 cursor=end;
 }
 }
 string result=output.Append(text,cursor,text.Length-cursor).ToString();
 var check=ParsePlayer(result);
 foreach(var edit in edits)if(Node(check,edit.Key).InnerText!=edit.Value)throw new InvalidDataException("Could not update "+edit.Key);
 return Bytes((data.Length>=3&&data[0]==239&&data[1]==187&&data[2]==191?"\uFEFF":"")+result);
 }
 static XmlNode Node(XmlDocument doc,string key){
 var n=doc.SelectSingleNode("//Properties/*[@name='"+key+"']");if(n==null)throw new Exception("Missing Player preference: "+key);return n;
 }
 static void Load(){
 cfg=File.Exists(state)?json.Deserialize<Config>(File.ReadAllText(state)):new Config();
 custom=ParseCustom(json.Serialize(cfg.Custom??new Dictionary<string,object>()),new List<string>());C<CheckBox>("Alt").IsChecked=cfg.Alt;api=cfg.Api;for(int i=0;i<9;i++)boxes[i].IsChecked=i!=0&&cfg.Toggles[i];
 C<CheckBox>("CloseAfter").IsChecked=cfg.Close;
 settingsWarning=null;
 try{if(File.Exists(xml)){var doc=ReadXml();fps.Text=Node(doc,"FramerateCap").InnerText;C<CheckBox>("Full").IsChecked=Node(doc,"Fullscreen").InnerText=="true";}
 else fps.Text="60";}catch(InvalidDataException ex){settingsWarning=ex.Message;fps.Text="60";}
 Scan(cfg.Choice);Sync();
 }
 static void Write(string file,byte[] bytes){
 if(bytes==null){if(File.Exists(file))File.Delete(file);return;}
 Directory.CreateDirectory(P.GetDirectoryName(file));string tmp=file+Guid.NewGuid().ToString("N")+".tmp";
 try{File.WriteAllBytes(tmp,bytes);if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);}finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static byte[] Bytes(string s){return System.Text.Encoding.UTF8.GetBytes(s);}
 static byte[] Before(string f){return File.Exists(f)?File.ReadAllBytes(f):null;}
 static void Commit(Dictionary<string,byte[]> changes){
 var old=changes.Keys.ToDictionary(f=>f,Before);var done=new Stack<string>();
 try{foreach(var p in changes){Write(p.Key,p.Value);done.Push(p.Key);}}
 catch{foreach(string f in done)Write(f,old[f]);throw;}
 }
 static void Idle(){if(Process.GetProcessesByName("RobloxPlayerBeta").Length!=0)throw new Exception("Close Roblox Player before applying or restoring settings.");}
 static string FlagPath(string file){return P.Combine(P.GetDirectoryName(file),"ClientSettings","ClientAppSettings.json");}
 static void ApplyTo(string f){
 int cap;if(!int.TryParse(fps.Text,out cap)||cap<1||cap>5000)throw new Exception("Enter a whole FPS target from 1 to 5000.");
 if(!File.Exists(xml))throw new Exception("Open Roblox once, then close it to initialise Player settings.");
 var source=ReadPlayerSettings(xml);var updated=json.Deserialize<Config>(json.Serialize(cfg));
 updated.Alt=C<CheckBox>("Alt").IsChecked==true;updated.Api=api;updated.Toggles=boxes.Select(b=>b.IsChecked==true).ToArray();updated.Close=C<CheckBox>("CloseAfter").IsChecked==true;updated.Choice=choice;
 var edits=new Dictionary<string,string>{{"FramerateCap",cap.ToString()},{"Fullscreen",C<CheckBox>("Full").IsChecked==true?"true":"false"}};
 // Consume only an explicit request. Old profiles stored the level switch permanently.
 if(updated.Toggles[0])edits["SavedQualityLevel"]="1";
 updated.Toggles[0]=false;
 updated.Quality=null;updated.Custom=new Dictionary<string,object>(custom);
 string file=FlagPath(f);
 var d=File.Exists(file)?json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file)):new Dictionary<string,object>();
 if(d==null)throw new Exception("Invalid ClientAppSettings.json.");
 Dictionary<string,object> orig;
 if(updated.Originals.TryGetValue(file,out orig)){foreach(var item in orig){if(item.Value==null)d.Remove(item.Key);else d[item.Key]=item.Value;}}
 orig=new Dictionary<string,object>();
 foreach(var item in Flags()){orig[item.Key]=d.ContainsKey(item.Key)?d[item.Key]:null;d[item.Key]=item.Value;}
 updated.Originals[file]=orig;
 var changes=new Dictionary<string,byte[]>();
 changes[xml]=PatchPlayer(source,edits);
 if(!source.SequenceEqual(ReadPlayerSettings(xml)))throw new IOException("Roblox settings changed. Try again.");
 if(d.Count!=0||File.Exists(file))changes[file]=Bytes(json.Serialize(d));
 changes[state]=Bytes(json.Serialize(updated));
 foreach(string key in changes.Keys.ToArray()){var bytes=Before(key);if(bytes!=null&&bytes.SequenceEqual(changes[key]))changes.Remove(key);}
 if(changes.Count==0){boxes[0].IsChecked=false;Sync();Tell("Already applied to "+VersionOf(f)+".");return;}
 string dir=P.Combine(root,"Backups",DateTime.UtcNow.ToString("yyyyMMddHHmmssfffffff"));
 Directory.CreateDirectory(dir);
 foreach(string key in changes.Keys){if(File.Exists(key))File.Copy(key,P.Combine(dir,P.GetFileName(key)));}
 File.WriteAllText(P.Combine(dir,"files.json"),json.Serialize(changes.Keys.ToArray()));
 Commit(changes);File.WriteAllText(P.Combine(dir,"saved"),"");cfg=updated;boxes[0].IsChecked=false;Sync();Tell("Applied to "+VersionOf(f)+". Backup saved.");
 }
 static void Undo(){
 string folder=P.Combine(root,"Backups");
 string dir=Directory.Exists(folder)?Directory.GetDirectories(folder).OrderByDescending(x=>x).FirstOrDefault(x=>File.Exists(P.Combine(x,"saved"))):null;
 if(dir==null){Tell("No backup available yet.");return;}
 var files=json.Deserialize<string[]>(File.ReadAllText(P.Combine(dir,"files.json")));
 if(MessageBox.Show(win,"Replace these files with their previous versions? Later edits will be lost.\n\n"+string.Join("\n",files),"Restore backup",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
 Idle();Restore(dir,files);Load();Tell("Previous settings restored.");
 }
 static void Restore(string dir,string[] files){
 if(files.Any(f=>f!=state&&f!=xml&&(!P.IsPathRooted(f)||!f.EndsWith(@"\ClientSettings\ClientAppSettings.json"))))throw new Exception("Invalid backup.");
 if(files.Contains(xml)){
 string saved=P.Combine(dir,P.GetFileName(xml));
 ParsePlayer(SettingsText(ReadPlayerSettings(saved)));
 if(File.Exists(xml)&&new FileInfo(xml).Length>SettingsLimit)throw new InvalidDataException("Move the oversized Roblox settings file to a safe folder before restoring.");
 }
  var pending=files.ToDictionary(f=>f,f=>Before(P.Combine(dir,P.GetFileName(f))));
 byte[] previous;
 if(pending.TryGetValue(state,out previous)&&previous!=null){
 var profile=json.Deserialize<Config>(System.Text.Encoding.UTF8.GetString(previous).TrimStart('\uFEFF'));
 const string oldLock="DFIntDebugFRMQualityLevelOverride";
 foreach(string path in pending.Keys.ToArray()){
 Dictionary<string,object> managed;
 if(!profile.Originals.TryGetValue(path,out managed)||!managed.ContainsKey(oldLock)||managed[oldLock]!=null||pending[path]==null)continue;
 var oldFlags=json.Deserialize<Dictionary<string,object>>(System.Text.Encoding.UTF8.GetString(pending[path]).TrimStart('\uFEFF'));
 if(oldFlags.Remove(oldLock))pending[path]=Bytes(json.Serialize(oldFlags));
 }
 }
 Commit(pending);
 File.Delete(P.Combine(dir,"saved"));
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] class FileInfoTrust{
 public int size=Marshal.SizeOf(typeof(FileInfoTrust));public string path;public IntPtr handle,subject;}
 [StructLayout(LayoutKind.Sequential)] class Trust{
 public int size=Marshal.SizeOf(typeof(Trust));public IntPtr policy,sip;public int ui=2,checks=0,type=1;public IntPtr file;public int action;public IntPtr data,url;public int flags=0x1010,context;public IntPtr signature;}
 [DllImport("wintrust.dll",ExactSpelling=true)]static extern int WinVerifyTrust(IntPtr wnd,ref Guid id,Trust trust);
 static void Verify(string f){
 if(!string.Equals(P.GetFileName(f),"RobloxPlayerBeta.exe",StringComparison.OrdinalIgnoreCase))throw new Exception("Select RobloxPlayerBeta.exe.");
 VerifyPublisher(f);
 }
 static void VerifyPublisher(string f){
 var id=new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");var file=new FileInfoTrust{path=f};
 var ptr=Marshal.AllocHGlobal(file.size);Marshal.StructureToPtr(file,ptr,false);
 try{if(WinVerifyTrust(new IntPtr(-1),ref id,new Trust{file=ptr})!=0)throw new Exception("Windows couldn't verify this Roblox executable. Use Get Roblox for an official copy.");}
 finally{Marshal.DestroyStructure(ptr,typeof(FileInfoTrust));Marshal.FreeHGlobal(ptr);}
 using(var cert=new X509Certificate2(X509Certificate.CreateFromSignedFile(f)))if(cert.GetNameInfo(X509NameType.SimpleName,false)!="Roblox Corporation")throw new Exception("Select a Player signed by Roblox Corporation.");
 }
 static void Run(bool launch){
 Action a=delegate{
 string f=Target();if(f==null){Page(2);throw new Exception("Selected build missing. Use Get Roblox to install or update, then refresh.");}
 Verify(f);
 Idle();ApplyTo(f);
 if(launch){Process.Start(new ProcessStartInfo(f){WorkingDirectory=P.GetDirectoryName(f),UseShellExecute=false});Tell("Started Roblox "+VersionOf(f)+".");if(cfg.Close){if(HasOverlay)win.WindowState=WindowState.Minimized;else win.Close();}}
 };
 if(choice=="LIVE")Check(a);else a();
 }
 static bool browserRelay;
 static void Init(){
 win=(Window)XamlReader.Load(Res("Main.xaml"));win.Icon=BitmapFrame.Create(Res("FiveStrap.ico"));
 win.MaxHeight=SystemParameters.WorkArea.Height;win.MaxWidth=SystemParameters.WorkArea.Width;

 var chrome=new System.Windows.Shell.WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false};
 System.Windows.Shell.WindowChrome.SetWindowChrome(win,chrome);
 Action maximise=()=>win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 Click("Min",()=>win.WindowState=WindowState.Minimized);Click("Max",maximise);Click("Quit",()=>win.Close());
 win.StateChanged+=delegate{C<Button>("Max").Content=win.WindowState==WindowState.Maximized?"\uE923":"\uE922";};
 C<Grid>("TitleBar").MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)maximise();else if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)win.DragMove();};
 var fan=BitmapFrame.Create(Res("Rotor.png"),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
 foreach(string name in new[]{"Hero","GraphicsArt","SettingsArt"})C<System.Windows.Controls.Image>(name).Source=fan;
 C<System.Windows.Controls.Image>("Logo").Source=new IconBitmapDecoder(Res("FiveStrap.ico"),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames.OrderByDescending(z=>z.PixelWidth).First();
 var scale=C<Canvas>("Scale");
 Action<Point> drag=p=>fps.Text=CapAt((p.X-6)/860).ToString();
 scale.MouseLeftButtonDown+=(s,e)=>{scale.CaptureMouse();drag(e.GetPosition(scale));};
 scale.MouseMove+=(s,e)=>{if(scale.IsMouseCaptured)drag(e.GetPosition(scale));};
 scale.MouseLeftButtonUp+=delegate{scale.ReleaseMouseCapture();};
 for(int i=0;i<9;i++){var b=boxes[i]=new CheckBox{Content=names[i]};b.Click+=delegate{Sync();};C<Panel>("Flags").Children.Add(b);}
 string[] caps={"60","120","144","165","240","360"};
 Buttons("Caps",caps,i=>fps.Text=caps[i]);Buttons("Apis",render,i=>{api=i;Sync();});
 C<CheckBox>("Alt").Click+=delegate{Sync();};fps.TextChanged+=delegate{Sync();};combo.SelectionChanged+=delegate{if(combo.SelectedIndex>=0)Info();};
 Click("Home",()=>Page(0));Click("Tune",()=>Page(1));Click("Prefs",()=>Page(2));Click("SelectBuild",()=>Page(2));
 Click("Lowest",()=>Preset(2));Click("Low2",()=>Preset(2));Click("Default",()=>Preset(0));Click("Balanced",()=>Preset(1));
 Click("CustomFlags",Editor);Click("ListFlags",()=>MessageBox.Show(win,Flags().Count==0?"No overrides selected.":string.Join("\n",Flags().Select(p=>p.Key+"   =   "+p.Value)),"FiveStrap  /  Graphics"));
 Click("Scan",()=>Scan(choice));Click("Live",()=>{combo.SelectedIndex=1;Check(null);});
 Click("Browse",()=>{var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Roblox Player|RobloxPlayerBeta.exe"};if(dlg.ShowDialog(win)==true){Verify(dlg.FileName);Scan(dlg.FileName);}});
 Click("Allow",()=>Process.Start("https://devforum.roblox.com/t/3966569"));
 Click("Install",()=>Process.Start("https://www.roblox.com/download"));
 Click("Apply",()=>Run(false));Click("Launch",()=>Run(true));Click("Undo",Undo);
 Load();SetupAutoPlayer();SetupBrowser();SetupOverlay();SetupVisibility();SetupDiscord();SetupUpdates();Page(0);Tell(settingsWarning??(Process.GetProcessesByName("RobloxPlayerBeta").Length==0?"Ready. Apply or launch to save your changes.":"Roblox is open. Close Player before applying changes."));
 }
#if TEST
 static void Test(){
 var original=xml;root=P.Combine(Environment.CurrentDirectory,"test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);xml=P.Combine(root,"settings.xml");File.Copy(original,xml);
 // Ensure the first Apply changes XML so Undo spans the simulated manual edit.
 var seed=PatchPlayer(Before(xml),new Dictionary<string,string>{{"FramerateCap","144"}});
 Write(xml,seed);
 string sample="\uFEFF<roblox>\r\n<Properties><string name=\"CompletedTutorials\">&#195;&#131;&#194;&#130;</string>\r\n<int name=\"FramerateCap\">60</int><bool name=\"Fullscreen\">false</bool></Properties></roblox>";
 var payload=Bytes(sample);
 for(int i=0;i<50;i++)payload=PatchPlayer(payload,new Dictionary<string,string>{{"FramerateCap",i%2==0?"5000":"60"},{"Fullscreen",i%2==0?"true":"false"}});
 if(!payload.SequenceEqual(Bytes(sample)))throw new Exception("Settings bytes changed");
 try{ParsePlayer("<roblox>&#19");throw new Exception("Accepted incomplete settings");}catch(InvalidDataException){}
 var large=P.Combine(root,"oversized");
 using(var temp=File.Create(large))temp.SetLength(SettingsLimit+1);
 try{ReadPlayerSettings(large);throw new Exception("Accepted oversized settings");}catch(InvalidDataException){}
 Console.WriteLine("50 lossless settings edits, incomplete XML and size checks passed.");
 Write(PresenceFile,Bytes(DiscordApp));
 Init();
 if(!Sharing||!presenceTimer.IsEnabled||rpcBusy)throw new Exception("Presence must wait for the UI dispatcher");
 C<CheckBox>("DiscordOn").IsChecked=false;
 C<CheckBox>("DiscordOn").RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
 if(Sharing||presenceTimer.IsEnabled)throw new Exception("Presence did not stop");
 Console.WriteLine("Saved Discord preference waits for dispatcher startup.");
 Console.WriteLine("Found "+(paths.Count-2)+" builds. "+Target());Verify(Target());Console.WriteLine("Signature verified.");
 var result=json.Deserialize<Dictionary<string,string>>(Environment.GetEnvironmentVariable("FIVE_FIXTURE")??LiveData());liveId=result["clientVersionUpload"];liveVer=result["version"];Scan("LIVE");Console.WriteLine("LIVE: "+liveVer+" => "+Target());if(Target()==null)throw new Exception("LIVE matching failed");
 win.Measure(new Size(960,716));win.Arrange(new Rect(0,0,960,716));win.UpdateLayout();
 for(int i=0;i<3;i++){Page(i);var view=(FrameworkElement)win.Content;view.Measure(new Size(940,670));view.Arrange(new Rect(0,0,940,670));view.UpdateLayout();var b=new RenderTargetBitmap(940,670,96,96,PixelFormats.Pbgra32);b.Render(view);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var s=File.Create("preview"+i+".png"))enc.Save(s);}
 Preset(2);api=2;C<CheckBox>("Alt").IsChecked=true;if(Flags().Count!=17)throw new Exception("Flag coverage");C<CheckBox>("Alt").IsChecked=false;
 TestOverlay();MeterTest();TestVisibility();TestUpdates();TestBrowser();TestPresence();var exe=P.Combine(root,"RobloxPlayerBeta.exe");File.Copy(Assembly.GetExecutingAssembly().Location,exe);var file=FlagPath(exe);Write(file,Bytes("{\"Other\":1,\"FIntFRMMinGrassDistance\":12}"));
 for(int n=1;n<=5000;n++)if(CapAt(CapPosition(n))!=n)throw new Exception("FPS slider mismatch");
 fps.Text="5001";bool rejected=false;try{ApplyTo(exe);}catch(Exception){rejected=true;}
 if(!rejected)throw new Exception("Accepted invalid cap");
 Preset(2);fps.Text="5000";ApplyTo(exe);
 if(Flags().Count!=13||Node(ReadXml(),"FramerateCap").InnerText!="5000"||Node(ReadXml(),"SavedQualityLevel").InnerText!="1"||!File.ReadAllText(file).Contains("Other"))throw new Exception("Apply failed");
 Load();if(api!=0||fps.Text!="5000"||Flags().Count!=13)throw new Exception("Profile load failed"); const string pin="DFIntDebugFRMQualityLevelOverride";
 if(File.ReadAllText(file).Contains(pin)||boxes[0].IsChecked==true)throw new Exception("Persistent override");
 var edit=ReadXml();Node(edit,"SavedQualityLevel").InnerText="7";edit.Save(xml);
 ApplyTo(exe);Load();ApplyTo(exe);
 if(Node(ReadXml(),"SavedQualityLevel").InnerText!="7")throw new Exception("Relaunch reset user quality");
 var legacy=json.Deserialize<Config>(File.ReadAllText(state));legacy.Toggles[0]=true;legacy.Quality="5";legacy.Originals[file][pin]=null;
 var pinned=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));pinned[pin]=1;
 File.WriteAllText(file,json.Serialize(pinned));File.WriteAllText(state,json.Serialize(legacy));
 Load();ApplyTo(exe);
 if(Node(ReadXml(),"SavedQualityLevel").InnerText!="7"||File.ReadAllText(file).Contains(pin)||!File.ReadAllText(file).Contains("Other")||cfg.Originals[file].ContainsKey(pin))throw new Exception("Old profile migration failed");
 Preset(0);ApplyTo(exe);
 if(Node(ReadXml(),"SavedQualityLevel").InnerText!="7")throw new Exception("Clearing flags reset quality");
 Console.WriteLine("One-shot level, relaunch, legacy migration and manual quality preservation passed.");
 if(!File.ReadAllText(file).Contains(":12"))throw new Exception("Reset failed");TestCustom(exe,file);
 foreach(var dir in Directory.GetDirectories(P.Combine(root,"Backups")).OrderByDescending(x=>x))Restore(dir,json.Deserialize<string[]>(File.ReadAllText(P.Combine(dir,"files.json"))));
 if(!seed.SequenceEqual(Before(xml))||File.Exists(state)||!File.ReadAllText(file).Contains(":12"))throw new Exception("Undo failed");
 Console.WriteLine("Apply/reset/undo passed.");
 if(Environment.GetEnvironmentVariable("CHECK_WINDOW")=="yes"){
 win.ShowActivated=false;win.ShowInTaskbar=false;win.Opacity=0;win.Show();UpdateKeys(3);Console.WriteLine("Shortcut registration mask "+registered+" / 14");UpdateKeys(0);if(registered!=0)throw new Exception("Key cleanup");Editor();if(custom.Count!=2)throw new Exception("Dialog staging failed");
 foreach(var name in new[]{"Home","Tune","Prefs","Home"}){
 C<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 var frame=new System.Windows.Threading.DispatcherFrame();var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(360)};
 delay.Tick+=delegate{delay.Stop();frame.Continue=false;};delay.Start();System.Windows.Threading.Dispatcher.PushFrame(frame);
 }
 if(activePage!=0||C<Panel>("Dashboard").Visibility!=Visibility.Visible||C<Panel>("Settings").Visibility!=Visibility.Collapsed||C<Panel>("Options").Visibility!=Visibility.Collapsed)throw new Exception("Nav fault");
 C<Button>("Quit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Console.WriteLine("Window navigation and shutdown passed.");
 }
 }
#endif
 [STAThread]static void Main(string[] args){
 if(args.Length>0&&args[0]=="--frames"){ReadFrames(args);return;}
#if TEST
 if(args.Length==1 && args[0]=="--check-presence"){
  ResolveGame("1818");Console.WriteLine(gameName+" "+gameUrl+" "+gameArt);
  if(DiscordApp.Length>0)using(var test=new DiscordLink()){test.Connect(DiscordApp);Console.WriteLine("Discord handshake passed.");}
  return;
 }
 if(args.Length==1 && args[0]=="--verify-update"){VerifyPublished();return;}
 Test();
#else
 try{
 bool browser=args.Length>0&&args[0]=="--browser";
 if(browser&&(args.Length!=2||!GameLink(args[1])))throw new ArgumentException("Invalid Roblox launch link.");
 bool first;
 using(var presence=new System.Threading.Mutex(false,@"Local\FiveStrap.Launcher",out first)){
  browserRelay=browser&&!first;
  var app=new Application();Init();
  if(browser){
   win.WindowState=WindowState.Minimized;win.ShowInTaskbar=false;
   win.Loaded+=delegate{
    string link=args[1];args[1]=null;
    OpenBrowserGame(link);
   };
  }
  app.Run(win);
 }
 }catch(Exception e){MessageBox.Show(e.Message,"FiveStrap");}
#endif
 }
}
