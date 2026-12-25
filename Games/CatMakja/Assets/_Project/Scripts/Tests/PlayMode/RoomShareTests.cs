using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Sharing;
using TMPro;
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 방 코드의 공유 (M2 S6c): 코드 줄의 공유 단추가 초대 문장 (표의 글 + 코드) 을 기기의 공유 창에 건네고, 받은 친구가 그 문장을 통째로 붙여 넣어도 들어온다.
    /// 공유 창은 적어 두는 가짜다 (RecordingShareSheet): 진짜 창은 iOS 시뮬레이터에서 본다. 두 언어의 문장을 다 본다.
    /// </summary>
    [TestFixture(SystemLanguage.Korean)]
    [TestFixture(SystemLanguage.English)]
    public sealed class RoomShareTests : RoomScreenTestBase
    {
        private const string ShareTextKey = "room.share.text";
        private const string NoPasteKey = "online.code.noPaste";
        private const float AnchorTolerance = 0.01f;

        private readonly SystemLanguage _language;

        public RoomShareTests(SystemLanguage language)
        {
            _language = language;
        }

        protected override SystemLanguage Language => _language;

        [UnityTest]
        public IEnumerator Host_SharesTheInvite_OnceWhileItIsUp_AndTheWholeSentenceGetsAFriendIn()
        {
            yield return CreateRoom();
            RecordingShareSheet sheet = Rig.Share;
            string mine = Desk.Code;
            Assert.IsTrue(IsShown(ShareButton), "공유 창이 있는 기기인데 단추가 없다");
            Assert.IsTrue(IsShown(CopyButton), "복사는 그대로다");

            // 문장은 표에서 오고 코드가 들어 있다. 창은 단추의 자리에서 뜬다 (iPad 의 말풍선): 자리는 화면을 1 로 본 네모, 왼쪽 위가 원점이다.
            yield return Tap(ShareButton);
            Assert.AreEqual(1, sheet.Opens);
            Assert.AreEqual(Line(ShareTextKey, mine), sheet.Text);
            StringAssert.Contains(mine, sheet.Text);
            Assert.AreEqual(mine, Rig.Service.CodeShape.Find(sheet.Text), "건넨 문장에서 코드가 찾아지지 않는다");
            Assert.IsTrue(sheet.Anchor.HasArea, "공유 창이 뜰 자리를 주지 않았다");
            Vector2 button = CenterOf(ShareButton);
            Assert.AreEqual(button.x / Screen.width, sheet.Anchor.X + sheet.Anchor.Width * 0.5f, AnchorTolerance, "자리의 가로가 단추와 다르다");
            Assert.AreEqual(1f - button.y / Screen.height, sheet.Anchor.Y + sheet.Anchor.Height * 0.5f, AnchorTolerance, "자리의 세로가 단추와 다르다 (위가 0 이다)");
            Assert.AreNotEqual(Line("room.notice.CodeCopied"), Shown(StatusLine), "공유는 복사했다고 말하지 않는다");
            Assert.IsTrue(string.IsNullOrEmpty(Rig.Clipboard.Text), "공유가 클립보드를 건드렸다");

            // 떠 있는 동안 또 눌러도 창은 하나다. 닫은 뒤에는 다시 열 수 있다.
            yield return Tap(ShareButton);
            Assert.AreEqual(1, sheet.Opens, "떠 있는 창 위에 또 열었다");
            sheet.Close();
            yield return Tap(ShareButton);
            Assert.AreEqual(2, sheet.Opens, "닫은 뒤에 다시 열리지 않는다");

            // 창을 띄운 채 방을 나가면 창도 닫힌다
            Assert.IsTrue(sheet.IsOpen);
            yield return Tap(RoomLeave);
            Assert.IsFalse(sheet.IsOpen, "방을 떠났는데 공유 창이 남았다");
            Assert.AreEqual(1, sheet.Dismissals);

            // 받은 친구의 자리에서: 메신저의 문장을 통째로 복사해 붙여 넣는다 (앞뒤에 줄바꿈이 붙어 있어도). 코드만 칸에 들어가고 그 방에 선다.
            RoomPeer host = Rig.AddPeer();
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            yield return Tap(JoinButton);
            Rig.Clipboard.Text = "\n" + Line(ShareTextKey, host.Entry.Code) + "\n";
            yield return Tap(PasteButton);
            Assert.AreEqual(host.Entry.Code, Find(CodeInput).GetComponent<TMP_InputField>().text);
            yield return Tap(EnterButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면 (손님)");
            Assert.AreEqual(host.Entry.Code, Desk.Code);
            Assert.IsFalse(Desk.IsHost);
        }

        [UnityTest]
        public IEnumerator PastedText_WithNoCodeOrMoreThanOne_IsNotGuessed()
        {
            yield return OpenDoor();
            yield return Tap(JoinButton);
            var input = Find(CodeInput).GetComponent<TMP_InputField>();
            foreach (string copied in new[] { Line(ShareTextKey, string.Empty), Line(ShareTextKey, "KREEBY") + " / " + Line(ShareTextKey, "W8W8W8"), "please join my room" })
            {
                Rig.Clipboard.Text = copied;
                yield return Tap(PasteButton);
                Assert.AreEqual(string.Empty, input.text, "코드가 아닌 것이 칸에 들어갔다: " + copied);
                Assert.AreEqual(Line(NoPasteKey), Shown(CodeHint), copied);
            }

            // 같은 코드가 두 번 든 글 (문장을 두 번 붙여 보낸 친구) 은 하나로 본다
            Rig.Clipboard.Text = Line(ShareTextKey, "KREEBY") + "\n" + Line(ShareTextKey, "KREEBY");
            yield return Tap(PasteButton);
            Assert.AreEqual("KREEBY", input.text);
        }

        [UnityTest]
        public IEnumerator WithoutAShareSheet_TheButtonIsGone_AndCopyStaysWhereItWas()
        {
            Rig.ShareLess();
            yield return CreateRoom();
            Assert.IsFalse(IsShown(ShareButton), "공유 창이 없는 기기에 공유 단추가 보인다");
            yield return Tap(CopyButton);
            Assert.AreEqual(Desk.Code, Rig.Clipboard.Text);
            Assert.AreEqual(0, Rig.Share.Opens);
            yield return Fits("room_plain", RoomCanvas, TitleCanvas);
        }
    }
}
