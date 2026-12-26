using System.IO;
using NUnit.Framework;
using UnityEngine;
using CatGames.Sharing;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>
    /// 공유 창의 인터페이스: 에디터에는 창이 없고, 가리킬 자리는 화면의 비율로 (왼쪽 위가 원점) 건너가고, 적어 두는 가짜는 진짜처럼 떠 있는 동안 다시 열리지 않는다.
    /// 네이티브 쪽은 기기에서만 돈다: 여기서는 이름이 맞는지와, iPad 에서 죽지 않게 하는 줄이 있는지를 소스에서 본다.
    /// </summary>
    public sealed class ShareSheetTests
    {
        private const string NativePath = "Packages/com.catgames.services/Runtime/Plugins/iOS/CatGamesShare.mm";
        private const string BridgePath = "Packages/com.catgames.services/Runtime/Sharing/IosShareSheet.cs";
        private const float Tolerance = 0.0001f;

        [Test]
        public void Factory_InEditor_HasNoSheet()
        {
            IShareSheet sheet = ShareSheetFactory.Create();

            Assert.IsInstanceOf<NullShareSheet>(sheet);
            Assert.IsFalse(sheet.IsSupported);
            Assert.IsFalse(sheet.Share("hello", ShareAnchor.None), "없는 창은 열리지 않는다");
            Assert.IsFalse(sheet.IsOpen);
            Assert.DoesNotThrow(sheet.Dismiss);
        }

        [Test]
        public void Anchor_FromScreenPixels_IsAFractionOfTheScreen_FromTheTopLeft()
        {
            // 1000×2000 화면의 오른쪽 위 구석에 가까운 단추: Unity 는 아래에서 위로 재고 UIKit 은 위에서 아래로 잰다
            ShareAnchor anchor = ShareAnchor.FromScreen(new Rect(700f, 1700f, 200f, 100f), 1000f, 2000f);

            Assert.IsTrue(anchor.HasArea);
            Assert.AreEqual(0.7f, anchor.X, Tolerance);
            Assert.AreEqual(0.1f, anchor.Y, Tolerance, "위에서 200 픽셀 (2000 − 1800)");
            Assert.AreEqual(0.2f, anchor.Width, Tolerance);
            Assert.AreEqual(0.05f, anchor.Height, Tolerance);
        }

        [Test]
        public void Anchor_HangingOffTheScreen_IsCutToTheScreen()
        {
            ShareAnchor anchor = ShareAnchor.FromScreen(new Rect(-50f, 1900f, 150f, 300f), 1000f, 2000f);

            Assert.IsTrue(anchor.HasArea);
            Assert.AreEqual(0f, anchor.X, Tolerance);
            Assert.AreEqual(0f, anchor.Y, Tolerance);
            Assert.AreEqual(0.1f, anchor.Width, Tolerance);
            Assert.AreEqual(0.05f, anchor.Height, Tolerance);
        }

        [Test]
        public void Anchor_WithNegativeSize_IsReadAsTheSameBox()
        {
            ShareAnchor anchor = ShareAnchor.FromScreen(Rect.MinMaxRect(900f, 1800f, 700f, 1700f), 1000f, 2000f);

            Assert.AreEqual(0.7f, anchor.X, Tolerance);
            Assert.AreEqual(0.1f, anchor.Y, Tolerance);
            Assert.AreEqual(0.2f, anchor.Width, Tolerance);
            Assert.AreEqual(0.05f, anchor.Height, Tolerance);
        }

        [Test]
        public void Anchor_ThatCannotPoint_IsNone()
        {
            Assert.IsFalse(ShareAnchor.None.HasArea);
            Assert.IsFalse(ShareAnchor.FromScreen(new Rect(10f, 10f, 0f, 50f), 1000f, 2000f).HasArea, "넓이가 없다");
            Assert.IsFalse(ShareAnchor.FromScreen(new Rect(1200f, 10f, 50f, 50f), 1000f, 2000f).HasArea, "화면 밖이다");
            Assert.IsFalse(ShareAnchor.FromScreen(new Rect(10f, 10f, 50f, 50f), 0f, 2000f).HasArea, "화면의 크기를 모른다");
            Assert.IsFalse(ShareAnchor.FromScreen(new Rect(float.NaN, 10f, 50f, 50f), 1000f, 2000f).HasArea, "셈이 깨진 자리");
        }

        [Test]
        public void Recording_WhileOpen_DoesNotOpenAgain_UntilThePersonClosesIt()
        {
            var sheet = new RecordingShareSheet();
            ShareAnchor anchor = ShareAnchor.FromScreen(new Rect(0f, 0f, 10f, 10f), 100f, 100f);

            Assert.IsTrue(sheet.Share("first", anchor));
            Assert.IsTrue(sheet.IsOpen);
            Assert.IsFalse(sheet.Share("second", anchor), "두 번 눌러도 창은 하나다");
            Assert.AreEqual("first", sheet.Text);
            Assert.AreEqual(1, sheet.Opens);

            sheet.Close();
            Assert.IsFalse(sheet.IsOpen);
            Assert.IsTrue(sheet.Share("second", ShareAnchor.None), "닫은 뒤에는 다시 열린다");
            Assert.AreEqual("second", sheet.Text);
            Assert.IsFalse(sheet.Anchor.HasArea);
            Assert.AreEqual(2, sheet.Opens);
            Assert.AreEqual(0, sheet.Dismissals, "사람이 닫은 것은 코드가 닫은 것이 아니다");
        }

        [Test]
        public void Recording_Dismiss_ClosesAnOpenSheet_AndIsQuietOtherwise()
        {
            var sheet = new RecordingShareSheet();
            sheet.Dismiss();
            Assert.AreEqual(0, sheet.Dismissals);

            sheet.Share("code", ShareAnchor.None);
            sheet.Dismiss();
            Assert.IsFalse(sheet.IsOpen);
            Assert.AreEqual(1, sheet.Dismissals);
        }

        [Test]
        public void Recording_RefusesEmptyText_AndAnUnsupportedPlatform()
        {
            var sheet = new RecordingShareSheet();
            Assert.IsFalse(sheet.Share(string.Empty, ShareAnchor.None));
            Assert.IsFalse(sheet.Share(null, ShareAnchor.None));
            Assert.IsFalse(sheet.IsOpen);

            var none = new RecordingShareSheet(false);
            Assert.IsFalse(none.IsSupported);
            Assert.IsFalse(none.Share("code", ShareAnchor.None));
            Assert.AreEqual(0, none.Opens);
        }

        // 이름이 어긋나면 iOS 링크에서야 드러난다
        [TestCase("CatGamesShareText", "(const char *text, float x, float y, float width, float height)", "(string text, float x, float y, float width, float height);")]
        [TestCase("CatGamesShareIsOpen", "(void)", "();")]
        [TestCase("CatGamesShareDismiss", "(void)", "();")]
        public void NativeFunctions_HaveTheNamesAndShapesTheBridgeCalls(string function, string nativeArguments, string bridgeArguments)
        {
            string native = File.ReadAllText(Path.GetFullPath(NativePath));
            StringAssert.Contains("extern \"C\"", native);
            StringAssert.Contains(" " + function + nativeArguments, native);
            StringAssert.Contains(" " + function + bridgeArguments, File.ReadAllText(Path.GetFullPath(BridgePath)));
        }

        // iPad 의 공유 시트는 말풍선이다: 가리킬 뷰와 자리를 주지 않으면 UIKit 이 던져 앱이 죽는다. 자리가 없는 길에도 준다.
        [Test]
        public void Native_AlwaysGivesThePopoverAPlaceToPointAt()
        {
            string native = File.ReadAllText(Path.GetFullPath(NativePath));
            int popover = native.IndexOf("if (popover != nil)", System.StringComparison.Ordinal);
            int present = native.IndexOf("presentViewController:sheet", System.StringComparison.Ordinal);
            Assert.Greater(popover, 0);
            Assert.Greater(present, popover, "자리를 준 뒤에 띄운다");

            string block = native.Substring(popover, present - popover);
            StringAssert.Contains("popover.sourceView = top.view;", block);
            int withArea = block.IndexOf("popover.sourceRect = CGRectMake(", System.StringComparison.Ordinal);
            int orElse = block.IndexOf("else", System.StringComparison.Ordinal);
            int withoutArea = block.LastIndexOf("popover.sourceRect = CGRectMake(", System.StringComparison.Ordinal);
            Assert.Greater(withArea, 0);
            Assert.Greater(orElse, withArea);
            Assert.Greater(withoutArea, orElse, "받은 자리가 없을 때에도 자리를 준다 (화면 가운데)");
        }

        // 떠 있는 동안에는 다시 띄우지 않는다 (같은 컨트롤러 위에 둘을 띄우면 UIKit 이 버린다)
        [Test]
        public void Native_RefusesASecondSheetWhileOneIsUp()
        {
            string native = File.ReadAllText(Path.GetFullPath(NativePath));
            StringAssert.Contains("if (text == NULL || IsOpen())", native);
        }

        // 띄우는 사이 (presentViewController 의 완료 전) 에 온 닫기는 UIKit 이 버리거나 닫을 것을 찾지 못한다: 완료 블록으로 미뤄 다 뜬 직후에 닫는다
        [Test]
        public void Native_DismissWhilePresenting_IsPutOffToThePresentCompletion()
        {
            string native = File.ReadAllText(Path.GetFullPath(NativePath));

            string dismiss = Between(native, "extern \"C\" void CatGamesShareDismiss(void)", null);
            int whilePresenting = dismiss.IndexOf("if (s_isPresenting", System.StringComparison.Ordinal);
            int putOff = dismiss.IndexOf("s_isDismissPending = true;", System.StringComparison.Ordinal);
            int leave = dismiss.IndexOf("return;", System.StringComparison.Ordinal);
            int now = dismiss.IndexOf("DismissNow();", System.StringComparison.Ordinal);
            Assert.Greater(whilePresenting, 0, "띄우는 중인지 먼저 본다");
            Assert.Greater(putOff, whilePresenting, "띄우는 중이면 닫기를 적어만 둔다");
            Assert.Greater(leave, putOff, "그리고 지금은 닫지 않는다");
            Assert.Greater(now, leave, "띄우는 중이 아닐 때만 곧바로 닫는다");

            string completion = Between(native, "presentViewController:sheet animated:YES completion:^{", "}];");
            int done = completion.IndexOf("s_isPresenting = false;", System.StringComparison.Ordinal);
            int pending = completion.IndexOf("if (s_isDismissPending)", System.StringComparison.Ordinal);
            int close = completion.IndexOf("DismissNow();", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(done, 0, "다 뜨면 띄우는 중이 아니다");
            Assert.Greater(pending, done, "미뤄 둔 닫기가 있는지 본다");
            Assert.Greater(close, pending, "있으면 다 뜬 직후에 닫는다");
        }

        // 띄우지 못하면 UIKit 은 완료 블록을 부르지 않는다. "띄우는 중" 이 참으로 남으면 IsOpen 이 영영 참이라 공유 단추가 다시는 듣지 않는다.
        [Test]
        public void Native_PresentingFlag_DoesNotStayTrueWhenNothingWasPresented()
        {
            string native = File.ReadAllText(Path.GetFullPath(NativePath));
            const string Raise = "s_isPresenting = true;";
            int raise = native.IndexOf(Raise, System.StringComparison.Ordinal);
            Assert.Greater(raise, 0);
            Assert.AreEqual(raise, native.LastIndexOf(Raise, System.StringComparison.Ordinal), "띄우는 중을 세우는 곳은 하나다");

            // 띄울 뷰 컨트롤러가 없거나 창에 붙지 않았으면 세우기 전에 돌아간다
            int noPlace = native.IndexOf("top == nil || top.view == nil || top.view.window == nil", System.StringComparison.Ordinal);
            Assert.Greater(noPlace, 0);
            Assert.Less(noPlace, raise, "띄울 곳이 없으면 띄우는 중을 세우지 않는다");

            // 띄우라고 한 직후에 관계가 서지 않았으면 띄우지 못한 것이다: 내리고 0 을 돌려준다
            string after = Between(native, "presentViewController:sheet animated:YES completion:^{", "return 1;");
            after = after.Substring(after.IndexOf("}];", System.StringComparison.Ordinal));
            int failed = after.IndexOf("if (sheet.presentingViewController == nil)", System.StringComparison.Ordinal);
            int lower = after.IndexOf("s_isPresenting = false;", System.StringComparison.Ordinal);
            int refuse = after.IndexOf("return 0;", System.StringComparison.Ordinal);
            Assert.Greater(failed, 0, "띄우기가 받아들여졌는지 본다");
            Assert.Greater(lower, failed, "받아들여지지 않았으면 띄우는 중을 내린다");
            Assert.Greater(refuse, lower, "그리고 열지 못했다고 답한다");

            // 시트가 사라졌는데 띄우는 중일 수는 없다: IsOpen 이 스스로 내린다
            string isOpen = Between(native, "static bool IsOpen(void)", "static void DismissNow(void)");
            int gone = isOpen.IndexOf("if (sheet == nil)", System.StringComparison.Ordinal);
            int reset = isOpen.IndexOf("s_isPresenting = false;", System.StringComparison.Ordinal);
            int closed = isOpen.IndexOf("return false;", System.StringComparison.Ordinal);
            Assert.Greater(gone, 0);
            Assert.Greater(reset, gone);
            Assert.Greater(closed, reset);
        }

        // text 에서 from 뒤부터 to 앞까지 (to 가 null 이면 끝까지). 없으면 시험이 그 자리에서 실패한다.
        private static string Between(string text, string from, string to)
        {
            int start = text.IndexOf(from, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, "소스에 없다: " + from);
            start += from.Length;
            if (to == null) return text.Substring(start);
            int end = text.IndexOf(to, start, System.StringComparison.Ordinal);
            Assert.Greater(end, start, "소스에 없다: " + to);
            return text.Substring(start, end - start);
        }
    }
}
