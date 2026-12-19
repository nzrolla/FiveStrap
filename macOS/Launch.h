#import <QuartzCore/QuartzCore.h>
static NSPanel *launchPanel;
static NSTextField *launchLabel;
static unsigned launchNumber;
static BOOL updatingPlayer;
static void finishLaunch(void){
 launchNumber++;
 [launchPanel orderOut:nil];
 launchPanel=nil;launchLabel=nil;
}
static void launchFailure(NSString *reason){
 finishLaunch();[window makeKeyAndOrderFront:nil];say(reason);
}
static NSRect launchFrame(NSRect screen){
 CGFloat scale=MAX(1.,MIN(1.5,sqrt(MIN(NSWidth(screen)/1920.,NSHeight(screen)/1080.))));
 CGFloat w=2*round(184*scale),h=2*round(69*scale);
 return NSMakeRect(NSMidX(screen)-w/2,NSMidY(screen)-h/2,w,h);
}
static void testLaunchFrame(void){
 for(int height=1440;height<=2160;height+=720)for(int density=1;density<=2;density++){
  NSRect screen=NSMakeRect(-2560,300,height*16./9/density,height/density);
  NSRect frame=launchFrame(screen);
  if(!NSContainsRect(screen,frame)||fabs(NSMidX(frame)-NSMidX(screen))>.01||fabs(NSMidY(frame)-NSMidY(screen))>.01)exit(47);
 }
}
static void showLaunch(void){
 if(launchPanel)return;
 NSScreen *display=NSScreen.mainScreen;
 NSPoint pointer=NSEvent.mouseLocation;
 for(NSScreen *screen in NSScreen.screens)if(NSPointInRect(pointer,screen.frame)){display=screen;break;}
 NSRect frame=launchFrame(display.frame);
 launchPanel=[[NSPanel alloc]initWithContentRect:frame styleMask:NSWindowStyleMaskNonactivatingPanel backing:NSBackingStoreBuffered defer:NO];
 launchPanel.opaque=NO;launchPanel.backgroundColor=NSColor.clearColor;
 launchPanel.level=NSFloatingWindowLevel;launchPanel.hidesOnDeactivate=NO;
 launchPanel.collectionBehavior=NSWindowCollectionBehaviorCanJoinAllSpaces|NSWindowCollectionBehaviorFullScreenAuxiliary;
 NSView *surface=launchPanel.contentView;
 [surface setBoundsSize:NSMakeSize(368,138)];
 surface.wantsLayer=YES;
 surface.layer.backgroundColor=[NSColor colorWithRed:.078 green:.086 blue:.102 alpha:1].CGColor;
 surface.layer.cornerRadius=18;surface.layer.borderWidth=1;
 surface.layer.borderColor=[NSColor colorWithWhite:1 alpha:.14].CGColor;
 NSImageView *logo=[NSImageView imageViewWithImage:NSApp.applicationIconImage];
 logo.frame=NSMakeRect(20,52,60,60);[surface addSubview:logo];
 NSTextField *title=[NSTextField labelWithString:@"FiveStrap"];
 title.font=[NSFont boldSystemFontOfSize:22];title.textColor=NSColor.whiteColor;
 title.frame=NSMakeRect(92,81,245,29);[surface addSubview:title];
 launchLabel=[NSTextField labelWithString:@"Preparing Roblox…"];
 launchLabel.font=[NSFont systemFontOfSize:14];launchLabel.textColor=NSColor.lightGrayColor;
 launchLabel.frame=NSMakeRect(92,56,255,21);[surface addSubview:launchLabel];
 CALayer *track=[CALayer layer];track.frame=CGRectMake(28,27,312,4);track.cornerRadius=2;
 track.backgroundColor=[NSColor colorWithWhite:.21 alpha:1].CGColor;[surface.layer addSublayer:track];
 CALayer *pulse=[CALayer layer];pulse.frame=CGRectMake(0,0,96,4);pulse.cornerRadius=2;
 pulse.backgroundColor=[NSColor colorWithRed:1 green:.47 blue:.22 alpha:1].CGColor;[track addSublayer:pulse];
 CABasicAnimation *travel=[CABasicAnimation animationWithKeyPath:@"position.x"];
 travel.fromValue=@48;travel.toValue=@264;travel.autoreverses=YES;travel.duration=.85;travel.repeatCount=HUGE_VALF;
 travel.timingFunction=[CAMediaTimingFunction functionWithName:kCAMediaTimingFunctionEaseInEaseOut];
 [pulse addAnimation:travel forKey:@"loading"];
 [launchPanel setFrame:frame display:NO];[launchPanel orderFrontRegardless];
 unsigned ticket=++launchNumber;
 dispatch_after(dispatch_time(DISPATCH_TIME_NOW,20*NSEC_PER_SEC),dispatch_get_main_queue(),^{
  if(ticket==launchNumber&&!updatingPlayer)finishLaunch();
 });
}
static void waitForPlayer(void){
 unsigned ticket=launchNumber;
 double deadline=NSDate.timeIntervalSinceReferenceDate+20;
 [NSTimer scheduledTimerWithTimeInterval:.25 repeats:YES block:^(NSTimer *timer){
  if(ticket!=launchNumber){[timer invalidate];return;}
  if(inGame()||NSDate.timeIntervalSinceReferenceDate>=deadline){finishLaunch();[timer invalidate];}
 }];
}
