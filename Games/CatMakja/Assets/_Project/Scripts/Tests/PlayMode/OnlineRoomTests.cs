using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Scenes;
using CatGames.Net;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 방에서 경기까지, 진짜 전송 위에서 (M2 S6a): 개발용 루프백 방으로 방을 만들고 코드로 들어가, 방 규약으로 준비하고 시작해, Game 씬에서 한 경기를 끝까지 하고
    /// 한 판 더를 골라 다음 경기까지 한다. 내 기기는 씬이고 상대 기기는 화면 없이 돈다. 둘 사이는 이 컴퓨터 안의 진짜 UDP 소켓이다 (가짜 채널이 아니다).
    /// 경기의 시계는 가상이다 (한 걸음이 1/60 초): 소켓은 제 속도로 나르고, 두 기기는 그보다 훨씬 느린 가상의 시간으로 본다.
    /// 방 화면 (S6b) 이 할 일을 시험이 한다: 입장을 돌리고, 링크와 방을 만들고, 시작 알림에서 차림과 표를 만든다.
    /// </summary>
    public sealed class OnlineRoomTests : SoundTestBase
    {
        private const uint RoomSeed = 20261226u;
        private const float Step = 1f / 60f;
        private const double StepSeconds = 1.0 / 60.0;
        private const double RemoteClockOffset = 1000.25;
        private const int StepsPerYield = 120;
        private const int MaxMatchFrames = 60 * 300;
        private const int MaxLobbyFrames = 600;

        private readonly List<OnlinePlan> _myPlans = new List<OnlinePlan>();
        private readonly List<OnlinePlan> _theirPlans = new List<OnlinePlan>();
        private readonly List<RoomEnd> _myEnds = new List<RoomEnd>();
        private readonly List<RoomEnd> _theirEnds = new List<RoomEnd>();
        private IRoomEntry _myEntry;
        private IRoomEntry _theirEntry;
        private NetLink _myLink;
        private NetLink _theirLink;
        private Room _myRoom;
        private Room _theirRoom;
        private OnlineDirector _remote;
        private ItemKind _myPick;
        private ItemKind _theirPick;
        private long _frames;

        private static OnlineDirector Online => Match.Online;
        private double Now => _frames * StepSeconds;
        private double RemoteNow => Now + RemoteClockOffset;

        [TearDown]
        public void CloseTheRoom()
        {
            _remote?.Release();
            _remote = null;
            _myEntry?.Close();
            _theirEntry?.Close();
            _myEntry = null;
            _theirEntry = null;
            TransportChannel.CloseAll();
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫히지 않은 소켓이 남았다");
        }

        [UnityTest]
        public IEnumerator Room_OverRealSockets_FromTheCodeToAMatch_AndOneMore([Values] bool isHost)
        {
            yield return BootToTitle();
            _frames = 0;
            _myPlans.Clear();
            _theirPlans.Clear();
            _myEnds.Clear();
            _theirEnds.Clear();
            int opened = TransportChannel.OpenedCount;

            // 만들기 → 코드 → 들어가기
            yield return Enter(isHost);
            Assert.AreEqual(opened + 2, TransportChannel.OpenedCount, "소켓은 기기마다 하나다");
            Room host = isHost ? _myRoom : _theirRoom;
            Room guest = isHost ? _theirRoom : _myRoom;
            yield return LobbyUntil(() => guest.Status == RoomStatus.Joined, "손님의 방");
            Assert.AreEqual(2, host.State.PeopleCount);
            Assert.AreEqual(RoomStartBlock.NotReady, host.Start());

            // 방에서: 손님이 털을 고르고 준비한다, 방장이 시작한다
            Assert.AreEqual(RoomAnswer.Sent, guest.AskFur(1));
            yield return LobbyUntil(() => !guest.IsPending && host.State.Fur(guest.MySeat) == 1, "털");
            Assert.AreEqual(RoomAnswer.Sent, guest.AskReady(true));
            yield return LobbyUntil(() => host.StartBlock == RoomStartBlock.None, "준비와 지연 재기");
            Assert.AreEqual(RoomStartBlock.None, host.Start());
            yield return LobbyUntil(() => _myPlans.Count == 1 && _theirPlans.Count == 1, "시작 알림");
            AssertSamePlan(_myPlans[0], _theirPlans[0], "첫 경기");
            Assert.AreEqual(0, _myPlans[0].FirstTurn);
            Assert.IsTrue(_myPlans[0].IsValid(Menu.CourseCount, Menu.CatCount, Menu.LevelCount, Furs.Count), "방이 낸 차림을 이 빌드가 차릴 수 없다");

            // 첫 경기: 대진 카드에서 이모트와 소품 고르기가 진짜 전송을 지난다
            _myPick = ItemKind.Box;
            _theirPick = ItemKind.Vacuum;
            yield return OpenMatch(0);
            SayLoaded();
            var heardHere = new List<EmoteKind>();
            var heardThere = new List<EmoteKind>();
            Online.EmoteHeard += (place, emote) => heardHere.Add(emote);
            _remote.EmoteHeard += (place, emote) => heardThere.Add(emote);
            StepMatch(default);
            Assert.AreEqual(MatchStage.Lineup, Online.Stage);
            Assert.IsTrue(Online.IsPicking && _remote.IsPicking, "대진 카드에서 고르기가 열리지 않았다");
            Assert.IsTrue(Online.SendEmote(EmoteKind.Happy), "이모트가 나가지 않았다");
            Assert.IsTrue(_remote.SendEmote(EmoteKind.Meow));
            for (int i = 0; i < 12; i++) StepMatch(default);
            CollectionAssert.AreEqual(new[] { EmoteKind.Happy }, heardThere, "상대 기기가 들은 이모트");
            CollectionAssert.AreEqual(new[] { EmoteKind.Meow }, heardHere, "내 기기가 들은 이모트");
            yield return PlayUntil(() => !Online.IsPicking && !_remote.IsPicking, "소품 고르기의 끝");
            Assert.AreEqual(ItemKind.Box, Online.PlayerItem);
            Assert.AreEqual(ItemKind.Vacuum, Online.RivalItem, "상대가 고른 소품이 오지 않았다");
            Assert.AreEqual(ItemKind.Vacuum, _remote.PlayerItem);
            Assert.AreEqual(ItemKind.Box, _remote.RivalItem);
            yield return PlayToResult();
            uint firstEnd = AssertSameMatch("첫 경기");

            // 결과 뒤: 방장이 끝을 알리고, 둘 다 한 판 더
            Assert.AreEqual(RoomPhase.Match, host.State.Phase);
            Assert.IsTrue(host.State.IsLive && guest.State.IsLive, "판을 차렸다는 말이 방에 닿지 않았다");
            Assert.AreEqual(RoomAnswer.Ok, host.EndMatch(0));
            yield return PlayUntil(() => guest.State.Phase == RoomPhase.Result, "결과 단계");
            Assert.AreEqual(isHost ? RoomAnswer.Ok : RoomAnswer.Sent, _myRoom.AskVote(RoomVote.Again));
            Assert.AreEqual(isHost ? RoomAnswer.Sent : RoomAnswer.Ok, _theirRoom.AskVote(RoomVote.Again));
            yield return PlayUntil(() => _myPlans.Count == 2 && _theirPlans.Count == 2, "한 판 더의 시작 알림");
            AssertSamePlan(_myPlans[1], _theirPlans[1], "둘째 경기");
            Assert.AreNotEqual(_myPlans[0].Seed, _myPlans[1].Seed, "씨앗이 새로 나오지 않았다");
            Assert.AreEqual(1 - _myPlans[0].FirstTeam, _myPlans[1].FirstTeam, "달리는 차례가 바뀌지 않았다");
            Assert.AreEqual(2, _myPlans[1].FirstTurn, "턴 번호가 앞 판과 겹친다");
            Assert.AreEqual(_myPlans[0].Fur(_myPlans[0].Runner(1)), _myPlans[1].Fur(_myPlans[1].Runner(1)), "털은 방에서 고른 그대로다");

            // 둘째 경기: 같은 링크, 새 표. 고르기의 줄도 새 판의 것이다 (앞 판에서 고른 것이 남지 않는다).
            _myPick = ItemKind.Spring;
            _theirPick = ItemKind.Cucumber;
            yield return OpenMatch(1);
            SayLoaded();
            Assert.AreEqual(ItemKind.Yarn, Online.PlayerItem, "앞 판에서 고른 소품이 남았다");
            yield return PlayUntil(() => !Online.IsPicking && !_remote.IsPicking, "둘째 경기의 소품 고르기");
            Assert.AreEqual(ItemKind.Cucumber, Online.RivalItem);
            Assert.AreEqual(ItemKind.Spring, _remote.RivalItem);
            yield return PlayToResult();
            uint secondEnd = AssertSameMatch("둘째 경기");
            Assert.AreNotEqual(firstEnd, secondEnd, "두 경기가 같은 판이다");

            // 방은 그대로 살아 있다: 끊긴 적도, 버린 말도 없다
            Assert.AreEqual(RoomStatus.Joined, _myRoom.Status);
            Assert.AreEqual(RoomStatus.Joined, _theirRoom.Status);
            CollectionAssert.IsEmpty(_myEnds);
            CollectionAssert.IsEmpty(_theirEnds);
            Assert.AreEqual(RoomEntryState.Open, _myEntry.State);
            Assert.AreEqual(RoomEntryState.Open, _theirEntry.State);
            Assert.AreEqual(0, host.Stats.Broken + host.Stats.Unknown + host.Stats.Unwelcome, "방장이 버린 말");
            Assert.AreEqual(0, guest.Stats.Broken + guest.Stats.Unknown, "손님이 버린 말");
            Assert.AreEqual(0, _myLink.Stats.RoomDropped + _theirLink.Stats.RoomDropped, "방의 말이 줄에서 넘쳤다");
            TestContext.WriteLine("[online-room] " + (isHost ? "host" : "guest") + " 코드 " + _myEntry.Code + ", 경기 둘의 걸음 " + _frames
                + ", 코스 " + _myPlans[0].Course + "→" + _myPlans[1].Course + ", D " + _myPlans[0].Delay + "/" + _myPlans[1].Delay
                + ", 끝 해시 " + firstEnd.ToString("x8") + " " + secondEnd.ToString("x8") + ", 방의 상태 " + host.Stats.StatesSent + " 번");

            // 방장이 나가면 손님의 방이 닫힌다 (진짜 전송의 끊김)
            host.Leave();
            (isHost ? _myEntry : _theirEntry).Close();
            List<RoomEnd> guestEnds = isHost ? _theirEnds : _myEnds;
            for (int i = 0; i < MaxLobbyFrames && guestEnds.Count == 0; i++)
            {
                _frames++;
                if (isHost)
                {
                    _theirLink.Pump(RemoteNow);
                    _theirRoom.Tick(RemoteNow);
                    _theirEntry.Update(RemoteNow);
                }
                else
                {
                    Match.Advance(Step, default);
                    _myRoom.Tick(Now);
                    _myEntry.Update(Now);
                }

                yield return null;
            }

            CollectionAssert.AreEqual(new[] { RoomEnd.HostLeft }, guestEnds);
            Assert.AreEqual(RoomFailure.Lost, (isHost ? _theirEntry : _myEntry).Failure, "손님의 입장이 방을 잃은 것을 말하지 않는다");
        }

        private static HeroFursAsset Furs
        {
            get
            {
                HeroFursAsset[] all = Resources.FindObjectsOfTypeAll<HeroFursAsset>();
                Assert.IsNotEmpty(all, "털의 목록이 읽히지 않았다");
                return all[0];
            }
        }

        // 방을 만들고, 코드를 받아, 다른 기기가 그 코드로 들어간다. 그리고 두 기기의 링크와 방을 만든다.
        private IEnumerator Enter(bool isHost)
        {
            var service = new LoopbackRoomService();
            Assert.IsTrue(service.IsAvailable, "에디터에는 개발용 방이 있다");
            var request = new RoomRequest(RoomRules.OpenPeople, Room.RequestProtocol);
            double hostClock = isHost ? 0.0 : RemoteClockOffset;
            double guestClock = isHost ? RemoteClockOffset : 0.0;

            IRoomEntry hostEntry = service.Create(request);
            hostEntry.Update(Now + hostClock);
            Assert.AreEqual(RoomEntryState.Open, hostEntry.State, "방을 만들지 못했다: " + hostEntry.Failure);
            string code = hostEntry.Code;
            Assert.IsTrue(service.CodeShape.Fits(code), "코드의 모양: " + code);
            var hostLink = new NetLink(hostEntry.Channel);

            // 코드는 사람이 옮긴다 (말로, 메신저로): 띄어 쓴 것도 받는다
            IRoomEntry guestEntry = service.Join(" " + code + " ", request);
            for (int i = 0; i < MaxLobbyFrames && guestEntry.State == RoomEntryState.Entering; i++)
            {
                _frames++;
                hostLink.Pump(Now + hostClock);
                hostLink.Flush();
                guestEntry.Update(Now + guestClock);
                yield return null;
            }

            Assert.AreEqual(RoomEntryState.Open, guestEntry.State, "방에 들어가지 못했다: " + guestEntry.Failure + " " + guestEntry.Detail);
            Assert.AreEqual(code, guestEntry.Code);
            var guestLink = new NetLink(guestEntry.Channel);

            _myEntry = isHost ? hostEntry : guestEntry;
            _theirEntry = isHost ? guestEntry : hostEntry;
            _myLink = isHost ? hostLink : guestLink;
            _theirLink = isHost ? guestLink : hostLink;
            _myRoom = new Room(_myLink, Setup());
            _theirRoom = new Room(_theirLink, Setup());
            Assert.AreEqual(isHost, _myRoom.IsHost);
            Assert.AreNotEqual(isHost, _theirRoom.IsHost);
            _myRoom.MatchStarted += match => _myPlans.Add(RoomPlans.PlanOf(match));
            _theirRoom.MatchStarted += match => _theirPlans.Add(RoomPlans.PlanOf(match));
            _myRoom.Closed += _myEnds.Add;
            _theirRoom.Closed += _theirEnds.Add;
        }

        // 두 기기가 같은 빌드다: 같은 목록, 같은 지문 (지문을 재는 것은 RoomIdentityTests 가 본다)
        private static RoomSetup Setup()
        {
            RoomLimits limits = RoomPlans.LimitsOf(Menu, Furs, ItemKind.Yarn);
            return new RoomSetup(limits, new RoomIdentity(0x51A7C0DEu, 0xF10A7u, 12)) { Seed = RoomSeed };
        }

        // 방에 있는 동안의 한 걸음: 기기마다 받고, 방이 돌고, 보낸다. 소켓이 나를 틈을 프레임마다 준다.
        private IEnumerator LobbyUntil(Func<bool> isDone, string what)
        {
            for (int i = 0; !isDone(); i++)
            {
                Assert.Less(i, MaxLobbyFrames, "방에서 기다리다 넘었다: " + what + " (" + Describe() + ")");
                _frames++;
                _theirLink.Pump(RemoteNow);
                _theirRoom.Tick(RemoteNow);
                _theirLink.Flush();
                _theirEntry.Update(RemoteNow);
                _myLink.Pump(Now);
                _myRoom.Tick(Now);
                _myLink.Flush();
                _myEntry.Update(Now);
                yield return null;
            }
        }

        // 방이 낸 차림으로 두 기기의 경기를 연다: 내 기기는 표를 올리고 Game 씬을 (다시) 열고, 상대 기기는 새 감독을 만든다
        private IEnumerator OpenMatch(int number)
        {
            var flow = Services.Get<ISceneFlow>();
            var maps = Services.Get<MapShelf>();
            maps.Request(Menu.GetCourse(_myPlans[number].Course).Map);
            yield return WaitUntil(() => maps.IsSettled, "맵의 그림");
            MatchRunner old = Match;
            _remote?.Release();
            _remote = null;
            Services.Register(new OnlineTicket(_myPlans[number], _myLink, new RollbackTuning(), () => Now));

            // 씬이 열리고 경기를 끄기까지의 몇 프레임이 판의 시간을 쓰지 않게 한다
            Time.timeScale = 0f;
            Awaitable load = flow.LoadAsync(SceneNames.Game);
            yield return WaitUntil(() => !flow.IsLoading && flow.CurrentScene == SceneNames.Game && Match != null && Match != old, "새 Game 씬");
            yield return null;
            yield return null;
            Assert.IsTrue(load.IsCompleted, "씬 로드가 끝나지 않았다");
            Assert.IsNotNull(Match.Online, "온라인 경기가 차려지지 않았다");
            Assert.IsFalse(Services.IsRegistered<OnlineTicket>(), "표는 한 번 쓰고 내린다");
            Match.enabled = false;
            Time.timeScale = 1f;

            var tuning = new RollbackTuning { StartLeadSeconds = Feel.SweepSeconds };
            _remote = new OnlineDirector(new OnlineTicket(_theirPlans[number], _theirLink, tuning), Match.BuildOnlineConfig(Menu), Feel);
            _remote.Begin(RemoteNow);
            Listen();
        }

        // 두 기기가 판을 차렸다고 방에 알린다 (M2 S6b). 이 시험은 감독을 손으로 돌려 표의 붙듦을 쓰지 않는다 (그 길은 RoomFlowTests 가 본다):
        // 알리지 않으면 방장이 여는 기한 뒤에 경기를 거둔다. 말은 경기가 도는 동안 링크를 건너간다.
        private void SayLoaded()
        {
            Assert.AreEqual(_myRoom.IsHost ? RoomAnswer.Ok : RoomAnswer.Sent, _myRoom.AskLoaded());
            Assert.AreEqual(_theirRoom.IsHost ? RoomAnswer.Ok : RoomAnswer.Sent, _theirRoom.AskLoaded());
        }

        private static FeelSettingsAsset Feel => Resources.FindObjectsOfTypeAll<FeelSettingsAsset>()[0];

        // 경기 중의 한 걸음: 링크는 감독이 돌린다 (받고 보낸다). 방은 그 뒤에 알림을 낸다.
        private void StepMatch(SimInput mine)
        {
            Player.StopAllSounds();
            _frames++;
            Pick(_remote, _theirPick, 1.7f);
            SimInput theirs = ScriptedPlayer.Think(_remote, out bool isPressing);
            if (isPressing) _remote.QueuePress();
            _remote.Tick(Step, RemoteNow, theirs);
            _theirRoom.Tick(RemoteNow);
            _theirEntry.Update(RemoteNow);
            Pick(Online, _myPick, 1.2f);
            Match.Advance(Step, mine);
            _myRoom.Tick(Now);
            _myEntry.Update(Now);
        }

        private IEnumerator PlayUntil(Func<bool> isDone, string what)
        {
            for (int i = 0; !isDone(); i++)
            {
                Assert.Less(i, MaxMatchFrames, "기다리다 프레임이 넘었다: " + what + " (" + Describe() + ")");
                Assert.IsFalse(Online.IsFolded, "경기가 접혔다: " + Online.FoldReason + " (" + what + ")");
                Assert.IsFalse(_remote.IsFolded, "상대 기기의 경기가 접혔다: " + _remote.FoldReason + " (" + what + ")");
                SimInput mine = ScriptedPlayer.Think(Match.State, out bool isPressing);
                if (isPressing) Match.PressShove();
                StepMatch(mine);
                if (i % StepsPerYield == StepsPerYield - 1) yield return null;
            }
        }

        private IEnumerator PlayToResult()
        {
            yield return PlayUntil(() => Online.Stage == MatchStage.Result && _remote.Stage == MatchStage.Result, "두 기기의 결과");
            yield return null;
        }

        // 두 기기의 확정 세계가 반마다 같다. 후반의 끝 해시를 돌려준다.
        private uint AssertSameMatch(string what)
        {
            OnlineDirector mine = Online;
            Assert.IsFalse(mine.IsFolded || _remote.IsFolded, what + ": 경기가 접혔다");
            Assert.IsFalse(mine.IsAlone || _remote.IsAlone, what + ": 끊긴 적이 없는데 혼자 끝냈다");
            for (int half = 0; half < OnlinePlan.TeamCount; half++)
            {
                Assert.AreNotEqual(0u, mine.EndHash(half), what + ": 반 " + half + " 의 확정 해시가 없다");
                Assert.AreEqual(_remote.EndHash(half), mine.EndHash(half), what + ": 반 " + half + " 의 확정 세계가 두 기기에서 다르다");
            }

            Assert.AreNotEqual(_remote.PlayerWon, mine.PlayerWon, what + ": 이긴 쪽이 둘이거나 없다");
            return mine.EndHash(1);
        }

        private static void AssertSamePlan(OnlinePlan a, OnlinePlan b, string what)
        {
            Assert.AreNotSame(a, b, what + ": 두 기기가 차림 하나를 나눠 쥐었다");
            Assert.AreEqual(a.Seed, b.Seed, what + " 씨앗");
            Assert.AreEqual(a.Course, b.Course, what + " 코스");
            Assert.AreEqual(a.Level, b.Level, what + " 수준");
            Assert.AreEqual(a.FirstTeam, b.FirstTeam, what + " 먼저 달리는 팀");
            Assert.AreEqual(a.Delay, b.Delay, what + " 입력 지연");
            Assert.AreEqual(a.FirstTurn, b.FirstTurn, what + " 턴 번호");
            for (int place = 0; place < OnlinePlan.PlaceCount; place++)
            {
                Assert.AreEqual(a.Owner(place), b.Owner(place), what + " 자리 " + place + " 의 사람");
                Assert.AreEqual(a.Fur(place), b.Fur(place), what + " 자리 " + place + " 의 털");
                Assert.AreEqual(a.Mate(place), b.Mate(place), what + " 자리 " + place + " 의 짝꿍");
                Assert.AreEqual(a.Item(place), b.Item(place), what + " 자리 " + place + " 의 소품");
            }

            for (int team = 0; team < OnlinePlan.TeamCount; team++) Assert.AreEqual(a.Runner(team), b.Runner(team), what + " 팀 " + team + " 의 달리는 자리");
            Assert.AreNotEqual(a.Owner(a.Runner(0)), a.Owner(a.Runner(1)), what + ": 두 팀의 사람이 같다");
            Assert.AreNotEqual(a.Mate(a.Runner(0) ^ 1), a.Mate(a.Runner(1) ^ 1), what + ": 두 팀의 짝꿍이 같다");
        }

        // 대진 카드의 사람: 소품을 고르고 때가 되면 "다 골랐다" 를 누른다
        private static void Pick(OnlineDirector device, ItemKind pick, float lockAt)
        {
            if (device == null || !device.IsPicking || device.IsPickLocked) return;
            if (pick != ItemKind.None && device.PlayerItem != pick) device.PickItem(pick);
            if (device.StageTime >= lockAt) device.LockPick();
        }

        private string Describe()
        {
            string text = "걸음 " + _frames + ", 내 방 " + _myRoom.Status + " " + _myRoom.State.Phase + " r" + _myRoom.State.Revision
                + ", 상대 방 " + _theirRoom.Status + " " + _theirRoom.State.Phase + " r" + _theirRoom.State.Revision
                + ", 입장 " + _myEntry.State + "/" + _theirEntry.State;
            MatchRunner match = Match;
            if (match != null && match.Online != null && _remote != null)
            {
                text += ", 나 " + match.Online.Stage + " 반 " + match.Online.Half + ", 상대 " + _remote.Stage + " 반 " + _remote.Half;
            }

            return text;
        }
    }
}
