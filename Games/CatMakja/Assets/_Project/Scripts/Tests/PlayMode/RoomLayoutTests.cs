using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.Core;
using CatGames.Core.Scenes;
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 친구와 온라인의 화면을 기기 여섯, 두 언어에서 본다 (M2 S6b): 처음 안내, 문, 코드 적기, 방 (방장과 손님, 혼자와 둘, 같은 편), 기다린다는 알림, 결과의 방 단추들.
    /// 잣대는 LayoutTests 와 같다 (세이프에어리어 안, 44 pt 의 단추, 글자의 크기와 넘침). 까닭의 화면은 RoomTroubleTests 가 까닭마다 본다.
    /// CATMAKJA_CAPTURE_DIR 을 주면 같은 화면을 그림으로 남긴다.
    /// </summary>
    [TestFixture(SystemLanguage.Korean)]
    [TestFixture(SystemLanguage.English)]
    public sealed class RoomLayoutTests : RoomScreenTestBase
    {
        private readonly SystemLanguage _language;

        public RoomLayoutTests(SystemLanguage language)
        {
            _language = language;
        }

        protected override SystemLanguage Language => _language;

        protected override bool TakesPictures => true;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Door_OnEveryDevice_EveryViewFits()
        {
            yield return BootToTitle();
            yield return Fits("online_menu", TitleCanvas);
            yield return Tap(OnlineButton);
            Assert.IsTrue(IsShown(IntroView), "처음에는 온라인이 무엇을 하는지 한 번 알린다");
            yield return Fits("online_intro", DoorCanvas, TitleCanvas);
            yield return Tap(IntroOk);
            yield return Fits("online_door", DoorCanvas, TitleCanvas);
            yield return Tap(JoinButton);
            yield return Fits("online_code", DoorCanvas, TitleCanvas);

            // 붙여 넣을 코드가 없다, 모양이 틀린 코드를 넣으려 했다, 코드를 다 적었다
            Rig.Clipboard.Text = string.Empty;
            yield return Tap(PasteButton);
            Assert.AreEqual(Line("online.code.noPaste"), Shown(CodeHint));
            yield return Fits("online_code_nopaste", DoorCanvas, TitleCanvas);
            yield return Tap(EnterButton);
            yield return Fits("online_code_bad", DoorCanvas, TitleCanvas);
            Rig.Clipboard.Text = "  w8w8w8\n";
            yield return Tap(PasteButton);
            yield return Fits("online_code_typed", DoorCanvas, TitleCanvas);

            // 안내는 앱을 켠 동안 한 번이다
            yield return Tap(CodeBack);
            yield return Tap(DoorBack);
            yield return Tap(OnlineButton);
            Assert.IsFalse(IsShown(IntroView), "안내를 두 번 보였다");
            Assert.IsTrue(IsShown(CreateButton));
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator HostRoom_OnEveryDevice_EveryStateFits()
        {
            yield return CreateRoom();
            yield return Fits("room_host_alone", RoomCanvas, TitleCanvas);
            yield return Tap(CopyButton);
            yield return Fits("room_host_copied", RoomCanvas, TitleCanvas);

            RoomPeer friend = Rig.AddPeer();
            friend.Join(Rig.Service, Desk.Code);
            yield return Lobby(() => friend.IsJoined && Desk.HasFriend, "친구가 들어옴");
            yield return Fits("room_host_joined", RoomCanvas, TitleCanvas);
            yield return ShowsSoon(StatusLine, "room.block.NotReady");
            yield return Fits("room_host_waiting", RoomCanvas, TitleCanvas);

            // 코스를 하나 고른다, 친구가 내 편으로 온다 (아직 못 하는 모양), 친구가 준비한다
            Room room = Desk.Room;
            yield return Tap(CourseButton);
            yield return Lobby(() => room.State.Course != RoomState.AnyCourse, "코스 고르기");
            int rivalSeat = friend.Room.MySeat;
            friend.Room.AskSeat(room.MySeat ^ 1);
            yield return Lobby(() => room.State.IsHuman(room.MySeat ^ 1), "친구가 내 편으로");
            yield return ShowsSoon(StatusLine, "room.block.ModeClosed");
            yield return Fits("room_host_sameteam", RoomCanvas, TitleCanvas);
            friend.Room.AskSeat(rivalSeat);
            yield return Lobby(() => room.State.IsHuman(rivalSeat) && friend.Room.MySeat == rivalSeat, "친구가 맞은편으로");
            Assert.AreEqual(RoomAnswer.Sent, friend.Room.AskReady(true));
            yield return Lobby(() => room.StartBlock == RoomStartBlock.None, "친구의 준비");
            yield return ShowsSoon(StatusLine, "room.block.None");
            yield return Fits("room_host_ready", RoomCanvas, TitleCanvas);

            // 시작한 뒤: 내 기기는 열었고 친구는 아직 여는 중이다
            friend.LoadSeconds = double.PositiveInfinity;
            yield return OpenMatchScene(() => Tap(MainButton));
            yield return WaitUntil(() => IsShown(HoldCard), "기다린다는 알림");
            yield return Fits("room_hold", PauseCanvas, HudCanvas);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator GuestRoom_AndTheResult_OnEveryDevice_EveryStateFits()
        {
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            yield return ShowsSoon(StatusLine, "room.status.pressReady");
            yield return Fits("room_guest", RoomCanvas, TitleCanvas);
            yield return Tap(MainButton);
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "내 준비");
            yield return ShowsSoon(StatusLine, "room.status.waitHost");
            yield return Fits("room_guest_ready", RoomCanvas, TitleCanvas);

            // 결과: 한 판 더와 방으로, 내가 한 판 더를 누르고 기다리는 때
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayToResult(host);
            yield return Fits("room_result", ResultCanvas, HudCanvas);
            yield return Tap(RematchButton);
            yield return ShowsSoon(RematchButton, "online.result.again.waiting");
            yield return Fits("room_result_waiting", ResultCanvas, HudCanvas);

            // 둘째 판의 결과: 친구가 먼저 한 판 더를 누른 때, 방장이 떠난 뒤
            yield return OpenMatchScene(() => Ask(() => host.Room.AskVote(RoomVote.Again)));
            yield return PlayToResult(host);
            host.Room.AskVote(RoomVote.Again);
            yield return ShowsSoon(RematchButton, "online.result.again.friend");
            yield return Fits("room_result_friend", ResultCanvas, HudCanvas);
            host.Leave();
            yield return Lobby(() => Desk.Stage == DeskStage.Failed, "방장이 나감");
            yield return null;
            Assert.AreEqual(Line("online.result.RoomClosed"), Shown(ResultNoteLine));
            yield return Fits("room_result_closed", ResultCanvas, HudCanvas);

            // 방이 닫힌 뒤의 큰 단추는 까닭과 다음 행동이 있는 화면으로 간다
            yield return Tap(RematchButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(TroubleView), "까닭의 화면");
            Assert.AreEqual(RoomTrouble.HostLeft, Desk.Trouble);
            Assert.AreEqual(Line("online.trouble.HostLeft"), Shown(TroubleLine));
        }
    }
}
