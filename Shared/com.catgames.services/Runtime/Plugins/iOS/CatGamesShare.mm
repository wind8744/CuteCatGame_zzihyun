// 글을 건네는 공유 시트 (IosShareSheet.cs 가 부른다). Unity 의 스크립트는 메인 스레드에서 돌아 여기도 메인 스레드다.
// iPad 에서는 공유 시트가 말풍선 (popover) 으로 뜬다: 가리킬 자리 (sourceView 와 sourceRect) 를 주지 않으면 UIKit 이 예외를 던져 앱이 죽는다.
// 그래서 popoverPresentationController 가 있으면 늘 자리를 준다 (받은 자리가 없으면 화면 가운데, 화살 없이).
#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController(void);

// 떠 있는 시트. 닫히면 UIKit 이 놓아 nil 이 된다 (약한 참조): 닫힘 알림이 오지 않는 길이 있어도 떠 있지 않은 창을 떠 있다고 답하지 않는다.
static __weak UIActivityViewController *s_sheet = nil;

// 띄우라고 한 뒤 화면에 붙기까지의 사이. 시트가 살아 있는 동안에만 뜻이 있다 (IsOpen 이 그렇게 읽는다).
static bool s_isPresenting = false;

// 띄우는 사이에 닫으라는 말이 왔다: 다 뜬 직후에 닫는다
static bool s_isDismissPending = false;

static bool IsOpen(void)
{
    UIActivityViewController *sheet = s_sheet;
    if (sheet == nil)
    {
        // 시트가 사라졌으면 띄우는 중일 수 없다: 완료 블록이 불리지 않는 길이 있어도 "띄우는 중" 이 참으로 남지 않는다
        s_isPresenting = false;
        s_isDismissPending = false;
        return false;
    }

    return s_isPresenting || sheet.presentingViewController != nil;
}

static void DismissNow(void)
{
    UIActivityViewController *sheet = s_sheet;
    s_sheet = nil;
    s_isPresenting = false;
    s_isDismissPending = false;
    if (sheet != nil && sheet.presentingViewController != nil)
    {
        // 시트가 띄운 것 (메시지 쓰기 창 등) 도 함께 내려간다
        [sheet.presentingViewController dismissViewControllerAnimated:NO completion:nil];
    }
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
    if (body.length == 0 || top == nil || top.view == nil || top.view.window == nil)
    {
        // 창에 붙지 않은 뷰 위에는 UIKit 이 띄우지 않고 완료 블록도 부르지 않는다
        return 0;
    }

    UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[body] applicationActivities:nil];

    // 아래 두 블록은 뒤늦게 불릴 수 있다 (닫힌 시트의 알림이 다음 시트를 띄운 뒤에 온다): 제 시트의 것일 때만 상태를 고친다
    __weak UIActivityViewController *mine = sheet;
    sheet.completionWithItemsHandler = ^(UIActivityType type, BOOL completed, NSArray *items, NSError *error) {
        if (s_sheet != nil && s_sheet != mine)
        {
            return;
        }

        s_sheet = nil;
        s_isPresenting = false;
        s_isDismissPending = false;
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
    s_isDismissPending = false;
    [top presentViewController:sheet animated:YES completion:^{
        if (s_sheet != mine)
        {
            return;
        }

        s_isPresenting = false;
        if (s_isDismissPending)
        {
            DismissNow();
        }
    }];

    // UIKit 은 받아들인 띄우기의 관계 (presentingViewController) 를 곧바로 세운다. 서지 않았으면 띄우지 못한 것이고 완료 블록은 오지 않는다:
    // "띄우는 중" 을 참으로 남기면 IsOpen 이 영영 참이라 다시는 열리지 않는다. s_sheet 는 그대로 둔다 (약한 참조라 스스로 비고,
    // UIKit 이 미뤘다가 뒤늦게 띄우는 드문 길에서는 IsOpen 과 닫기가 그 창을 본다).
    if (sheet.presentingViewController == nil)
    {
        s_isPresenting = false;
        s_isDismissPending = false;
        return 0;
    }

    return 1;
}

extern "C" int CatGamesShareIsOpen(void)
{
    return IsOpen() ? 1 : 0;
}

extern "C" void CatGamesShareDismiss(void)
{
    if (s_isPresenting && s_sheet != nil)
    {
        // 띄우는 사이의 닫기는 UIKit 이 버리거나 (전환 중) 닫을 것을 찾지 못한다. 띄우기가 끝난 직후로 미룬다:
        // 그때까지 IsOpen 은 참이다 (창이 실제로 화면에 있고, 그 위에 또 띄우면 안 된다).
        s_isDismissPending = true;
        return;
    }

    DismissNow();
}
