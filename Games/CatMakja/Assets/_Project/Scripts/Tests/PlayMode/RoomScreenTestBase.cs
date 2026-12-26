using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Scenes;
using TMPro;
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 방 화면 시험의 바탕 (M2 S6b): 내 기기는 진짜 씬과 진짜 단추고, 방 서비스는 가짜고, 친구의 기기는 화면 없이 돈다 (RoomRig, RoomPeer).
    /// 시간은 가상이다: 방에 있는 동안은 화면의 프레임마다 한 걸음, 경기 중에는 시험이 한 걸음씩 돌린다 (씬의 경기는 꺼 둔다).
    /// </summary>
    public abstract class RoomScreenTestBase : OnlineTestBase
    {
        private const uint RigSeed = 20261225u;
        private const float LobbyTimeoutSeconds = 40f;
        private const int MaxMatchSteps = 60 * 300;
        private const int StepsPerYield = 120;
        private const int SaidTail = 8;

        private protected RoomRig Rig { get; private set; }

        private protected static RoomDesk Desk => Services.Get<RoomDesk>();

        /// <summary>이 시험이 도는 기기의 언어. 두 언어로 보는 시험이 바꾼다.</summary>
        protected virtual SystemLanguage Language => SystemLanguage.English;

        [SetUp]
        public void PrepareRoom()
        {
            // 바탕은 영어 기기로 켠다. 다른 언어로 보는 시험은 서비스를 올리기 전에 그 언어의 기기로 다시 켠다.
            if (Language != SystemLanguage.English) ColdStart(Language);
            Rig = new RoomRig(RigSeed);
        }

        [TearDown]
        public void ReleaseRoom()
        {
            Time.timeScale = 1f;
            Rig.Desk.Shutdown();
            Rig.Release();
        }

        /// <summary>표의 글 (지금 언어).</summary>
        protected static string Line(string key, params object[] arguments)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key, arguments: arguments);
        }

        /// <summary>그 라벨에 지금 보이는 글.</summary>
        protected static string Shown(string path)
        {
            return Find(path).GetComponentInChildren<TMP_Text>().text;
        }

        protected static bool CanPress(string path)
        {
            return Find(path).GetComponent<Button>().interactable;
        }

        /// <summary>타이틀에서 온라인의 문까지: 처음이면 안내를 읽고 넘긴다.</summary>
        protected IEnumerator OpenDoor()
        {
            yield return BootToTitle();
            Assert.IsTrue(IsShown(OnlineButton), "타이틀에 온라인의 문이 없다");
            yield return Tap(OnlineButton);
            if (IsShown(IntroView)) yield return Tap(IntroOk);
            Assert.IsTrue(IsShown(CreateButton), "방 만들기가 보이지 않는다");
        }

        /// <summary>방을 만들어 방 화면에 선다.</summary>
        protected IEnumerator CreateRoom()
        {
            yield return OpenDoor();
            yield return Tap(CreateButton);
            yield return Lobby(() => IsShown(RoomCard), "방 화면 (방장)");
        }

        /// <summary>코드를 붙여 넣고 들어가기를 누른다 (결과는 기다리지 않는다).</summary>
        protected IEnumerator EnterCode(string copied)
        {
            yield return Tap(JoinButton);
            Rig.Clipboard.Text = copied;
            yield return Tap(PasteButton);
            yield return Tap(EnterButton);
        }

        /// <summary>친구가 만든 방에 코드로 들어가 방 화면에 선다.</summary>
        private protected IEnumerator JoinRoom(RoomPeer host)
        {
            yield return OpenDoor();
            host.Create(Rig.Service);
            yield return Lobby(() => host.IsJoined, "친구의 방");
            yield return EnterCode(host.Entry.Code);
            yield return Lobby(() => IsShown(RoomCard), "방 화면 (손님)");
        }

        /// <summary>
        /// 화면의 프레임마다 한 걸음 (방에 있는 동안, 결과 카드 앞에서). 경기 씬에 있으면 내 경기도 한 걸음 간다: 방의 말은 감독이 링크를 돌려야 닿는다.
        /// </summary>
        protected IEnumerator Lobby(Func<bool> isDone, string what)
        {
            float deadline = Time.realtimeSinceStartup + LobbyTimeoutSeconds;
            while (!isDone())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "기다리다 시간이 넘었다: " + what + " (" + DescribeRoom() + ")");
                Rig.Step(StepMine);
                yield return null;
            }
        }

        /// <summary>그만큼 (가상의 초) 프레임마다 한 걸음씩 보낸다.</summary>
        protected IEnumerator LobbyFor(double seconds)
        {
            double until = Rig.Now + seconds;
            while (Rig.Now < until)
            {
                Rig.Step(StepMine);
                yield return null;
            }
        }

        /// <summary>그 라벨이 그 글을 보일 때까지 (잠깐 알리는 한 줄이 지나가기를) 기다린다.</summary>
        protected IEnumerator ShowsSoon(string path, string key)
        {
            yield return Lobby(() => IsShown(path) && Shown(path) == Line(key), "글 " + key + " (지금: " + (IsShown(path) ? Shown(path) : "없음") + ")");
        }

        /// <summary>
        /// 방장이 시작한 경기의 씬이 열릴 때까지 기다리고, 씬의 경기를 꺼 시험이 한 걸음씩 돌리게 한다. start 는 시작을 일으키는 일이다 (단추, 친구의 시작).
        /// </summary>
        protected IEnumerator OpenMatchScene(Func<IEnumerator> start)
        {
            var flow = Services.Get<ISceneFlow>();
            MatchRunner old = Match;

            // 씬이 열리고 경기를 끄기까지의 몇 프레임이 판의 시간을 쓰지 않게 한다
            yield return start();
            Time.timeScale = 0f;
            yield return Lobby(() => !flow.IsLoading && flow.CurrentScene == SceneNames.Game && Match != null && Match != old, "경기 씬");
            Assert.IsNotNull(Match.Online, "온라인 경기가 차려지지 않았다");
            Assert.IsFalse(Services.IsRegistered<OnlineTicket>(), "표는 한 번 쓰고 내린다");
            Match.enabled = false;
            Time.timeScale = 1f;
            Listen();
        }

        /// <summary>경기 중의 한 걸음: 두 기기와 방이 1/60 초를 간다. 내 손은 ScriptedPlayer 다.</summary>
        protected void StepMatch()
        {
            Player.StopAllSounds();
            Rig.Step(StepMine);
        }

        protected IEnumerator PlayUntil(Func<bool> isDone, string what)
        {
            for (int i = 0; !isDone(); i++)
            {
                Assert.Less(i, MaxMatchSteps, "기다리다 걸음이 넘었다: " + what + " (" + DescribeRoom() + ")");
                StepMatch();
                if (i % StepsPerYield == StepsPerYield - 1) yield return null;
            }
        }

        /// <summary>두 기기가 결과에 닿고 결과 카드의 단추가 살아날 때까지 한다.</summary>
        private protected IEnumerator PlayToResult(RoomPeer friend)
        {
            yield return PlayUntil(() => Match.Online.Stage == MatchStage.Result && friend.Match != null && friend.Match.Stage == MatchStage.Result, "두 기기의 결과");
            Assert.IsFalse(Match.Online.IsFolded, "경기가 접혔다: " + Match.Online.FoldReason);
            Assert.IsFalse(friend.Match.IsFolded, "친구의 경기가 접혔다: " + friend.Match.FoldReason);
            for (int half = 0; half < OnlinePlan.TeamCount; half++)
            {
                Assert.AreNotEqual(0u, Match.Online.EndHash(half), "반 " + half + " 의 확정 해시가 없다");
                Assert.AreEqual(friend.Match.EndHash(half), Match.Online.EndHash(half), "반 " + half + " 의 확정 세계가 두 기기에서 다르다");
            }

            Assert.AreNotEqual(friend.Match.PlayerWon, Match.Online.PlayerWon, "이긴 쪽이 둘이거나 없다");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
        }

        /// <summary>내가 방장인 방에 친구들이 차례로 들어온다 (자리는 0 내 것, 그 뒤로 2, 1, 3: 팀을 번갈아 채운다).</summary>
        private protected IEnumerator Gather(params RoomPeer[] friends)
        {
            yield return CreateRoom();
            for (int i = 0; i < friends.Length; i++) yield return Admit(friends[i], i + 2);
        }

        /// <summary>내가 방장인 방에 친구 하나가 들어와 사람이 people 이 된다.</summary>
        private protected IEnumerator Admit(RoomPeer friend, int people)
        {
            friend.Join(Rig.Service, Desk.Code);
            yield return Lobby(() => friend.IsJoined && Desk.Room.State.PeopleCount == people && friend.Room.State.PeopleCount == people, "친구가 들어와 사람 " + people);
        }

        /// <summary>친구들이 모두 준비해 방장인 내가 시작할 수 있는 데까지.</summary>
        private protected IEnumerator AllReady(params RoomPeer[] friends)
        {
            foreach (RoomPeer friend in friends)
            {
                yield return Lobby(() => !friend.Room.IsPending, "친구의 앞선 청");
                Assert.AreEqual(RoomAnswer.Sent, friend.Room.AskReady(true));
            }

            yield return Lobby(() => Desk.Room.StartBlock == RoomStartBlock.None, "모두의 준비");
        }

        /// <summary>사람 여럿의 경기: 모든 기기가 결과에 닿고 결과 카드의 단추가 살아날 때까지 한다. 확정 세계와 이긴 팀이 모든 기기에서 같다.</summary>
        private protected IEnumerator PlayPartyToResult(params RoomPeer[] friends)
        {
            yield return PlayUntil(
                () => Match.Online.Stage == MatchStage.Result && Array.TrueForAll(friends, friend => friend.Match != null && friend.Match.Stage == MatchStage.Result),
                "모든 기기의 결과");
            Assert.IsFalse(Match.Online.IsFolded, "경기가 접혔다: " + Match.Online.FoldReason);
            foreach (RoomPeer friend in friends)
            {
                Assert.IsFalse(friend.Match.IsFolded, "친구의 경기가 접혔다: " + friend.Match.FoldReason);
                for (int half = 0; half < OnlinePlan.TeamCount; half++)
                {
                    Assert.AreNotEqual(0u, Match.Online.EndHash(half), "반 " + half + " 의 확정 해시가 없다");
                    Assert.AreEqual(friend.Match.EndHash(half), Match.Online.EndHash(half), "반 " + half + " 의 확정 세계가 기기마다 다르다");
                }

                Assert.AreEqual(Match.Online.WinnerTeam, friend.Match.WinnerTeam, "이긴 팀이 기기마다 다르다");
                Assert.AreEqual(friend.Match.MyTeam == Match.Online.MyTeam, friend.Match.PlayerWon == Match.Online.PlayerWon, "같은 편은 함께 이기고 진다");
            }

            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
        }

        /// <summary>중계가 그 종류의 줄을 말했는가 (어느 말투든). 이름이 들어가는 줄이라 줄의 끝으로 견준다.</summary>
        protected static bool WasSaid(List<string> said, CommentaryKind kind)
        {
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
            {
                for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                {
                    string line = Line(CommentarySetAsset.KeyOf(kind, i, tone));
                    string tail = line.Substring(line.Length - SaidTail);
                    if (said.Exists(text => text.EndsWith(tail, StringComparison.Ordinal))) return true;
                }
            }

            return false;
        }

        /// <summary>지금 화면의 배치를 기기 여섯에서 본다 (LayoutTests 와 같은 잣대). 그림을 남기는 실행이면 그림도 남긴다.</summary>
        protected static IEnumerator Fits(string screen, params string[] canvases)
        {
            yield return LayoutTests.CheckAll(screen, canvases);
        }

        /// <summary>친구와 방에서 만나 시작할 수 있는 데까지 간다: 내가 방장이면 친구가 들어와 준비하고, 손님이면 내가 들어가 준비한다.</summary>
        private protected IEnumerator Meet(RoomPeer friend, bool isHost)
        {
            if (isHost)
            {
                yield return CreateRoom();
                friend.Join(Rig.Service, Desk.Code);
                yield return Lobby(() => friend.IsJoined && Desk.HasFriend, "친구가 들어옴");
                friend.Room.AskReady(true);
                yield return Lobby(() => Desk.Room.StartBlock == RoomStartBlock.None, "친구의 준비");
            }
            else
            {
                yield return JoinRoom(friend);
                yield return Tap(MainButton);
                yield return Lobby(() => friend.Room.StartBlock == RoomStartBlock.None, "내 준비");
            }
        }

        /// <summary>방장이 시작한다: 내가 방장이면 단추로, 아니면 친구가.</summary>
        private protected IEnumerator StartMatch(RoomPeer friend, bool isHost)
        {
            if (isHost) yield return Tap(MainButton);
            else Assert.AreEqual(RoomStartBlock.None, friend.Room.Start());
        }

        /// <summary>단추가 아닌 일 (친구가 한 일) 로 경기를 연다.</summary>
        protected static IEnumerator Ask(Action act)
        {
            act();
            yield break;
        }

        protected string DescribeRoom()
        {
            RoomDesk desk = Rig.Desk;
            string text = "t=" + Rig.Now.ToString("0.00") + ", 주인 " + desk.Stage + " " + desk.Trouble;
            if (desk.Room != null) text += ", 방 " + desk.Room.Status + " " + desk.Room.State.Phase + " r" + desk.Room.State.Revision + " 사람 " + desk.Room.State.PeopleCount;
            MatchRunner match = Match;
            if (match != null && match.Online != null) text += ", 경기 " + match.Online.Stage + (match.Online.IsFolded ? " 접힘 " + match.Online.FoldReason : string.Empty);
            return text;
        }

        private void StepMine()
        {
            MatchRunner match = Match;
            if (match == null || match.Online == null) return;
            SimInput mine = default;
            if (!Rig.Desk.IsHolding)
            {
                OnlineDirector online = match.Online;
                if (online.IsPicking && !online.IsPickLocked && online.StageTime >= 1.2f) online.LockPick();

                // 쉬는 턴 (판에 내 고양이가 없다) 에는 손을 뗀다
                if (online.PlayerCat != MatchSeat.Absent)
                {
                    mine = ScriptedPlayer.Think(match.State, out bool isPressing);
                    if (isPressing) match.PressShove();
                }
            }

            match.Advance(RoomRig.StepDelta, mine);
        }
    }
}
