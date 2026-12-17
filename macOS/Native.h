#include <stddef.h>
#ifdef MAC_SDK
#import <Cocoa/Cocoa.h>
#import <WebKit/WebKit.h>
#else
typedef signed char BOOL;
typedef unsigned long NSUInteger;
typedef long NSInteger;
typedef double CGFloat;
typedef struct {double x,y;} NSPoint;
typedef struct {double width,height;} NSSize;
typedef struct {NSPoint origin;NSSize size;} NSRect;
#define NSMakeRect(x,y,w,h) ((NSRect){{x,y},{w,h}})
#define NSMakeSize(w,h) ((NSSize){w,h})
#define nil ((id)0)
#define YES 1
#define NO 0
@class NSString,NSDictionary,NSArray,NSData,NSURL,NSWindow,NSError,NSAppleEventDescriptor;
extern NSString *NSHomeDirectory(void);
@protocol NSApplicationDelegate @end
@protocol WKScriptMessageHandler @end
@interface NSObject
+(id)new; +(id)alloc; +(Class)class; -(BOOL)isKindOfClass:(Class)c;
@end
@interface NSString:NSObject
+(id)stringWithFormat:(NSString*)format,...;
+(id)stringWithContentsOfFile:(NSString*)f encoding:(NSUInteger)e error:(NSError**)err;
-(id)initWithData:(NSData*)data encoding:(NSUInteger)e;
-(NSString*)stringByAppendingPathComponent:(NSString*)f;
-(NSString*)stringByAppendingString:(NSString*)s;
-(BOOL)isEqualToString:(NSString*)s; -(NSUInteger)length;
-(BOOL)writeToFile:(NSString*)f atomically:(BOOL)a encoding:(NSUInteger)e error:(NSError**)err;
-(NSData*)dataUsingEncoding:(NSUInteger)e;
-(NSString*)path;
@end
@interface NSArray:NSObject
+(id)arrayWithObjects:(const id[])objs count:(NSUInteger)n;
-(NSUInteger)count; -(id)objectAtIndexedSubscript:(NSUInteger)i;
@end
@interface NSMutableArray:NSArray
+(id)array; -(void)addObject:(id)obj;
@end
@interface NSDictionary:NSObject
+(id)dictionaryWithObjects:(const id[])obj forKeys:(const id[])keys count:(NSUInteger)n;
-(id)objectForKeyedSubscript:(id)key;
@end
@interface NSMutableDictionary:NSDictionary
+(id)dictionary; -(void)setObject:(id)o forKeyedSubscript:(id)key;
@end
@interface NSNumber:NSObject
+(id)numberWithBool:(BOOL)b; +(id)numberWithInt:(int)i;
-(BOOL)boolValue;
@end
@interface NSJSONSerialization:NSObject
+(NSData*)dataWithJSONObject:(id)o options:(NSUInteger)opt error:(NSError**)err;
+(id)JSONObjectWithData:(NSData*)data options:(NSUInteger)opt error:(NSError**)err;
@end
@interface NSError:NSObject
-(NSString*)localizedDescription;
@end
@interface NSURL:NSObject
+(id)fileURLWithPath:(NSString*)p; +(id)URLWithString:(NSString*)s; -(NSString*)path;
@end
@interface NSFileManager:NSObject
+(id)defaultManager; -(BOOL)fileExistsAtPath:(NSString*)f;
-(BOOL)createDirectoryAtPath:(NSString*)p withIntermediateDirectories:(BOOL)b attributes:(NSDictionary*)d error:(NSError**)err;
-(BOOL)removeItemAtPath:(NSString*)p error:(NSError**)err;
@end
@interface NSBundle:NSObject
+(id)mainBundle; +(id)bundleWithPath:(NSString*)p; -(NSString*)bundleIdentifier; -(NSString*)resourcePath;
-(id)objectForInfoDictionaryKey:(NSString*)key;
@end
@interface NSRunningApplication:NSObject
+(NSArray*)runningApplicationsWithBundleIdentifier:(NSString*)s; -(NSString*)bundleIdentifier;
@end
@interface NSWorkspace:NSObject
+(NSWorkspace*)sharedWorkspace; -(NSRunningApplication*)frontmostApplication;
-(BOOL)openURL:(NSURL*)url; -(NSURL*)URLForApplicationWithBundleIdentifier:(NSString*)s;
@end
@interface NSOpenPanel:NSObject
+(NSOpenPanel*)openPanel; -(NSInteger)runModal; -(NSURL*)URL; -(void)setAllowedFileTypes:(NSArray*)ar;
@end
@interface NSView:NSObject
-(void)setAutoresizingMask:(NSUInteger)m;
@end
@interface NSWindow:NSObject
-(id)initWithContentRect:(NSRect)r styleMask:(NSUInteger)style backing:(NSUInteger)b defer:(BOOL)yes;
-(void)setDelegate:(id)d; -(void)setTitle:(NSString*)s; -(void)setMinSize:(NSSize)s; -(void)setContentView:(NSView*)v; -(void)center;
-(void)makeKeyAndOrderFront:(id)sender; -(void)setReleasedWhenClosed:(BOOL)b; -(void)setCollectionBehavior:(NSUInteger)m;
-(void)setLevel:(NSInteger)l; -(void)setMovableByWindowBackground:(BOOL)b; -(BOOL)setFrameAutosaveName:(NSString*)n;
-(void)orderFrontRegardless; -(void)orderOut:(id)sender; -(BOOL)isVisible;
@end
@interface NSPanel:NSWindow
-(void)setHidesOnDeactivate:(BOOL)b; -(void)setFloatingPanel:(BOOL)b;
@end
@interface NSMenu:NSObject
-(id)initWithTitle:(NSString*)s; -(void)addItem:(id)i;
-(id)addItemWithTitle:(NSString*)s action:(SEL)a keyEquivalent:(NSString*)key;
@end
@interface NSMenuItem:NSObject
-(void)setSubmenu:(NSMenu*)menu;
@end
@interface NSApplication:NSObject
+(NSApplication*)sharedApplication; -(void)setDelegate:(id)d; -(BOOL)setActivationPolicy:(NSInteger)p;
-(void)setMainMenu:(NSMenu*)m; -(void)activateIgnoringOtherApps:(BOOL)b; -(void)run; -(void)terminate:(id)s;
@end
@interface WKUserContentController:NSObject
-(void)addScriptMessageHandler:(id)o name:(NSString*)s;
@end
@interface WKWebViewConfiguration:NSObject
-(WKUserContentController*)userContentController;
@end
@interface WKWebView:NSView
-(id)initWithFrame:(NSRect)r configuration:(WKWebViewConfiguration*)config;
-(id)loadFileURL:(NSURL*)url allowingReadAccessToURL:(NSURL*)dir;
-(void)evaluateJavaScript:(NSString*)script completionHandler:(id)b;
@end
@interface WKScriptMessage:NSObject
-(id)body; -(WKWebView*)webView;
@end
@interface NSTimer:NSObject
+(id)scheduledTimerWithTimeInterval:(double)t target:(id)obj selector:(SEL)s userInfo:(id)i repeats:(BOOL)b;
@end
@interface NSAppleScript:NSObject
-(id)initWithSource:(NSString*)s; -(NSAppleEventDescriptor*)executeAndReturnError:(NSDictionary**)error;
@end
@interface NSAppleEventDescriptor:NSObject
-(NSString*)stringValue; -(id)descriptorAtIndex:(NSInteger)i; -(NSInteger)numberOfItems;
@end
#endif


