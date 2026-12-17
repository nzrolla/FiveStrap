using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
public partial class Five {
 const int MusicBit=1,FrameBit=2,BothBits=3,HotBase=0x5150;
 static int hidden,restoreMask,registered,attempted;
 static IntPtr keyWindow;
 static DispatcherTimer keyTimer;
 static int EnabledMask {get{return (prefs.Enabled?MusicBit:0)|(prefs.Counter?FrameBit:0);}}
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 static bool GameFocused(){
 int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
 return pid>0&&IsPlayer(pid);
 }
 static void UpdateKeys(int mask){
 for(int i=1;i<=3;i++){
 int bit=1<<i;
 if((mask&i)!=0){
 if((attempted&bit)!=0)continue;
 attempted|=bit;
 if(RegisterHotKey(keyWindow,HotBase+i,0x4006,(uint)(0x75+i)))registered|=bit;
 else Tell("Ctrl + Shift + F"+(6+i)+" is in use. Use Show overlays in Settings to restore.");
 }else{
 if((registered&bit)!=0)UnregisterHotKey(keyWindow,HotBase+i);
 registered&=~bit;attempted&=~bit;
 }
 }
 }
 static void ChangeVisibility(int which){
 int enabled=EnabledMask;hidden&=enabled;
 if(which==0){hidden=restoreMask=0;}
 else if(which==BothBits){
 if(hidden==enabled){hidden=restoreMask&enabled;restoreMask=0;}
 else {restoreMask=hidden;hidden=enabled;}
 }else {hidden^=which&enabled;restoreMask=0;}
 C<Button>("ShowOverlays").IsEnabled=hidden!=0;
 if((hidden&MusicBit)!=0){clock.Stop();if(bar.IsVisible)bar.Hide();}
 else if(prefs.Enabled&&(which&MusicBit)!=0)RefreshOverlay();
 if((hidden&FrameBit)!=0){if(counter.IsVisible)counter.Hide();}
 else if(prefs.Counter&&(which&FrameBit)!=0&&fpsTimer.IsEnabled)try{Sample();}catch{}
 }
 static IntPtr KeyHook(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
 if(msg==0x312&&!closed){
 int which=wp.ToInt32()-HotBase;
 if(which>=1&&which<=3&&(registered&(1<<which))!=0&&GameFocused()){
 handled=true;ChangeVisibility(which);
 }
 }
 return IntPtr.Zero;
 }
 static void SetupVisibility(){
 keyTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
 keyTimer.Tick+=delegate{UpdateKeys(HasOverlay&&GameFocused()?EnabledMask:0);};
 win.SourceInitialized+=delegate{
 keyWindow=new WindowInteropHelper(win).Handle;
 HwndSource.FromHwnd(keyWindow).AddHook(KeyHook);if(!browserRelay)keyTimer.Start();
 };
 win.Closing+=delegate{keyTimer.Stop();UpdateKeys(0);};
 C<Button>("ShowOverlays").IsEnabled=false;
 Click("ShowOverlays",()=>{ChangeVisibility(0);Tell("Enabled overlays will show when you return to Roblox.");});
 bar.PreviewMouseRightButtonDown+=(s,e)=>{e.Handled=true;ChangeVisibility(MusicBit);};
 counter.PreviewMouseRightButtonDown+=(s,e)=>{e.Handled=true;ChangeVisibility(FrameBit);};
 counter.ToolTip="Drag to move · Right-click to hide · Ctrl + Shift + F8 to toggle";
 C<CheckBox>("Music").Click+=delegate{hidden&=~MusicBit;restoreMask=0;C<Button>("ShowOverlays").IsEnabled=hidden!=0;};
 C<CheckBox>("FrameMeter").Click+=delegate{hidden&=~FrameBit;restoreMask=0;C<Button>("ShowOverlays").IsEnabled=hidden!=0;};
 }
#if TEST
 static void TestVisibility(){
 prefs.Enabled=prefs.Counter=true;
 ChangeVisibility(1);if(hidden!=1)throw new Exception("Music toggle");
 ChangeVisibility(3);if(hidden!=3)throw new Exception("Both toggle");
 ChangeVisibility(3);if(hidden!=1)throw new Exception("Restore previous");
 ChangeVisibility(2);if(hidden!=3)throw new Exception("FPS toggle");
 ChangeVisibility(0);if(hidden!=0)throw new Exception("Show both");
 prefs.Enabled=false;ChangeVisibility(3);if(hidden!=2)throw new Exception("Disabled overlay");
 ChangeVisibility(0);prefs.Counter=false;
 Console.WriteLine("Individual, combined, disabled and reset visibility passed.");
 }
#endif
}
