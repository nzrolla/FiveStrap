static NSString *const playerOff=@"DisablePlayerUpdates";
static BOOL autoPlayer(void){return ![NSUserDefaults.standardUserDefaults boolForKey:playerOff];}
static NSString *installedVersion(NSString *path){
 if(!path.length)return nil;
 return [NSDictionary dictionaryWithContentsOfFile:at(path,@"Contents/Info.plist")][@"CFBundleShortVersionString"];
}
static BOOL isPlayerVersion(NSString *text){
 return [text isKindOfClass:NSString.class]&&[text rangeOfString:@"^[0-9]+\\.[0-9]+\\.[0-9]+\\.[0-9]+$" options:NSRegularExpressionSearch].location==0;
}
static BOOL needsLive(NSString *current,NSString *latest){
 return isPlayerVersion(latest)&&(!current.length||(isPlayerVersion(current)&&[current compare:latest options:NSNumericSearch]==NSOrderedAscending));
}
static NSString *managedPlayer(void){return at(root,@"Player/RobloxPlayer.app");}
static BOOL selectUpdate(NSString *candidate,NSString *version){
 // Only replace a FiveStrap-managed copy. Leave the selected external installation intact.
 if(![installedVersion(candidate)isEqual:version]||playerRunning())return NO;
 NSString *dest=managedPlayer();
 BOOL replacing=exists(dest);
 NSFileManager *fm=NSFileManager.defaultManager;
 if(replacing){
  if(![installedVersion(dest)length]||playerSignatureError(dest)||[fm destinationOfSymbolicLinkAtPath:dest error:NULL]||!swapMac(dest,candidate))return NO;
 }else if(![fm moveItemAtPath:candidate toPath:dest error:NULL])return NO;
 if(!put(at(root,@"selected.txt"),dest)){
  if(replacing)swapMac(dest,candidate);else [fm moveItemAtPath:dest toPath:candidate error:NULL];
  return NO;
 }
 player=dest;return YES;
}
static void getPlayer(NSString *version,NSString *upload,void (^done)(NSString*)){
 NSString *base=at(root,@"Player");
 NSString *stage=at(base,NSUUID.UUID.UUIDString),*candidate=at(stage,@"RobloxPlayer.app");
 NSFileManager *fm=NSFileManager.defaultManager;
 if([fm destinationOfSymbolicLinkAtPath:base error:NULL]||![fm createDirectoryAtPath:stage withIntermediateDirectories:YES attributes:@{NSFilePosixPermissions:@0700} error:NULL]){
  done(@"Cannot create the Roblox update folder.");return;
 }
 NSString *source=[NSString stringWithFormat:@"https://setup.rbxcdn.com/mac/%@-RobloxPlayer.zip",upload];
 NSString *initial=player;
 launchLabel.stringValue=@"Downloading Roblox LIVE…";
 NSMutableURLRequest *request=[NSMutableURLRequest requestWithURL:[NSURL URLWithString:source] cachePolicy:NSURLRequestReloadIgnoringLocalCacheData timeoutInterval:60];
 [[[NSURLSession sharedSession]downloadTaskWithRequest:request completionHandler:^(NSURL *url,NSURLResponse *response,NSError *error){
  NSString *failure=nil;
  if(error||!url||![[response.URL scheme]isEqual:@"https"]||[(NSHTTPURLResponse*)response statusCode]!=200||
     [[[fm attributesOfItemAtPath:url.path error:NULL]objectForKey:NSFileSize]longLongValue]>1073741824){
   failure=@"Roblox download failed. Check your connection and press Play again.";
  }else{
   dispatch_async(dispatch_get_main_queue(),^{launchLabel.stringValue=@"Verifying Roblox update…";});
   if(!runTool(@"/usr/bin/ditto",@[@"-x",@"-k",url.path,stage])||![installedVersion(candidate)isEqual:version])
    failure=@"Roblox package version mismatch. Retry Play.";
   else failure=playerSignatureError(candidate);
  }
  dispatch_async(dispatch_get_main_queue(),^{
   NSString *reason=failure;
   if(!reason&&autoPlayer()&&(player==initial||[initial isEqual:player])&&!playerRunning()){
    if(selectUpdate(candidate,version))syncUI();
    else reason=@"Cannot install Roblox. Check free space and retry Play.";
   }
   dispatch_async(dispatch_get_global_queue(QOS_CLASS_UTILITY,0),^{[fm removeItemAtPath:stage error:NULL];});
   done(reason);
  });
 }]resume];
}
static void updateBeforePlay(void (^done)(NSString*)){
 launchLabel.stringValue=@"Checking Roblox LIVE…";
 fetchUpdate(@"https://clientsettings.roblox.com/v2/client-version/MacPlayer/channel/LIVE",1048576,^(NSData *response){
  NSDictionary *obj=response?[NSJSONSerialization JSONObjectWithData:response options:0 error:NULL]:nil;
  if(![obj isKindOfClass:NSDictionary.class])obj=nil;
  NSString *ver=obj[@"version"],*upload=obj[@"clientVersionUpload"];
  if(!isPlayerVersion(ver)||![upload isKindOfClass:NSString.class]||[upload rangeOfString:@"^version-[a-fA-F0-9]+\\z" options:NSRegularExpressionSearch].location!=0){
   done(valid(player)?nil:@"Cannot check Roblox LIVE. Check the connection and retry Play.");return;
  }
  deliverWebMessage(mainView,@{@"live":ver});
  if(!autoPlayer()||playerRunning()||!needsLive(installedVersion(player),ver)){done(nil);return;}
  if(!cleanupFlags()){done(@"Cannot clear temporary Player settings before updating.");return;}
  getPlayer(ver,upload,done);
 });
}
