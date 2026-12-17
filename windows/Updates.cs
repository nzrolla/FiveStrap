using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

public partial class Five {
 const string asset="FiveStrap-1.6.exe";
 const string endpoint="https://api.github.com/repos/nzrolla/FiveStrap/releases/latest";
 public class ReleaseInfo {
  public string tag_name,body;
  public bool draft,prerelease;
  public AssetInfo[] assets;
 }
 public class AssetInfo { public string browser_download_url,digest; public long size; }
 class Package { public byte[] bytes; public Version version; }
 static Package staged;
 static bool querying;
 static int preference;
 static readonly DispatcherTimer updateClock=new DispatcherTimer();
 static string ReadResource(string name){using(var reader=new StreamReader(Res(name)))return reader.ReadToEnd().Trim();}
 static bool Signed(string message,string proof){
  var der=Convert.FromBase64String(ReadResource("update-key.txt"));
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;
   rsa.ImportParameters(new RSAParameters{Modulus=der.Skip(9).Take(384).ToArray(),Exponent=new byte[]{1,0,1}});
   return rsa.VerifyData(Encoding.ASCII.GetBytes(message),"SHA256",Convert.FromBase64String(proof));
  }
 }
 static byte[] FetchUpdate(string url,int max){
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.UserAgent="FiveStrap-Windows";req.Timeout=req.ReadWriteTimeout=45000;
  req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  using(var res=(HttpWebResponse)req.GetResponse())
  using(var stream=res.GetResponseStream())
  using(var buffer=new MemoryStream()){
   if(res.StatusCode!=HttpStatusCode.OK||res.ResponseUri.Scheme!="https"||res.ContentLength>max)throw new IOException();
   byte[] block=new byte[65536];int n;
   while((n=stream.Read(block,0,block.Length))>0){
    if(buffer.Length+n>max)throw new IOException();
    buffer.Write(block,0,n);
   }
   return buffer.ToArray();
  }
 }
 static Version Candidate(ReleaseInfo r,Version current){
  if(r.draft||r.prerelease||!Regex.IsMatch(r.tag_name??"",@"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z"))return null;
  var version=new Version(r.tag_name.Substring(1));
  return version>current?version:null;
 }
 static Package Latest(Version current){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var r=new JavaScriptSerializer().Deserialize<ReleaseInfo>(Encoding.UTF8.GetString(FetchUpdate(endpoint,1048576)));
  var v=Candidate(r,current);if(v==null)return null;
  string url="https://github.com/nzrolla/FiveStrap/releases/download/"+r.tag_name+"/"+asset;
  var a=r.assets.Single(x=>x.browser_download_url==url);
  var proof=Regex.Match(r.body??"","<!-- fivestrap-win:([a-zA-Z0-9+/]{512}) -->");
  if(a.size<1||a.size>67108864||!Regex.IsMatch(a.digest??"",@"\Asha256:[a-f0-9]{64}\z")||!proof.Success||
      !Signed("FiveStrap|"+r.tag_name+"|"+asset+"|"+a.digest.Substring(7),proof.Groups[1].Value))throw new InvalidDataException();
  var data=FetchUpdate(url,(int)a.size);
  using(var sha=SHA256.Create()){
   if(data.Length!=a.size||"sha256:"+BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant()!=a.digest)throw new InvalidDataException();
  }
  return new Package{bytes=data,version=v};
 }
 static void SwapFiles(string target,string next,string backup){
  File.Move(target,backup);
  try{File.Move(next,target);}
  catch{File.Move(backup,target);throw;}
 }
 static void InstallUpdate(string path,Package pkg){
  string tmp=path+"."+Guid.NewGuid().ToString("N");
  try{
   using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){file.Write(pkg.bytes,0,pkg.bytes.Length);file.Flush(true);}
   if(AssemblyName.GetAssemblyName(tmp).Version.ToString(3)!=pkg.version.ToString())throw new InvalidDataException();
   if(AssemblyName.GetAssemblyName(path).Version>=pkg.version)return;
   SwapFiles(path,tmp,tmp+".bak");
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void UpdateStatus(string s){
  var label=C<TextBlock>("UpdateState");label.Text=s;label.ToolTip=s;
 }
 static async void CheckUpdates(bool manual){
  if(querying||staged!=null||(!manual&&C<CheckBox>("AutoUpdates").IsChecked!=true))return;
  querying=true;int generation=preference;UpdateStatus("Checking GitHub...");
  try{
   var result=await Task.Run(()=>Latest(Assembly.GetExecutingAssembly().GetName().Version));
   if(generation!=preference)return;
   staged=result;UpdateStatus(result==null?"Up to date":"v"+result.version+" ready. Quit to install.");
  }catch(InvalidDataException){if(generation==preference)UpdateStatus("Update verification failed.");}
  catch{if(generation==preference)UpdateStatus("Check failed. Try again later.");}
  finally{querying=false;}
 }
 static void SetupUpdates(){
  var box=C<CheckBox>("AutoUpdates");var file=Path.Combine(root,"updates-off");
  box.IsChecked=!File.Exists(file);
  box.Click+=delegate{Safe(delegate{
   bool on=box.IsChecked==true;
   try{Directory.CreateDirectory(root);if(on)File.Delete(file);else File.WriteAllText(file,"off");}
   catch{box.IsChecked=!on;throw;}
   preference++;staged=null;UpdateStatus(on?"Enabled":"Off");
   if(on)CheckUpdates(false);
  });};
  Click("CheckNow",()=>{CheckPlayer();CheckUpdates(true);});
#if !TEST
  win.Loaded+=delegate{if(!browserRelay){CheckPlayer();CheckUpdates(false);}};
  updateClock.Interval=TimeSpan.FromHours(4);updateClock.Tick+=delegate{CheckUpdates(false);};updateClock.Start();
  win.Closed+=delegate{
   updateClock.Stop();if(staged==null)return;
   try{InstallUpdate(Assembly.GetExecutingAssembly().Location,staged);}
   catch{MessageBox.Show("Update failed. Check that the launcher folder is writable and try again.","FiveStrap");}
  };
#endif
 }
#if TEST
 static void VerifyPublished(){
  var pkg=Latest(new Version("1.6.0"));
  if(pkg==null)throw new Exception("No published update");
  Console.WriteLine("Verified signed download "+pkg.version+" bytes "+pkg.bytes.Length);
 }
 static void TestUpdates(){
  if(!PlayerStatus("0.9.1","0.10.1").StartsWith("Update")||!PlayerStatus("0.10.1","0.10.1").StartsWith("Up to date")||!PlayerStatus("0.11.1","0.10.1").StartsWith("Newer"))throw new Exception("LIVE comparison failed");
  var proof=ReadResource("update-test.txt");var msg="FiveStrap|v1.6.1|test|"+new string('0',64);
  var v=new Version("1.6.1.0");
  if(!Signed(msg,proof)||Signed(msg+"x",proof)||Candidate(new ReleaseInfo{tag_name="v1.6.1"},v)!=null||
     Candidate(new ReleaseInfo{tag_name="v2.0.0",prerelease=true},v)!=null||Candidate(new ReleaseInfo{tag_name="v1.6.2"},v)==null)throw new Exception("Update verification failed");
  string a=Path.Combine(root,"current"),b=a+".new",c=a+".bak";
  File.WriteAllText(a,"old");File.WriteAllText(b,"new");SwapFiles(a,b,c);
  try{SwapFiles(a,b,b+".bak");throw new Exception("Missing file accepted");}catch(FileNotFoundException){}
  if(File.ReadAllText(a)!="new"||File.ReadAllText(c)!="old")throw new Exception("Rollback failed");
  Console.WriteLine("Update verification, version, swap and rollback passed.");
 }
#endif
}
