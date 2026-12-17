using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
public partial class Five {
 static Dictionary<string,object> custom=new Dictionary<string,object>();
 const string rendererPrefix="FFlagDebugGraphicsPrefer";
 static readonly HashSet<string> allowedKeys=new HashSet<string>(new[]{
 "DFIntCSGLevelOfDetailSwitchingDistance","DFIntCSGLevelOfDetailSwitchingDistanceL12",
 "DFIntCSGLevelOfDetailSwitchingDistanceL23","DFIntCSGLevelOfDetailSwitchingDistanceL34",
 "FFlagHandleAltEnterFullscreenManually","DFFlagTextureQualityOverrideEnabled","DFIntTextureQualityOverride",
 "FIntDebugForceMSAASamples","DFFlagDisableDPIScale","FFlagDebugGraphicsPreferD3D11","FFlagDebugSkyGray",
 "DFFlagDebugPauseVoxelizer","FIntFRMMaxGrassDistance","FIntFRMMinGrassDistance",
 "FFlagDebugGraphicsPreferVulkan","FFlagDebugGraphicsPreferOpenGL","FIntGrassMovementReducedMotionFactor"});
 static string Pretty(Dictionary<string,object> set){
 if(set.Count==0)return "{}";
 return "{\r\n"+string.Join(",\r\n",set.Select(kv=>"  "+json.Serialize(kv.Key)+": "+json.Serialize(kv.Value)))+"\r\n}";
 }
 static Dictionary<string,object> ParseCustom(string input,List<string> skipped){
 if(input.Length>262144)throw new Exception("Paste less than 256 KB at a time.");
 string s=input.Trim().TrimStart('\uFEFF').Trim();
 if(!s.StartsWith("{")||!s.EndsWith("}"))throw new Exception("Paste one JSON object enclosed in braces.");
 var output=new Dictionary<string,object>();var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 int index=1;
 var token=new Regex(@"\G\s*""([a-zA-Z0-9_]+)""\s*:\s*(""(?:[^""\\\r\n]|\\.)*""|true|false|null|-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)\s*([,}])",RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1));
 if(s.Substring(1,s.Length-2).Trim()=="")return output;
 while(index<s.Length){
 var m=token.Match(s,index);
 if(!m.Success)throw new Exception("Invalid flag or missing comma near character "+(index+1)+". Use double quotes for names.");
 string key=m.Groups[1].Value,raw=m.Groups[2].Value;index+=m.Length;
 if(!keys.Add(key))throw new Exception("Duplicate flag: "+key);
 if(m.Groups[3].Value=="}"&&index!=s.Length)throw new Exception("Unexpected content after closing brace.");
 if(!allowedKeys.Contains(key)){skipped.Add(key+"  —  "+(key=="DFIntDebugFRMQualityLevelOverride"?"locks the graphics slider":"outside the supported list"));continue;}
 string value=raw.StartsWith("\"")?json.Deserialize<string>(raw):raw;
 if(key.StartsWith("FFlag")||key.StartsWith("DFFlag")){
 bool flag;if(!bool.TryParse(value,out flag))throw new Exception(key+" requires true or false.");output[key]=flag;
 }else{
 int n;if(!int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out n))throw new Exception(key+" requires a whole number.");output[key]=n;
 }
 }
 if(output.Count(k=>k.Key.StartsWith(rendererPrefix)&&(bool)k.Value)>1)throw new Exception("Choose only one preferred graphics API.");
 return output;
 }
 static void Merge(Dictionary<string,object> d){
 if(custom.Any(k=>k.Key.StartsWith(rendererPrefix)&&(bool)k.Value))
 foreach(string name in render.Skip(1))d[rendererPrefix+name]=false;
 foreach(var item in custom)d[item.Key]=item.Value;
 }
 static void Editor(){
 var dialog=(Window)XamlReader.Load(Res("Flags.xaml"));dialog.Owner=win;dialog.Icon=win.Icon;
 dialog.Resources.MergedDictionaries.Add(win.Resources);dialog.MaxHeight=SystemParameters.WorkArea.Height;dialog.MaxWidth=SystemParameters.WorkArea.Width;
 var input=(TextBox)dialog.FindName("Input");var report=(TextBlock)dialog.FindName("Report");
 var preview=(TextBox)dialog.FindName("Result");var use=(Button)dialog.FindName("Use");
 Dictionary<string,object> parsed=null;
 Action validate=delegate{
 try{
 var skipped=new List<string>();parsed=ParseCustom(input.Text,skipped);
 report.Text=parsed.Count+" accepted    /    "+skipped.Count+" skipped";
 preview.Text=Pretty(parsed)+(skipped.Count==0?"":"\r\n\r\nSKIPPED\r\n"+string.Join("\r\n",skipped));
 use.IsEnabled=parsed.Count!=0||skipped.Count==0;
 report.Foreground=Ink(skipped.Count==0?"#90E4B4":"#FFA55C");
 }catch(Exception ex){parsed=null;use.IsEnabled=false;report.Text="Check your JSON";report.Foreground=Ink("#FF8B77");preview.Text=ex.Message;}
 };
 input.TextChanged+=delegate{validate();};input.Text=Pretty(custom);
 ((Button)dialog.FindName("Paste")).Click+=delegate{try{input.Text=Clipboard.GetText();input.Focus();}catch{report.Text="Clipboard unavailable. Try Ctrl+V.";}};
 ((Button)dialog.FindName("Clear")).Click+=delegate{input.Text="{}";input.Focus();input.SelectAll();};
 ((Button)dialog.FindName("Cancel")).Click+=delegate{dialog.DialogResult=false;};
 use.Click+=delegate{if(parsed!=null)dialog.DialogResult=true;};
 dialog.ContentRendered+=delegate{input.Focus();input.SelectAll();};
#if TEST
 if(Environment.GetEnvironmentVariable("CHECK_WINDOW")=="yes"){
 dialog.ShowActivated=false;dialog.Opacity=0;
 dialog.ContentRendered+=delegate{
 input.Text="{\r\n  \"FFlagDebugSkyGray\": true,\r\n  \"DFIntTextureQualityOverride\": 0,\r\n  \"DFIntDebugFRMQualityLevelOverride\": 1\r\n}";
 dialog.UpdateLayout();
 var v=(FrameworkElement)dialog.Content;var image=new System.Windows.Media.Imaging.RenderTargetBitmap(824,510,96,96,PixelFormats.Pbgra32);image.Render(v);
 var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));using(var stream=System.IO.File.Create("editor.png"))enc.Save(stream);
 if(!use.IsEnabled||parsed.Count!=2)throw new Exception("Editor parse fault");use.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
 }
#endif
 if(dialog.ShowDialog()==true){custom=parsed;Sync();Tell("Custom flags staged. Apply or launch to save.");}
 }
#if TEST
 static void TestCustom(string exe,string file){
 var skipped=new List<string>();
 custom=ParseCustom("{\"DFIntTextureQualityOverride\":\"2\",\"FFlagDebugSkyGray\":\"False\",\"Unknown\":1,\"DFIntDebugFRMQualityLevelOverride\":1}",skipped);
 if(custom.Count!=2||skipped.Count!=2)throw new Exception("Filter failed");
 foreach(string bad in new[]{"[1]","{bad}","{\"FFlagDebugSkyGray\":23}","{\"FFlagDebugSkyGray\":true,}","{\"FIntFRMMinGrassDistance\":5,\"FIntFRMMinGrassDistance\":4}","{\"FFlagDebugGraphicsPreferVulkan\":true,\"FFlagDebugGraphicsPreferD3D11\":true}"}){
 bool rejected=false;try{ParseCustom(bad,new List<string>());}catch{rejected=true;}if(!rejected)throw new Exception("Bad input accepted");
 }
 ApplyTo(exe);Load();if(custom.Count!=2||(int)Flags()["DFIntTextureQualityOverride"]!=2)throw new Exception("Custom reload failed");
 var data=json.Deserialize<Dictionary<string,object>>(System.IO.File.ReadAllText(file));
 if(data.ContainsKey("DFIntDebugFRMQualityLevelOverride")||data.ContainsKey("Unknown")||(bool)data["FFlagDebugSkyGray"])throw new Exception("Import failed");
 Preset(0);ApplyTo(exe);if(System.IO.File.ReadAllText(file).Contains("FFlagDebugSkyGray"))throw new Exception("Custom clear failed");
 Console.WriteLine("Custom JSON validation, filtering, persistence and clearing passed.");
 }
#endif
}

