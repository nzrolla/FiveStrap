#import "Native.h"
#import <UniformTypeIdentifiers/UniformTypeIdentifiers.h>
#include <stdlib.h>
static BOOL smokeMode,homeLoaded,miniLoaded;
static void checkReady(void){
 if(smokeMode&&homeLoaded&&miniLoaded){NSLog(@"Launcher and mini player loaded.");exit(0);}
}
static NSApplication *app;
static NSWindow *window;
static NSPanel *panel;
static WKWebView *mainView,*mini;
static NSString *root,*player,*xml,*flags,*settings,*backup;
static BOOL enabled,hidden,ready;
static NSString *const bundle=@"com.roblox.RobloxPlayer";
static NSString *at(NSString *a,NSString *b){return [a stringByAppendingPathComponent:b];}
static BOOL exists(NSString *p){return [[NSFileManager defaultManager]fileExistsAtPath:p];}
static NSString *readFile(NSString *p){return [NSString stringWithContentsOfFile:p encoding:4 error:NULL];}
static NSString *encode(id data){return [[NSString alloc]initWithData:[NSJSONSerialization dataWithJSONObject:data options:0 error:NULL] encoding:4];}
static id decode(NSString *s){return s?[NSJSONSerialization JSONObjectWithData:[s dataUsingEncoding:4] options:0 error:NULL]:nil;}
static BOOL put(NSString *p,NSString *s){
 if(!s)return !exists(p)||[[NSFileManager defaultManager]removeItemAtPath:p error:NULL];
 return [s writeToFile:p atomically:YES encoding:4 error:NULL];
}
static void deliverWebMessage(WKWebView *view,NSDictionary *msg){
 NSString *json=encode(msg);if(json)[view evaluateJavaScript:[NSString stringWithFormat:@"receive(%@)",json] completionHandler:nil];
}
static void say(NSString *text){deliverWebMessage(mainView,@{@"status":text});}
#import "Updates.h"
static BOOL valid(NSString *p){
 if(!p.length)return NO;
 NSString *bid=[[NSBundle bundleWithPath:p]bundleIdentifier];
 return ([bid isEqualToString:bundle]||[bid isEqualToString:@"com.roblox.Roblox"])&&(exists(at(p,@"Contents/MacOS/RobloxPlayer"))||exists(at(p,@"Contents/MacOS/Roblox")));
}
static BOOL running(NSString *bid){return [[NSRunningApplication runningApplicationsWithBundleIdentifier:bid]count]>0;}
static BOOL inGame(){NSString *bid=[[[NSWorkspace sharedWorkspace]frontmostApplication]bundleIdentifier];return [bid isEqualToString:bundle]||[bid isEqualToString:@"com.roblox.Roblox"];}
#import "PlayerSettings.h"
static NSDictionary *snapshot(){
 NSMutableDictionary *d=[NSMutableDictionary dictionary];
 for(int i=0;i<3;i++){
 NSString *p=(@[xml,flags,settings])[i];NSString *v=readFile(p);
 if(!v&&exists(p))return nil;
 if(v)d[(@[@"xml",@"flags",@"profile"])[i]]=v;
 }
 return d;
}
static BOOL writeSet(NSDictionary *next,NSDictionary *old){
 NSArray *keys=@[@"xml",@"flags",@"profile"],*paths=@[xml,flags,settings];
 for(int i=0;i<3;i++){
 NSString *k=keys[i],*value=next[k];
 if(value==old[k]||[value isEqualToString:old[k]])continue;
 if(!put(paths[i],value)||(value?![readFile(paths[i]) isEqual:value]:exists(paths[i]))){
 for(int j=i;j>=0;j--)put(paths[j],old[keys[j]]);
 return NO;
 }
 }
 return YES;
}
#import "LaunchChecks.h"
static NSString *livePlayer;
static BOOL checkingPlayer;
static void checkPlayer(void){
 if(smokeMode||checkingPlayer)return;
 checkingPlayer=YES;
 deliverWebMessage(mainView,@{@"live":@"checking"});
 fetchUpdate(@"https://clientsettings.roblox.com/v2/client-version/MacPlayer/channel/LIVE",1048576,^(NSData *response){
  checkingPlayer=NO;
  NSDictionary *obj=response?[NSJSONSerialization JSONObjectWithData:response options:0 error:NULL]:nil;
  id ver=[obj isKindOfClass:NSDictionary.class]?obj[@"version"]:nil;
  livePlayer=[ver isKindOfClass:NSString.class]?ver:@"";
  deliverWebMessage(mainView,@{@"live":livePlayer});
 });
}
static NSString *installedVersion(NSString *path);
static void syncUI(){
 NSDictionary *d=snapshot();if(!d){say(@"Cannot read your settings. Check file permissions.");return;}
 NSBundle *b=valid(player)?[NSBundle bundleWithPath:player]:nil;
 deliverWebMessage(mainView,@{@"load":d,@"player":b?player:@"",@"version":installedVersion(player)?:@"",@"undo":@(exists(backup))});
 inspectDisk(nil);
}
static void commit(NSDictionary *msg,BOOL undo){
 if(running(bundle)||running(@"com.roblox.Roblox")){say(@"Quit Roblox with ⌘Q before saving or restoring.");return;}
 NSDictionary *old=snapshot();if(!old){say(@"Could not safely read current preferences.");return;}
 NSDictionary *next=undo?decode(readFile(backup)):msg[@"data"];
 if(![next isKindOfClass:[NSDictionary class]]||![next[@"xml"]isKindOfClass:[NSString class]]||![next[@"xml"]length]){say(@"Open Roblox once and quit it, then refresh.");return;}
 for(int i=0;i<2;i++){NSString *k=(@[@"flags",@"profile"])[i];if(next[k]&&(![next[k]isKindOfClass:[NSString class]]||![decode(next[k])isKindOfClass:[NSDictionary class]])){say(@"Invalid settings JSON.");return;}}
 if(!validXML(next[@"xml"])){say(@"Invalid Player XML. No changes made.");return;}
 if(!undo){
 if(![(old[@"profile"]?:@"") isEqual:msg[@"beforeProfile"]]){syncUI();say(@"Profile changed. Review and apply again.");return;}
 if(![old[@"xml"]length]){say(@"Launch Player once before applying changes.");return;}
 if(![old[@"xml"]isEqualToString:msg[@"beforeXML"]]||![(old[@"flags"]?:@"")isEqualToString:msg[@"beforeFlags"]]){syncUI();say(@"Settings changed outside FiveStrap. Reloaded. Please try again.");return;}
 if([msg[@"launch"]boolValue])next=withDeliveryChoice(next);
 }
 if(undo){
  if(next[@"flags"]&&![[NSFileManager defaultManager]createDirectoryAtPath:flags.stringByDeletingLastPathComponent withIntermediateDirectories:YES attributes:nil error:NULL]){say(@"Cannot restore Player flags.");return;}
  if(!writeSet(next,old)){say(@"Restore failed. Check file permissions.");return;}
 }else if(!persistPreferences(next,old)){say(@"Could not save safely. Quit Roblox, refresh and check permissions.");return;}
 sessionNumber++;lastCheck=nil;
 if(undo)put(backup,nil);
 syncUI();say(undo?@"Previous settings restored.":@"Saved. Roblox may ignore unsupported preferences.");
 if(!undo&&[msg[@"launch"]boolValue]){
 if(!valid(player)){say(@"Settings saved. Select a Roblox.app in Settings.");return;}
 NSDictionary *profile=decode(next[@"profile"]);
 if([profile[@"compat"]boolValue]&&[profile[@"original"]count]){
  NSString *problem=checkPlayerLaunch();
  if(problem){say(problem);return;}
  if(!prepareFlags(profile))return;
 }
 monitorLaunch(profile);
 if([[NSWorkspace sharedWorkspace]openURL:[NSURL fileURLWithPath:player]])say(@"Opening Roblox. Check Player settings on the Performance tab.");
 else{sessionNumber++;cleanupFlags();say(@"Player did not open. Check the selected app and Graphics options.");}
 }
}
static NSArray *discordSong;
static void spotify(NSString *action){
 discordSong=nil;
 if(!running(@"com.spotify.client")){deliverWebMessage(mini,@{@"title":@"Spotify",@"artist":@"Play a song in Spotify"});return;}
 NSDictionary *commands=@{@"toggle":@"playpause",@"next":@"next track",@"prev":@"previous track",@"loop":@"set repeating to not repeating"};
 NSString *command=commands[action]?:@"";
 NSString *source=[NSString stringWithFormat:@"tell application id \"com.spotify.client\"\n%@\nset t to current track\nreturn {name of t,artist of t,(player position as integer) as text,(duration of t) as text, (player state is playing) as text,repeating as text,album of t}\nend tell",command];
 NSAppleEventDescriptor *result=[[[NSAppleScript alloc]initWithSource:source]executeAndReturnError:NULL];
 if([result numberOfItems]!=7){deliverWebMessage(mini,@{@"title":@"Spotify unavailable",@"artist":@"Check Automation permission or playback"});return;}
 NSMutableArray *values=[NSMutableArray array];for(int i=1;i<=7;i++)[values addObject:[[result descriptorAtIndex:i]stringValue]?:@""];
 discordSong=values;deliverWebMessage(mini,@{@"song":values});
}
#import "Discord.h"
#import "Meter.h"
#import "Launch.h"
#import "PlayerUpdate.h"
#import "Browser.h"
@interface Host:NSObject<NSApplicationDelegate,WKScriptMessageHandler>
@end
@implementation Host
-(void)application:(NSApplication*)sender openURLs:(NSArray<NSURL *>*)urls{
 for(NSURL *url in urls)if(gameLink(url)){openGame(url);break;}
}
-(WKWebView*)page:(NSString*)file width:(int)w height:(int)h{
 WKWebViewConfiguration *cfg=[WKWebViewConfiguration new];
 [[cfg userContentController]addScriptMessageHandler:self name:@"five"];
 WKWebView *view=[[WKWebView alloc]initWithFrame:NSMakeRect(0,0,w,h) configuration:cfg];
 [view setAutoresizingMask:18];
 NSString *resources=[[NSBundle mainBundle]resourcePath];
 [view loadFileURL:[NSURL fileURLWithPath:at(resources,file)] allowingReadAccessToURL:[NSURL fileURLWithPath:resources]];
 return view;
}
-(void)tick:(id)sender{
 discordTick();
 if(!enabled||hidden||!inGame()){if([panel isVisible])[panel orderOut:nil];return;}
 if(![panel isVisible])[panel orderFrontRegardless];if(ready)spotify(@"read");
}
-(void)userContentController:(WKUserContentController*)controller didReceiveScriptMessage:(WKScriptMessage*)message{
 NSDictionary *m=[message body];if(![m isKindOfClass:[NSDictionary class]])return;
 NSString *op=m[@"op"];if(![op isKindOfClass:[NSString class]])return;
 if([message webView]==mini){
 if([op isEqualToString:@"ready"]){ready=YES;miniLoaded=YES;checkReady();}
 else if([op isEqualToString:@"hide"]){hidden=YES;[panel orderOut:nil];say(@"Music hidden. Click Show player in Settings to restore it.");}
 else if(enabled&&!hidden)spotify(op);
 return;
 }
 if([message webView]!=mainView)return;
 if(smokeMode){
 discordGame=@"Crossroads";discordPage=@"https://www.roblox.com/games/1818";discordIcon=@"https://tr.rbxcdn.com/test";
 NSDictionary *card=discordCard(@[@"Track",@"Artist",@"65",@"190000",@"true"],1700000065);
 if(![card[@"type"]isEqual:@2]||[card[@"timestamps"][@"end"]longLongValue]!=1700000190||
    ![card[@"buttons"][1][@"label"]isEqual:@"Download"]||
    ![card[@"buttons"][1][@"url"]isEqual:@"https://github.com/nzrolla/FiveStrap/releases/latest"]||
    ![card[@"assets"][@"small_image"]containsString:@"avatars.githubusercontent.com/u/9919"]||
    ![discordCard(nil,1700000065)[@"type"]isEqual:@0]||
    discordCard(@[@"Radio",@"Artist",@"0",@"0",@"true"],1700000065)[@"timestamps"])exit(59);
 if([card[@"timestamps"][@"start"]longLongValue]!=1700000000||
    !sameMusic(card,discordCard(@[@"Track",@"Artist",@"75",@"190000",@"true"],1700000075))||
    sameMusic(card,discordCard(@[@"Track",@"Artist",@"15",@"190000",@"true"],1700000075))||
    sameMusic(card,discordCard(nil,1700000075))||discordCard(@[@"Track",@"Artist",@"65",@"190000",@"false"],1700000065)[@"timestamps"])exit(58);
 if(![card[@"state"]isEqual:@"Listening to Track — Artist"]||[card[@"buttons"]count]!=2||![placeInLog(@"[FLog::Output] ! Joining game 'x' place 1818 at example",nil)isEqual:@"1818"]||placeInLog(@"[FLog::Network] Disconnect reason received: 1",@"1818"))exit(57);
 if([op isEqualToString:@"load"])deliverWebMessage(mainView,@{@"load":@{@"xml":@"<roblox><Item class=\"UserGameSettings\"><Properties><bool name=\"Fullscreen\">false</bool></Properties></Item></roblox>"},@"version":@"Test",@"player":@"Test",@"undo":@NO});
 if([op isEqualToString:@"loaded"]){
  [mainView evaluateJavaScript:@"FS.field(FS.apply(old,{...values(),fps:144,options:[0]}).xml,'FramerateCap')==='144' && $('fps').value==='60' && !!$('meter') && !!$('discord') && FS.inspect(FS.replay(FS.apply(old,{...values(),fps:30,options:[0]}))).includes('Player file 30 · Preferences 2/2')" completionHandler:^(id value,NSError *error){
   if(error||![value boolValue])exit(45);
   homeLoaded=YES;checkReady();
  }];
 }
 return;
 }
 if([op isEqualToString:@"loaded"]&&!homeLoaded){homeLoaded=YES;discordSet([NSUserDefaults.standardUserDefaults boolForKey:@"DiscordPresence"]);if(!queuedGame)checkPlayer();meterMessage(m);deliverWebMessage(mainView,@{@"autoPlayer":@(autoPlayer())});if(queuedGame){NSURL *link=queuedGame;queuedGame=nil;openGame(link);}browserStatus();reportUpdate(automatic()?@"Automatic checks enabled":@"Automatic updates off");checkApp(NO);}
 if([@[@"meter",@"showMeter",@"resetMeter"] containsObject:op])meterMessage(m);
 if([op isEqualToString:@"discord"])discordSet([m[@"on"]boolValue]);
 if([op isEqualToString:@"autoPlayer"])[NSUserDefaults.standardUserDefaults setBool:![m[@"on"]boolValue] forKey:playerOff];
 if([op isEqualToString:@"browser"])bindBrowser([m[@"on"]boolValue],0);
 if([op isEqualToString:@"checkUpdate"]){checkApp(YES);checkPlayer();}
 if([op isEqualToString:@"checkPlayer"])checkPlayer();
 if([op isEqualToString:@"autoUpdate"]){
 BOOL on=[m[@"on"]boolValue];[[NSUserDefaults standardUserDefaults]setBool:!on forKey:offKey];
 if(!on){pending=nil;reportUpdate(@"Automatic updates off");}else{reportUpdate(@"Automatic checks enabled");checkApp(NO);}
 }
 if([op isEqualToString:@"inspect"])inspectDisk(nil);
 if([op isEqualToString:@"fresh"]){
  NSDictionary *current=snapshot();
  if(!current){say(@"Cannot read current Player preferences.");return;}
  deliverWebMessage(mainView,@{@"fresh":current,@"launch":@([m[@"launch"]boolValue])});
 }
 if([op isEqualToString:@"load"])syncUI();
 if([op isEqualToString:@"first"]&&valid(player))[[NSWorkspace sharedWorkspace]openURL:[NSURL fileURLWithPath:player]];
 if([op isEqualToString:@"browse"]){
 NSOpenPanel *picker=[NSOpenPanel openPanel];[picker setAllowedContentTypes:@[UTTypeApplicationBundle]];
 if([picker runModal]==1){NSString *p=[[picker URL]path];if(valid(p)){player=p;put(at(root,@"selected.txt"),p);syncUI();}else say(@"Select Roblox.app containing RobloxPlayer.");}
 }
 if([op isEqualToString:@"music"]){enabled=[m[@"on"]boolValue];hidden=NO;[self tick:nil];}
 if([op isEqualToString:@"show"]){hidden=NO;[self tick:nil];}
 if([op isEqualToString:@"save"]||[op isEqualToString:@"undo"])commit(m,[op isEqualToString:@"undo"]);
 if([op isEqualToString:@"download"])[[NSWorkspace sharedWorkspace]openURL:[NSURL URLWithString:@"https://www.roblox.com/download"]];
 if([op isEqualToString:@"folder"])[[NSWorkspace sharedWorkspace]openURL:[NSURL fileURLWithPath:root]];
}
-(void)applicationWillTerminate:(NSNotification*)n{
 if(@available(macOS 12.3,*)){[observer stop];}
 if(!smokeMode)cleanupFlags();
 if(pending&&!installMac(NSBundle.mainBundle.bundlePath,pending,pendingVersion)){
 NSAlert *alert=[NSAlert new];alert.messageText=@"FiveStrap could not install the update.";
 alert.informativeText=@"Move the app to a writable Applications folder and try again. Your current version is unchanged.";[alert runModal];
 }
}
-(BOOL)applicationShouldTerminateAfterLastWindowClosed:(NSApplication*)sender{return YES;}
-(void)windowWillClose:(id)note{[app terminate:nil];}
@end
static Host *host;
int main(){
 @autoreleasepool{
 if(getenv("FIVESTRAP_VERIFY_PLAYER")){
  player=[NSString stringWithUTF8String:getenv("FIVESTRAP_VERIFY_PLAYER")];
  if(!valid(player))return 51;
  NSString *problem=playerSignatureError(player);
  if(problem){NSLog(@"%@",problem);return 52;}
  if(!playerSignatureError(NSBundle.mainBundle.bundlePath))return 53;
  NSLog(@"Official Player signature accepted.");
  if(getenv("FIVESTRAP_INSTALL_TEST")){
   root=at(NSTemporaryDirectory(),NSUUID.UUID.UUIDString);
   NSFileManager *fm=NSFileManager.defaultManager;
   if(![fm createDirectoryAtPath:at(root,@"Player") withIntermediateDirectories:YES attributes:nil error:NULL])return 54;
   NSString *source=player,*ver=installedVersion(player),*candidate=at(root,@"Test.app");
   if(!isPlayerVersion(ver)||needsLive(ver,ver)||!needsLive(@"0.1.0.1",ver)||needsLive(@"0.99.1.1",@"0.9.0.5"))return 55;
   for(int i=0;i<2;i++){
    if(![fm copyItemAtPath:source toPath:candidate error:NULL]||selectUpdate(candidate,@"0.0.0.0")||!selectUpdate(candidate,ver)||playerSignatureError(player)||![readFile(at(root,@"selected.txt"))isEqual:player])return 56;
   }
   [fm removeItemAtPath:root error:NULL];
   NSLog(@"Fresh installation, version rejection and replacement passed.");
  }
  return 0;
 }
 smokeMode=getenv("FIVESTRAP_SMOKE")!=NULL;
 app=[NSApplication sharedApplication];[app setActivationPolicy:0];host=[Host new];[app setDelegate:host];
 root=at(NSHomeDirectory(),@"Library/Application Support/FiveStrap");
 [[NSFileManager defaultManager]createDirectoryAtPath:root withIntermediateDirectories:YES attributes:nil error:NULL];
 if(!smokeMode)cleanupFlags();
 xml=at(NSHomeDirectory(),@"Library/Roblox/GlobalBasicSettings_13.xml");
 flags=at(NSHomeDirectory(),@"Library/Preferences/com.roblox.Roblox/ClientAppSettings.json");
 settings=at(root,@"profile.json");backup=at(root,@"last-backup.json");
 player=readFile(at(root,@"selected.txt"));
 if(!valid(player))player=@"/Applications/Roblox.app";
 if(!valid(player))player=at(NSHomeDirectory(),@"Applications/Roblox.app");
 if(!valid(player))player=at(NSHomeDirectory(),@"Library/Roblox/UnzippedBundle/RobloxPlayer.app");
 if(!valid(player))player=[[[NSWorkspace sharedWorkspace]URLForApplicationWithBundleIdentifier:bundle]path];
 if(!valid(player))player=nil;
 NSMenu *menu=[NSMenu new]; NSMenuItem *file=[NSMenuItem new],*edit=[NSMenuItem new];
 [menu addItem:file];[menu addItem:edit];
 NSMenu *a=[[NSMenu alloc]initWithTitle:@"FiveStrap"],*e=[[NSMenu alloc]initWithTitle:@"Edit"];[file setSubmenu:a];[edit setSubmenu:e];
 [a addItemWithTitle:@"Hide FiveStrap" action:@selector(hide:) keyEquivalent:@"h"];
 [a addItemWithTitle:@"Quit FiveStrap" action:@selector(terminate:) keyEquivalent:@"q"];
 [e addItemWithTitle:@"Undo" action:@selector(undo:) keyEquivalent:@"z"];
 [e addItemWithTitle:@"Cut" action:@selector(cut:) keyEquivalent:@"x"];
 [e addItemWithTitle:@"Copy" action:@selector(copy:) keyEquivalent:@"c"];
 [e addItemWithTitle:@"Paste" action:@selector(paste:) keyEquivalent:@"v"];
 [e addItemWithTitle:@"Select All" action:@selector(selectAll:) keyEquivalent:@"a"];[app setMainMenu:menu];
 window=[[NSWindow alloc]initWithContentRect:NSMakeRect(0,0,940,680) styleMask:15 backing:2 defer:NO];
 [window setDelegate:(id)host];[window setReleasedWhenClosed:NO];[window setTitle:@"FiveStrap"];[window setMinSize:NSMakeSize(760,620)];[window center];
 panel=[[NSPanel alloc]initWithContentRect:NSMakeRect(30,100,390,190) styleMask:128 backing:2 defer:NO];
 [panel setReleasedWhenClosed:NO];[panel setFloatingPanel:YES];[panel setHidesOnDeactivate:NO];[panel setLevel:3];[panel setCollectionBehavior:257];[panel setMovableByWindowBackground:YES];[panel setFrameAutosaveName:@"FiveStrapMusic"];
 setupMeter();
 mini=[host page:@"music.html" width:390 height:190];[panel setContentView:mini];if(smokeMode)[panel orderFrontRegardless];
 mainView=[host page:@"home.html" width:940 height:680];[window setContentView:mainView];
 [NSTimer scheduledTimerWithTimeInterval:1 target:host selector:@selector(tick:) userInfo:nil repeats:YES];
 if(smokeMode){dispatch_after(dispatch_time(DISPATCH_TIME_NOW,25*NSEC_PER_SEC),dispatch_get_main_queue(),^{NSLog(@"UI startup timed out");exit(1);});}
 if(smokeMode){
 if(!gameLink([NSURL URLWithString:@"roblox-player:1+launchmode:play"])||!gameLink([NSURL URLWithString:@"roblox://experiences/start?placeId=123"])||gameLink([NSURL URLWithString:@"https://example.com"]))exit(35);
 if(loggedKeys(@"other FFlagDebugSkyGray\nLoadClientSettingsFromLocal: DFIntTextureQualityOverride",@[@"FFlagDebugSkyGray",@"DFIntTextureQualityOverride"])!=1)exit(48);
 settingsTest();updateTest();testLaunchFrame();showLaunch();finishLaunch();
 }else [NSTimer scheduledTimerWithTimeInterval:14400 repeats:YES block:^(NSTimer *timer){checkApp(NO);}];
 [window makeKeyAndOrderFront:nil];[app activateIgnoringOtherApps:YES];[app run];
 }return 0;
}
