// 글을 건네는 공유 시트 (IosShareSheet.cs 가 부른다). Unity 의 스크립트는 메인 스레드에서 돌아 여기도 메인 스레드다.
// iPad 에서는 공유 시트가 말풍선 (popover) 으로 뜬다: 가리킬 자리 (sourceView 와 sourceRect) 를 주지 않으면 UIKit 이 예외를 던져 앱이 죽는다.
// 그래서 popoverPresentationController 가 있으면 늘 자리를 준다 (받은 자리가 없으면 화면 가운데, 화살 없이).
#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController(void);

// 떠 있는 시트. 닫히면 UIKit 이 놓아 nil 이 된다 (약한 참조): 닫힘 알림이 오지 않는 길이 있어도 떠 있지 않은 창을 떠 있다고 답하지 않는다.
static __weak UIActivityViewController *s_sheet = nil;

// 띄우라고 한 뒤 화면에 붙기까지의 사이
static bool s_isPresenting = false;

static bool IsOpen(void)
{
    UIActivityViewController *sheet = s_sheet;
    return s_isPresenting || (sheet != nil && sheet.presentingViewController != nil);
}

// 지금 맨 위에 떠 있는 것 위에 띄운다 (Unity 의 뷰 위에 다른 창이 떠 있을 수 있다)
static UIViewController *TopController(void)
{
    UIViewController *top = UnityGetGLViewController();
    while (top.presentedViewController != nil && !top.presentedViewController.isBeingDismissed)
    {
        top = top.presentedViewController;
    }

    return top;
}

// x, y, width, height: 화면을 1 로 본 네모, 왼쪽 위가 원점 (ShareAnchor). 넓이가 없으면 자리가 없다.
extern "C" int CatGamesShareText(const char *text, float x, float y, float width, float height)
{
    if (text == NULL || IsOpen())
    {
        return 0;
    }

    NSString *body = [NSString stringWithUTF8String:text];
    UIViewController *top = TopController();
    if (body.length == 0 || top == nil || top.view == nil)
    {
        return 0;
    }

    UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[body] applicationActivities:nil];
    sheet.completionWithItemsHandler = ^(UIActivityType type, BOOL completed, NSArray *items, NSError *error) {
        s_sheet = nil;
        s_isPresenting = false;
    };

    UIPopoverPresentationController *popover = sheet.popoverPresentationController;
    if (popover != nil)
    {
        CGRect bounds = top.view.bounds;
        popover.sourceView = top.view;
        if (width > 0.0f && height > 0.0f)
        {
            popover.sourceRect = CGRectMake(
                bounds.origin.x + x * bounds.size.width, bounds.origin.y + y * bounds.size.height, width * bounds.size.width, height * bounds.size.height);
        }
        else
        {
            popover.sourceRect = CGRectMake(CGRectGetMidX(bounds), CGRectGetMidY(bounds), 0.0, 0.0);
            popover.permittedArrowDirections = (UIPopoverArrowDirection)0;
        }
    }

    s_sheet = sheet;
    s_isPresenting = true;
    [top presentViewController:sheet animated:YES completion:^{
        s_isPresenting = false;
    }];
    return 1;
}

extern "C" int CatGamesShareIsOpen(void)
{
    return IsOpen() ? 1 : 0;
}

extern "C" void CatGamesShareDismiss(void)
{
    UIActivityViewController *sheet = s_sheet;
    s_sheet = nil;
    s_isPresenting = false;
    if (sheet != nil && sheet.presentingViewController != nil)
    {
        // 시트가 띄운 것 (메시지 쓰기 창 등) 도 함께 내려간다
        [sheet.presentingViewController dismissViewControllerAnimated:NO completion:nil];
    }
}
