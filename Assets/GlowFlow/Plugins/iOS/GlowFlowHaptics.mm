// Glow Flow dokunsal geri bildirim (iOS 10+). Haptics.cs bunu [DllImport("__Internal")] ile çağırır.
// kind: 0 hafif, 1 orta, 2 sert, 3 başarı, 4 uyarı, 5 hata
#import <UIKit/UIKit.h>

extern "C" void GlowFlowHaptic(int kind)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (kind >= 3)
        {
            UINotificationFeedbackGenerator *g = [[UINotificationFeedbackGenerator alloc] init];
            UINotificationFeedbackType type = kind == 3 ? UINotificationFeedbackTypeSuccess
                                            : kind == 4 ? UINotificationFeedbackTypeWarning
                                                        : UINotificationFeedbackTypeError;
            [g notificationOccurred:type];
            return;
        }
        UIImpactFeedbackStyle style = kind == 0 ? UIImpactFeedbackStyleLight
                                    : kind == 1 ? UIImpactFeedbackStyleMedium
                                                : UIImpactFeedbackStyleHeavy;
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
        [g impactOccurred];
    });
}
