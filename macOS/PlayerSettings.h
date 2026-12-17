#include <unistd.h>

static BOOL playerRunning(void){
 return running(bundle)||running(@"com.roblox.Roblox");
}
static BOOL validXML(NSString *text){
 if(!text.length||[text containsString:@"<!DOCTYPE"])return NO;
 NSXMLDocument *doc=[[NSXMLDocument alloc]initWithXMLString:text options:NSXMLNodeLoadExternalEntitiesNever error:NULL];
 return [doc.rootElement.name isEqual:@"roblox"];
}
static BOOL signedPlayer(void){
 NSString *req=@"anchor apple generic and certificate leaf[subject.O] = \"Roblox Corporation\" and (identifier \"com.roblox.RobloxPlayer\" or identifier \"com.roblox.Roblox\")";
 return valid(player)&&runTool(@"/usr/bin/codesign",@[@"--verify",@"-R",req,player]);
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
static BOOL prepareFlags(NSDictionary *profile){
 if(![profile[@"compat"]boolValue]||playerRunning())return YES;
 NSDictionary *entries=profile[@"original"];
 if(![entries isKindOfClass:NSDictionary.class]||!entries.count)return YES;
 NSSet *supported=[NSSet setWithArray:@[@"DFIntCSGLevelOfDetailSwitchingDistance",@"DFIntCSGLevelOfDetailSwitchingDistanceL12",@"DFIntCSGLevelOfDetailSwitchingDistanceL23",@"DFIntCSGLevelOfDetailSwitchingDistanceL34",@"DFFlagTextureQualityOverrideEnabled",@"DFIntTextureQualityOverride",@"FIntDebugForceMSAASamples",@"DFFlagDisableDPIScale",@"FFlagDebugSkyGray",@"DFFlagDebugPauseVoxelizer",@"FIntFRMMaxGrassDistance",@"FIntFRMMinGrassDistance",@"FIntGrassMovementReducedMotionFactor"]];
 NSMutableDictionary *selected=[NSMutableDictionary dictionary];
 for(NSString *name in entries){
  if(![supported containsObject:name]||![entries[name]isKindOfClass:NSDictionary.class])continue;
  id value=entries[name][@"applied"];
  if(![value isKindOfClass:NSNumber.class])return NO;
  selected[name]=value;
 }
 if(!selected.count)return YES;
 if(!stageFlags(player,selected)){
  say(@"Cannot add temporary flags. Check write access or an existing ClientSettings file. Turn off the Graphics compatibility option to launch normally.");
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
 NSDictionary *values=@{@"DFIntTextureQualityOverride":@0};
 if(!stageFlags(target,values)||![decode(readFile(file))isEqual:values]||!cleanupFlags()||exists(file))exit(41);
 if(!stageFlags(target,values)||!put(file,@"{}")||cleanupFlags()||![readFile(file)isEqual:@"{}"])exit(42);
 if(!put(receipt(),nil)||stageFlags(target,values)||![readFile(file)isEqual:@"{}"])exit(43);
 if(!validXML(@"<roblox><Properties/></roblox>")||validXML(@"<roblox>"))exit(44);
 [fm removeItemAtPath:root error:NULL];root=saved;
 NSLog(@"Mac temporary flag delivery, cleanup and XML checks passed.");
}
