// 1 pt 가 몇 픽셀인가 (ScreenPoints.cs 가 부른다).
// Unity 의 Screen.dpi 는 기종 표에서 읽는다. 표에 없는 새 기종에서는 어림한 값이 와서 3배 화면을 2배로 알았다 (시뮬레이터에서 실측).
#import <UIKit/UIKit.h>

extern "C" float CatPoolScreenScale(void)
{
    return (float)[UIScreen mainScreen].nativeScale;
}
