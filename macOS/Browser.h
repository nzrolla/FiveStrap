static NSArray *gameSchemes(void){return @[@"roblox-player",@"roblox"];}
static BOOL gameLink(NSURL *url){
 NSString *raw=url.absoluteString;
 if(!raw.length||raw.length>30000)return NO;
 if([url.scheme.lowercaseString isEqual:@"roblox"])return raw.length>7;
 return [raw.lowercaseString hasPrefix:@"roblox-player:1+"];
}
static void openGame(NSURL *url){
 if(!gameLink(url)||smokeMode)return;
 // Deliver the URL only to the signed Player, never to the default handler (ourselves).
 NSString *req=@"anchor apple generic and certificate leaf[subject.O] = \"Roblox Corporation\" and (identifier \"com.roblox.RobloxPlayer\" or identifier \"com.roblox.Roblox\")";
 if(!valid(player)||!runTool(@"/usr/bin/codesign",@[@"--verify",@"-R",req,player])){
  say(@"Select an official signed Roblox.app in Settings, then press Play again.");return;
 }
 NSWorkspaceOpenConfiguration *cfg=[NSWorkspaceOpenConfiguration configuration];
 [[NSWorkspace sharedWorkspace]openURLs:@[url] withApplicationAtURL:[NSURL fileURLWithPath:player] configuration:cfg completionHandler:^(NSRunningApplication *runningApp,NSError *error){
  dispatch_async(dispatch_get_main_queue(),^{say(error?@"Could not open this game. Check your selected Roblox app.":@"Opening browser game…");});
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
