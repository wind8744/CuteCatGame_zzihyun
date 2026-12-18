// 짧은 진동 (IosHaptics.cs 가 부른다). 종류의 번호는 HapticKind 와 같다: 0 약하게, 1 중간, 2 세게, 3 성공.
// 만들어 둔 것을 돌려 쓰고, 낼 때마다 다음 것을 준비해 늦지 않게 한다.
#import <UIKit/UIKit.h>

static const int kImpactCount = 3;
static UIImpactFeedbackGenerator *s_impacts[kImpactCount];
static UINotificationFeedbackGenerator *s_notification;

extern "C" int CatGamesHapticsPrepare(void)
{
    if (s_notification == nil)
    {
        const UIImpactFeedbackStyle styles[kImpactCount] = {
            UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy};
        for (int i = 0; i < kImpactCount; i++)
        {
            s_impacts[i] = [[UIImpactFeedbackGenerator alloc] initWithStyle:styles[i]];
            [s_impacts[i] prepare];
        }

        s_notification = [[UINotificationFeedbackGenerator alloc] init];
    }

    // iPad 에는 진동 장치가 없다. 없는 아이폰에서는 UIKit 이 조용히 넘긴다.
    return [UIDevice currentDevice].userInterfaceIdiom == UIUserInterfaceIdiomPhone ? 1 : 0;
}

extern "C" void CatGamesHapticsPlay(int kind)
{
    if (kind < 0 || kind > kImpactCount || s_notification == nil)
    {
        return;
    }

    if (kind == kImpactCount)
    {
        [s_notification notificationOccurred:UINotificationFeedbackTypeSuccess];
        return;
    }

    [s_impacts[kind] impactOccurred];
    [s_impacts[kind] prepare];
}
