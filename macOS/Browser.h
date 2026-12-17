static NSArray *gameSchemes(void){return @[@"roblox-player",@"roblox"];}
static BOOL gameLink(NSURL *url){
 NSString *raw=url.absoluteString;
 if(!raw.length||raw.length>30000)return NO;
 if([url.scheme.lowercaseString isEqual:@"roblox"])return raw.length>7;
 return [raw.lowercaseString hasPrefix:@"roblox-player:1+"];
}
static NSURL *queuedGame;
static void launchGame(NSURL *url,NSDictionary *profile){
 launchLabel.stringValue=@"Checking Roblox Player…";
 if(!cleanupFlags()||!signedPlayer()){
  launchFailure(@"Select an official signed Roblox.app in Settings, then press Play again.");return;
 }
 if(!prepareFlags(profile)){finishLaunch();return;}
 launchLabel.stringValue=@"Opening your game…";
 NSWorkspaceOpenConfiguration *cfg=[NSWorkspaceOpenConfiguration configuration];
 [[NSWorkspace sharedWorkspace]openURLs:@[url] withApplicationAtURL:[NSURL fileURLWithPath:player] configuration:cfg completionHandler:^(NSRunningApplication *runningApp,NSError *error){
  dispatch_async(dispatch_get_main_queue(),^{
   if(error){cleanupFlags();launchFailure(@"Could not open this game. Check your selected Roblox app.");}
   else{say(@"Opening browser game…");waitForPlayer();}
  });
 }];
}
static void openGame(NSURL *url){
 if(!gameLink(url)||smokeMode)return;
 showLaunch();
 if(!homeLoaded){queuedGame=url;return;}
 NSDictionary *profile=decode(readFile(settings));
 if(![profile isKindOfClass:NSDictionary.class])profile=@{};
 NSString *before=readFile(xml);
 NSNumber *cap=profile[@"fps"];
 if(playerRunning()||![cap isKindOfClass:NSNumber.class]||cap.intValue<1||cap.intValue>1000||!before){
  launchGame(url,profile);return;
 }
 // Keep the game URL native. Only send the preferences and target to the shared XML editor.
 [mainView callAsyncJavaScript:@"return FS.field(text,'FramerateCap',target)" arguments:@{@"text":before,@"target":cap} inFrame:nil inContentWorld:WKContentWorld.pageWorld completionHandler:^(id result,NSError *error){
  if(error||![result isKindOfClass:NSString.class]||!validXML(result)){
   launchFailure(@"Cannot read the frame limit. Refresh Player settings and retry.");return;
  }
  if(![before isEqual:result]&&!playerRunning()){
   if(![before isEqual:readFile(xml)]||!put(at(root,@"before-browser.xml"),before)||!put(xml,result)||![readFile(xml)isEqual:result]){
    launchFailure(@"Could not save the frame limit. Check Player settings and retry.");return;
   }
  }
  launchGame(url,profile);
 }];
}
static NSURL *currentHandler(NSString *scheme){
 NSURL *sample=[NSURL URLWithString:[scheme stringByAppendingString:@"://"]];
 return [[NSWorkspace sharedWorkspace]URLForApplicationToOpenURL:sample];
}
static BOOL isFive(NSURL *url){
 return url&&[[NSBundle bundleWithURL:url].bundleIdentifier isEqual:NSBundle.mainBundle.bundleIdentifier];
}
static void browserStatus(void){
 BOOL on=YES;
 for(NSString *s in gameSchemes())if(!isFive(currentHandler(s)))on=NO;
 deliverWebMessage(mainView,@{@"browser":@(on)});
}
static void bindBrowser(BOOL enable,NSUInteger index){
 NSArray *list=gameSchemes();
 if(index>=list.count){browserStatus();say(@"Browser launch settings updated.");return;}
 NSString *scheme=list[index];
 NSURL *previous=currentHandler(scheme);
 if(isFive(previous)==enable){bindBrowser(enable,index+1);return;}
 NSUserDefaults *prefs=NSUserDefaults.standardUserDefaults;
 NSString *key=[@"PreviousHandler-" stringByAppendingString:scheme];
 NSURL *target=NSBundle.mainBundle.bundleURL;
 if(enable){
  if(previous)[prefs setURL:previous forKey:key];else [prefs removeObjectForKey:key];
 }else{
  target=[prefs URLForKey:key];
  if(!target||!exists(target.path))target=valid(player)?[NSURL fileURLWithPath:player]:nil;
 }
 if(!target){browserStatus();say(@"Choose Roblox.app before restoring browser links.");return;}
 [[NSWorkspace sharedWorkspace]setDefaultApplicationAtURL:target toOpenURLsWithScheme:scheme completionHandler:^(NSError *error){
  dispatch_async(dispatch_get_main_queue(),^{
   if(error){browserStatus();say(@"macOS did not change this link. Check the default app and retry.");}
   else bindBrowser(enable,index+1);
  });
 }];
}
