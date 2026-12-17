#include <unistd.h>

static BOOL playerRunning(void){
 return running(bundle)||running(@"com.roblox.Roblox");
}
static BOOL validXML(NSString *text){
 if(!text.length||[text containsString:@"<!DOCTYPE"])return NO;
 NSXMLDocument *doc=[[NSXMLDocument alloc]initWithXMLString:text options:NSXMLNodeLoadExternalEntitiesNever error:NULL];
 return [doc.rootElement.name isEqual:@"roblox"];
}
// Verify the signed Player bundle, including its Apple-issued developer team.
static NSString *playerSignatureError(NSString *path){
 if(!valid(path))return @"Choose the installed Roblox.app in Settings. The Player executable is missing.";
 SecRequirementRef requirement=NULL;
 CFStringRef rule=CFSTR("anchor apple generic and certificate leaf[subject.OU] = \"2CFABCH843\" and (identifier \"com.roblox.RobloxPlayer\" or identifier \"com.roblox.Roblox\")");
 OSStatus status=SecRequirementCreateWithString(rule,kSecCSDefaultFlags,&requirement);
 if(status!=errSecSuccess)return [NSString stringWithFormat:@"FiveStrap could not initialize Player verification (%d).",(int)status];
 SecStaticCodeRef code=NULL;
 status=SecStaticCodeCreateWithPath((__bridge CFURLRef)[NSURL fileURLWithPath:path],kSecCSDefaultFlags,&code);
 if(status==errSecSuccess)status=SecStaticCodeCheckValidity(code,kSecCSCheckAllArchitectures,requirement);
 if(code)CFRelease(code);
 CFRelease(requirement);
 if(status==errSecSuccess)return nil;
 NSString *detail=CFBridgingRelease(SecCopyErrorMessageString(status,NULL));
 return [NSString stringWithFormat:@"Roblox signature check failed (%d). %@ Select an unmodified official Player in Settings.",(int)status,detail?:@""];
}
static NSString *receipt(void){return at(root,@"temporary-flags.json");}
static NSString *clientDir(NSString *appPath){return at(appPath,@"Contents/MacOS/ClientSettings");}
static BOOL cleanupFlags(void){
 if(!exists(receipt()))return YES;
 NSDictionary *record=decode(readFile(receipt()));
 if(![record isKindOfClass:NSDictionary.class])return NO;
 NSString *path=record[@"app"];
 if(![path isKindOfClass:NSString.class]||![path.pathExtension isEqual:@"app"])return NO;
 NSString *dir=clientDir(path),*file=at(dir,@"ClientAppSettings.json");
 if(![dir.stringByResolvingSymlinksInPath isEqual:dir])return NO;
 if(exists(file)){
  NSFileManager *fm=NSFileManager.defaultManager;
  NSDictionary *attrs=[fm attributesOfItemAtPath:file error:NULL];
  NSData *data=[NSData dataWithContentsOfFile:file];
  if(!data||![attrs[NSFileType]isEqual:NSFileTypeRegular]||![hashData(data)isEqual:record[@"hash"]])return NO;
  if(unlink(file.fileSystemRepresentation)!=0)return NO;
 }
 if([record[@"created"]boolValue])rmdir(dir.fileSystemRepresentation);
 return put(receipt(),nil);
}
static NSString *checkPlayerLaunch(void){
 if(!playerRunning()&&!cleanupFlags())return @"Could not clear the previous temporary flags. Check App Management access and any edits to ClientAppSettings.json.";
 return playerSignatureError(player);
}
static BOOL stageFlags(NSString *target,NSDictionary *selected){
 NSString *path=target.stringByResolvingSymlinksInPath;
 NSString *dir=clientDir(path),*file=at(dir,@"ClientAppSettings.json");
 if(exists(receipt())||exists(file)||![dir.stringByResolvingSymlinksInPath isEqual:dir])return NO;
 BOOL created=!exists(dir);
 NSFileManager *fm=NSFileManager.defaultManager;
 if(created&&![fm createDirectoryAtPath:dir withIntermediateDirectories:NO attributes:nil error:NULL])return NO;
 NSData *data=[NSJSONSerialization dataWithJSONObject:selected options:0 error:NULL];
 BOOL saved=data&&put(receipt(),encode(@{@"app":path,@"hash":hashData(data),@"created":@(created)}));
 if(!saved||![data writeToFile:file options:NSDataWritingWithoutOverwriting error:NULL]){
  if(saved)put(receipt(),nil);
  if(created)rmdir(dir.fileSystemRepresentation);
  return NO;
 }
 if(![[NSData dataWithContentsOfFile:file]isEqual:data]){cleanupFlags();return NO;}
 return YES;
}
static BOOL requestCompatibility(NSDictionary *profile){
 if([profile[@"compat"]boolValue]||![profile[@"original"]count]||[NSUserDefaults.standardUserDefaults boolForKey:@"AskedAboutFlags"])return [profile[@"compat"]boolValue];
 NSAlert *a=[NSAlert new];
 a.messageText=@"Load FastFlags from the Player folder?";
 a.informativeText=@"Some Mac builds ignore user preferences. FiveStrap can temporarily add ClientSettings inside Roblox.app for this and future launches. This may cause signature checks to fail. Existing files stay untouched. You can change this in Graphics.";
 [a addButtonWithTitle:@"Use Player folder"];[a addButtonWithTitle:@"Preferences only"];
 BOOL answer=[a runModal]==NSAlertFirstButtonReturn;
 [NSUserDefaults.standardUserDefaults setBool:YES forKey:@"AskedAboutFlags"];
 return answer;
}
static BOOL prepareFlags(NSDictionary *profile){
 if(![profile[@"compat"]boolValue]||playerRunning())return YES;
 NSDictionary *entries=profile[@"original"];
 if(![entries isKindOfClass:NSDictionary.class]||!entries.count)return YES;
 NSSet *supported=[NSSet setWithArray:@[@"DFIntCSGLevelOfDetailSwitchingDistance",@"DFIntCSGLevelOfDetailSwitchingDistanceL12",@"DFIntCSGLevelOfDetailSwitchingDistanceL23",@"DFIntCSGLevelOfDetailSwitchingDistanceL34",@"DFFlagTextureQualityOverrideEnabled",@"DFIntTextureQualityOverride",@"FIntDebugForceMSAASamples",@"DFFlagDisableDPIScale",@"FFlagDebugSkyGray",@"DFFlagDebugPauseVoxelizer",@"FIntFRMMaxGrassDistance",@"FIntFRMMinGrassDistance",@"FIntGrassMovementReducedMotionFactor"]];
 NSMutableDictionary *selected=[NSMutableDictionary dictionary];
 for(NSString *name in entries){
  if(![supported containsObject:name]||![entries[name]isKindOfClass:NSDictionary.class])continue;
  id value=entries[name][@"applied"];
  if(![value isKindOfClass:NSString.class]&&![value isKindOfClass:NSNumber.class])return NO;
  NSString *text=[value description];
  if([name containsString:@"Flag"]){
   if([value isKindOfClass:NSNumber.class])text=[value boolValue]?@"True":@"False";
   if(![@[@"True",@"False"]containsObject:text])return NO;
  }else{
   NSScanner *scanner=[NSScanner scannerWithString:text];int number;
   if(![scanner scanInt:&number]||!scanner.isAtEnd)return NO;
   text=[NSString stringWithFormat:@"%d",number];
  }
  selected[name]=text;
 }
 if(!selected.count)return YES;
 if(!stageFlags(player,selected)){
  say(exists(at(clientDir(player),@"ClientAppSettings.json"))?@"Roblox.app already has ClientAppSettings.json. Back it up and move it out before retrying.":@"Cannot write Player flags. Check System Settings → Privacy & Security → App Management for FiveStrap.");
  return NO;
 }
 NSString *token=readFile(receipt());
 dispatch_after(dispatch_time(DISPATCH_TIME_NOW,30*NSEC_PER_SEC),dispatch_get_main_queue(),^{
  if([readFile(receipt())isEqual:token]&&!cleanupFlags())say(@"Temporary flags changed or could not be removed. Check Roblox.app’s ClientSettings folder.");
 });
 return YES;
}
static void settingsTest(void){
 NSString *saved=root;
 root=at(NSTemporaryDirectory(),NSUUID.UUID.UUIDString);
 NSString *target=at(root,@"Sample.app"),*file=at(clientDir(target),@"ClientAppSettings.json");
 NSFileManager *fm=NSFileManager.defaultManager;
 if(![fm createDirectoryAtPath:at(target,@"Contents/MacOS") withIntermediateDirectories:YES attributes:nil error:NULL])exit(40);
 NSDictionary *values=@{@"DFIntTextureQualityOverride":@"0",@"FFlagDebugSkyGray":@"True"};
 NSString *originalPlayer=player;player=target;
 NSDictionary *example=@{@"compat":@YES,@"original":@{@"DFIntTextureQualityOverride":@{@"applied":@"0"},@"FFlagDebugSkyGray":@{@"applied":@YES},@"Other":@{@"applied":@1}}};
 if(!prepareFlags(example)||![decode(readFile(file))isEqual:values]||!cleanupFlags()||exists(file))exit(41);
 player=originalPlayer;
 if(!stageFlags(target,values)||!put(file,@"{}")||cleanupFlags()||![readFile(file)isEqual:@"{}"])exit(42);
 if(!put(receipt(),nil)||stageFlags(target,values)||![readFile(file)isEqual:@"{}"])exit(43);
 if(!validXML(@"<roblox><Properties/></roblox>")||validXML(@"<roblox>"))exit(44);
 [fm removeItemAtPath:root error:NULL];root=saved;
 NSLog(@"Mac temporary flag delivery, cleanup and XML checks passed.");
}
