// CritterAR - haptic feedback (UIImpactFeedbackGenerator / UINotificationFeedbackGenerator).
// style: 0 light, 1 medium, 2 heavy, 3 success.

#import <UIKit/UIKit.h>

extern "C" void CritterAR_Haptic(int style)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (style == 3) {
            UINotificationFeedbackGenerator* g = [[UINotificationFeedbackGenerator alloc] init];
            [g notificationOccurred:UINotificationFeedbackTypeSuccess];
            return;
        }
        UIImpactFeedbackStyle s = style == 2 ? UIImpactFeedbackStyleHeavy
                                : style == 1 ? UIImpactFeedbackStyleMedium
                                             : UIImpactFeedbackStyleLight;
        UIImpactFeedbackGenerator* g = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [g impactOccurred];
    });
}
