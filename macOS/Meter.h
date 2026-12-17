#import <ScreenCaptureKit/ScreenCaptureKit.h>
#import <CoreMedia/CoreMedia.h>
#import <QuartzCore/QuartzCore.h>

// Count complete frame timestamps in a trailing second. Never retain image buffers.
typedef struct {double stamp[1024];unsigned head,count;} FPSWindow;
static void addStamp(FPSWindow *w,double t){
 if(!isfinite(t))return;
 if(w->count&&t<=w->stamp[(w->head+1023)%1024])return;
 w->stamp[w->head]=t;w->head=(w->head+1)%1024;
 if(w->count<1024)w->count++;
 while(w->count>1&&t-w->stamp[(w->head+1024-w->count)%1024]>1.0)w->count--;
}
static int rate(FPSWindow *w){
 if(w->count<2)return 0;
 double span=w->stamp[(w->head+1023)%1024]-w->stamp[(w->head+1024-w->count)%1024];
 return span<.35?0:(int)lround((w->count-1)/span);
}
static NSString *const fpsKey=@"ShowWindowFPS",*const positionKey=@"FPSPosition";
static NSPanel *meter;
static NSString *reading=@"—",*capLabel=@"WINDOW";
static BOOL meterHidden;
static void reportMeter(NSString *status){
 deliverWebMessage(mainView,@{@"meter":@([NSUserDefaults.standardUserDefaults boolForKey:fpsKey]),@"meterStatus":status,@"meterHidden":@(meterHidden)});
}
static void positionMeter(BOOL reset){
 NSUserDefaults *prefs=NSUserDefaults.standardUserDefaults;
 if(reset)[prefs removeObjectForKey:positionKey];
 NSString *saved=[prefs stringForKey:positionKey];
 NSRect frame=NSScreen.mainScreen.visibleFrame;
 NSPoint p=NSMakePoint(NSMaxX(frame)-meter.frame.size.width-18,NSMaxY(frame)-meter.frame.size.height-18);
 if(saved){
  NSPoint q=NSPointFromString(saved);
  for(NSScreen *screen in NSScreen.screens)if(NSContainsRect(screen.frame,(NSRect){q,meter.frame.size})){p=q;break;}
 }
 [meter setFrameOrigin:p];
}
@interface MeterView:NSView
@end
@implementation MeterView
-(BOOL)acceptsFirstMouse:(NSEvent*)event{return YES;}
-(void)mouseDown:(NSEvent*)event{
 [meter performWindowDragWithEvent:event];
 [NSUserDefaults.standardUserDefaults setObject:NSStringFromPoint(meter.frame.origin) forKey:positionKey];
}
-(void)rightMouseDown:(NSEvent*)event{
 meterHidden=YES;[meter orderOut:nil];reportMeter(@"Hidden. Choose Show counter to bring it back.");
}
-(void)drawRect:(NSRect)dirty{
 NSBezierPath *plate=[NSBezierPath bezierPathWithRoundedRect:NSInsetRect(self.bounds,.5,.5) xRadius:11 yRadius:11];
 [[NSColor colorWithWhite:.075 alpha:.94]setFill];[plate fill];
 [[NSColor colorWithWhite:1 alpha:.18]setStroke];[plate stroke];
 NSColor *accent=[NSColor colorWithRed:1 green:.47 blue:.2 alpha:1];
 NSDictionary *digits=@{NSFontAttributeName:[NSFont monospacedDigitSystemFontOfSize:22 weight:NSFontWeightBold],NSForegroundColorAttributeName:NSColor.whiteColor};
 [reading drawAtPoint:NSMakePoint(63-[reading sizeWithAttributes:digits].width,9) withAttributes:digits];
 [@"FPS" drawAtPoint:NSMakePoint(72,22) withAttributes:@{NSFontAttributeName:[NSFont boldSystemFontOfSize:12],NSForegroundColorAttributeName:accent}];
 [capLabel drawAtPoint:NSMakePoint(72,8) withAttributes:@{NSFontAttributeName:[NSFont systemFontOfSize:10 weight:NSFontWeightMedium],NSForegroundColorAttributeName:NSColor.lightGrayColor}];
}
@end
static void buildMeter(void){
 meter=[[NSPanel alloc]initWithContentRect:NSMakeRect(0,0,138,46) styleMask:NSWindowStyleMaskNonactivatingPanel backing:NSBackingStoreBuffered defer:NO];
 meter.opaque=NO;meter.backgroundColor=NSColor.clearColor;meter.hasShadow=NO;
 meter.hidesOnDeactivate=NO;meter.level=NSFloatingWindowLevel;
 meter.collectionBehavior=NSWindowCollectionBehaviorCanJoinAllSpaces|NSWindowCollectionBehaviorFullScreenAuxiliary;
 meter.contentView=[[MeterView alloc]initWithFrame:meter.contentView.bounds];
 positionMeter(NO);
}
API_AVAILABLE(macos(12.3))
@interface FrameObserver:NSObject<SCStreamOutput,SCStreamDelegate>{
 SCStream *stream;
 pid_t pid;
 unsigned generation;
 FPSWindow samples;
 double last,retry;
 BOOL finding;
}
-(void)tick;
-(void)stop;
@end
@implementation FrameObserver
-(void)stop{
 generation++;finding=NO;pid=0;
 SCStream *old=stream;stream=nil;
 [old stopCaptureWithCompletionHandler:^(NSError *error){}];
 samples=(FPSWindow){0};last=0;reading=@"—";
 [meter orderOut:nil];
}
-(void)failed{
 [self stop];retry=CACurrentMediaTime()+5;
 reportMeter(@"Capture unavailable. Check Screen Recording permission and reopen FiveStrap.");
}
-(void)stream:(SCStream*)sender didStopWithError:(NSError*)error{
 dispatch_async(dispatch_get_main_queue(),^{if(sender==self->stream)[self failed];});
}
-(void)stream:(SCStream*)sender didOutputSampleBuffer:(CMSampleBufferRef)buffer ofType:(SCStreamOutputType)type{
 if(sender!=stream||type!=SCStreamOutputTypeScreen||!CMSampleBufferIsValid(buffer))return;
 NSArray *attachments=(__bridge NSArray*)CMSampleBufferGetSampleAttachmentsArray(buffer,false);
 NSNumber *status=[attachments.firstObject objectForKey:SCStreamFrameInfoStatus];
 if(!status||status.integerValue!=SCFrameStatusComplete)return;
 addStamp(&samples,CMTimeGetSeconds(CMSampleBufferGetPresentationTimeStamp(buffer)));
 last=CACurrentMediaTime();
}
-(void)tick{
 NSRunningApplication *front=NSWorkspace.sharedWorkspace.frontmostApplication;
 if(![NSUserDefaults.standardUserDefaults boolForKey:fpsKey]||meterHidden||!inGame()){
  if(stream||finding)[self stop];return;
 }
 if(pid&&pid!=front.processIdentifier)[self stop];
 if(finding||CACurrentMediaTime()<retry)return;
 if(stream){
  double age=CACurrentMediaTime()-last;
  if(age>5){[self stop];return;}
  int value=age<1?rate(&samples):0;
  reading=value?[NSString stringWithFormat:@"%d",value]:@"—";
  [meter.contentView setNeedsDisplay:YES];
  if(!meter.visible)[meter orderFrontRegardless];
  return;
 }
 if(!CGPreflightScreenCaptureAccess()){reportMeter(@"Allow Screen Recording for FiveStrap and reopen it.");retry=CACurrentMediaTime()+4;return;}
 finding=YES;pid=front.processIdentifier;
 unsigned sequence=++generation;
 [SCShareableContent getShareableContentExcludingDesktopWindows:YES onScreenWindowsOnly:YES completionHandler:^(SCShareableContent *content,NSError *error){
  dispatch_async(dispatch_get_main_queue(),^{
   if(sequence!=self->generation)return;
   self->finding=NO;
   if(error){[self failed];return;}
   if(!inGame()||self->pid!=NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier){[self stop];return;}
   SCWindow *best=nil;CGFloat area=0;
   for(SCWindow *candidate in content.windows){
    if(candidate.owningApplication.processID!=self->pid||candidate.windowLayer!=0)continue;
    CGFloat size=candidate.frame.size.width*candidate.frame.size.height;
    if(size>area){area=size;best=candidate;}
   }
   if(!best){self->retry=CACurrentMediaTime()+1;return;}
   SCContentFilter *filter=[[SCContentFilter alloc]initWithDesktopIndependentWindow:best];
   SCStreamConfiguration *config=[SCStreamConfiguration new];
   config.width=64;config.height=36;config.showsCursor=NO;config.queueDepth=3;
   config.minimumFrameInterval=kCMTimeZero;
   SCStream *source=[[SCStream alloc]initWithFilter:filter configuration:config delegate:self];
   self->stream=source;self->last=CACurrentMediaTime();
   if(![source addStreamOutput:self type:SCStreamOutputTypeScreen sampleHandlerQueue:dispatch_get_main_queue() error:NULL]){[self failed];return;}
   NSDictionary *profile=decode(readFile(settings));
   NSInteger cap=[profile isKindOfClass:NSDictionary.class]?[profile[@"fps"]integerValue]:0;
   capLabel=cap>0&&cap<=5000?[NSString stringWithFormat:@"CAP %ld",(long)cap]:@"WINDOW";
   positionMeter(NO);
   [source startCaptureWithCompletionHandler:^(NSError *err){
    dispatch_async(dispatch_get_main_queue(),^{
     if(self->stream!=source)return;
     if(err)[self failed];else reportMeter(@"Drag to move. Right-click to hide.");
    });
   }];
  });
 }];
}
@end
static FrameObserver *observer API_AVAILABLE(macos(12.3));
static void meterMessage(NSDictionary *msg){
 if(@available(macOS 12.3,*)){
  NSString *op=msg[@"op"];
  if([op isEqual:@"meter"]){
   BOOL on=[msg[@"on"]boolValue];
   [NSUserDefaults.standardUserDefaults setBool:on forKey:fpsKey];meterHidden=NO;
   if(!on)[observer stop];
   if(on&&!CGPreflightScreenCaptureAccess())CGRequestScreenCaptureAccess();
  }
  if([op isEqual:@"showMeter"])meterHidden=NO;
  if([op isEqual:@"resetMeter"]){positionMeter(YES);meterHidden=NO;}
  BOOL on=[NSUserDefaults.standardUserDefaults boolForKey:fpsKey];
  reportMeter(!on?@"Off":!CGPreflightScreenCaptureAccess()?@"Allow Screen Recording and reopen FiveStrap.":@"Switch to Roblox. Drag to move, right-click to hide.");
 }else reportMeter(@"Requires macOS 12.3 or newer.");
}
static void setupMeter(void){
 if(smokeMode){
  for(int n=30;n<=240;n*=2){
   FPSWindow w={0};
   for(int j=0;j<1500;j++){addStamp(&w,(double)j/n);addStamp(&w,(double)j/n);}
   if(rate(&w)!=n)exit(46);
  }
  buildMeter();[meter.contentView display];return;
 }
 if(@available(macOS 12.3,*)){
  buildMeter();observer=[FrameObserver new];
  [NSTimer scheduledTimerWithTimeInterval:.25 repeats:YES block:^(NSTimer *timer){[observer tick];}];
 }
}
