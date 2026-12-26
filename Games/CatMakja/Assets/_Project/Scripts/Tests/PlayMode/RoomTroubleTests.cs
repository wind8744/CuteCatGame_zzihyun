using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.Net;
using TMPro;
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 들어가지 못했거나 방이 닫힌 까닭마다의 화면 (M2 S6b): 사람이 읽을 한 줄, 다음 행동의 단추, 그리고 그 단추가 정말 그 일을 한다.
    /// 가짜 방 서비스가 일을 낸다 (틀린 코드, 찬 방, 연결 없음, 답 없음, 거절, 죽은 방). 방의 까닭은 친구의 기기가 낸다 (버전, 부류, 경기 중, 나감, 침묵).
    /// </summary>
    [TestFixture(SystemLanguage.Korean)]
    [TestFixture(SystemLanguage.English)]
    public sealed class RoomTroubleTests : RoomScreenTestBase
    {
        private const string NoSuchCode = "ZZZZZZ";

        private readonly SystemLanguage _language;

        public RoomTroubleTests(SystemLanguage language)
        {
            _language = language;
        }

        protected override SystemLanguage Language => _language;

        [UnityTest]
        public IEnumerator WrongCode_SaysSo_AndLetsMeEditTheCode()
        {
            yield return OpenDoor();
            RoomPeer host = Rig.AddPeer();
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            Assert.AreNotEqual(NoSuchCode, host.Entry.Code);
            yield return EnterCode(NoSuchCode);
            yield return ShowsTrouble(RoomTrouble.BadCode, TroubleNext.EditCode);

            // 다시 적기: 적었던 코드가 그대로 있다. 고쳐 넣으면 들어간다.
            yield return Tap(TroubleNextButton);
            Assert.AreEqual(NoSuchCode, Find(CodeInput).GetComponent<TMP_InputField>().text);
            Rig.Clipboard.Text = host.Entry.Code;
            yield return Tap(PasteButton);
            yield return Tap(EnterButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
        }

        [UnityTest]
        public IEnumerator FullRoom_SaysSo_AndLetsMeEditTheCode()
        {
            yield return OpenDoor();
            // 문이 넷까지 열려 있다 (M2 S7b): 방장과 먼저 온 손님 셋이 방을 채운다
            RoomPeer host = Rig.AddPeer();
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            for (int i = 1; i < RoomPlans.MaxPeople; i++)
            {
                RoomPeer other = Rig.AddPeer();
                int people = i + 1;
                other.Join(Rig.Service, host.Entry.Code);
                yield return Lobby(() => other.IsJoined && host.Room.State.PeopleCount == people, "먼저 온 손님 " + i);
            }

            yield return EnterCode(host.Entry.Code);
            yield return ShowsTrouble(RoomTrouble.RoomFull, TroubleNext.EditCode);
            yield return Tap(TroubleNextButton);
            Assert.IsTrue(IsShown(CodeInput));
        }

        [UnityTest]
        public IEnumerator NoConnection_SaysSo_AndTryingAgainWorksOnceOnline()
        {
            yield return OpenDoor();
            Rig.Service.IsOnline = false;
            yield return Tap(CreateButton);
            yield return ShowsTrouble(RoomTrouble.NoConnection, TroubleNext.Retry);

            // 아직 끊겨 있으면 같은 까닭이 다시 나온다. 이어지면 하던 일 (방 만들기) 이 된다.
            yield return Tap(TroubleNextButton);
            yield return ShowsTrouble(RoomTrouble.NoConnection, TroubleNext.Retry);
            Rig.Service.IsOnline = true;
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            Assert.IsTrue(Desk.IsHost);
        }

        [UnityTest]
        public IEnumerator NoAnswer_TimesOut_AndTryingAgainJoinsWithTheSameCode()
        {
            yield return OpenDoor();
            RoomPeer host = Rig.AddPeer();
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            Rig.Service.IsSilent = true;
            yield return EnterCode(host.Entry.Code);
            yield return Lobby(() => Desk.Stage == DeskStage.Entering, "방을 찾는 중");
            Assert.AreEqual(Line("online.wait.joining"), Shown(WaitLine));
            Assert.IsTrue(IsShown(CancelButton), "기다림에는 늘 취소가 있다");
            yield return ShowsTrouble(RoomTrouble.TimedOut, TroubleNext.Retry);
            Rig.Service.IsSilent = false;
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            Assert.AreEqual(host.Entry.Code, Desk.Code);
        }

        [UnityTest]
        public IEnumerator Waiting_CanAlwaysBeCanceled()
        {
            yield return OpenDoor();
            Rig.Service.IsSilent = true;
            yield return Tap(CreateButton);
            yield return Lobby(() => Desk.Stage == DeskStage.Entering, "방을 만드는 중");
            Assert.AreEqual(Line("online.wait.creating"), Shown(WaitLine));
            Assert.IsTrue(Desk.KeepsAwake);
            yield return Fits("online_wait", DoorCanvas, TitleCanvas);
            yield return Tap(CancelButton);
            Assert.AreEqual(DeskStage.Idle, Desk.Stage);
            Assert.IsFalse(Desk.KeepsAwake);
            Assert.IsTrue(IsShown(CreateButton), "취소하면 문으로 돌아온다");
            Assert.AreEqual(0, Rig.Service.Alive, "취소한 방이 서비스에 남았다");
        }

        [UnityTest]
        public IEnumerator ServiceRefusal_SaysOnlineIsNotAvailable_AndOnlyGoesBack(
            [Values(RoomFailure.Refused, RoomFailure.VersionMismatch)] RoomFailure failure)
        {
            yield return OpenDoor();
            Rig.Service.NextFailure = failure;
            yield return Tap(CreateButton);
            yield return ShowsTrouble(failure == RoomFailure.Refused ? RoomTrouble.Refused : RoomTrouble.UpdateBoth, TroubleNext.None);
            yield return Tap(TroubleBack);
            Assert.IsTrue(IsShown(CreateButton), "돌아가면 문이다");
            Assert.AreEqual(DeskStage.Idle, Desk.Stage);
        }

        [UnityTest]
        public IEnumerator UnusableService_SaysOnlineCouldNotBePrepared()
        {
            yield return OpenDoor();
            Rig.Service.IsAvailable = false;
            yield return Tap(CreateButton);
            yield return ShowsTrouble(RoomTrouble.Broken, TroubleNext.None);
        }

        [UnityTest]
        public IEnumerator OtherVersion_SaysWhoShouldUpdate([Values(-1, 0, 1)] int hostIsNewer)
        {
            // 판의 지문이 다르다. 빌드 번호를 견줘 누가 업데이트할지 말한다: 방장이 새것이면 나, 옛것이면 방장, 모르면 둘 다.
            yield return OpenDoor();
            RoomIdentity mine = Rig.Identity;
            RoomPeer host = Rig.AddPeer(new RoomIdentity(mine.SimPrint ^ 1u, mine.FloatClass, RoomDesk.BuildNumber + hostIsNewer), null);
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            yield return EnterCode(host.Entry.Code);
            RoomTrouble expected = hostIsNewer > 0 ? RoomTrouble.UpdateMine : (hostIsNewer < 0 ? RoomTrouble.UpdateHost : RoomTrouble.UpdateBoth);
            yield return ShowsTrouble(expected, TroubleNext.None);
            Assert.AreEqual(1, host.Room.State.PeopleCount, "버전이 다른 기기가 방에 앉았다");
        }

        [UnityTest]
        public IEnumerator OtherDeviceClass_SaysTheDevicesCannotPlayTogether()
        {
            yield return OpenDoor();
            RoomIdentity mine = Rig.Identity;
            RoomPeer host = Rig.AddPeer(new RoomIdentity(mine.SimPrint, mine.FloatClass ^ 1u, RoomDesk.BuildNumber), null);
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            yield return EnterCode(host.Entry.Code);
            yield return ShowsTrouble(RoomTrouble.DeviceClass, TroubleNext.None);
        }

        [UnityTest]
        public IEnumerator Host_IsToldWhyAFriendCouldNotJoin([Values(0, 1, 2)] int which)
        {
            // 방장 쪽: 들어오려던 친구가 왜 못 들어왔는지 방 화면의 한 줄로 안다 (어느 쪽이 업데이트할지)
            yield return CreateRoom();
            RoomIdentity mine = Rig.Identity;
            RoomIdentity theirs = which == 0
                ? new RoomIdentity(mine.SimPrint ^ 1u, mine.FloatClass, RoomDesk.BuildNumber - 1)
                : (which == 1 ? new RoomIdentity(mine.SimPrint ^ 1u, mine.FloatClass, RoomDesk.BuildNumber + 1) : new RoomIdentity(mine.SimPrint, mine.FloatClass ^ 1u, RoomDesk.BuildNumber));
            RoomPeer friend = Rig.AddPeer(theirs, null);
            friend.Join(Rig.Service, Desk.Code);
            yield return Lobby(() => friend.Ends.Count > 0, "친구가 돌려보내짐");
            CollectionAssert.AreEqual(new[] { which == 2 ? RoomEnd.DeviceClass : RoomEnd.Version }, friend.Ends);
            string[] notices = { "room.notice.GuestOutdated", "room.notice.HostOutdated", "room.notice.GuestOtherClass" };
            Assert.AreEqual(Line(notices[which]), Shown(StatusLine));
            yield return Fits("room_notice_" + which, RoomCanvas, TitleCanvas);
            Assert.AreEqual(DeskStage.Joined, Desk.Stage, "방은 그대로다");
            Assert.AreEqual(1, Desk.Room.State.PeopleCount);
        }

        [UnityTest]
        public IEnumerator RoomInAMatch_SaysSo_AndTryingAgainJoinsOnceItEnds()
        {
            yield return OpenDoor();

            // 친구 둘이 경기를 시작했고 손님이 나갔다: 방장은 AI 와 끝까지 한다. 그 방에 코드로 들어가려 한다.
            RoomPeer host = Rig.AddPeer(Rig.Identity, setup => setup.LoadSeconds = 0.0);
            RoomPeer other = Rig.AddPeer();
            host.LoadSeconds = double.PositiveInfinity;
            other.LoadSeconds = double.PositiveInfinity;
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            other.Join(Rig.Service, host.Entry.Code);
            yield return Lobby(() => other.IsJoined, "먼저 온 손님");
            other.Room.AskReady(true);
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "손님의 준비");
            Assert.AreEqual(RoomStartBlock.None, host.Room.Start());
            yield return Lobby(() => other.Room.State.Phase == RoomPhase.Match, "경기 중");
            other.Leave();
            yield return Lobby(() => host.Room.State.PeopleCount == 1, "손님이 나감");
            Assert.AreEqual(RoomPhase.Match, host.Room.State.Phase);

            yield return EnterCode(host.Entry.Code);
            yield return ShowsTrouble(RoomTrouble.MatchRunning, TroubleNext.Retry);

            // 경기가 끝나고 방장이 방으로 돌아오면 다시 해 보기로 들어간다
            Assert.AreEqual(RoomAnswer.Ok, host.Room.EndMatch(0));
            host.Room.AskVote(RoomVote.Lobby);
            yield return Lobby(() => host.Room.State.Phase == RoomPhase.Lobby, "방장이 방으로");
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
        }

        [UnityTest]
        public IEnumerator HostLeaving_ClosesMyRoom_AndOffersANewRoom()
        {
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            string code = Desk.Code;
            host.Leave();
            yield return ShowsTrouble(RoomTrouble.HostLeft, TroubleNext.Create);

            // 새 방 만들기: 이번에는 내가 방장이다
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "새 방");
            Assert.IsTrue(Desk.IsHost);
            Assert.AreNotEqual(code, Desk.Code);
            Assert.AreEqual(Line("room.note.host"), Shown(HostNote));
        }

        [UnityTest]
        public IEnumerator HostGoingSilent_ClosesMyRoom_AfterTheLimit()
        {
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            double silentFrom = Rig.Now;
            host.IsFrozen = true;
            yield return LobbyFor(8.0);
            Assert.AreEqual(DeskStage.Joined, Desk.Stage, "한도 전에 방을 닫았다");
            yield return ShowsTrouble(RoomTrouble.HostSilent, TroubleNext.Create);
            Assert.Less(Rig.Now - silentFrom, 12.0);
        }

        [UnityTest]
        public IEnumerator RoomDyingWhileIWasAway_SaysSo_AndOffersToCreateAgain()
        {
            // 방장이 코드를 보내러 메신저에 다녀온 사이 서비스가 방을 닫았다 (검토 6.1)
            yield return CreateRoom();
            string code = Desk.Code;
            LeaveApp();
            Assert.IsTrue(Rig.Service.KillRoom(code));
            Rig.StepWithoutMe(90.0);
            ReturnToApp();
            yield return ShowsTrouble(RoomTrouble.RoomDied, TroubleNext.Create);
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "다시 만든 방");
            Assert.AreNotEqual(code, Desk.Code, "죽은 방의 코드를 다시 보인다");
            Assert.AreEqual(Desk.Code, Shown(RoomCode));
        }

        [UnityTest]
        public IEnumerator LosingTheConnection_SaysSo_AndTryingAgainComesBack()
        {
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            Rig.Service.NetOf(Desk.Code).Kill(Desk.Room.LocalId, true);
            yield return ShowsTrouble(RoomTrouble.Lost, TroubleNext.Retry);
            yield return Lobby(() => host.Room.State.PeopleCount == 1, "방장이 내가 끊긴 것을 앎");
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            Assert.AreEqual(2, host.Room.State.PeopleCount);
        }

        [UnityTest]
        public IEnumerator BeingAwayTooLong_LosesMySeat_AndTryingAgainComesBack()
        {
            // 손님이 앱을 오래 떠나 있었다: 방장이 자리를 비웠다. 방은 살아 있으니 같은 코드로 다시 들어간다.
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            LeaveApp();
            Rig.StepWithoutMe(12.0);
            Assert.AreEqual(1, host.Room.State.PeopleCount, "방장이 조용한 손님의 자리를 비우지 않았다");
            ReturnToApp();
            yield return ShowsTrouble(RoomTrouble.Dropped, TroubleNext.Retry);
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            Assert.AreEqual(2, host.Room.State.PeopleCount);
        }

        [UnityTest]
        public IEnumerator NeverOpeningTheMatch_LosesMySeatWithTheReason_AndTryingAgainComesBack()
        {
            // 내 기기가 경기를 열다 멎었다 (기한을 넘겼다): 방장이 나를 내보내고 경기를 거둔다. 돌아오면 까닭과 다음 행동이 보인다.
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            yield return Tap(MainButton);
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "내 준비");
            Assert.AreEqual(RoomStartBlock.None, host.Room.Start());
            Rig.StepWithoutMe(26.0);
            Assert.AreEqual(1, host.Cancels, "방장이 열지 못한 경기를 거두지 않았다");
            Assert.AreEqual(RoomPhase.Lobby, host.Room.State.Phase);
            Assert.AreEqual(1, host.Room.State.PeopleCount);

            yield return ShowsTrouble(RoomTrouble.SlowLoad, TroubleNext.Retry);
            Assert.IsFalse(CatGames.Core.Services.IsRegistered<OnlineTicket>(), "거둔 경기의 표가 올라갔다");
            yield return Tap(TroubleNextButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면");
            Assert.AreEqual(2, host.Room.State.PeopleCount);
        }

        [UnityTest]
        public IEnumerator Guest_ChangingAChoiceAfterReady_IsToldToUndoReady()
        {
            RoomPeer host = Rig.AddPeer();
            yield return JoinRoom(host);
            Room room = Desk.Room;
            yield return Tap(MainButton);
            yield return Lobby(() => room.State.IsReady(room.MySeat), "내 준비");
            int fur = room.State.Fur(room.MySeat);
            yield return Tap(SeatMine);
            Assert.AreEqual(Line("room.status.locked"), Shown(StatusLine));
            yield return Fits("room_guest_locked", RoomCanvas, TitleCanvas);
            yield return LobbyFor(0.5);
            Assert.AreEqual(fur, room.State.Fur(room.MySeat), "준비한 뒤에 털이 바뀌었다");

            // 준비를 풀면 다시 고를 수 있다
            yield return Tap(MainButton);
            yield return Lobby(() => !room.State.IsReady(room.MySeat), "준비 풀기");
            yield return Tap(SeatMine);
            yield return Lobby(() => room.State.Fur(room.MySeat) != fur, "털 바꾸기");
        }

        // 까닭의 화면: 한 줄, 늘 있는 돌아가기, 그리고 다음 행동의 단추 (없는 까닭도 있다)
        private IEnumerator ShowsTrouble(RoomTrouble trouble, TroubleNext next)
        {
            yield return Lobby(() => Desk.Stage == DeskStage.Failed && IsShown(TroubleView), "까닭의 화면: " + trouble);
            Assert.AreEqual(trouble, Desk.Trouble);
            string line = Line("online.trouble." + trouble);
            Assert.IsNotEmpty(line);
            Assert.AreEqual(line, Shown(TroubleLine));
            Assert.IsTrue(IsShown(TroubleBack), "까닭에는 늘 돌아가기가 있다");
            Assert.AreEqual(next, RoomTroubles.NextOf(trouble));
            Assert.AreEqual(next != TroubleNext.None, IsShown(TroubleNextButton), "다음 행동의 단추");
            if (next != TroubleNext.None) Assert.AreEqual(Line("online.next." + next), Shown(TroubleNextButton));
            Assert.IsFalse(Desk.KeepsAwake, "방이 없는데 화면을 켜 둔다");
            Assert.IsFalse(IsShown(RoomCard));
            yield return Fits("online_trouble_" + trouble, DoorCanvas, TitleCanvas);
        }
    }
}
