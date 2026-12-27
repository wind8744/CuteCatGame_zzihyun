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
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 사람 2–4명의 방과 시리즈를 진짜 화면으로 (M2 S7b): 셋·넷이 모여 편을 옮기고, 2:2 시리즈와 협동을 시작해 결과까지 가고,
    /// 다음 판과 방으로, 같은 편이 나간 때, 쉬는 사람의 응원을 본다. 내 기기는 진짜 씬과 단추고 친구들의 기기는 화면 없이 돈다.
    /// </summary>
    public sealed class RoomPartyTests : RoomScreenTestBase
    {
        private const int MaxGames = RoomMatch.SeriesGames;

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator FourPeople_PlayATwoOnTwoSeries_GameByGame_ToTheSeriesResult_AndBackToTheRoom()
        {
            RoomPeer[] friends = { Rig.AddPeer(), Rig.AddPeer(), Rig.AddPeer() };
            yield return CreateRoom();
            Assert.AreEqual(Line("room.mode.Alone"), Shown(ModeTitle));
            Room room = Desk.Room;
            string[] shapes = { "Duel", "TwoOnOne", "TwoOnTwo" };
            for (int i = 0; i < friends.Length; i++)
            {
                RoomPeer friend = friends[i];
                int people = i + 2;
                friend.Join(Rig.Service, Desk.Code);
                yield return Lobby(() => friend.IsJoined && room.State.PeopleCount == people, "친구 " + (i + 1) + " 이 들어옴");
                yield return null;
                Assert.AreEqual(Line("room.mode." + shapes[i]), Shown(ModeTitle), "사람 " + people + " 의 모양");
                Assert.IsFalse(CanPress(ModeButton), "겨루는 모양에는 고를 것이 없다");
            }

            Assert.AreEqual(1, RoomState.TeamOf(friends[0].Room.MySeat), "둘째 사람은 맞은편에 앉는다");
            Assert.AreEqual(0, RoomState.TeamOf(friends[1].Room.MySeat), "셋째 사람은 내 편에 앉는다");
            Assert.IsFalse(CanPress(MoveButton), "맞은편이 꽉 차면 편을 바꾸지 못한다");
            Assert.IsFalse(CanPress(MainButton));
            yield return AllReady(friends);
            yield return ShowsSoon(StatusLine, "room.block.None");
            yield return OpenMatchScene(() => Tap(MainButton));

            RoomPeer mate = friends[1];
            int ours = 0;
            int theirs = 0;
            bool hasRested = false;
            bool hasRun = false;
            bool hasOtherMap = false;
            for (int game = 0; ; game++)
            {
                Assert.Less(game, MaxGames, "시리즈가 세 판을 넘었다");
                OnlineDirector online = Match.Online;
                Assert.AreEqual(RoomMatch.SeriesGames, room.State.Match.Games);
                Assert.AreEqual(game, room.State.Match.Game);
                bool rests = online.RestsOnRun;
                bool runsFirst = online.Plan.FirstTeam == online.MyTeam;
                Assert.AreNotEqual(rests, mate.Match.RestsOnRun, "우리 편에서 한 사람만 달린다");

                // 대진 카드: 몇째 판, 승수, 이번에 달리는 사람
                yield return PlayUntil(() => online.Stage == MatchStage.Lineup && online.IsPicking, "대진 카드");
                yield return null;
                Assert.AreEqual(Line("online.series", ours, theirs, game + 1), Shown(LineupSeries));
                Assert.AreEqual(Line("card.turn." + (rests ? "mate" : "me") + (runsFirst ? "First" : "Second")), Shown(LineupTurns));
                Assert.AreEqual(!rests, IsShown(LineupUs + "/Run_Hero"), "달리는 사람의 깃발 (나)");
                Assert.AreEqual(rests, IsShown(LineupUs + "/Run_Kkami"), "달리는 사람의 깃발 (짝꿍)");
                Assert.AreNotEqual(IsShown(LineupThem + "/Run_Nabi"), IsShown(LineupThem + "/Run_Mochi"), "상대 편에서도 한 사람만 달린다");

                // 우리가 달리는 턴: 쉬는 사람은 조작이 없고 응원을 보낸다. 달리는 사람은 짝꿍의 응원을 구석에서 받는다.
                yield return PlayUntil(() => online.Stage == MatchStage.Run && online.PlayerRuns && online.Session.Frame > 60, "우리가 달리는 턴");
                yield return null;
                Assert.AreEqual(rests, online.IsResting);
                if (rests)
                {
                    hasRested = true;
                    yield return WatchResting(online, mate, runsFirst, ours == 0 && theirs == 0);
                }
                else
                {
                    hasRun = true;
                    yield return HearACheer(online, mate);
                }

                // 교대 카드: 다음이 우리의 달릴 차례인데 내가 쉬면 짝꿍이 달린다고 알린다
                if (!runsFirst)
                {
                    Assert.IsTrue(online.Half == 1);
                }
                else
                {
                    yield return PlayUntil(() => online.Stage == MatchStage.Swap, "교대 카드");
                    yield return null;
                    Assert.IsFalse(IsShown(SwapRest), "막을 차례의 교대 카드");
                    Assert.IsTrue(IsShown(SwapBlock));
                }

                yield return PlayPartyToResult(friends);
                if (online.PlayerWon) ours++;
                else theirs++;
                bool isOver = ours == room.State.Match.WinsNeeded || theirs == room.State.Match.WinsNeeded;
                yield return Lobby(() => room.State.Phase == RoomPhase.Result, "방의 결과 단계");
                Assert.AreEqual(ours, room.State.Match.Wins(online.MyTeam), "화면의 승수는 방의 것과 같다");
                Assert.AreEqual(theirs, room.State.Match.Wins(1 - online.MyTeam));
                Assert.AreEqual(isOver, room.State.Match.IsSeriesOver);
                Assert.AreEqual(isOver, IsShown(SeriesOverPlate), "시리즈가 끝난 결과에만 금빛 판이 선다");
                if (isOver)
                {
                    Assert.AreEqual(Line(ours > theirs ? "online.series.won" : "online.series.lost", ours, theirs), Shown(ResultSeries));
                    Assert.AreEqual(Line("online.result.again"), Shown(RematchButton));
                    break;
                }

                Assert.AreEqual(Line("online.series.after", ours, theirs, game + 1), Shown(ResultSeries));
                Assert.AreEqual(Line("online.result.next"), Shown(RematchButton));
                Assert.AreEqual(Line("online.result.toRoom"), Shown(ToTitleButton));

                // 다음 판: 친구 하나가 먼저 누르면 큰 단추가 알리고, 내가 누르고 모두가 누르면 열린다
                friends[0].Room.AskVote(RoomVote.Again);
                yield return ShowsSoon(RematchButton, "online.result.next.friend");
                yield return Tap(RematchButton);
                yield return Lobby(() => room.State.Vote(room.MySeat) == RoomVote.Again, "내 다음 판");
                Assert.AreEqual(Line("online.result.again.waiting"), Shown(RematchButton));
                MatchRunner before = Match;

                // 다음 판의 맵이 달라도 이 씬이 내려갈 때까지는 지금 그리는 맵을 쥐고 있다 (S7c: 미리 읽느라 놓으면 코스가 사라진다)
                MapShelf maps = Services.Get<MapShelf>();
                MapKind map = RoomRig.Kit.Menu.GetCourse(online.Plan.Course).Map;
                int released = 0;
                System.Action watch = () => released += maps.IsHolding(map) ? 0 : 1;
                Desk.MatchReady += watch;
                try
                {
                    yield return OpenMatchScene(() => Ask(() =>
                    {
                        friends[1].Room.AskVote(RoomVote.Again);
                        friends[2].Room.AskVote(RoomVote.Again);
                    }));
                }
                finally
                {
                    Desk.MatchReady -= watch;
                }

                Assert.AreEqual(0, released, "다음 경기를 여는 사이에 그리고 있는 맵을 놓았다");
                hasOtherMap |= RoomRig.Kit.Menu.GetCourse(Match.Online.Plan.Course).Map != map;
                Assert.AreNotSame(before, Match);
            }

            Assert.IsTrue(hasRested && hasRun, "두 판 안에 한 번은 달리고 한 번은 쉰다");
            Assert.IsTrue(hasOtherMap, "이 시리즈에서 맵이 바뀌지 않았다: 맵을 쥐고 있는지 보지 못했다 (방의 씨앗이 바뀌었으면 이 시험의 방을 바꾼다)");

            // 방으로: 모두가 방 화면으로 돌아오고 모양은 그대로다
            yield return Tap(ToTitleButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면");
            yield return Lobby(() => room.State.Phase == RoomPhase.Lobby && friends[2].Room.State.Phase == RoomPhase.Lobby, "모두의 방");
            Assert.AreEqual(friends.Length + 1, room.State.PeopleCount);
            Assert.AreEqual(Line("room.mode.TwoOnTwo"), Shown(ModeTitle));
        }

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Coop_WithTheGentleAi_NextGame_AndThePartnerLeaving_IsToldApartFromARivalLeaving()
        {
            RoomPeer friend = Rig.AddPeer();
            yield return Gather(friend);
            Room room = Desk.Room;
            Assert.AreEqual(Line("room.mode.Duel"), Shown(ModeTitle));
            Assert.AreEqual(Line("room.mode.hint.Duel"), Shown(ModeHint), "1:1 의 방이 협동도 된다는 것을 알린다");

            // 편 바꾸기: 친구의 편으로 가면 함께 AI 에 맞서는 모양이 된다. 방장이 AI 의 수준을 고른다.
            Assert.IsTrue(CanPress(MoveButton));
            yield return Tap(MoveButton);
            yield return Lobby(() => room.State.IsCoop && friend.Room.State.IsCoop, "같은 편");
            yield return null;
            Assert.AreEqual(Line("room.mode.Coop"), Shown(ModeTitle));
            Assert.AreEqual(Line("room.level.normal"), Shown(ModeHint));
            Assert.IsTrue(CanPress(ModeButton), "방장은 협동의 AI 수준을 고른다");
            yield return Tap(ModeButton);
            yield return Lobby(() => room.State.IsGentle && friend.Room.State.IsGentle, "순한 맛");
            yield return null;
            Assert.AreEqual(Line("room.level.gentle"), Shown(ModeHint));

            friend.Pick = ItemKind.Box;
            yield return AllReady(friend);
            yield return OpenMatchScene(() => Tap(MainButton));
            MatchMenuAsset menu = RoomRig.Kit.Menu;
            Assert.AreNotEqual(menu.NormalLevel, menu.GentleLevel, "전제: 순한 맛은 보통과 다른 수준이다");
            Assert.AreEqual(menu.GentleLevel, room.State.Match.Level);
            Assert.AreEqual(menu.GentleLevel, friend.Room.State.Match.Level);
            Assert.AreEqual(RoomMatch.SeriesGames, room.State.Match.Games);

            // 고르기 줄: 짝꿍이 고른 것이 고르는 동안에도 보이고, 상대 (AI 둘) 의 칩은 없다
            OnlineDirector online = Match.Online;
            Assert.AreEqual(online.MyTeam, friend.Match.MyTeam);
            yield return PlayUntil(() => online.Stage == MatchStage.Lineup && online.IsPicking && online.AllyItem == ItemKind.Box, "짝꿍이 고른 것");
            yield return null;
            Assert.IsTrue(IsShown(AllyItem), "짝꿍이 고른 것이 발치에 보인다");
            Assert.IsFalse(IsShown(PickRivalChip), "협동에는 상대의 칩이 없다");
            Assert.IsTrue(IsShown(LineupSeries));

            // 나가기 창의 한 줄: 같은 편에 사람이 있으면 남는 것은 "상대" 가 아니라 "남은 사람들" 이다 (S7c)
            yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Session.Frame > 30, "달리기");
            EventBus menuBus = Services.Get<EventBus>();
            menuBus.Publish(new PauseRequested());
            yield return null;
            Assert.IsTrue(IsShown(MenuTeamNote), "같은 편에 사람이 있는데 상대만 남는다고 말한다");
            Assert.IsFalse(IsShown(MenuNote));
            Assert.AreEqual(Line("online.menu.note.team"), Shown(MenuTeamNote));
            menuBus.Publish(new PauseRequested());
            yield return null;
            Assert.IsFalse(IsShown(OnlineMenuCard));

            yield return PlayPartyToResult(friend);
            int ours = online.PlayerWon ? 1 : 0;
            Assert.AreEqual(Line("online.series.after", ours, 1 - ours, 1), Shown(ResultSeries));
            Assert.AreEqual(Line("online.result.next"), Shown(RematchButton));
            yield return Tap(RematchButton);
            yield return Lobby(() => room.State.Vote(room.MySeat) == RoomVote.Again, "내 다음 판");
            yield return OpenMatchScene(() => Ask(() => friend.Room.AskVote(RoomVote.Again)));

            // 둘째 판: 달리는 도중에 짝꿍이 나간다. 중계가 알리고 (우리 편이라고), 결과의 한마디도 상대가 나간 것과 다르다.
            online = Match.Online;
            Assert.AreEqual(menu.GentleLevel, room.State.Match.Level, "시리즈의 다음 판도 같은 수준이다");
            var said = new List<string>();
            System.Action<CommentaryShown> listen = shown => said.Add(shown.Text);
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe(listen);
            try
            {
                yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Session.Frame > 90, "달리기");
                friend.Leave();
                yield return PlayUntil(() => online.IsAllyGone, "짝꿍이 나간 것을 안다");
                Assert.IsFalse(online.IsRivalGone);
                yield return PlayUntil(() => WasSaid(said, CommentaryKind.AllyGone) || online.Stage == MatchStage.Result, "나감의 알림");
                Assert.IsTrue(WasSaid(said, CommentaryKind.AllyGone), "같은 편이 나갔다는 중계의 알림이 없다. 나온 줄: " + string.Join(" / ", said));
                Assert.IsFalse(WasSaid(said, CommentaryKind.RivalGone), "상대가 나갔다고 알렸다");
            }
            finally
            {
                bus.Unsubscribe(listen);
            }

            yield return PlayUntil(() => online.Stage == MatchStage.Result, "결과");
            Assert.IsFalse(online.IsFolded, "짝꿍이 나가도 경기는 이어진다 (AI 가 이어 뛴다)");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");

            // 방장인 내가 끝까지 함께한 사람 없이 끝낸 시리즈의 판이다 (S7c): 승수에 세지 않고 화면도 그렇게 말한다
            Assert.AreEqual(Line("online.result.NotCounted"), Shown(ResultNoteLine));
            Assert.IsFalse(IsShown(ResultSeries), "세지 않은 판에 승수가 보인다");
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton), "방에 나만 남았다: 큰 단추는 방으로 간다");
            Assert.IsFalse(IsShown(QuitButton));

            // 방장은 따르는 사람이 아니라 고르는 사람이다 (S7d): 방은 내가 고를 때까지 결과 단계에 있고, 큰 단추가 방을 고르는 단계로 돌린다.
            yield return LobbyFor(1.0);
            Assert.AreEqual(RoomPhase.Result, room.State.Phase, "방장이 고르기도 전에 방이 고르는 단계로 돌아갔다");
            Assert.AreEqual(RoomVote.None, room.State.Vote(room.MySeat));
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton));
            yield return Tap(RematchButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면");
            Assert.AreEqual(RoomPhase.Lobby, room.State.Phase);
            Assert.AreEqual(Line("room.mode.Alone"), Shown(ModeTitle));
        }

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator HostFinishingASeriesGameWithNoOneLeft_Chooses_AndReplaysItWithTheFriendStillInTheRoom()
        {
            // 협동의 시리즈. 친구의 기기가 몇 초 멎어 친구의 판은 접혔고 (내 판은 그 자리를 AI 에 넘겼다) 친구는 방에 남아 있다.
            // 방장인 나는 함께 끝낸 사람 없이 끝냈다: 그 판은 세지 않는다. 방장은 따르는 사람이 아니라 고르는 사람이다 (S7d):
            // 예전에는 방장도 따른다고 내, 친구까지 따르면 고를 사람이 없어 방이 곧바로 고르는 단계로 돌아가고 시리즈가 사라졌다.
            RoomPeer friend = Rig.AddPeer();
            yield return Gather(friend);
            Room room = Desk.Room;
            yield return Tap(MoveButton);
            yield return Lobby(() => room.State.IsCoop && friend.Room.State.IsCoop, "같은 편");
            yield return AllReady(friend);
            yield return OpenMatchScene(() => Tap(MainButton));
            OnlineDirector online = Match.Online;
            Assert.AreEqual(RoomMatch.SeriesGames, room.State.Match.Games);
            int game = room.State.Match.Game;
            yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Session.Frame > 90, "달리기");
            friend.IsFrozen = true;
            double thaw = Rig.Now + new RollbackTuning().GraceSeconds + 1.5;
            yield return PlayUntil(() => Rig.Now >= thaw, "친구가 멎은 동안");
            friend.IsFrozen = false;
            yield return PlayUntil(() => friend.Match != null && friend.Match.IsFolded, "친구의 판이 접힘");
            Assert.AreEqual(2, room.State.PeopleCount, "전제: 친구는 방에 남아 있다");

            yield return PlayUntil(() => online.Stage == MatchStage.Result, "결과");
            Assert.IsFalse(online.IsFolded);
            Assert.IsFalse(online.EndedTogether, "전제: 끝까지 함께한 사람이 없다");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            Assert.AreEqual(RoomMatch.Voided, room.State.Match.Winner, "함께 끝낸 사람이 없는 판은 세지 않는다");
            Assert.AreEqual(Line("result.rematch"), Shown(RematchButton), "방에 친구가 있다: 같은 판을 다시 할 수 있다");
            Assert.IsTrue(IsShown(ToTitleButton));
            Assert.AreEqual(Line("online.result.toRoom"), Shown(ToTitleButton));
            Assert.IsTrue(IsShown(QuitButton));
            Assert.IsTrue(IsShown(HungNote), "세지 않는다는 한마디가 단추에 밀려 사라졌다");
            Assert.AreEqual(Line("online.result.NotCounted"), Shown(HungNote));
            Assert.IsFalse(IsShown(ResultSeries), "세지 않은 판에 승수가 보인다");

            // 친구는 따른다 (접힌 판에서 방 화면으로 먼저 갔다). 방장이 고를 때까지 방은 결과 단계다.
            Assert.AreEqual(RoomAnswer.Sent, friend.Room.AskVote(RoomVote.Follow));
            int friendSeat = friend.Room.MySeat;
            yield return Lobby(() => room.State.Vote(friendSeat) == RoomVote.Follow, "친구의 따른다는 뜻");
            yield return LobbyFor(1.0);
            Assert.AreEqual(RoomPhase.Result, room.State.Phase, "방장이 고르기도 전에 방이 고르는 단계로 돌아갔다 (시리즈가 사라진다)");
            Assert.AreEqual(RoomVote.None, room.State.Vote(room.MySeat), "방장은 따르지 않고 고른다");
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene);

            // 다시 하기: 같은 판 번호로 다시 한다. 승수는 그대로고 시리즈는 이어진다.
            yield return OpenMatchScene(() => Tap(RematchButton));
            Assert.AreEqual(1, room.State.Match.Number);
            Assert.AreEqual(game, room.State.Match.Game, "세지 않은 판은 같은 번호로 다시 한다");
            Assert.AreEqual(0, room.State.Match.Wins(0) + room.State.Match.Wins(1));
            Assert.AreEqual(RoomMatch.SeriesGames, room.State.Match.Games);
            yield return Lobby(() => friend.Plans.Count == 2, "친구도 다시 하는 판의 차림을 받는다");
        }

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator FriendLeavingAfterTheLastTurn_BeforeTheResultCard_StillFinishedTheGameTogether()
        {
            // 마지막 턴이 끝나고 (끝난 순간, 다시 보기) 결과 카드가 뜨기 전에 친구가 나갔다. 끝까지 함께한 판이다: 방장은 그 판을 센다 (S7d).
            // 예전에는 카드가 뜰 때 사람이 남아 있는지를 봐서, 그 몇 초에 나가면 끝까지 한 판이 세지 않은 판이 됐다.
            RoomPeer friend = Rig.AddPeer();
            yield return Gather(friend);
            Room room = Desk.Room;
            yield return Tap(MoveButton);
            yield return Lobby(() => room.State.IsCoop && friend.Room.State.IsCoop, "같은 편");
            yield return AllReady(friend);
            yield return OpenMatchScene(() => Tap(MainButton));
            OnlineDirector online = Match.Online;
            Assert.AreEqual(RoomMatch.SeriesGames, room.State.Match.Games);
            yield return PlayUntil(() => online.Half == 1 && online.Stage == MatchStage.MatchEnd, "마지막 턴의 끝");
            Assert.IsTrue(online.EndedTogether);
            friend.Leave();
            yield return PlayUntil(() => room.State.PeopleCount == 1, "친구가 방에서 나감");
            Assert.AreNotEqual(MatchStage.Result, online.Stage, "전제: 결과 카드는 아직 뜨지 않았다");
            Assert.IsFalse(online.HasCompany, "전제: 지금은 아무도 없다");

            yield return PlayUntil(() => online.Stage == MatchStage.Result, "결과");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            Assert.AreEqual(online.WinnerTeam, room.State.Match.Winner, "끝까지 함께한 판을 세지 않았다");
            Assert.AreEqual(1, room.State.Match.Wins(0) + room.State.Match.Wins(1));
            int ours = online.PlayerWon ? 1 : 0;
            Assert.IsTrue(IsShown(ResultSeries), "센 판의 승수가 보이지 않는다");
            Assert.AreEqual(Line("online.series.after", ours, 1 - ours, 1), Shown(ResultSeries));
            Assert.AreEqual(Line("online.result.FriendLeft"), Shown(ResultNoteLine));
            Assert.AreEqual(Line("online.result.toRoom"), Shown(RematchButton));
        }

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Guest_AmongThree_SwitchesTeams_PlaysTwoOnOne_AndGoesBackToTheRoomMidSeries()
        {
            // 방장과 셋째가 한편, 나는 맞은편에 앉는다 (0, 2, 1 의 차례)
            RoomPeer host = Rig.AddPeer();
            RoomPeer third = Rig.AddPeer();
            yield return JoinRoom(host);
            Room room = Desk.Room;
            third.Join(Rig.Service, host.Entry.Code);
            yield return Lobby(() => third.IsJoined && room.State.PeopleCount == 3, "셋째가 들어옴");
            yield return null;
            Assert.AreEqual(Line("room.mode.TwoOnOne"), Shown(ModeTitle));
            Assert.AreEqual(Line("room.mode.hint.TwoOnOne"), Shown(ModeHint));
            Assert.IsFalse(CanPress(ModeButton));
            Assert.IsFalse(CanPress(MoveButton), "맞은편이 꽉 찼다");

            // 셋째가 내 편으로 오면 맞은편에 자리가 난다: 단추로 편을 바꾼다
            int myTeam = RoomState.TeamOf(room.MySeat);
            Assert.AreEqual(RoomAnswer.Sent, third.Room.AskSeat((myTeam * RoomState.SeatsPerTeam) + 1 - (room.MySeat % RoomState.SeatsPerTeam)));
            yield return Lobby(() => RoomState.TeamOf(room.State.SeatOf(third.Room.LocalId)) == myTeam, "셋째가 내 편으로");
            yield return null;
            Assert.IsTrue(CanPress(MoveButton));
            yield return Tap(MoveButton);
            yield return Lobby(() => room.MySeat != RoomState.NoSeat && RoomState.TeamOf(room.MySeat) != myTeam, "편 바꾸기");
            yield return null;
            Assert.AreEqual(RoomState.TeamOf(host.Room.MySeat), RoomState.TeamOf(room.MySeat), "이제 방장과 한편이다");
            Assert.AreEqual(Line("room.mode.TwoOnOne"), Shown(ModeTitle));

            // 준비하면 편을 바꾸지 못한다 (준비를 풀어야 한다)
            yield return Tap(MainButton);
            yield return Lobby(() => room.State.IsReady(room.MySeat), "내 준비");
            yield return null;
            Assert.IsFalse(CanPress(MoveButton));
            Assert.AreEqual(RoomAnswer.Sent, third.Room.AskReady(true));
            yield return Lobby(() => host.Room.StartBlock == RoomStartBlock.None, "모두의 준비");
            yield return OpenMatchScene(() => StartMatch(host, false));

            OnlineDirector online = Match.Online;
            Assert.AreEqual(RoomMatch.SeriesGames, room.State.Match.Games, "2 대 1 도 3판 2선승이다");
            yield return PlayUntil(() => online.Stage == MatchStage.Lineup && online.IsPicking, "대진 카드");
            yield return null;
            bool rests = online.RestsOnRun;
            Assert.AreEqual(Line("online.series", 0, 0, 1), Shown(LineupSeries));
            Assert.AreEqual(!rests, IsShown(LineupUs + "/Run_Hero"));
            Assert.IsFalse(IsShown(LineupThem + "/Run_Nabi"), "혼자인 편에는 깃발이 없다: 늘 그 사람이 달린다");
            Assert.IsFalse(IsShown(LineupThem + "/Run_Mochi"));

            // 손님의 결과 카드: 방장의 결과가 닿기 전에도 승수가 맞다
            yield return PlayPartyToResult(host, third);
            int ours = online.PlayerWon ? 1 : 0;
            Assert.AreEqual(Line("online.series.after", ours, 1 - ours, 1), Shown(ResultSeries));
            Assert.AreEqual(Line("online.result.next"), Shown(RematchButton));
            Assert.IsFalse(IsShown(SeriesOverPlate));

            // 시리즈 도중에 방으로: 모두가 방으로 돌아오고 시리즈는 접힌다
            yield return Tap(ToTitleButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면");
            yield return Lobby(() => room.State.Phase == RoomPhase.Lobby && host.Room.State.Phase == RoomPhase.Lobby, "모두의 방");
            Assert.AreEqual(3, room.State.PeopleCount);
            Assert.AreEqual(Line("room.mode.TwoOnOne"), Shown(ModeTitle));
        }

        // 쉬는 턴의 화면: 응원 딱지, 다음에 언제 뛰는지의 한 줄, 감춘 조작, 달리는 동안에도 열린 이모트 줄. 보낸 응원은 달리는 짝꿍에게 닿는다.
        private IEnumerator WatchResting(OnlineDirector online, RoomPeer mate, bool runsFirst, bool isNextGameSure)
        {
            Assert.IsTrue(online.CanEmote, "쉬는 사람은 달리는 동안에도 응원을 보낸다");
            yield return WaitUntil(() => Find(RestBadge).GetComponent<CanvasGroup>().alpha > 0.9f, "응원 딱지");
            // 다음 판에 내가 달린다는 말은 다음 판이 꼭 있을 때만 한다 (3판 2선승의 첫 판)
            string note = runsFirst ? "ThenBlock" : (isNextGameSure ? "ThenRun" : "Last");
            yield return WaitUntil(() => Find(RestNote + "/" + note).GetComponent<CanvasGroup>().alpha > 0.9f, "다음에 언제 뛰는지의 한 줄 (" + note + ")");
            foreach (string other in new[] { "ThenBlock", "ThenRun", "Last" })
            {
                if (other != note) Assert.AreEqual(0f, Find(RestNote + "/" + other).GetComponent<CanvasGroup>().alpha, other);
            }

            Assert.AreEqual(0f, Find(HudCanvas + "/RunBadge").GetComponent<CanvasGroup>().alpha, "달리기 딱지는 내 것이 아니다");
            Assert.AreEqual(0f, Find(HudCanvas + "/ShoveArt").GetComponent<CanvasGroup>().alpha, "누를 수 없는 조작은 보이지 않는다");
            Assert.IsFalse(Find(ItemButton).GetComponent<CanvasGroup>().blocksRaycasts);

            var heard = new List<EmoteKind>();
            mate.Match.EmoteHeard += (place, emote) => heard.Add(emote);
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "이모트 줄");
            uint before = online.Session.Frame > 0 ? online.EndHash(0) : 0u;
            yield return Tap(EmoteRow + "/HappyButton");
            Assert.IsTrue(Find(MineBubble).GetComponent<EmoteBubble>().IsShown, "내 응원의 말풍선");
            yield return PlayUntil(() => heard.Count > 0 || online.Stage != MatchStage.Run, "짝꿍이 응원을 듣기");
            CollectionAssert.AreEqual(new[] { EmoteKind.Happy }, heard, "달리는 짝꿍이 들은 것");
            Assert.AreEqual(before, online.Session.Frame > 0 ? online.EndHash(0) : 0u, "응원은 판에 닿지 않는다");
        }

        // 달리는 턴: 쉬는 짝꿍의 응원이 구석의 작은 말풍선으로 온다. 내 이모트 줄은 닫혀 있다.
        private IEnumerator HearACheer(OnlineDirector online, RoomPeer mate)
        {
            Assert.IsFalse(online.CanEmote, "달리는 사람은 이모트를 보내지 않는다");
            Assert.IsTrue(mate.Match.IsResting);
            Assert.AreEqual(0f, Find(RestBadge).GetComponent<CanvasGroup>().alpha);
            var cheer = Find(CheerBubble).GetComponent<EmoteBubble>();
            Assert.IsFalse(cheer.IsShown);
            Assert.IsTrue(mate.Match.SendEmote(EmoteKind.Happy), "쉬는 짝꿍은 달리는 동안에도 보낸다");
            yield return PlayUntil(() => cheer.IsShown || online.Stage != MatchStage.Run, "짝꿍의 응원");
            Assert.IsTrue(cheer.IsShown, "응원의 말풍선이 뜨지 않았다");
            Assert.IsFalse(Find(TheirBubble).GetComponent<EmoteBubble>().IsShown, "큰 말풍선은 달리는 화면에 뜨지 않는다");
            Assert.IsFalse(Find(EmoteRow).GetComponent<CanvasGroup>().blocksRaycasts);

            // 구석의 말풍선은 멈춤 단추도 자막도 조작의 자리도 가리지 않는다
            yield return null;
            Rect bubble = RectOf(CheerBubble + "/Body");
            foreach (string other in new[] { PauseButton, HudCanvas + "/Commentary/Body", HudCanvas + "/ShoveArt", StickZone })
            {
                Assert.IsFalse(bubble.Overlaps(RectOf(other)), "응원의 말풍선이 가렸다: " + other);
            }
        }

        private static Rect RectOf(string path)
        {
            var corners = new Vector3[4];
            ((RectTransform)Find(path).transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
