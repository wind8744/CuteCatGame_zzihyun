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
