// Read only the beginning of a fresh Player log. Never retain or display raw log lines.
static NSUInteger loggedKeys(NSString *head,NSArray *keys){
 NSMutableSet *seen=[NSMutableSet set];
 for(NSString *line in [head componentsSeparatedByString:@"\n"]){
  if(![line containsString:@"LoadClientSettingsFromLocal"])continue;
  for(NSString *part in [line componentsSeparatedByCharactersInSet:NSCharacterSet.alphanumericCharacterSet.invertedSet])
   if(part.length&&[keys containsObject:part])[seen addObject:part];
 }
 return seen.count;
}
static NSUInteger playerLogCount(NSDate *start,NSArray *keys){
 NSString *dir=at(NSHomeDirectory(),@"Library/Logs/Roblox");
 NSFileManager *fm=NSFileManager.defaultManager;
 NSUInteger count=0;
 for(NSString *name in [fm contentsOfDirectoryAtPath:dir error:NULL]){
  if(![name.lowercaseString containsString:@"player"]||![name.pathExtension.lowercaseString isEqual:@"log"])continue;
  NSString *path=at(dir,name);
  NSDictionary *attr=[fm attributesOfItemAtPath:path error:NULL];
  if(![attr[NSFileType]isEqual:NSFileTypeRegular]||!attr[NSFileCreationDate]||[attr[NSFileCreationDate]compare:start]==NSOrderedAscending)continue;
  NSFileHandle *handle=[NSFileHandle fileHandleForReadingAtPath:path];
  NSData *head=[handle readDataUpToLength:524288 error:NULL];[handle closeAndReturnError:NULL];
  if(!head.length)continue;
  NSString *text=[[NSString alloc]initWithData:head encoding:NSISOLatin1StringEncoding];
  count=MAX(count,loggedKeys(text,keys));
 }
 return count;
}
static unsigned sessionNumber;
static NSString *lastCheck;
static void inspectDisk(NSString *message){
 if(smokeMode)return;
 NSDictionary *files=snapshot();
 if(!files){say(@"Cannot read Player settings.");return;}
 if(message)lastCheck=message;
 NSScreen *screen=window.screen?:NSScreen.mainScreen;
 NSString *display=screen.maximumFramesPerSecond>0?[NSString stringWithFormat:@"Launcher screen up to %ld Hz",(long)screen.maximumFramesPerSecond]:@"Refresh unknown";
 deliverWebMessage(mainView,@{@"disk":files,@"display":display,@"launchState":lastCheck?:@""});
}
static void monitorLaunch(NSDictionary *profile){
 unsigned ticket=++sessionNumber;
 NSArray *keys=[profile[@"original"] allKeys]?:@[];
 NSDate *start=[NSDate dateWithTimeIntervalSinceNow:-1];
 NSString *mode=keys.count?(exists(receipt())?@"Player folder + preferences":@"Preferences only"):@"No flags selected";
 inspectDisk([mode stringByAppendingString:@" · Waiting for Player"]);
 __block BOOL observed=NO;
 __block int ticks=0;
 __block NSString *evidence=@"";
 [NSTimer scheduledTimerWithTimeInterval:2 repeats:YES block:^(NSTimer *timer){
  if(ticket!=sessionNumber){[timer invalidate];return;}
  ticks++;
  if(!playerRunning()){
   if(observed||ticks>=30){
    inspectDisk(observed?[NSString stringWithFormat:@"%@ · Player quit. Files rechecked. %@",mode,evidence]:@"Player not detected. Check your selected Roblox.app.");
    [timer invalidate];
   }
   return;
  }
  observed=YES;
  if(ticks==1||ticks==3||ticks==8||ticks==15||ticks==25){
   if(!keys.count){inspectDisk(mode);return;}
   dispatch_async(dispatch_get_global_queue(QOS_CLASS_UTILITY,0),^{
    NSUInteger matches=playerLogCount(start,keys);
    dispatch_async(dispatch_get_main_queue(),^{
     if(ticket!=sessionNumber||!timer.valid)return;
     evidence=matches?[NSString stringWithFormat:@"Player log lists %lu of %lu keys. Effects unconfirmed.",(unsigned long)matches,(unsigned long)keys.count]:@"No matching startup log entries. Flag use unconfirmed.";
     inspectDisk([NSString stringWithFormat:@"%@ · %@",mode,evidence]);
    });
   });
  }
 }];
}
static NSDictionary *withDeliveryChoice(NSDictionary *next){
 NSMutableDictionary *profile=[decode(next[@"profile"])mutableCopy];
 if(![profile isKindOfClass:NSDictionary.class])return next;
 if(![profile[@"compat"]boolValue]&&requestCompatibility(profile)){
  profile[@"compat"]=@YES;
  NSMutableDictionary *changed=[next mutableCopy];changed[@"profile"]=encode(profile);return changed;
 }
 return next;
}
static BOOL persistPreferences(NSDictionary *next,NSDictionary *old){
 if(playerRunning()||!validXML(next[@"xml"])||![snapshot()isEqual:old])return NO;
 if(next[@"flags"]&&![[NSFileManager defaultManager]createDirectoryAtPath:flags.stringByDeletingLastPathComponent withIntermediateDirectories:YES attributes:nil error:NULL])return NO;
 if([next isEqual:old])return YES;
 return put(backup,encode(old))&&writeSet(next,old);
}
