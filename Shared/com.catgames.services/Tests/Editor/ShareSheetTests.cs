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
    }
}
