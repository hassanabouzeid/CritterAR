// CritterAR - saves a PNG to the iPhone's Photos library (add-only permission).
// Called from ScreenshotCapture.cs; reports back with UnitySendMessage(callbackObject, "OnPhotoSaved", result).

#import <Foundation/Foundation.h>
#import <Photos/Photos.h>

extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);

static void CritterAR_Report(NSString* callbackObject, NSString* result)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UnitySendMessage([callbackObject UTF8String], "OnPhotoSaved", [result UTF8String]);
    });
}

extern "C" void CritterAR_SaveImageToPhotos(const char* path, const char* callbackObject)
{
    NSString* file = [NSString stringWithUTF8String:path];
    NSString* callback = [NSString stringWithUTF8String:callbackObject];

    [PHPhotoLibrary requestAuthorizationForAccessLevel:PHAccessLevelAddOnly handler:^(PHAuthorizationStatus status) {
        if (status != PHAuthorizationStatusAuthorized && status != PHAuthorizationStatusLimited) {
            CritterAR_Report(callback, @"denied");
            return;
        }
        [[PHPhotoLibrary sharedPhotoLibrary] performChanges:^{
            [PHAssetChangeRequest creationRequestForAssetFromImageAtFileURL:[NSURL fileURLWithPath:file]];
        } completionHandler:^(BOOL success, NSError* error) {
            CritterAR_Report(callback, success ? @"ok" : (error.localizedDescription ?: @"unknown error"));
        }];
    }];
}
