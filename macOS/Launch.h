#import <QuartzCore/QuartzCore.h>
static NSPanel *launchPanel;
static NSTextField *launchLabel;
static unsigned launchNumber;
static void finishLaunch(void){
 launchNumber++;
 [launchPanel orderOut:nil];
 launchPanel=nil;launchLabel=nil;
}
static void launchFailure(NSString *reason){
 finishLaunch();[window makeKeyAndOrderFront:nil];say(reason);
}
static void showLaunch(void){
 if(launchPanel)return;
 launchPanel=[[NSPanel alloc]initWithContentRect:NSMakeRect(0,0,368,138) styleMask:NSWindowStyleMaskNonactivatingPanel backing:NSBackingStoreBuffered defer:NO];
 launchPanel.opaque=NO;launchPanel.backgroundColor=NSColor.clearColor;
 launchPanel.level=NSFloatingWindowLevel;launchPanel.hidesOnDeactivate=NO;
 launchPanel.collectionBehavior=NSWindowCollectionBehaviorCanJoinAllSpaces|NSWindowCollectionBehaviorFullScreenAuxiliary;
 NSView *surface=launchPanel.contentView;surface.wantsLayer=YES;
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
 [launchPanel center];[launchPanel orderFrontRegardless];
 unsigned ticket=++launchNumber;
 dispatch_after(dispatch_time(DISPATCH_TIME_NOW,20*NSEC_PER_SEC),dispatch_get_main_queue(),^{
  if(ticket==launchNumber)finishLaunch();
 });
}
static void waitForPlayer(void){
 unsigned ticket=launchNumber;
 [NSTimer scheduledTimerWithTimeInterval:.25 repeats:YES block:^(NSTimer *timer){
  if(ticket!=launchNumber){[timer invalidate];return;}
  if(inGame()){finishLaunch();[timer invalidate];}
 }];
}
