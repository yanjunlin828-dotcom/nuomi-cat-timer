#import <AppKit/AppKit.h>
#import <CoreGraphics/CoreGraphics.h>

// Retained for the lifetime of the UI thread. Flags preserve overlapping sleep/lock events.
// The generation counter catches a whole sleep/wake pair between dispatcher ticks.
static int flags;
static unsigned generation;
static void watch(NSNotificationCenter *center, NSString *event, int bit, BOOL set) {
    [center addObserverForName:event object:nil queue:NSOperationQueue.mainQueue
                    usingBlock:^(NSNotification *note) {
        int next = set ? flags | bit : flags & ~bit;
        if (flags != next) { generation++; flags = next; }
    }];
}
void nuomi_watch(void) {
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        NSNotificationCenter *w = NSWorkspace.sharedWorkspace.notificationCenter;
        NSNotificationCenter *d = NSDistributedNotificationCenter.defaultCenter;
        watch(w, NSWorkspaceWillSleepNotification, 1, YES);
        watch(w, NSWorkspaceDidWakeNotification, 1, NO);
        watch(w, NSWorkspaceScreensDidSleepNotification, 2, YES);
        watch(w, NSWorkspaceScreensDidWakeNotification, 2, NO);
        watch(w, NSWorkspaceSessionDidResignActiveNotification, 4, YES);
        watch(w, NSWorkspaceSessionDidBecomeActiveNotification, 4, NO);
        watch(d, @"com.apple.screenIsLocked", 8, YES);
        watch(d, @"com.apple.screenIsUnlocked", 8, NO);
    });
}
unsigned nuomi_state(void) { return (generation << 1) | (flags != 0); }
static NSWindow *getWindow(void *h) {
    id object = (__bridge id)h;
    if ([object isKindOfClass:NSWindow.class]) return object;
    if ([object isKindOfClass:NSView.class]) return [(NSView *)object window];
    return nil;
}
void nuomi_overlay(void *h) {
    NSWindow *window = getWindow(h);
    if (!window) return;
    window.level = NSFloatingWindowLevel;
    window.hasShadow = NO;
    window.hidesOnDeactivate = NO;
    // Apply before first show, including the keyable settings window. Otherwise
    // AppKit switches to the app's old Space as soon as the panel becomes key.
    NSWindowCollectionBehavior behavior = NSWindowCollectionBehaviorCanJoinAllSpaces |
        NSWindowCollectionBehaviorFullScreenAuxiliary | NSWindowCollectionBehaviorIgnoresCycle;
#if __MAC_OS_X_VERSION_MAX_ALLOWED >= 130000
    if (@available(macOS 13.0, *))
        behavior |= NSWindowCollectionBehaviorCanJoinAllApplications;
#endif
    if (window.collectionBehavior != behavior) window.collectionBehavior = behavior;
}
void nuomi_mouse(void *h, double *x, double *y) {
    NSWindow *window = getWindow(h);
    NSPoint p = window.mouseLocationOutsideOfEventStream;
    *x = p.x; *y = window.frame.size.height - p.y;
}
void nuomi_ignore(void *h, int value) { getWindow(h).ignoresMouseEvents = value != 0; }
int nuomi_front(void) { return NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier; }
int nuomi_top(void *h) { return getWindow(h).level >= NSFloatingWindowLevel; }
int nuomi_busy(void *h) {
    @autoreleasepool {
        NSScreen *screen = getWindow(h).screen ?: NSScreen.mainScreen;
        if (!screen) return 0;
        CGDirectDisplayID display = [screen.deviceDescription[@"NSScreenNumber"] unsignedIntValue];
        CGRect target = CGDisplayBounds(display);
        // Query only onscreen window geometry. Do not capture images or inspect window titles.
        NSArray *windows = CFBridgingRelease(CGWindowListCopyWindowInfo(
          kCGWindowListOptionOnScreenOnly | kCGWindowListExcludeDesktopElements, kCGNullWindowID));
        int front = nuomi_front();
        if (front == NSProcessInfo.processInfo.processIdentifier) return 0;
        for (NSDictionary *entry in windows) {
            if ([entry[(id)kCGWindowOwnerPID] intValue] != front ||
                [entry[(id)kCGWindowLayer] intValue] != 0) continue;
            CGRect r;
            if (!CGRectMakeWithDictionaryRepresentation((__bridge CFDictionaryRef)entry[(id)kCGWindowBounds], &r)) continue;
            if (CGRectContainsRect(CGRectInset(r, -1, -1), target)) return 1;
        }
        return 0;
    }
}


#ifdef NUOMI_PROBE
// The live test looks for an actual external full-screen window below our panel.
// Do not mistake a level flag or an off-Space screenshot for a visible overlay.
int nuomi_probe_space(void *h, int pid) {
    NSWindow *w = getWindow(h);
    if (!w || !w.isVisible || !w.isOnActiveSpace ||
        !(w.occlusionState & NSWindowOcclusionStateVisible)) return 0;
    NSWindowCollectionBehavior required = NSWindowCollectionBehaviorCanJoinAllSpaces |
        NSWindowCollectionBehaviorFullScreenAuxiliary;
    if ((w.collectionBehavior & required) != required || w.level < NSFloatingWindowLevel) return 1;
    if (pid <= 0) return 2;
    CGRect display = CGDisplayBounds([w.screen.deviceDescription[@"NSScreenNumber"] unsignedIntValue]);
    NSArray *windows = CFBridgingRelease(CGWindowListCopyWindowInfo(
        kCGWindowListOptionOnScreenBelowWindow | kCGWindowListExcludeDesktopElements,
        (CGWindowID)w.windowNumber));
    for (NSDictionary *entry in windows) {
        if ([entry[(id)kCGWindowOwnerPID] intValue] != pid ||
            [entry[(id)kCGWindowLayer] intValue] != 0) continue;
        CGRect r;
        if (!CGRectMakeWithDictionaryRepresentation((__bridge CFDictionaryRef)entry[(id)kCGWindowBounds], &r)) continue;
        if (CGRectContainsRect(CGRectInset(r, -1, -1), display)) return 3;
        // Some displays reserve the camera housing / menu bar at the top.
        if (CGRectContainsRect(CGRectInset(r, -1, -1), CGRectMake(display.origin.x,
            display.origin.y + 45, display.size.width, display.size.height - 45))) return 4;
    }
    return 2;
}
void nuomi_probe_release(void) { [NSApp deactivate]; }
int nuomi_probe_ignores(void *h) { return getWindow(h).ignoresMouseEvents; }
#endif
