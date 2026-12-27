using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using CatGames.Net;
using TMPro;
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 친구와 온라인의 길을 사람 손으로 끝까지 (M2 S6b): 타이틀 → 만들기·들어가기 → 방 → 경기 → 한 판 더 → 방으로 → 나가기.
    /// 내 기기는 진짜 씬과 진짜 단추다. 방 서비스는 가짜고 친구의 기기는 화면 없이 돈다. 함께 시작하기 (늦게 여는 기기, 열다 사라진 기기) 와
    /// 저장이 바뀌지 않는 것도 여기서 본다.
    /// </summary>
    public sealed class RoomFlowTests : RoomScreenTestBase
    {
        // 친구의 기기가 경기 씬을 여는 데 걸리는 시간 (S5a 에서 본 십몇 초보다 길다) 과 방장이 기다리는 기한
        private const double LateLoadSeconds = 20.0;
        private const double LoadDeadlineSeconds = 25.0;

        // 맵을 읽지 못하게 감춘 Addressables 의 길잡이들. 시험이 도중에 떨어져도 TearDown 이 돌려놓는다
        // (안쪽 코루틴에서 떨어지면 바깥의 finally 는 돌지 않아, 감춘 채 남으면 뒤의 시험이 모두 떨어진다)
        private List<UnityEngine.AddressableAssets.ResourceLocators.IResourceLocator> _hiddenLocators;

        [TearDown]
        public void ShowLocators()
        {
            if (_hiddenLocators == null) return;
            foreach (var locator in _hiddenLocators) UnityEngine.AddressableAssets.Addressables.AddResourceLocator(locator);
            _hiddenLocators = null;
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Host_CreatesARoom_PlaysTwice_GoesBackToTheRoom_AndLeaves()
        {
            yield return OpenDoor();
            Dictionary<string, string> before = Snapshot();
            int sleepBefore = Screen.sleepTimeout;
            yield return Tap(CreateButton);
            Assert.IsTrue(IsShown(CancelButton), "기다림에는 늘 취소가 있다");
            yield return Lobby(() => IsShown(RoomCard), "방 화면");

            // 방: 코드, 방장의 표시, 혼자일 때 시작하지 못하는 까닭
            RoomDesk desk = Desk;
            Assert.IsTrue(desk.IsHost);
            Assert.IsTrue(desk.KeepsAwake, "방에 있는 동안 화면이 꺼지지 않게 한다");
            Assert.IsTrue(Rig.Service.CodeShape.Fits(desk.Code), "코드의 모양: " + desk.Code);
            Assert.AreEqual(desk.Code, Shown(RoomCode));
            Assert.AreEqual(Line("room.note.host"), Shown(HostNote));
            Assert.AreEqual(Line("room.block.NeedPeople"), Shown(StatusLine));
            Assert.IsFalse(CanPress(MainButton), "혼자서는 시작하지 못한다");
            Assert.AreEqual(Line("room.tag.host"), Shown(SeatMine + "/Tag"));
            Assert.AreEqual(Line("room.tag.ai"), Shown(SeatRival + "/Tag"));

            // 코드를 복사해 친구에게 보낸다. 친구는 작은 글자로 적어도 들어온다 (코드는 대소문자를 가리지 않는다).
            yield return Tap(CopyButton);
            Assert.AreEqual(desk.Code, Rig.Clipboard.Text);
            Assert.AreEqual(Line("room.notice.CodeCopied"), Shown(StatusLine));
            RoomPeer friend = Rig.AddPeer();
            friend.Join(Rig.Service, Rig.Clipboard.Text.ToLowerInvariant());
            yield return Lobby(() => friend.IsJoined && desk.HasFriend, "친구가 들어옴");
            Assert.AreEqual(Line("room.notice.FriendJoined"), Shown(StatusLine));
            Assert.AreEqual(Line("room.tag.picking"), Shown(SeatRival + "/Tag"));
            Assert.IsFalse(CanPress(MainButton), "친구가 준비하기 전에는 시작하지 못한다");

            // 고르기: 털, 내 편의 AI 짝꿍, 코스
            Room room = desk.Room;
            int fur = room.State.Fur(room.MySeat);
            yield return Tap(SeatMine);
            yield return Lobby(() => room.State.Fur(room.MySeat) != fur, "털 바꾸기");
            int mateSeat = room.MySeat ^ 1;
            int mate = room.State.Mate(mateSeat);
            yield return Tap(SeatMate);
            yield return Lobby(() => room.State.Mate(mateSeat) != mate, "짝꿍 바꾸기");
            Assert.AreEqual(Line("cat." + RoomRig.Kit.Menu.GetCat(room.State.Mate(mateSeat)).PersonaName), Shown(SeatMate + "/Name"));
            Assert.AreEqual(RoomState.AnyCourse, room.State.Course);
            yield return Tap(CourseButton);
            yield return Lobby(() => room.State.Course != RoomState.AnyCourse, "코스 고르기");
            yield return Lobby(() => friend.Room.State.Course == room.State.Course, "친구의 방이 같은 코스를 본다");

            // 지금 모양이 무엇으로 열리는지 한 줄로 보인다. 친구가 내 편으로 오면 함께 AI 에 맞서는 모양이고 (M2 S7b), 돌아가면 다시 1:1 이다.
            Assert.AreEqual(Line("room.mode.Duel"), Shown(ModeTitle));
            Assert.IsFalse(CanPress(ModeButton), "1:1 에는 고를 것이 없다");
            int rivalSeat = friend.Room.MySeat;
            friend.Room.AskSeat(mateSeat);
            yield return Lobby(() => room.State.IsHuman(mateSeat), "친구가 내 편으로");
            Assert.AreEqual(Line("room.mode.Coop"), Shown(ModeTitle));
            yield return ShowsSoon(StatusLine, "room.block.NotReady");
            Assert.IsFalse(CanPress(MainButton));
            friend.Room.AskSeat(rivalSeat);
            yield return Lobby(() => room.State.IsHuman(rivalSeat) && friend.Room.MySeat == rivalSeat, "친구가 맞은편으로");
            Assert.AreEqual(Line("room.mode.Duel"), Shown(ModeTitle));

            // 친구가 준비하면 시작할 수 있다
            Assert.AreEqual(RoomAnswer.Sent, friend.Room.AskReady(true));
            yield return Lobby(() => room.StartBlock == RoomStartBlock.None, "친구의 준비");
            Assert.AreEqual(Line("room.tag.ready"), Shown(SeatRival + "/Tag"));
            yield return ShowsSoon(StatusLine, "room.block.None");
            Assert.IsTrue(CanPress(MainButton));
            yield return OpenMatchScene(() => Tap(MainButton));
            yield return PlayToResult(friend);
            Assert.AreEqual(1, friend.Plans.Count);
            Assert.AreEqual(RoomPhase.Result, room.State.Phase, "방장의 경기가 결과에 닿으면 방이 결과 단계로 간다");

            // 결과: 큰 단추가 한 판 더, 작은 단추 둘이 방으로와 나가기
            Assert.AreEqual(Line("online.result.again"), Shown(RematchButton));
            Assert.AreEqual(Line("online.result.toRoom"), Shown(ToTitleButton));
            Assert.IsTrue(IsShown(QuitButton));
            yield return Tap(RematchButton);
            yield return Lobby(() => room.State.Vote(room.MySeat) == RoomVote.Again, "내 한 판 더");
            Assert.AreEqual(Line("online.result.again.waiting"), Shown(RematchButton));
            MatchRunner first = Match;
            yield return OpenMatchScene(() => Ask(() => friend.Room.AskVote(RoomVote.Again)));
            Assert.AreNotSame(first, Match);
            yield return PlayToResult(friend);
            Assert.AreEqual(2, friend.Plans.Count);
            Assert.AreEqual(friend.Plans[0].FirstTurn + OnlinePlan.TeamCount, friend.Plans[1].FirstTurn, "둘째 경기의 턴 번호가 앞 경기를 잇는다");

            // 방으로: 둘 다 고르는 단계로 돌아온다
            yield return Tap(ToTitleButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            yield return Lobby(() => room.State.Phase == RoomPhase.Lobby && friend.Room.State.Phase == RoomPhase.Lobby, "고르는 단계");
            Assert.AreSame(room, Desk.Room, "방이 씬을 넘어 그대로다");
            Assert.AreEqual(desk.Code, Shown(RoomCode));
            Assert.AreEqual(2, room.State.PeopleCount);

            // 나가기: 방장이 나가면 친구의 방이 닫힌다
            yield return Tap(RoomLeave);
            Assert.AreEqual(DeskStage.Idle, desk.Stage);
            Assert.IsFalse(desk.KeepsAwake);
            Assert.AreEqual(sleepBefore, Screen.sleepTimeout, "화면 꺼짐을 앞의 값으로 되돌린다");
            Assert.IsTrue(IsShown(CreateButton), "나온 뒤에는 온라인의 문이다");
            yield return Lobby(() => friend.Ends.Count > 0, "친구의 방이 닫힘");
            CollectionAssert.AreEqual(new[] { RoomEnd.HostLeft }, friend.Ends);
            yield return Tap(DoorBack);
            Assert.IsTrue(IsShown(StartButton), "메뉴로 돌아온다");
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "방에 들어가 두 판을 하고 나왔다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Guest_JoinsWithAPastedCode_PlaysTwice_GoesBackToTheRoom_AndLeaves()
        {
            yield return OpenDoor();
            Dictionary<string, string> before = Snapshot();
            RoomPeer host = Rig.AddPeer();
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            string code = host.Entry.Code;

            // 코드 적기: 모양이 틀리면 왜 틀렸는지, 복사해 둔 것이 코드가 아니면 그렇다고 말한다
            yield return Tap(JoinButton);
            int length = Rig.Service.CodeShape.MaxLength;
            Assert.AreEqual(Line("online.code.letters", length), Shown(CodeHint));
            yield return Tap(EnterButton);
            Assert.AreEqual(Line("online.code.bad", length), Shown(CodeHint));
            Assert.AreEqual(DeskStage.Idle, Desk.Stage, "모양이 틀린 코드로는 서비스에 묻지 않는다");
            Rig.Clipboard.Text = "오늘 저녁에 한 판?";
            yield return Tap(PasteButton);
            Assert.AreEqual(Line("online.code.noPaste"), Shown(CodeHint));

            // 메신저에서 복사해 온 코드: 앞뒤의 빈칸과 줄바꿈, 작은 글자를 받는다
            Rig.Clipboard.Text = "  " + code.ToLowerInvariant() + " \n";
            yield return Tap(PasteButton);
            Assert.AreEqual(code, Find(CodeInput).GetComponent<TMP_InputField>().text);
            yield return Tap(EnterButton);
            Assert.IsTrue(IsShown(CancelButton), "기다림에는 늘 취소가 있다");
            yield return Lobby(() => IsShown(RoomCard), "방 화면");

            RoomDesk desk = Desk;
            Room room = desk.Room;
            Assert.IsFalse(desk.IsHost);
            Assert.AreEqual(code, Shown(RoomCode));
            Assert.AreEqual(Line("room.note.guest"), Shown(HostNote));
            Assert.AreEqual(Line("room.tag.host"), Shown(SeatRival + "/Tag"), "방장이 누구인지 보인다");
            Assert.AreEqual(Line("room.status.pressReady"), Shown(StatusLine));
            Assert.AreEqual(Line("room.ready"), Shown(MainButton));
            Assert.IsFalse(CanPress(CourseButton), "코스는 방장이 고른다");

            // 준비를 누르면 고른 것이 잠긴다. 풀어야 바꿀 수 있다고 말한다.
            yield return Tap(MainButton);
            yield return Lobby(() => room.State.IsReady(room.MySeat), "내 준비");
            Assert.AreEqual(Line("room.unready"), Shown(MainButton));
            Assert.AreEqual(Line("room.status.waitHost"), Shown(StatusLine));

            // 방장은 지연을 다 잰 뒤에 시작할 수 있다 (방금 들어온 손님이면 잠깐 걸린다)
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "방장이 시작할 수 있음");

            // 방장이 시작한다
            yield return OpenMatchScene(() => Ask(() => host.Room.Start()));
            yield return PlayToResult(host);
            yield return Lobby(() => room.State.Phase == RoomPhase.Result, "방의 결과 단계");
            Assert.AreEqual(Line("online.result.again"), Shown(RematchButton));

            // 친구가 먼저 한 판 더를 내면 단추가 그렇게 말한다. 나도 누르면 둘째 경기가 열린다.
            host.Room.AskVote(RoomVote.Again);
            yield return Lobby(() => room.State.Vote(host.Room.MySeat) == RoomVote.Again, "친구의 한 판 더");
            Assert.AreEqual(Line("online.result.again.friend"), Shown(RematchButton));
            yield return OpenMatchScene(() => Tap(RematchButton));
            yield return PlayToResult(host);
            Assert.AreEqual(2, host.Plans.Count);

            // 방으로, 그리고 나가기: 방장의 방은 살아 있고 내 자리가 빈다
            yield return Tap(ToTitleButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            yield return Lobby(() => room.State.Phase == RoomPhase.Lobby && host.Room.State.Phase == RoomPhase.Lobby, "고르는 단계");
            Assert.AreEqual(Line("room.status.pressReady"), Shown(StatusLine));
            yield return Tap(RoomLeave);
            Assert.AreEqual(DeskStage.Idle, desk.Stage);
            Assert.IsTrue(IsShown(CreateButton));
            yield return Lobby(() => host.Room.State.PeopleCount == 1, "방장이 내가 나간 것을 앎");
            CollectionAssert.IsEmpty(host.Ends, "손님이 나가도 방은 산다");
            Assert.AreEqual(RoomStatus.Joined, host.Room.Status);
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "방에 들어가 두 판을 하고 나왔다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Friend_OpeningTheMatchTwentySecondsLate_StillStartsTogether([Values(false, true)] bool isHost)
        {
            // 구형 기기와 새 기기가 만났다 (S5a: 한쪽의 씬 로드가 십몇 초 늦으면 먼저 연 쪽이 혼자 턴을 열고 접었다)
            RoomPeer friend = Rig.AddPeer();
            friend.LoadSeconds = LateLoadSeconds;
            yield return Meet(friend, isHost);
            yield return OpenMatchScene(() => StartMatch(friend, isHost));
            double openedAt = Rig.Now;

            // 내 판은 차려졌고 친구의 기기를 기다린다: 경기는 시작하지 않았고, 조금 지나면 기다린다고 알리고, 나가기가 있다
            yield return Lobby(() => Desk.Room.State.IsLoaded(Desk.Room.MySeat), "내가 열었다는 말");
            yield return PlayUntil(() => Rig.Now - openedAt >= LateLoadSeconds - 2.0, "친구의 기기를 기다림");
            Assert.IsTrue(Desk.IsHolding, "친구가 열기 전에 시작했다");
            Assert.IsNull(Match.Online.Session, "기다리는 동안 턴을 열지 않는다");
            Assert.IsNull(friend.Match, "친구의 기기는 아직 여는 중이다");
            yield return WaitUntil(() => IsShown(HoldCard), "기다린다는 알림");
            Assert.AreEqual(Line("online.hold.title"), Shown(HoldCard + "/Title"));
            Assert.IsTrue(IsShown(HoldLeave), "기다림에는 늘 나가기가 있다");
            Assert.AreEqual(RoomPhase.Match, Desk.Room.State.Phase);

            // 기다리는 동안 시작하지 않은 경기의 HUD (빈 점수판, 멈춤 단추, 조작) 는 보이지도 눌리지도 않는다
            var hud = Find(Hud).GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, hud.alpha, "기다림의 창 뒤로 시작 전의 HUD 가 보인다");
            Assert.IsFalse(hud.blocksRaycasts, "보이지 않는 HUD 가 눌린다");

            // 친구가 열면 함께 시작해 끝까지 한다
            yield return PlayUntil(() => friend.IsPlaying && !Desk.IsHolding, "함께 시작");
            Assert.GreaterOrEqual(Rig.Now - openedAt, LateLoadSeconds - 1.0);
            Assert.Less(Rig.Now - openedAt, LoadDeadlineSeconds, "기한 안에 연 기기를 기다리지 못했다");
            yield return PlayUntil(() => Match.Online.Stage != MatchStage.Lineup || Match.Online.StageTime > 0.5f, "대진 카드");
            yield return null;
            Assert.IsFalse(IsShown(HoldCard), "시작한 뒤에도 기다린다고 한다");
            Assert.AreEqual(1f, hud.alpha, "시작했는데 HUD 가 돌아오지 않았다");
            Assert.IsTrue(hud.blocksRaycasts, "시작했는데 HUD 가 눌리지 않는다");
            yield return PlayToResult(friend);
            Assert.AreEqual(0, friend.Cancels);
            CollectionAssert.IsEmpty(friend.Ends);
            Assert.AreEqual(DeskStage.Joined, Desk.Stage);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Fold_SaysWhereItsButtonGoes_ToTheRoomWhileItLives_OutOnceItIsGone([Values(false, true)] bool roomDies)
        {
            // 손님인 내 기기가 몇 초 멎었다 (전화가 왔다): 방장의 경기는 내 자리를 AI 에 넘겼고 (3 초), 방은 아직 나를 기다린다 (10 초).
            // 접힌 경기의 창에서 나가면 방으로 돌아간다: 단추도 그렇게 말한다.
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            Rig.StepWithoutMe(new RollbackTuning().GraceSeconds + 2.0);
            yield return PlayUntil(() => Match.Online.IsFolded, "내 경기가 접힘");
            Assert.AreEqual(DeskStage.Joined, Desk.Stage, "전제: 방은 살아 있다");
            yield return WaitUntil(() => IsShown(FoldCard), "접힌 까닭의 창");
            Assert.AreEqual(Line("online.result.toRoom"), Shown(FoldLeave), "방으로 가는 단추가 나간다고 말한다");
            var notice = Object.FindAnyObjectByType<FoldNotice>();

            if (roomDies)
            {
                // 창을 읽는 사이 방장이 사라져 방이 닫혔다: 이제 단추는 방 밖으로 나간다. 글도 그렇게 바뀌고, 창은 그대로 떠 있다.
                yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
                host.IsFrozen = true;
                yield return Lobby(() => Desk.Stage == DeskStage.Failed, "방이 닫힘");
                Assert.IsTrue(IsShown(FoldCard), "방이 닫혔다고 까닭의 창이 사라졌다");
                Assert.IsTrue(notice.IsSettled, "글만 바뀌었는데 단추가 다시 굳었다");
                Assert.AreEqual(Line("pause.leave"), Shown(FoldLeave), "방이 없는데 방으로 간다고 말한다");
                yield return Tap(FoldLeave);
                yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(TroubleView), "까닭의 화면");
                yield break;
            }

            yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
            yield return Tap(FoldLeave);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            Assert.AreEqual(DeskStage.Joined, Desk.Stage);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator FoldedGuest_GoingToTheRoomFirst_DoesNotFoldTheOthersResult_AndFollowsIntoTheNextMatch()
        {
            // 내 기기에서만 판이 접혔다 (몇 초 멎어 방장이 내 자리를 AI 에 넘겼다). 방 화면으로 먼저 가 있는 나는 결과를 보지 못한 사람이다:
            // 방장의 결과를 방으로 끌지 않고 (S7c: 예전에는 내 "방으로" 가 결과가 뜨자마자 모두를 방으로 불렀다), 방장이 한 판 더를 고르면 함께 간다.
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");

            // 1:1 의 나가기 창은 남는 사람을 "상대" 라고 한다 (같은 편에 사람이 있을 때의 글은 RoomPartyTests 가 본다)
            EventBus bus = Services.Get<EventBus>();
            bus.Publish(new PauseRequested());
            yield return null;
            Assert.IsTrue(IsShown(MenuNote));
            Assert.IsFalse(IsShown(MenuTeamNote));
            bus.Publish(new PauseRequested());
            yield return null;
            Assert.IsFalse(IsShown(OnlineMenuCard));

            Rig.StepWithoutMe(new RollbackTuning().GraceSeconds + 2.0);
            yield return PlayUntil(() => Match.Online.IsFolded, "내 경기가 접힘");
            yield return WaitUntil(() => IsShown(FoldCard), "접힌 까닭의 창");
            Assert.IsFalse(IsShown(FoldRetry), "방장의 판은 돌고 있다: 다시 할 판이 없다");
            var notice = Object.FindAnyObjectByType<FoldNotice>();
            yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
            yield return Tap(FoldLeave);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            Assert.AreEqual(RoomPhase.Match, host.Room.State.Phase, "전제: 방장의 판은 아직 돈다");
            yield return ShowsSoon(StatusLine, "room.status.busy");

            // 방장이 AI 와 끝까지 한다. 방의 결과 단계는 방장이 고를 때까지 그대로다.
            yield return PlayUntil(() => host.Room.State.Phase == RoomPhase.Result, "방장의 결과");
            int mySeat = Desk.Room.MySeat;
            yield return Lobby(() => host.Room.State.Vote(mySeat) == RoomVote.Follow, "따른다는 뜻");
            yield return LobbyFor(1.0);
            Assert.AreEqual(RoomPhase.Result, host.Room.State.Phase, "접힌 기기가 남의 결과를 접었다");
            Assert.IsTrue(IsShown(RoomCard));

            // 앞 경기는 끝났다: 이제 기다리는 것은 결과를 본 친구가 고르는 것이다 (S7d: 예전에는 끝난 경기가 끝나기를 기다린다고 했다)
            yield return ShowsSoon(StatusLine, "room.status.choosing");

            yield return OpenMatchScene(() => Ask(() => Assert.AreEqual(RoomAnswer.Ok, host.Room.AskVote(RoomVote.Again))));
            Assert.AreEqual(1, Desk.Room.State.Match.Number, "결과를 본 사람이 고른 다음 경기에 함께 들어간다");
            Assert.AreEqual(RoomVote.None, Desk.Wish, "앞 경기의 뜻은 잊는다");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator FoldWindow_WhenTheGameEndedWithNoWinnerInTheRoom_OffersToReplayIt()
        {
            // 방장 쪽의 판도 이긴 팀 없이 끝났다 (방장의 판이 접혔다: 여기서는 방장의 기기가 그렇게 알린다). 접힘 창에 "다시 하기" 가 선다:
            // 고른 사람이 모두 누르면 같은 판을 다시 한다. "방으로" 도 그대로 있다.
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            Rig.StepWithoutMe(new RollbackTuning().GraceSeconds + 2.0);
            yield return PlayUntil(() => Match.Online.IsFolded, "내 경기가 접힘");
            yield return WaitUntil(() => IsShown(FoldCard), "접힌 까닭의 창");
            var notice = Object.FindAnyObjectByType<FoldNotice>();
            yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
            Assert.IsFalse(IsShown(FoldRetry));
            float height = ((RectTransform)Find(FoldCard).transform).rect.height;

            Assert.AreEqual(RoomAnswer.Ok, host.Room.EndMatch(RoomMatch.Voided));
            yield return Lobby(() => IsShown(FoldRetry), "다시 하기");
            Assert.AreEqual(Line("result.rematch"), Shown(FoldRetry));
            Assert.AreEqual(Line("online.result.toRoom"), Shown(FoldLeave));
            Assert.Greater(((RectTransform)Find(FoldCard).transform).rect.height, height, "단추가 둘이면 카드가 큰다");
            Assert.IsFalse(notice.IsSettled, "단추의 자리가 바뀌면 다시 굳는다: 누르려던 손이 다른 단추를 누르지 않게");
            yield return LobbyFor(0.5);
            Assert.AreEqual(RoomVote.None, host.Room.State.Vote(Desk.Room.MySeat), "다시 할 수 있는 판에서는 스스로 고른다");

            yield return WaitUntil(() => notice.IsSettled, "창이 자리 잡기");
            yield return Tap(FoldRetry);
            int mySeat = Desk.Room.MySeat;
            yield return Lobby(() => host.Room.State.Vote(mySeat) == RoomVote.Again, "내 다시 하기");
            yield return null;
            Assert.AreEqual(Line("online.result.again.waiting"), Shown(FoldRetry), "남은 사람을 기다린다고 말한다");
            Assert.AreEqual(RoomPhase.Result, host.Room.State.Phase);
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);

            yield return OpenMatchScene(() => Ask(() => Assert.AreEqual(RoomAnswer.Ok, host.Room.AskVote(RoomVote.Again))));
            Assert.AreEqual(1, Desk.Room.State.Match.Number);
            Assert.IsFalse(IsShown(FoldCard), "새 경기에 앞 경기의 창이 남았다");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ButtonsPressedWhileTheNextMatchOpens_ReachNeitherTheRoomNorTheNextResult()
        {
            // 모두가 한 판 더를 내 방이 다음 경기를 열었다. 이 씬이 내려가기 전의 몇 프레임에 눌린 단추 (방으로, 나가기, 한 판 더) 는 듣지 않는다:
            // 예전에는 그 "방으로" 가 다음 경기의 결과까지 살아남아 뜨자마자 모두를 방으로 불렀고, "나가기" 는 열리는 경기를 두고 방에서 나갔다 (S7c).
            RoomPeer friend = Rig.AddPeer();
            yield return Meet(friend, true);
            yield return OpenMatchScene(() => StartMatch(friend, true));
            yield return PlayToResult(friend);
            yield return Tap(RematchButton);
            yield return Lobby(() => Desk.Room.State.Vote(Desk.Room.MySeat) == RoomVote.Again, "내 한 판 더");

            EventBus bus = Services.Get<EventBus>();
            int pressed = 0;
            System.Action late = () =>
            {
                // 씬의 주인이 다음 경기의 표를 올린 바로 뒤다 (먼저 듣는다)
                pressed++;
                bus.Publish(new LeaveMatchRequested());
                bus.Publish(new RematchRequested());
                bus.Publish(new QuitRoomRequested());
            };
            Desk.MatchReady += late;
            try
            {
                yield return OpenMatchScene(() => Ask(() => friend.Room.AskVote(RoomVote.Again)));
            }
            finally
            {
                Desk.MatchReady -= late;
            }

            Assert.AreEqual(1, pressed);
            Assert.AreEqual(DeskStage.Joined, Desk.Stage, "씬이 넘어가는 사이의 나가기가 방에서 나갔다");
            Assert.AreEqual(RoomVote.None, Desk.Wish, "앞 경기의 단추가 다음 경기에 뜻을 남겼다");
            Assert.AreEqual(1, Desk.Room.State.Match.Number);
            yield return PlayToResult(friend);
            yield return LobbyFor(1.0);
            Assert.AreEqual(RoomPhase.Result, Desk.Room.State.Phase, "다음 경기의 결과가 뜨자마자 방으로 돌아갔다");
            Assert.AreEqual(RoomVote.None, Desk.Room.State.Vote(Desk.Room.MySeat));
            Assert.AreEqual(2, friend.Room.State.PeopleCount);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator FinishingAlone_WhileTheRoomLives_OffersOnlyTheRoom_AndFollowsTheOthers()
        {
            // 방장이 몇 초 멎었다: 내 경기는 방장을 잃고 혼자 끝나고 (3 초), 방은 살아 있다 (10 초). 이 결과는 내 기기만의 것이다 (M2 §3.8):
            // 한 판 더를 내지 않고 (예전에는 냈다) 까닭과 "방으로" 만 보인다. 방장이 한 판 더를 고르면 함께 간다.
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            host.IsFrozen = true;
            yield return PlayUntil(() => Match.Online.IsAlone, "방장을 잃고 혼자 하기");
            host.IsFrozen = false;
            Assert.IsFalse(Match.Online.IsFolded);
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Result, "혼자 끝낸 결과");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            Assert.AreEqual(DeskStage.Joined, Desk.Stage, "전제: 방은 살아 있다");
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton), "혼자 끝낸 판에 한 판 더가 있다");
            Assert.AreEqual(Line("online.result.FinishedAlone"), Shown(ResultNoteLine));
            Assert.IsFalse(IsShown(QuitButton));
            Assert.IsFalse(IsShown(ToTitleButton));

            // 방장의 판 (내 자리는 AI 가 이었다) 이 끝난다. 나는 남들을 따른다: 방장의 결과를 막지도 끌지도 않는다.
            yield return PlayUntil(() => host.Room.State.Phase == RoomPhase.Result, "방장의 결과");
            int mySeat = Desk.Room.MySeat;
            yield return Lobby(() => host.Room.State.Vote(mySeat) == RoomVote.Follow, "따른다는 뜻");
            yield return LobbyFor(1.0);
            Assert.AreEqual(RoomPhase.Result, host.Room.State.Phase);
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton));
            yield return OpenMatchScene(() => Ask(() => Assert.AreEqual(RoomAnswer.Ok, host.Room.AskVote(RoomVote.Again))));
            Assert.AreEqual(1, Desk.Room.State.Match.Number);
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator GuestPlayingOnAlone_WhenTheHostsGameEndsFirst_FollowsAtOnce([Values(false, true)] bool othersPlayOn)
        {
            // 방장을 잃고 혼자 끝내는 중인데 (3 초) 방은 살아 있고 (10 초) 방장의 판이 먼저 끝났다 (내 자리는 AI 가 이었다).
            // 내 결과를 기다리지 않고 곧바로 따른다고 낸다 (S7d): 예전에는 내 혼자 하는 판이 끝날 때까지 남들의 한 판 더가 서 있었다.
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            host.IsFrozen = true;
            yield return PlayUntil(() => Match.Online.IsAlone, "방장을 잃고 혼자 하기");
            host.IsFrozen = false;
            yield return PlayUntil(() => !Desk.Room.IsPending && Desk.Room.QuietSeconds(Desk.Room.State.SeatOf(Desk.Room.HostId)) < 0.5, "방장이 돌아옴");

            // 방장의 판이 먼저 끝났다 (여기서는 방장의 기기가 그렇게 알린다)
            int mySeat = Desk.Room.MySeat;
            Assert.AreEqual(RoomAnswer.Ok, host.Room.EndMatch(0));
            for (int i = 0; i < 120 && host.Room.State.Vote(mySeat) != RoomVote.Follow; i++) StepMatch();
            Assert.AreEqual(RoomVote.Follow, host.Room.State.Vote(mySeat), "혼자 끝내는 손님이 제 결과가 뜰 때까지 남들을 세워 둔다");
            Assert.AreNotEqual(MatchStage.Result, Match.Online.Stage, "전제: 내 판은 아직 돈다");
            Assert.IsFalse(Match.Online.IsFolded);

            if (othersPlayOn)
            {
                // 남들이 다음 판을 열었다: 혼자 달리던 판을 끊고 함께 들어가 끝까지 한다
                yield return OpenMatchScene(() => Ask(() => Assert.AreEqual(RoomAnswer.Ok, host.Room.AskVote(RoomVote.Again))));
                Assert.AreEqual(1, Desk.Room.State.Match.Number);
                Assert.AreEqual(RoomVote.None, Desk.Wish, "앞 경기의 뜻은 잊는다");
                yield return PlayToResult(host);
                Assert.IsFalse(Match.Online.IsAlone, "새 판은 함께 한다");
                Assert.AreEqual(Line("online.result.again"), Shown(RematchButton));
                yield break;
            }

            // 남들이 방으로 갔다: 혼자 달리던 판은 끝까지 두고, 그 결과의 큰 단추가 방으로 간다 (예전에는 하던 판을 끊고 방으로 끌려갔다)
            Assert.AreEqual(RoomAnswer.Ok, host.Room.AskVote(RoomVote.Lobby));
            yield return PlayUntil(() => Desk.Room.State.Phase == RoomPhase.Lobby, "방의 고르는 단계");
            for (int i = 0; i < 90; i++) StepMatch();
            yield return null;
            var flow = Services.Get<ISceneFlow>();
            Assert.IsFalse(flow.IsLoading, "혼자 달리던 판을 끊고 방으로 나간다");
            Assert.AreEqual(SceneNames.Game, flow.CurrentScene);
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Result, "혼자 끝낸 결과");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton));
            Assert.AreEqual(Line("online.result.FinishedAlone"), Shown(ResultNoteLine));
            Assert.IsFalse(IsShown(QuitButton));
            yield return Tap(RematchButton);
            yield return Lobby(() => flow.CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            Assert.AreEqual(DeskStage.Joined, Desk.Stage);
            Assert.AreEqual(2, host.Room.State.PeopleCount);
            Assert.AreEqual(RoomPhase.Lobby, host.Room.State.Phase);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator NextMatchStartedWhileTheRoomScreenOpens_IsOpenedFromThere()
        {
            // 접힌 판에서 방으로 나가는 바로 그때 방장이 한 판 더를 골랐다. 시작의 알림은 내려가는 경기 씬이 흘리고 (나가는 중이다),
            // 열리는 방 화면이 기다리는 경기를 보고 연다 (TitleScreen.Start). 같은 코스라 맵은 이미 선반에 있다: 방 화면은 기다릴 것 없이
            // 곧바로 경기 씬을 청한다 (S7d 의 지적: 앞의 씬 전환이 끝나기 전에 청하면 던진다).
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            int course = host.Room.Limits.CourseAt(0);
            Assert.AreEqual(RoomAnswer.Ok, host.Room.SetCourse(course));
            yield return Lobby(() => Desk.Room.State.Course == course, "방장이 고른 코스");
            yield return Tap(MainButton);
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "내 준비");
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            Rig.StepWithoutMe(new RollbackTuning().GraceSeconds + 2.0);
            yield return PlayUntil(() => Match.Online.IsFolded, "내 경기가 접힘");
            yield return WaitUntil(() => IsShown(FoldCard), "접힌 까닭의 창");
            Assert.AreEqual(RoomAnswer.Ok, host.Room.EndMatch(0));
            int mySeat = Desk.Room.MySeat;
            yield return Lobby(() => host.Room.State.Vote(mySeat) == RoomVote.Follow, "따른다는 뜻");

            yield return OpenMatchScene(() => LeaveAsTheNextMatchStarts(host));
            Assert.AreEqual(1, Desk.Room.State.Match.Number);
            Assert.AreEqual(course, Desk.Room.State.Match.Course);
            Assert.AreEqual(DeskStage.Joined, Desk.Stage);
        }

        // 접힘 창의 "방으로" 를 누른 바로 그 프레임에 방장이 한 판 더를 고른다: 방 화면이 뜨기 전에 다음 경기의 시작이 내 기기에 닿는다
        private IEnumerator LeaveAsTheNextMatchStarts(RoomPeer host)
        {
            var flow = Services.Get<ISceneFlow>();
            Services.Get<EventBus>().Publish(new LeaveMatchRequested());
            Assert.IsTrue(flow.IsLoading, "전제: 방 화면이 열리는 중이다");
            Assert.AreEqual(RoomAnswer.Ok, host.Room.AskVote(RoomVote.Again));
            for (int i = 0; i < 600 && !Desk.HasPendingMatch; i++) StepMatch();
            Assert.IsTrue(Desk.HasPendingMatch, "전제: 다음 경기의 시작이 닿았다");
            Assert.AreEqual(SceneNames.Game, flow.CurrentScene, "전제: 방 화면은 아직 뜨지 않았다");
            yield break;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator LeavingMidMatch_ShowsNoFoldWindow_OnTheWayOut()
        {
            // 한창인 경기에서 나갔다. 씬이 내려가기까지의 몇 프레임에도 경기는 돈다: 그 사이 "나간" 세션을 접힌 것으로 읽어 접힘 창이 깜빡 뜨지 않는다 (S7c)
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Run && Match.Online.Session.Frame > 90, "전반의 달리기");
            EventBus bus = Services.Get<EventBus>();
            int folds = 0;
            System.Action<MatchFolded> count = folded => folds++;
            bus.Subscribe(count);
            try
            {
                bus.Publish(new LeaveMatchRequested());
                Assert.AreEqual(DeskStage.Idle, Desk.Stage, "전제: 한창인 경기에서 나가면 방에서도 나간다");

                // 씬이 내려가기 전에 경기가 이만큼 더 돈다 (방장은 내가 나간 것을 듣고 내 자리를 AI 에 넘긴다)
                for (int i = 0; i < 240 && Match != null; i++) Rig.Step(StepMatchOnly);
                Assert.AreEqual(0, folds, "나가는 길에 접힘 창이 떴다");
                Assert.IsFalse(IsShown(FoldCard));
                yield return Lobby(() => !Services.Get<ISceneFlow>().IsLoading && Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title, "타이틀");
                Assert.AreEqual(0, folds);
            }
            finally
            {
                bus.Unsubscribe(count);
            }
        }

        // 내 경기만 한 걸음 (손은 뗀 채): 나간 뒤에도 씬이 내려갈 때까지 MatchRunner 가 감독을 돌리는 것을 흉내 낸다
        private static void StepMatchOnly()
        {
            MatchRunner match = Match;
            if (match != null && match.Online != null) match.Advance(RoomRig.StepDelta, default);
        }

        [UnityTest]
        public IEnumerator Shutdown_WhileInTheRoom_GivesTheScreenSleepBack()
        {
            // 방에 있는 채로 방의 주인이 내려간다 (앱이 닫힌다, 에디터의 플레이가 멎는다): 꺼 둔 화면 잠금을 그대로 두고 가지 않는다 (S7c)
            int sleepBefore = Screen.sleepTimeout;
            yield return CreateRoom();
            Assert.AreEqual(SleepTimeout.NeverSleep, Screen.sleepTimeout, "전제: 방에 있는 동안은 화면이 꺼지지 않는다");

            Desk.Shutdown();

            Assert.AreEqual(sleepBefore, Screen.sleepTimeout, "화면 꺼짐을 앞의 값으로 되돌린다");
            Assert.AreEqual(DeskStage.Idle, Desk.Stage);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator MapThatCannotBeRead_TakesMeOutOfTheRoomToo()
        {
            // 방장이 시작한 경기의 맵을 내 기기가 읽지 못했다. 타이틀로 돌아가 알리는 것은 혼자 하는 경기와 같고, 방에서도 나간다 (S7c):
            // 방에 남아 있으면 남들이 내가 경기를 열기를 기한까지 기다린다.
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            _hiddenLocators = new List<UnityEngine.AddressableAssets.ResourceLocators.IResourceLocator>(UnityEngine.AddressableAssets.Addressables.ResourceLocators);
            LogAssert.ignoreFailingMessages = true;
            foreach (var locator in _hiddenLocators) UnityEngine.AddressableAssets.Addressables.RemoveResourceLocator(locator);
            Assert.AreEqual(RoomStartBlock.None, host.Room.Start());
            yield return Lobby(() => Desk.Stage == DeskStage.Idle, "방에서 나감");
            yield return Lobby(() => !Services.Get<ISceneFlow>().IsLoading && Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(StartButton), "타이틀");
            ShowLocators();

            yield return Lobby(() => host.Room.State.PeopleCount == 1, "방장이 내가 나간 것을 앎");
            Assert.AreEqual(RoomStatus.Joined, host.Room.Status);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Guest_VanishingWhileTheMatchOpens_BringsTheHostBackToTheRoom_WithTheReason()
        {
            // 친구의 기기가 경기를 열다 사라졌다 (앱이 죽었다): 방장은 기한까지 기다린 뒤 경기를 거두고 방으로 돌아온다. AI 와 처음부터 하게 두지 않는다.
            RoomPeer friend = Rig.AddPeer();
            friend.LoadSeconds = double.PositiveInfinity;
            yield return Meet(friend, true);
            yield return OpenMatchScene(() => StartMatch(friend, true));
            double openedAt = Rig.Now;
            friend.IsFrozen = true;
            yield return PlayUntil(() => Rig.Now - openedAt >= LoadDeadlineSeconds - 1.0, "기한 앞");
            Assert.IsTrue(Desk.IsHolding);
            Assert.AreEqual(RoomPhase.Match, Desk.Room.State.Phase, "기한 전에 거뒀다");
            yield return WaitUntil(() => IsShown(HoldCard), "기다린다는 알림");

            yield return Lobby(() => Desk.Room.State.Phase == RoomPhase.Lobby, "방장이 경기를 거둠");
            Assert.Less(Rig.Now - openedAt, LoadDeadlineSeconds + 1.0, "기한이 지나도 기다렸다");
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            Assert.AreEqual(DeskStage.Joined, Desk.Stage);
            Assert.AreEqual(RoomPhase.Lobby, Desk.Room.State.Phase);
            Assert.AreEqual(1, Desk.Room.State.PeopleCount, "열지 못한 기기의 자리를 비운다");
            Assert.AreEqual(Line("room.notice.MatchCanceled"), Shown(StatusLine), "왜 방으로 돌아왔는지 보인다");
            Assert.IsFalse(Services.IsRegistered<OnlineTicket>(), "거둔 경기의 표가 남았다");
            yield return ShowsSoon(StatusLine, "room.block.NeedPeople");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Host_VanishingWhileTheMatchOpens_ClosesTheRoom_WithTheReasonAndAWayOn()
        {
            // 방장의 기기가 경기를 열다 사라졌다: 손님은 여는 기한에 침묵의 한도를 더한 만큼 기다린 뒤 까닭과 다음 행동을 본다
            RoomPeer host = Rig.AddPeer();
            host.LoadSeconds = double.PositiveInfinity;
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            double openedAt = Rig.Now;
            host.IsFrozen = true;
            yield return PlayUntil(() => Rig.Now - openedAt >= LoadDeadlineSeconds, "여는 기한");
            Assert.AreEqual(DeskStage.Joined, Desk.Stage, "방장이 여는 동안의 침묵을 끊김으로 셌다");

            yield return Lobby(() => Desk.Stage == DeskStage.Failed, "방이 닫힘");
            Assert.Less(Rig.Now - openedAt, LoadDeadlineSeconds + 11.0, "끝나지 않는 기다림");
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(TroubleView), "까닭의 화면");
            Assert.AreEqual(RoomTrouble.HostSilent, Desk.Trouble);
            Assert.AreEqual(Line("online.trouble.HostSilent"), Shown(TroubleLine));
            Assert.AreEqual(Line("online.next.Create"), Shown(TroubleNextButton));
        }

        [UnityTest]
        public IEnumerator HoldLeave_WhileWaitingForTheFriend_LeavesTheRoom_AndTheFriendGoesBackToChoosing()
        {
            RoomPeer host = Rig.AddPeer();
            host.LoadSeconds = double.PositiveInfinity;
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return Lobby(() => Desk.Room.State.IsLoaded(Desk.Room.MySeat), "내가 열었다는 말");
            yield return WaitUntil(() => IsShown(HoldCard), "기다린다는 알림");
            yield return Tap(HoldLeave);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(StartButton), "메뉴");
            Assert.AreEqual(DeskStage.Idle, Desk.Stage);

            // 방장은 시작하기 전에 사람이 빠진 경기를 곧바로 거둔다
            yield return Lobby(() => host.Cancels == 1, "방장이 경기를 거둠");
            Assert.AreEqual(RoomPhase.Lobby, host.Room.State.Phase);
            Assert.AreEqual(1, host.Room.State.PeopleCount);
        }

        [UnityTest]
        public IEnumerator Friend_LeavingOnTheResult_TurnsTheBigButtonIntoTheWayBack()
        {
            RoomPeer friend = Rig.AddPeer();
            yield return Meet(friend, true);
            yield return OpenMatchScene(() => StartMatch(friend, true));
            yield return PlayToResult(friend);
            Assert.AreEqual(Line("online.result.again"), Shown(RematchButton));

            // 상대가 떠난 뒤: 한 판 더는 못 한다. 큰 단추가 방으로 가고 까닭이 한마디로 보인다.
            friend.Leave();
            yield return Lobby(() => !Desk.HasFriend, "친구가 나감");
            yield return null;
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton));
            Assert.AreEqual(Line("online.result.FriendLeft"), Shown(ResultNoteLine));
            Assert.IsFalse(IsShown(QuitButton));
            yield return Tap(RematchButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면으로");
            yield return Lobby(() => Desk.Room.State.Phase == RoomPhase.Lobby, "고르는 단계");
            Assert.AreEqual(Line("room.notice.FriendLeft"), Shown(StatusLine), "방에 돌아오면 친구가 나갔다고 보인다");
            Assert.AreEqual(1, Desk.Room.State.PeopleCount);
        }

        [UnityTest]
        public IEnumerator QuitOnTheResult_LeavesTheRoomForTheMenu()
        {
            RoomPeer host = Rig.AddPeer();
            yield return Meet(host, false);
            yield return OpenMatchScene(() => StartMatch(host, false));
            yield return PlayToResult(host);
            yield return Tap(QuitButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(StartButton), "메뉴");
            Assert.AreEqual(DeskStage.Idle, Desk.Stage);
            yield return Lobby(() => host.Room.State.PeopleCount == 1, "방장이 내가 나간 것을 앎");
            Assert.AreEqual(RoomStatus.Joined, host.Room.Status);
        }

        [UnityTest]
        public IEnumerator EnteringAndLeavingTheRoom_ChangesNoSaveFile_EvenWhenTheAppGoesAway()
        {
            // 검토 8.5: 저장은 내용이 같아도 쓴 시각 (초) 이 바뀐다. 코드를 보내러 메신저에 다녀오는 것만으로 저장 파일이 달라지면 안 된다.
            yield return BootToTitle();
            Services.Get<CatGames.Core.Save.SaveSystem>().Save();
            Dictionary<string, string> before = Snapshot();
            Assert.Greater(before.Count, 0, "전제: 저장 파일이 있다");
            yield return new WaitForSecondsRealtime(1.1f);

            yield return Tap(OnlineButton);
            LeaveApp();
            ReturnToApp();
            Assert.AreEqual(TitlePage.Online, Object.FindAnyObjectByType<TitleScreen>().Page, "돌아오면 있던 화면이다");
            yield return Tap(IntroOk);
            yield return Tap(CreateButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            LeaveApp();
            yield return LobbyFor(1.0);
            ReturnToApp();
            Assert.AreEqual(TitlePage.Room, Object.FindAnyObjectByType<TitleScreen>().Page, "돌아오면 있던 화면이다");
            yield return Tap(CopyButton);
            yield return Tap(RoomLeave);
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "방에 들어갔다 나왔다");
            yield return Tap(DoorBack);
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "메뉴로 돌아왔다");

            // 이 시험이 볼 줄 아는가: 메뉴에서 앱을 떠나면 저장이 한 번 쓰이고 그것이 잡힌다
            LeaveApp();
            ReturnToApp();
            Assert.AreNotEqual(string.Empty, Changes(before, Snapshot()), "메뉴에서 떠날 때의 저장이 잡히지 않는다: 위의 견줌이 아무것도 못 본다");
        }

        [UnityTest]
        public IEnumerator Title_WithoutAUsableRoomService_HasNoOnlineDoor()
        {
            // 배포 빌드에는 방 서비스를 올리는 어셈블리가 없다: 타이틀에 문이 보이지 않는다
            Rig.Service.IsAvailable = false;
            yield return BootToTitle();
            Assert.IsFalse(IsShown(OnlineButton), "쓸 수 없는 서비스인데 문이 보인다");
            Assert.IsFalse(Object.FindAnyObjectByType<RoomDeskRunner>() != null, "문이 없는데 방의 주인을 돌린다");

            Services.Unregister<IRoomService>();
            yield return ReopenTitle();
            yield return null;
            Assert.IsFalse(IsShown(OnlineButton), "서비스가 없는데 문이 보인다");

            Rig.Service.IsAvailable = true;
            Services.Register<IRoomService>(Rig.Service);
            yield return ReopenTitle();
            yield return null;
            Assert.IsTrue(IsShown(OnlineButton), "쓸 수 있는 서비스가 있는데 문이 없다");
        }

        [UnityTest]
        public IEnumerator Fingerprint_IsMeasuredOnce_WithoutStoppingTheScreen()
        {
            yield return OpenDoor();
            var stages = new List<DeskStage>();
            Desk.Changed += () => stages.Add(Desk.Stage);

            // 같은 일을 이 스레드에서 하면 얼마나 걸리는가 (친구의 기기가 쓸 지문이기도 하다)
            float syncStart = Time.realtimeSinceStartup;
            RoomIdentity same = Rig.Identity;
            float syncSeconds = Time.realtimeSinceStartup - syncStart;

            // 재는 동안 화면이 멎지 않는다: 기다림과 취소가 보이고, 한 프레임이 재는 시간만큼 길어지지 않는다
            yield return Tap(CreateButton);
            float longest = 0f;
            while (Desk.Stage == DeskStage.Preparing)
            {
                Assert.AreEqual(Line("online.wait.preparing"), Shown(WaitLine));
                Assert.IsTrue(IsShown(CancelButton));
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                Rig.Step();
                yield return null;
            }

            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            CollectionAssert.Contains(stages, DeskStage.Preparing, "지문을 재는 단계를 거치지 않았다");
            TestContext.WriteLine("[room-flow] 지문: 이 스레드에서 " + (syncSeconds * 1000f).ToString("0") + " ms, 재는 동안 가장 긴 프레임 " + (longest * 1000f).ToString("0") + " ms");
            if (syncSeconds > 0.1f) Assert.Less(longest, syncSeconds, "지문을 재는 동안 화면이 멎었다");

            // 같은 재료로 잰 친구의 기기가 들어온다: 지문이 다르면 방장이 돌려보낸다
            RoomPeer friend = Rig.AddPeer(same, null);
            friend.Join(Rig.Service, Desk.Code);
            yield return Lobby(() => friend.IsJoined, "같은 지문의 친구");

            // 한 번 재어 쥔다: 나갔다 다시 만들 때는 재지 않는다
            yield return Tap(RoomLeave);
            stages.Clear();
            yield return Tap(CreateButton);
            yield return Lobby(() => IsShown(RoomCard), "둘째 방");
            CollectionAssert.DoesNotContain(stages, DeskStage.Preparing, "지문을 다시 쟀다");
        }
    }
}
