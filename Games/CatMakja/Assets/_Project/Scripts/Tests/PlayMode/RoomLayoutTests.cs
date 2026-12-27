using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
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
        private const string OpeningClose = OpeningCanvas + "/Content/Card/CloseButton";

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
        public IEnumerator DoorOnTheOpenMenu_OnEveryDevice_CoversNothing()
        {
            // 엔딩까지 본 사람의 메뉴: 단추가 가장 많다 (시작과 온라인, 오늘의 골목과 자유 대전, 스티커북과 설정). 로고와 단추가 서로 가리지 않는다 (LayoutTests.CheckMenuButtons).
            SeedEverythingOpen();
            yield return BootToTitle();
            if (IsShown(OpeningClose)) yield return Tap(OpeningClose);
            Assert.IsTrue(IsShown(OnlineButton));
            yield return Fits("online_menu_open", TitleCanvas);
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

            // 코스를 하나 고른다, 친구가 내 편으로 온다 (함께 AI 에 맞서는 모양. M2 S7b), 친구가 준비한다
            Room room = Desk.Room;
            yield return Tap(CourseButton);
            yield return Lobby(() => room.State.Course != RoomState.AnyCourse, "코스 고르기");
            int rivalSeat = friend.Room.MySeat;
            friend.Room.AskSeat(room.MySeat ^ 1);
            yield return Lobby(() => room.State.IsHuman(room.MySeat ^ 1), "친구가 내 편으로");
            yield return ShowsSoon(StatusLine, "room.block.NotReady");
            Assert.AreEqual(Line("room.mode.Coop"), Shown(ModeTitle));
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
        public IEnumerator FoldWithTheRoomAlive_OnEveryDevice_Fits()
        {
            // 내 기기가 몇 초 멎어 내 경기만 접혔다: 방은 살아 있고 단추는 방으로 간다
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            yield return Tap(MainButton);
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "내 준비");
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            Rig.StepWithoutMe(new RollbackTuning().GraceSeconds + 2.0);
            yield return PlayUntil(() => Match.Online.IsFolded, "내 경기가 접힘");
            yield return WaitUntil(() => IsShown(FoldCard), "접힌 까닭의 창");
            Assert.AreEqual(Line("online.result.toRoom"), Shown(FoldLeave));
            yield return Fits("room_fold", PauseCanvas, HudCanvas);

            // 방장 쪽의 판도 이긴 팀 없이 끝났다 (S7c): "다시 하기" 가 위에 서고 카드가 큰다. 고른 뒤에는 남은 사람을 기다린다.
            Assert.AreEqual(RoomAnswer.Ok, host.Room.EndMatch(RoomMatch.Voided));
            yield return Lobby(() => IsShown(FoldRetry), "다시 하기");
            yield return null;
            yield return Fits("room_fold_retry", PauseCanvas, HudCanvas);
            var notice = Object.FindAnyObjectByType<FoldNotice>();
            yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
            yield return Tap(FoldRetry);
            yield return ShowsSoon(FoldRetry, "online.result.again.waiting");
            yield return Fits("room_fold_retry_waiting", PauseCanvas, HudCanvas);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RoomWhileTheOthersPlayAndChoose_OnEveryDevice_Fits()
        {
            // 접힌 판에서 방 화면으로 먼저 와 있다: 방장의 판이 도는 동안과, 끝난 뒤 방장이 고르는 동안 (S7d) 의 맨 아래 한 줄
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            yield return Tap(MainButton);
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "내 준비");
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            Rig.StepWithoutMe(new RollbackTuning().GraceSeconds + 2.0);
            yield return PlayUntil(() => Match.Online.IsFolded, "내 경기가 접힘");
            yield return WaitUntil(() => IsShown(FoldCard), "접힌 까닭의 창");
            var notice = Object.FindAnyObjectByType<FoldNotice>();
            yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
            yield return Tap(FoldLeave);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            yield return ShowsSoon(StatusLine, "room.status.busy");
            yield return Fits("room_busy", RoomCanvas, TitleCanvas);

            Assert.AreEqual(RoomAnswer.Ok, host.Room.EndMatch(0));
            yield return ShowsSoon(StatusLine, "room.status.choosing");
            yield return Fits("room_choosing", RoomCanvas, TitleCanvas);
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
