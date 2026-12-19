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
 NSString *problem=checkPlayerLaunch();
 if(problem){launchFailure(problem);return;}
 if(!prepareFlags(profile)){finishLaunch();[window makeKeyAndOrderFront:nil];return;}
 if(!playerRunning())monitorLaunch(profile);
 launchLabel.stringValue=@"Opening your game…";
 NSWorkspaceOpenConfiguration *cfg=[NSWorkspaceOpenConfiguration configuration];
 [[NSWorkspace sharedWorkspace]openURLs:@[url] withApplicationAtURL:[NSURL fileURLWithPath:player] configuration:cfg completionHandler:^(NSRunningApplication *runningApp,NSError *error){
  dispatch_async(dispatch_get_main_queue(),^{
   if(error){sessionNumber++;cleanupFlags();launchFailure(@"Could not open this game. Check your selected Roblox app.");}
   else{say(@"Opening browser game…");waitForPlayer();}
  });
 }];
}
static void continueGame(NSURL *url);
static void openGame(NSURL *url){
 if(!gameLink(url)||smokeMode)return;
 showLaunch();
 if(!homeLoaded||updatingPlayer){queuedGame=url;return;}
 updatingPlayer=YES;
 updateBeforePlay(^(NSString *failure){
  updatingPlayer=NO;
  NSURL *game=queuedGame?:url;queuedGame=nil;
  if(failure){launchFailure(failure);return;}
  continueGame(game);
 });
}
static void continueGame(NSURL *url){
 NSDictionary *profile=decode(readFile(settings));
 if(![profile isKindOfClass:NSDictionary.class])profile=@{};
 if(playerRunning()){
  inspectDisk(@"Roblox was already running. Quit with Command + Q before launching to reload settings.");
  launchGame(url,profile);return;
 }
 NSDictionary *old=snapshot();
 if(!old){launchFailure(@"Cannot read Player preferences.");return;}
 if(!old[@"xml"]||!profile.count){launchGame(url,profile);return;}
 // Pass only preference data to WebKit. Keep the game link in native code.
 [mainView callAsyncJavaScript:@"return FS.replay(files)" arguments:@{@"files":old} inFrame:nil inContentWorld:WKContentWorld.pageWorld completionHandler:^(id result,NSError *error){
  if(error||![result isKindOfClass:NSDictionary.class]||!validXML(result[@"xml"])){
   launchFailure(@"Cannot rebuild Player settings. Open Graphics, review the flags and apply again.");return;
  }
  finishLaunch();
  NSDictionary *next=withDeliveryChoice(result);
  if(!persistPreferences(next,old)){
   launchFailure(@"Player settings changed or are not writable. Quit Roblox and retry.");return;
  }
  syncUI();showLaunch();
  launchGame(url,decode(next[@"profile"]));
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
