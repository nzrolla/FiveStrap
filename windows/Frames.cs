using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Linq;

sealed class FrameReader : IDisposable {
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]static extern uint StartTraceW(out ulong session,string name,IntPtr props);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]static extern uint ControlTraceW(ulong handle,string name,IntPtr p,uint action);
 [DllImport("advapi32.dll")]static extern uint EnableTraceEx2(ulong h,ref Guid provider,uint on,byte level,ulong any,ulong all,uint timeout,IntPtr args);
 [DllImport("advapi32.dll")]static extern ulong OpenTraceW(IntPtr trace);
 [DllImport("advapi32.dll")]static extern uint ProcessTrace(ulong[] handles,uint n,IntPtr start,IntPtr end);
 [DllImport("advapi32.dll")]static extern uint CloseTrace(ulong h);
 [DllImport("advapi32.dll",ExactSpelling=true)]static extern uint QueryAllTracesW([In] IntPtr[] properties,uint count,out uint found);
 delegate void Handler(IntPtr record);
 Handler callback; IntPtr props,log,name;
 ulong session,handle=ulong.MaxValue;
 Task thread;
 Guid dxgi=new Guid("ca11c036-0102-4a2d-a6ad-f03cfed5d3c9");
 readonly string label="FiveStrap-"+Process.GetCurrentProcess().Id;
 int target;
 readonly Dictionary<long,Queue<long>> streams=new Dictionary<long,Queue<long>>();
 static IntPtr Buffer(int size){var p=Marshal.AllocHGlobal(size);Marshal.Copy(new byte[size],0,p,size);return p;}
 public void Target(int pid){lock(streams){if(pid!=target){streams.Clear();target=pid;}}}
 // ETW sessions can outlive the process when Windows or an updater kills it.
 // Do not take over a live reader, including another user's launcher.
 internal static bool Abandoned(string logger){
 const string prefix="FiveStrap-";
 int pid;
 if(!logger.StartsWith(prefix,StringComparison.Ordinal)||
    !int.TryParse(logger.Substring(prefix.Length),out pid)||pid<=0||logger!=prefix+pid)return false;
 try{using(var owner=Process.GetProcessById(pid)){return false;}}
 catch(ArgumentException){return true;}
 catch(SystemException){return false;}
 }
 internal static void ReapAbandoned(){
 // x64 EVENT_TRACE_PROPERTIES plus room for both ETW names.
 const int size=4224;
 var list=new IntPtr[128];
 var block=Buffer(size*list.Length);
 try{
 for(int i=0;i<list.Length;i++){
 var p=list[i]=IntPtr.Add(block,i*size);
 Marshal.WriteInt32(p,0,size);
 Marshal.WriteInt32(p,116,120);
 Marshal.WriteInt32(p,112,2168);
 }
 uint count;
 uint rc=QueryAllTracesW(list,(uint)list.Length,out count);
 if(rc!=0&&rc!=234)return;
 for(int i=0;i<list.Length&&i<count;i++){
 var p=list[i];
 // Windows can add high mode flags (e.g. 0x400000) to our real-time session.
 if(Marshal.ReadInt32(p,48)!=16||(Marshal.ReadInt32(p,64)&0xffff)!=0x100||Marshal.ReadInt32(p,68)!=1)continue;
 int at=Marshal.ReadInt32(p,116);
 if(at<120||at>size-48)continue;
 var name=Marshal.PtrToStringUni(IntPtr.Add(p,at),24).Split('\0')[0];
 if(!Abandoned(name))continue;
 var stop=Buffer(size);
 try{
 Marshal.WriteInt32(stop,0,size);
 ControlTraceW(0,name,stop,1);
 }finally{Marshal.FreeHGlobal(stop);}
 }
 }finally{Marshal.FreeHGlobal(block);}
 }
 public uint Start(){
 ReapAbandoned();
 props=Buffer(1024);
 // x64 EVENT_TRACE_PROPERTIES: QPC clock, traced GUID, real-time delivery.
 Marshal.WriteInt32(props,0,1024);Marshal.WriteInt32(props,40,1);Marshal.WriteInt32(props,44,0x20000);
 Marshal.WriteInt32(props,48,16);Marshal.WriteInt32(props,64,0x100);Marshal.WriteInt32(props,68,1);Marshal.WriteInt32(props,116,120);
 uint rc=StartTraceW(out session,label,props);if(rc!=0){session=0;return rc;}
 rc=EnableTraceEx2(session,ref dxgi,1,5,2,0,1000,IntPtr.Zero);if(rc!=0)return rc;
 // x64 EVENT_TRACE_LOGFILEW, raw QPC timestamps and EVENT_RECORD callbacks.
 log=Buffer(448);name=Marshal.StringToHGlobalUni(label);callback=Receive;
 Marshal.WriteIntPtr(log,8,name);Marshal.WriteInt32(log,28,0x10001100);Marshal.WriteIntPtr(log,424,Marshal.GetFunctionPointerForDelegate(callback));
 handle=OpenTraceW(log);if(handle==ulong.MaxValue)return 6;
 var handles=new[]{handle};thread=Task.Factory.StartNew(()=>ProcessTrace(handles,1,IntPtr.Zero,IntPtr.Zero),TaskCreationOptions.LongRunning);return 0;
 }
 void Receive(IntPtr r){
 int pid=Marshal.ReadInt32(r,12);if(pid!=target||pid==0)return;
 short id=Marshal.ReadInt16(r,40);if(id!=42&&id!=55)return;
 int offset=(Marshal.ReadInt16(r,4)&32)!=0?4:8;
 if(Marshal.ReadInt16(r,86)<offset+4)return;
 var data=Marshal.ReadIntPtr(r,96);if(data==IntPtr.Zero||(Marshal.ReadInt32(data,offset)&1)!=0)return;
 long swap=offset==8?Marshal.ReadInt64(data):Marshal.ReadInt32(data);
 Add(pid,swap,Marshal.ReadInt64(r,16));
 }
 public void Add(int pid,long swap,long now){
 lock(streams){
 if(pid!=target)return;
 Queue<long> q;if(!streams.TryGetValue(swap,out q)){if(streams.Count>48)streams.Clear();streams[swap]=q=new Queue<long>();}
 if(q.Count>0&&now<q.Peek())q.Clear();
 q.Enqueue(now);while(q.Count>0&&now-q.Peek()>Stopwatch.Frequency)q.Dequeue();
 }}
 public int Read(){
 lock(streams){
 long now=Stopwatch.GetTimestamp();double peak=0;
 foreach(var q in streams.Values){
 if(q.Count<3)continue;long last=q.Last(),span=last-q.Peek();
 if(now-last>Stopwatch.Frequency*2||span<Stopwatch.Frequency/4)continue;
 peak=Math.Max(peak,(q.Count-1)*(double)Stopwatch.Frequency/span);
 }return (int)Math.Round(peak);
 }}
 public void Dispose(){
 if(session!=0){ControlTraceW(session,null,props,1);session=0;}
 if(handle!=ulong.MaxValue){CloseTrace(handle);handle=ulong.MaxValue;}
 if(thread!=null&&!thread.Wait(2000))return;
 Marshal.FreeHGlobal(props);Marshal.FreeHGlobal(log);Marshal.FreeHGlobal(name);
 GC.KeepAlive(callback);
 }
}
public partial class Five{
 static Window counter;static TextBlock number;
 static DispatcherTimer fpsTimer;
 static Process helper;static MemoryMappedFile shared;static MemoryMappedViewAccessor channel;
 static FrameReader localFrames;
 static DateTime waitingSince;static bool warnedFrames;
 static int lastPid;static bool moving;static Point offset,origin;static double spanX,spanY;
 static bool HasOverlay{get{return prefs.Enabled||prefs.Counter||Sharing;}}
 static bool IsPlayer(int id){try{using(var p=Process.GetProcessById(id))return p.ProcessName.Equals("RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 static void ReadFrames(string[] args){
 int parent;Guid key;
 if(args.Length!=3||!int.TryParse(args[1],out parent)||!Guid.TryParseExact(args[2],"N",out key))return;
 try{using(var owner=Process.GetProcessById(parent)){
 if(!string.Equals(owner.MainModule.FileName,Process.GetCurrentProcess().MainModule.FileName,StringComparison.OrdinalIgnoreCase))return;
 using(var mem=MemoryMappedFile.OpenExisting("FiveStrap"+key.ToString("N")))
 using(var view=mem.CreateViewAccessor(0,16))
 using(var read=new FrameReader()){
 uint rc=read.Start();view.Write(8,rc==0?1:-(int)rc);if(rc!=0)return;
 while(!owner.HasExited&&view.ReadInt32(12)==0){
 int target=view.ReadInt32(0);read.Target(target>0&&IsPlayer(target)?target:0);
 view.Write(4,read.Read());Thread.Sleep(200);
 }
 }}}catch{}
 }
 static void EndFrames(){
 fpsTimer.Stop();if(counter.IsVisible)counter.Hide();
 if(localFrames!=null){localFrames.Dispose();localFrames=null;}
 if(channel!=null){channel.Write(12,1);channel.Dispose();shared.Dispose();channel=null;}
 if(helper!=null){helper.Dispose();helper=null;}lastPid=0;
 }
 static void StartFrames(){
 localFrames=new FrameReader();uint rc=localFrames.Start();
 if(rc!=0){
 localFrames.Dispose();localFrames=null;
 if(rc!=5)throw new Exception("Windows frame tracking unavailable ("+rc+").");
 var key=Guid.NewGuid().ToString("N");
 shared=MemoryMappedFile.CreateNew("FiveStrap"+key,16);channel=shared.CreateViewAccessor();
 var p=Process.GetCurrentProcess();
 helper=Process.Start(new ProcessStartInfo(p.MainModule.FileName,"--frames "+p.Id+" "+key){UseShellExecute=true,Verb="runas"});
 }
 fpsTimer.Start();Tell("FPS counter enabled. Use Direct3D 11 if no reading appears.");
 }
 static void FramesFailed(string text){
 EndFrames();prefs.Counter=false;C<CheckBox>("FrameMeter").IsChecked=false;try{SaveOverlay();}catch{}Tell(text);
 C<CheckBox>("CloseAfter").Content=HasOverlay?"Minimise FiveStrap after launch":"Close FiveStrap after launch";
 }
#if TEST
 static void MeterTest(){
 number.Text="240";
 var v=(FrameworkElement)counter.Content;v.Measure(new Size(118,40));v.Arrange(new Rect(0,0,118,40));v.UpdateLayout();
 var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(118,40,96,96,PixelFormats.Pbgra32);bitmap.Render(v);
 var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using(var file=File.Create("meter.png"))png.Save(file);
 prefs.Fx=.35;prefs.Fy=.62;SaveOverlay();var copy=json.Deserialize<Preferences>(File.ReadAllText(OverlayFile));
 if(copy.Fx!=.35||copy.Fy!=.62)throw new Exception("Frame position not saved");
 C<Button>("ResetMeter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 if(prefs.Fx!=-1||prefs.Fy!=-1)throw new Exception("Reset failed");
 if(FrameReader.Abandoned("FiveStrap-"+Process.GetCurrentProcess().Id)||FrameReader.Abandoned("Other-2147483647")||
    FrameReader.Abandoned("FiveStrap-0")||FrameReader.Abandoned("FiveStrap-12-extra")||!FrameReader.Abandoned("FiveStrap-2147483647"))throw new Exception("Unsafe trace cleanup");
 var test=new FrameReader();test.Target(77);long now=Stopwatch.GetTimestamp();
 for(int i=0;i<=144;i++){test.Add(77,1,now-Stopwatch.Frequency+i*Stopwatch.Frequency/144);test.Add(98,2,now);}
 if(test.Read()!=144)throw new Exception("FPS sample inaccurate");
 Console.WriteLine("Position, reset, PID filter and 144 FPS clock passed.");
 RollLine("Test");Pulse(O<Button>("Lyrics"));
 if(Environment.GetEnvironmentVariable("TEST_FRAMES")!="yes")return;
 string name=Guid.NewGuid().ToString("N");
 using(var map=MemoryMappedFile.CreateNew("FiveStrap"+name,16))
 using(var view=map.CreateViewAccessor()){
 view.Write(0,Process.GetProcessesByName("RobloxPlayerBeta")[0].Id);
 using(var p=Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--frames "+Process.GetCurrentProcess().Id+" "+name){UseShellExecute=false})){
 try{
 for(int i=0;i<25&&view.ReadInt32(4)==0&&!p.HasExited;i++)Thread.Sleep(200);
 Console.WriteLine("Helper state "+view.ReadInt32(8)+" / live FPS "+view.ReadInt32(4));
 if(view.ReadInt32(4)<=0)throw new Exception("No frame data");
 }finally{view.Write(12,1);if(!p.WaitForExit(4500))throw new Exception("Reader shutdown failed");}
 }}
 }
#endif
 static void SetupCounter(){
 counter=(Window)System.Windows.Markup.XamlReader.Load(Res("Counter.xaml"));number=(TextBlock)counter.FindName("Reading");
 counter.SourceInitialized+=delegate{var h=new WindowInteropHelper(counter).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000080);HwndSource.FromHwnd(h).AddHook(KeepFocus);};
 ((Border)counter.FindName("CarbonPlate")).Background=Texture("Carbon.png",354);counter.Cursor=System.Windows.Input.Cursors.SizeAll;
 counter.MouseLeftButtonDown+=(s,e)=>{offset=e.GetPosition(counter);moving=counter.CaptureMouse();};
 counter.MouseMove+=(s,e)=>{if(!moving)return;var pt=e.GetPosition(counter);
 counter.Left=origin.X+Math.Max(0,Math.Min(spanX,counter.Left-origin.X+pt.X-offset.X));
 counter.Top=origin.Y+Math.Max(0,Math.Min(spanY,counter.Top-origin.Y+pt.Y-offset.Y));
 prefs.Fx=(counter.Left-origin.X)/spanX;prefs.Fy=(counter.Top-origin.Y)/spanY;};
 counter.LostMouseCapture+=delegate{if(moving){moving=false;Safe(SaveOverlay);}};
 counter.MouseLeftButtonUp+=delegate{counter.ReleaseMouseCapture();};
 Click("ResetMeter",()=>{prefs.Fx=-1;prefs.Fy=-1;SaveOverlay();Tell("FPS counter reset to the top right.");});
 fpsTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
 fpsTimer.Tick+=delegate{try{Sample();}catch{if(counter.IsVisible)counter.Hide();}};
 var box=C<CheckBox>("FrameMeter");box.IsChecked=prefs.Counter;
 box.Click+=delegate{try{
 prefs.Counter=box.IsChecked==true;
 if(prefs.Counter)StartFrames();else{EndFrames();Tell("FPS counter disabled.");}
 SaveOverlay();C<CheckBox>("CloseAfter").Content=HasOverlay?"Minimise FiveStrap after launch":"Close FiveStrap after launch";
 }catch(Exception ex){FramesFailed("Counter off. "+ex.Message);}};
 win.Loaded+=delegate{if(prefs.Counter&&!browserRelay)try{StartFrames();}catch(Exception e){FramesFailed("Counter off. "+e.Message);}};
 win.Closed+=delegate{EndFrames();counter.Close();};
 }
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Bounds r);
 [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref NativePoint p);
 struct NativePoint{public int x,y;}
 static void Sample(){
 if(helper!=null&&helper.HasExited){FramesFailed("Windows could not start the FPS reader. Toggle it to retry.");return;}
 if((hidden&FrameBit)!=0)return;
 int pid;var h=GetForegroundWindow();GetWindowThreadProcessId(h,out pid);
 if(pid<1||!IsPlayer(pid)){if(counter.IsVisible)counter.Hide();return;}
 Bounds r;var pos=new NativePoint();
 if(!GetClientRect(h,out r)||!ClientToScreen(h,ref pos))return;
 var m=PresentationSource.FromVisual(win).CompositionTarget.TransformFromDevice;
 var point=m.Transform(new Point(pos.x+r.right,pos.y));
  origin=m.Transform(new Point(pos.x,pos.y));
 spanX=Math.Max(1,point.X-origin.X-counter.Width);spanY=Math.Max(1,r.bottom*m.M22-counter.Height);
 if(!moving){
 counter.Left=origin.X+(prefs.Fx<0?Math.Max(0,spanX-16):Math.Min(1,prefs.Fx)*spanX);
 counter.Top=origin.Y+(prefs.Fy<0?Math.Min(16,spanY):Math.Min(1,prefs.Fy)*spanY);
 }
 if(channel!=null)channel.Write(0,pid);else localFrames.Target(pid);
 int value=lastPid==pid?(channel==null?localFrames.Read():channel.ReadInt32(4)):0;
 if(pid!=lastPid||value>0){waitingSince=DateTime.UtcNow;warnedFrames=false;}
 if(value==0&&!warnedFrames&&DateTime.UtcNow-waitingSince>TimeSpan.FromSeconds(6)){
 warnedFrames=true;
 Tell("No frames detected. Use D3D11 and toggle the FPS counter to retry.");
 }
 lastPid=pid;number.Text=value==0?"—":value.ToString();
 if(!counter.IsVisible){counter.Show();Reveal((FrameworkElement)counter.Content,4);}
 }
}




