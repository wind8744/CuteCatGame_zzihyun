// 다른 앱의 소리가 나는가 (IosOtherAudio.cs 가 부른다).
// 다른 앱이 음악을 시작하거나 끝낼 때의 알림은 앱이 앞에 있을 때만 온다. 그래서 앱이 다시 앞에 설 때도 한 번 읽는다.
#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>
#include <atomic>

static std::atomic<int> s_isPlaying(0);
static bool s_isWatching = false;

static void ReadHint(void)
{
    s_isPlaying = [AVAudioSession sharedInstance].secondaryAudioShouldBeSilencedHint ? 1 : 0;
}

extern "C" void CatGamesOtherAudioWatch(void)
{
    ReadHint();
    if (s_isWatching)
    {
        return;
    }

    // 앱이 사는 동안 듣는다. 떼지 않는다.
    s_isWatching = true;
    NSNotificationCenter *center = [NSNotificationCenter defaultCenter];
    [center addObserverForName:AVAudioSessionSilenceSecondaryAudioHintNotification
                        object:nil
                         queue:[NSOperationQueue mainQueue]
                    usingBlock:^(NSNotification *note) {
                        NSNumber *type = note.userInfo[AVAudioSessionSilenceSecondaryAudioHintTypeKey];
                        s_isPlaying = type.unsignedIntegerValue == AVAudioSessionSilenceSecondaryAudioHintTypeBegin ? 1 : 0;
                    }];
    [center addObserverForName:UIApplicationDidBecomeActiveNotification
                        object:nil
                         queue:[NSOperationQueue mainQueue]
                    usingBlock:^(NSNotification *note) {
                        ReadHint();
                    }];
}

extern "C" int CatGamesOtherAudioIsPlaying(void)
{
    return s_isPlaying;
}
