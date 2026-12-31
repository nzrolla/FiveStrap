#include <sys/socket.h>
#include <sys/un.h>
#include <unistd.h>
#include <stdatomic.h>

// The serial queue owns the connection and log cursor. Only the UI reads Spotify.
static dispatch_queue_t discordQueue;
static int discordFD=-1;
static atomic_int discordEpoch;
static BOOL discordOn,discordBusy;
static NSString *discordPlace,*discordFile,*discordIcon,*discordGame,*discordPage,*discordLast;
static unsigned long long discordOffset;
static NSTimeInterval discordNext,discordRetry,discordHeartbeat;
static NSDictionary *lastCard;
static void discordStatus(NSString *text){
 deliverWebMessage(mainView,@{@"discord":@(discordOn),@"discordStatus":text});
}
static void discordDrop(void){
 if(discordFD>=0)close(discordFD);
 discordFD=-1;discordNext=0;discordLast=nil;
}
static BOOL discordIO(void *buffer,size_t len,BOOL sending){
 char *p=buffer;
 while(len){
  ssize_t n=sending?send(discordFD,p,len,0):recv(discordFD,p,len,0);
  if(n<=0)return NO;
  len-=n;p+=n;
 }
 return YES;
}
static BOOL discordSend(uint32_t op,NSData *data){
 uint32_t header[2]={op,(uint32_t)data.length};
 return discordIO(header,8,YES)&&discordIO((void*)data.bytes,data.length,YES);
}
static BOOL discordRequest(NSDictionary *body,NSString *nonce){
 if(!discordSend(nonce?1:0,[NSJSONSerialization dataWithJSONObject:body options:0 error:NULL]))return NO;
 for(int i=0;i<10;i++){
  uint32_t h[2];
  if(!discordIO(h,8,NO)||h[1]>1048576)return NO;
  NSMutableData *data=[NSMutableData dataWithLength:h[1]];
  if(!discordIO(data.mutableBytes,h[1],NO))return NO;
  if(h[0]==3){if(!discordSend(4,data))return NO;continue;}
  if(h[0]!=1)return NO;
  NSDictionary *reply=[NSJSONSerialization JSONObjectWithData:data options:0 error:NULL];
  if(![reply isKindOfClass:NSDictionary.class]||[reply[@"evt"]isEqual:@"ERROR"])return NO;
  if(nonce?[nonce isEqual:reply[@"nonce"]]:[reply[@"evt"]isEqual:@"READY"])return YES;
 }
 return NO;
}
static BOOL discordConnect(void){
 if(discordFD>=0)return YES;
 NSDictionary *env=NSProcessInfo.processInfo.environment;
 for(NSString *dir in @[env[@"XDG_RUNTIME_DIR"]?:@"",env[@"TMPDIR"]?:NSTemporaryDirectory(),@"/tmp"]){
  if(!dir.length)continue;
  for(int i=0;i<10;i++){
   NSString *path=at(dir,[NSString stringWithFormat:@"discord-ipc-%d",i]);
   struct sockaddr_un addr={0};addr.sun_family=AF_UNIX;addr.sun_len=sizeof(addr);
   if(![path getFileSystemRepresentation:addr.sun_path maxLength:sizeof(addr.sun_path)])continue;
   discordFD=socket(AF_UNIX,SOCK_STREAM,0);
   if(discordFD<0)return NO;
   int yes=1;struct timeval tv={3,0};
   setsockopt(discordFD,SOL_SOCKET,SO_NOSIGPIPE,&yes,sizeof(yes));
   setsockopt(discordFD,SOL_SOCKET,SO_RCVTIMEO,&tv,sizeof(tv));
   setsockopt(discordFD,SOL_SOCKET,SO_SNDTIMEO,&tv,sizeof(tv));
   if(connect(discordFD,(struct sockaddr*)&addr,sizeof(addr))==0)
    return discordRequest(@{@"v":@1,@"client_id":@"1588210124072292536"},nil);
   discordDrop();
  }
 }
 return NO;
}
static NSString *placeInLog(NSString *lines,NSString *old){
 static NSRegularExpression *events;
 if(!events)events=[NSRegularExpression regularExpressionWithPattern:@"\\[FLog::Output\\]\\s*! Joining game '[^'\\r\\n]+' place ([0-9]{1,20})\\b|\\[FLog::(?:Network|SingleSurfaceApp)\\].*(?:Disconnect reason received|leaveUGCGameInternal|returnToLuaApp)" options:0 error:NULL];
 NSTextCheckingResult *m=[events matchesInString:lines options:0 range:NSMakeRange(0,lines.length)].lastObject;
 if(!m)return old;
 NSRange r=[m rangeAtIndex:1];
 return r.location==NSNotFound?nil:[lines substringWithRange:r];
}
static NSString *discordReadPlace(NSDate *start){
 static NSString *previous;
 if(!start){discordFile=nil;return nil;}
 NSString *folder=at(NSHomeDirectory(),@"Library/Logs/Roblox"),*file=nil;
 NSDate *latest=nil;
 NSFileManager *fm=NSFileManager.defaultManager;
 for(NSString *name in [fm contentsOfDirectoryAtPath:folder error:NULL]){
  if(![name containsString:@"_Player_"]||![name hasSuffix:@".log"]||[name containsString:@"CrashHandler"])continue;
  NSString *path=at(folder,name);
  NSDictionary *info=[fm attributesOfItemAtPath:path error:NULL];
  NSDate *modified=info[NSFileModificationDate];
  if([info[NSFileCreationDate]timeIntervalSinceDate:start]<-10||(latest&&[modified compare:latest]!=NSOrderedDescending))continue;
  latest=modified;file=path;
 }
 if(!file)return nil;
 NSFileHandle *f=[NSFileHandle fileHandleForReadingAtPath:file];
 if(!f)return nil;
 unsigned long long end=0;
 if(![f seekToEndReturningOffset:&end error:NULL])return nil;
 if(![file isEqual:discordFile]||end<discordOffset){discordFile=file;discordOffset=0;previous=nil;}
 if(![f seekToOffset:discordOffset error:NULL])return nil;
 while(discordOffset<end){
  NSData *chunk=[f readDataUpToLength:262144 error:NULL];
  if(!chunk.length)break;
  NSString *lines=[[NSString alloc]initWithData:chunk encoding:NSISOLatin1StringEncoding];
  NSRange last=[lines rangeOfString:@"\n" options:NSBackwardsSearch];
  NSUInteger count=last.location==NSNotFound?chunk.length:last.location+1;
  previous=placeInLog([lines substringToIndex:count],previous);
  discordOffset+=count;
  if(count<chunk.length&&![f seekToOffset:discordOffset error:NULL])break;
 }
 [f closeAndReturnError:NULL];return previous;
}
static NSDictionary *discordLookup(NSString *url,BOOL first){
 dispatch_semaphore_t sem=dispatch_semaphore_create(0);
 __block NSDictionary *result=nil;
 fetchUpdate(url,1048576,^(NSData *data){
  id obj=data?[NSJSONSerialization JSONObjectWithData:data options:0 error:NULL]:nil;
  if([obj isKindOfClass:NSDictionary.class]){
   if(first)obj=[obj[@"data"]isKindOfClass:NSArray.class]?[obj[@"data"]firstObject]:nil;
   if([obj isKindOfClass:NSDictionary.class])result=obj;
  }
  dispatch_semaphore_signal(sem);
 });
 if(dispatch_semaphore_wait(sem,dispatch_time(DISPATCH_TIME_NOW,8*NSEC_PER_SEC)))return nil;
 return result;
}
static BOOL discordResolve(NSString *place){
 if([place isEqual:discordPlace]&&NSDate.timeIntervalSinceReferenceDate<discordRetry)return YES;
 NSNumber *uid=discordLookup([NSString stringWithFormat:@"https://apis.roblox.com/universes/v1/places/%@/universe",place],NO)[@"universeId"];
 if(![uid isKindOfClass:NSNumber.class])return NO;
 NSDictionary *game=discordLookup([NSString stringWithFormat:@"https://games.roblox.com/v1/games?universeIds=%@",uid],YES);
 if(![game[@"name"]isKindOfClass:NSString.class]||![game[@"rootPlaceId"]isKindOfClass:NSNumber.class])return NO;
 discordGame=game[@"name"];discordPlace=place;
 discordPage=[NSString stringWithFormat:@"https://www.roblox.com/games/%@",game[@"rootPlaceId"]];
 NSString *url=discordLookup([NSString stringWithFormat:@"https://thumbnails.roblox.com/v1/games/icons?universeIds=%@&size=512x512&format=Png&isCircular=false",uid],YES)[@"imageUrl"];
 discordIcon=([url isKindOfClass:NSString.class]&&[url hasPrefix:@"https://"]&&[[NSURL URLWithString:url].host hasSuffix:@".rbxcdn.com"])?url:nil;
 discordRetry=NSDate.timeIntervalSinceReferenceDate+(discordIcon?3600:60);
 return YES;
}
static NSString *discordTrim(NSString *text,NSUInteger max){
 if(text.length<=max)return text;
 NSRange r=[text rangeOfComposedCharacterSequenceAtIndex:max-1];
 return [[text substringToIndex:r.location]stringByAppendingString:@"…"];
}
static NSString *discordTime(int n){return [NSString stringWithFormat:@"%d:%02d",n/60,n%60];}
static NSDictionary *discordCard(NSArray *song,long long now){
 NSMutableDictionary *card=[@{@"type":@0,@"details":[NSString stringWithFormat:@"Playing %@ With FiveStrap",discordTrim(discordGame,104)],
 @"buttons":@[@{@"label":@"Open Roblox game",@"url":discordPage},@{@"label":@"Download",@"url":@"https://github.com/nzrolla/FiveStrap/releases/latest"}]}mutableCopy];
 if(discordIcon)card[@"assets"]=@{@"large_image":discordIcon,@"large_text":discordTrim(discordGame,120),
  @"small_image":@"https://avatars.githubusercontent.com/u/9919?s=128",
  @"small_text":@"FiveStrap on GitHub",@"small_url":@"https://github.com/nzrolla/FiveStrap"};
 if(song.count>=5&&[song[4]boolValue]&&[song[0]length]){
  int duration=(int)ceil([song[3]doubleValue]/1000.0),pos=MAX(0,MIN(duration,[song[2]intValue]));
  NSString *progress=duration>0?[NSString stringWithFormat:@" (%@)",discordTime(duration)]:@"";
  if(pos<duration){
   card[@"type"]=@2;
   card[@"timestamps"]=@{@"start":@(now-pos),@"end":@(now-pos+duration)};
  }
  card[@"state"]=discordTrim([NSString stringWithFormat:@"Listening to %@ — %@%@",discordTrim(song[0],47),discordTrim(song[1],36),progress],128);
 }
 return card;
}
static BOOL sameMusic(NSDictionary *a,NSDictionary *b){
 NSString *label=a[@"state"];
 if(!label||!b[@"state"])return label==b[@"state"];
 return [label isEqual:b[@"state"]]&&llabs([a[@"timestamps"][@"start"]longLongValue]-[b[@"timestamps"][@"start"]longLongValue])<=1&&
  llabs([a[@"timestamps"][@"end"]longLongValue]-[b[@"timestamps"][@"end"]longLongValue])<=1;
}
static NSString *discordUpdate(NSDate *start,int epoch){
 NSString *place=discordReadPlace(start);
 if(!place.length){discordDrop();return @"Waiting for a Roblox game";}
 if(![place isEqual:discordLast])discordDrop();
 if(NSDate.timeIntervalSinceReferenceDate<discordNext)return nil;
 if(!discordConnect()){discordDrop();return @"Open Discord desktop · retrying";}
 if(!discordResolve(place)){discordDrop();return @"Game details unavailable · retrying";}
 __block NSArray *track=nil;__block BOOL active=NO;
 dispatch_sync(dispatch_get_main_queue(),^{
  if(epoch==atomic_load(&discordEpoch)&&playerRunning()){active=YES;spotify(@"read");track=discordSong;}
 });
 if(!active||![place isEqual:discordReadPlace(start)]||epoch!=atomic_load(&discordEpoch)){discordDrop();return nil;}
 NSDictionary *card=discordCard(track,(long long)NSDate.date.timeIntervalSince1970);
 if(discordLast&&sameMusic(card,lastCard)&&NSDate.timeIntervalSinceReferenceDate<discordHeartbeat){
  discordNext=NSDate.timeIntervalSinceReferenceDate+1.5;
  return nil;
 }
 NSString *nonce=NSUUID.UUID.UUIDString;
 if(!discordRequest(@{@"cmd":@"SET_ACTIVITY",@"nonce":nonce,@"args":@{@"pid":@(getpid()),@"activity":card}},nonce)){
  discordDrop();return @"Discord rejected the activity · retrying";
 }
 lastCard=card;discordHeartbeat=NSDate.timeIntervalSinceReferenceDate+30;discordNext=NSDate.timeIntervalSinceReferenceDate+3.5;discordLast=place;
 return [@"Sharing " stringByAppendingString:discordGame];
}
static void discordTick(void){
 if(!discordOn||discordBusy||smokeMode)return;
 discordBusy=YES;int epoch=atomic_load(&discordEpoch);
 NSRunningApplication *client=[NSRunningApplication runningApplicationsWithBundleIdentifier:bundle].firstObject?:[NSRunningApplication runningApplicationsWithBundleIdentifier:@"com.roblox.Roblox"].firstObject;
 NSDate *start=client.launchDate;
 dispatch_async(discordQueue,^{
  NSString *status=discordUpdate(start,epoch);
  dispatch_async(dispatch_get_main_queue(),^{
   discordBusy=NO;
   if(status&&epoch==atomic_load(&discordEpoch))discordStatus(status);
  });
 });
}
static void discordSet(BOOL on){
 if(!discordQueue)discordQueue=dispatch_queue_create("FiveStrap.Discord",DISPATCH_QUEUE_SERIAL);
 discordOn=on;atomic_fetch_add(&discordEpoch,1);
 [NSUserDefaults.standardUserDefaults setBool:on forKey:@"DiscordPresence"];
 if(!on)dispatch_async(discordQueue,^{discordDrop();discordFile=nil;});
 discordStatus(on?@"Waiting for a Roblox game":@"Share game, Spotify track and progress");
 discordTick();
}
