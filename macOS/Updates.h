#import <Security/Security.h>
#import <CommonCrypto/CommonDigest.h>
#include <stdio.h>
#import "UpdateKey.h"

static NSString *const latestURL=@"https://api.github.com/repos/nzrolla/FiveStrap/releases/latest";
static NSString *const assetName=@"FiveStrap-macOS.zip";
static NSString *const offKey=@"DisableAutomaticUpdates";
static BOOL checking,automaticRequest;
static NSData *pending;
static NSString *pendingVersion;
static BOOL automatic(void){return ![[NSUserDefaults standardUserDefaults]boolForKey:offKey];}
static void reportUpdate(NSString *s){
 deliverWebMessage(mainView,@{@"updates":s,@"auto":@(automatic())});
}
static BOOL validNumber(NSString *ver){
 if(![ver isKindOfClass:NSString.class])return NO;
 NSRegularExpression *r=[NSRegularExpression regularExpressionWithPattern:@"^[0-9]{1,5}\\.[0-9]{1,5}\\.[0-9]{1,5}$" options:0 error:NULL];
 return [r rangeOfFirstMatchInString:ver options:0 range:NSMakeRange(0,ver.length)].length==ver.length&&ver.length>0;
}
static BOOL signatureOK(NSString *text,NSString *proof){
 NSData *der=[[NSData alloc]initWithBase64EncodedString:releaseKey options:0];
 NSData *signature=[[NSData alloc]initWithBase64EncodedString:proof options:0];
 if(!der||signature.length!=384)return NO;
 NSDictionary *attrs=@{(__bridge id)kSecAttrKeyType:(__bridge id)kSecAttrKeyTypeRSA,(__bridge id)kSecAttrKeyClass:(__bridge id)kSecAttrKeyClassPublic};
 SecKeyRef k=SecKeyCreateWithData((__bridge CFDataRef)der,(__bridge CFDictionaryRef)attrs,NULL);
 if(!k)return NO;
 BOOL ok=SecKeyVerifySignature(k,kSecKeyAlgorithmRSASignatureMessagePKCS1v15SHA256,(__bridge CFDataRef)[text dataUsingEncoding:4],(__bridge CFDataRef)signature,NULL);
 CFRelease(k);return ok;
}
static NSString *hashData(NSData *data){
 unsigned char hash[CC_SHA256_DIGEST_LENGTH];CC_SHA256(data.bytes,(CC_LONG)data.length,hash);
 NSMutableString *s=[NSMutableString string];for(int i=0;i<32;i++)[s appendFormat:@"%02x",hash[i]];return s;
}
static void fetchUpdate(NSString *url,NSUInteger limit,void (^finish)(NSData*)){
 NSMutableURLRequest *r=[NSMutableURLRequest requestWithURL:[NSURL URLWithString:url] cachePolicy:NSURLRequestReloadIgnoringLocalCacheData timeoutInterval:45];
 [r setValue:@"FiveStrap-Mac" forHTTPHeaderField:@"User-Agent"];
 [[[NSURLSession sharedSession]dataTaskWithRequest:r completionHandler:^(NSData *data,NSURLResponse *response,NSError *error){
 BOOL ok=!error&&[(NSHTTPURLResponse*)response statusCode]==200&&[response.URL.scheme isEqualToString:@"https"]&&data.length>0&&data.length<=limit;
 dispatch_async(dispatch_get_main_queue(),^{finish(ok?data:nil);});
 }]resume];
}
static void updateDone(NSString *message){
 checking=NO;reportUpdate(automaticRequest&&!automatic()?@"Automatic updates off":message);
}
static void checkApp(BOOL manual){
 if(smokeMode||checking||(!manual&&!automatic()))return;
 if(pending){reportUpdate(@"Update ready. Quit FiveStrap to install.");return;}
 checking=YES;automaticRequest=!manual;reportUpdate(@"Checking GitHub…");
 fetchUpdate(latestURL,1048576,^(NSData *data){
 NSDictionary *rel=data?[NSJSONSerialization JSONObjectWithData:data options:0 error:NULL]:nil;
 if(![rel isKindOfClass:NSDictionary.class]||[rel[@"draft"]boolValue]||[rel[@"prerelease"]boolValue]){updateDone(@"Update check unavailable. Try again later.");return;}
 NSString *tag=rel[@"tag_name"];
 if(![tag isKindOfClass:NSString.class]||![tag hasPrefix:@"v"]||!validNumber([tag substringFromIndex:1])){updateDone(@"Unsupported release tag.");return;}
 NSString *ver=[tag substringFromIndex:1],*current=[NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleShortVersionString"];
 if([ver compare:current options:NSNumericSearch]!=NSOrderedDescending){updateDone(@"FiveStrap is up to date.");return;}
 if(automaticRequest&&!automatic()){updateDone(@"Off");return;}
 NSString *url=[NSString stringWithFormat:@"https://github.com/nzrolla/FiveStrap/releases/download/%@/%@",tag,assetName];
 NSString *digest=nil;
 if([rel[@"assets"]isKindOfClass:NSArray.class])for(NSDictionary *a in rel[@"assets"]){
 if([a isKindOfClass:NSDictionary.class]&&[url isEqual:a[@"browser_download_url"]]&&[a[@"size"]longLongValue]>0&&[a[@"size"]longLongValue]<=67108864)digest=a[@"digest"];
 }
 NSString *body=rel[@"body"];
 if(![digest isKindOfClass:NSString.class]||digest.length!=71||![digest hasPrefix:@"sha256:"]||![body isKindOfClass:NSString.class]){updateDone(@"Waiting for a verified Mac build.");return;}
 NSString *hash=[digest substringFromIndex:7];
 NSString *text=[NSString stringWithFormat:@"FiveStrap|%@|%@|%@",tag,assetName,hash];
 NSRegularExpression *rx=[NSRegularExpression regularExpressionWithPattern:@"<!-- fivestrap-mac:([a-zA-Z0-9+/]{512}) -->" options:0 error:NULL];
 NSTextCheckingResult *m=[rx firstMatchInString:body options:0 range:NSMakeRange(0,body.length)];
 if(!m||!signatureOK(text,[body substringWithRange:[m rangeAtIndex:1]])){updateDone(@"Missing or invalid update signature.");return;}
 reportUpdate([NSString stringWithFormat:@"Downloading %@…",tag]);
 fetchUpdate(url,67108864,^(NSData *zip){
 if(!zip||![hashData(zip)isEqual:hash]){updateDone(@"Download or integrity check failed.");return;}
 if(!automaticRequest||automatic()){pending=zip;pendingVersion=ver;}
 updateDone([NSString stringWithFormat:@"%@ ready. Quit FiveStrap to install.",tag]);
 });
 });
}
static BOOL runTool(NSString *path,NSArray *args){
 NSTask *t=[NSTask new];t.executableURL=[NSURL fileURLWithPath:path];t.arguments=args;
 if(![t launchAndReturnError:NULL])return NO;[t waitUntilExit];return t.terminationStatus==0;
}
static BOOL swapMac(NSString *target,NSString *next){
 return renamex_np(target.fileSystemRepresentation,next.fileSystemRepresentation,RENAME_SWAP)==0;
}
static BOOL installMac(NSString *current,NSData *archive,NSString *version){
 NSFileManager *fm=NSFileManager.defaultManager;
 NSString *parent=[current stringByDeletingLastPathComponent];
 NSString *stage=at(parent,[@".FiveStrap-" stringByAppendingString:NSUUID.UUID.UUIDString]);
 if(![fm createDirectoryAtPath:stage withIntermediateDirectories:NO attributes:@{NSFilePosixPermissions:@0700} error:NULL])return NO;
 NSString *zip=at(stage,@"update.zip"),*next=at(stage,@"FiveStrap.app");
 BOOL ok=[archive writeToFile:zip atomically:YES]&&runTool(@"/usr/bin/ditto",@[@"-x",@"-k",zip,stage]);
 if(ok){
 NSDictionary *info=[NSDictionary dictionaryWithContentsOfFile:at(next,@"Contents/Info.plist")];
 ok=[@"com.nzrolla.fivestrap" isEqual:info[@"CFBundleIdentifier"]]&&[version isEqual:info[@"CFBundleShortVersionString"]]&&
 runTool(@"/usr/bin/codesign",@[@"--verify",@"--strict",next])&&swapMac(current,next);
 }
 if(ok){
 NSString *previous=at(root,@"Previous.zip");
 NSString *temp=at(root,NSUUID.UUID.UUIDString);

 if(!runTool(@"/usr/bin/ditto",@[@"-c",@"-k",@"--keepParent",next,temp])||rename(temp.fileSystemRepresentation,previous.fileSystemRepresentation)!=0)return YES;
 }
 [fm removeItemAtPath:stage error:NULL];return ok;
}
static void updateTest(void){
 NSString *s=[@"FiveStrap|v1.6.1|test|" stringByAppendingString:[@"" stringByPaddingToLength:64 withString:@"0" startingAtIndex:0]];
 if(!validNumber(@"1.6.1")||validNumber(@"2.3-beta")||!signatureOK(s,testProof)||signatureOK([s stringByAppendingString:@"x"],testProof))exit(31);
 NSString *folder=at(NSTemporaryDirectory(),NSUUID.UUID.UUIDString);
 NSFileManager *fm=NSFileManager.defaultManager;
 if(![fm createDirectoryAtPath:folder withIntermediateDirectories:NO attributes:nil error:NULL])exit(32);
 NSString *a=at(folder,@"installed"),*b=at(folder,@"new");
 if(!put(a,@"one")||!put(b,@"two")||!swapMac(a,b)||![readFile(a)isEqual:@"two"]||![readFile(b)isEqual:@"one"])exit(33);
 NSString *installed=at(folder,@"FiveStrap.app");
 NSString *source=NSBundle.mainBundle.bundlePath;
 NSData *zip=[NSData dataWithContentsOfFile:at(source.stringByDeletingLastPathComponent,assetName)];
 NSString *savedRoot=root;root=folder;
 if(!zip||![fm createDirectoryAtPath:installed withIntermediateDirectories:NO attributes:nil error:NULL]||
    installMac(installed,zip,@"0.0.0")||!installMac(installed,zip,[NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleShortVersionString"])||
    !exists(at(installed,@"Contents/MacOS/FiveStrap"))||!exists(at(folder,@"Previous.zip")))exit(34);
 root=savedRoot;
 [fm removeItemAtPath:folder error:NULL];NSLog(@"Update signature, tamper rejection and atomic swap passed.");
}
