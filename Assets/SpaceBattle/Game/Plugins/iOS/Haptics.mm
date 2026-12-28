#import <UIKit/UIKit.h>

// style: UIImpactFeedbackStyle, 0 = light, 1 = medium, 2 = heavy.
extern "C" void StarDraftHapticImpact(int style)
{
    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
    [generator impactOccurred];
}
