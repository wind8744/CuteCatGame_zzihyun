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
using static CatGames.CatMakja.Tests.PlayMode.RoomScreens;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 사람 2–4명의 화면의 배치 (M2 S7b): 방 (셋·넷·협동), 사람 넷의 대진 카드, 쉬는 사람의 경기 화면, 교대, 판의 결과와 시리즈의 결과, 같은 편이 나간 알림을
    /// 기기 여섯과 두 언어에서 본다 (LayoutTests 와 같은 잣대). 그림을 남기는 실행이면 그림도 남긴다.
    /// </summary>
    [TestFixture(SystemLanguage.Korean)]
    [TestFixture(SystemLanguage.English)]
    public sealed class RoomPartyLayoutTests : RoomScreenTestBase
    {
        // 화면의 시계로 서서히 바뀌는 것 (이모트 줄, 자막) 이 자리 잡는 시간. 경기의 걸음은 한 프레임에 여럿이 지나간다.
        private const float ScreenSettle = 0.6f;

        private readonly SystemLanguage _language;

        public RoomPartyLayoutTests(SystemLanguage language)
        {
            _language = language;
        }

        protected override SystemLanguage Language => _language;

        protected override bool TakesPictures => true;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator PartyRoom_OnEveryDevice_EveryShapeFits()
        {
            // 둘: 내가 친구의 편으로 가면 함께 AI 에 맞서는 모양이다. 방장이 AI 의 수준을 고른다.
            RoomPeer first = Rig.AddPeer();
            yield return Gather(first);
            Room room = Desk.Room;
            yield return Tap(MoveButton);
            yield return Lobby(() => room.State.IsCoop, "같은 편");
            yield return ShowsSoon(StatusLine, "room.block.NotReady");
            yield return Fits("party_room_coop", RoomCanvas, TitleCanvas);
            yield return Tap(ModeButton);
            yield return Lobby(() => room.State.IsGentle, "순한 맛");
            yield return null;
            yield return Fits("party_room_coop_gentle", RoomCanvas, TitleCanvas);
            yield return Tap(MoveButton);
            yield return Lobby(() => !room.State.IsCoop, "맞은편으로");

            // 셋, 넷, 모두 준비한 넷
            RoomPeer second = Rig.AddPeer();
            second.Join(Rig.Service, Desk.Code);
            yield return Lobby(() => second.IsJoined && room.State.PeopleCount == 3, "셋째가 들어옴");
            yield return ShowsSoon(StatusLine, "room.block.NotReady");
            Assert.AreEqual(Line("room.mode.TwoOnOne"), Shown(ModeTitle));
            yield return Fits("party_room_three", RoomCanvas, TitleCanvas);
            RoomPeer third = Rig.AddPeer();
            third.Join(Rig.Service, Desk.Code);
            yield return Lobby(() => third.IsJoined && room.State.PeopleCount == 4, "넷째가 들어옴");
            yield return ShowsSoon(StatusLine, "room.block.NotReady");
            Assert.AreEqual(Line("room.mode.TwoOnTwo"), Shown(ModeTitle));
            yield return Fits("party_room_four", RoomCanvas, TitleCanvas);
            yield return AllReady(first, second, third);
            yield return ShowsSoon(StatusLine, "room.block.None");
            yield return Fits("party_room_four_ready", RoomCanvas, TitleCanvas);
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator PartyMatch_OnEveryDevice_EveryNewScreenFits()
        {
            // 같은 털이 넷이다 (모두가 처음 털 그대로): 이름표가 번호로 갈린다.
            // 내 자리는 내 편의 둘째다 (편을 두 번 바꿔 자리 1 에 앉는다): 이 방의 씨앗에서는 그 자리가 "우리가 나중에 달리는 판에 쉰다".
            // 교대 카드가 짝꿍이 달린다고 알리는 것은 그때뿐이다 (달릴 차례와 먼저 달리는 편이 판마다 함께 뒤집혀 한 시리즈 안에서는 바뀌지 않는다).
            RoomPeer[] friends = { Rig.AddPeer(), Rig.AddPeer(), Rig.AddPeer() };
            yield return CreateRoom();
            Room room = Desk.Room;
            yield return Admit(friends[0], 2);
            yield return Tap(MoveButton);
            yield return Lobby(() => room.MySeat == 3, "맞은편의 자리");
            yield return Admit(friends[1], 3);
            yield return Tap(MoveButton);
            yield return Lobby(() => room.MySeat == 1, "내 편의 둘째 자리");
            yield return Admit(friends[2], 4);
            Assert.AreEqual(0, friends[1].Room.MySeat, "전제: 짝꿍이 내 편의 첫 자리다");
            yield return AllReady(friends);
            RoomPeer mate = friends[1];
            mate.Pick = ItemKind.Box;
            friends[2].Pick = ItemKind.Spring;
            yield return OpenMatchScene(() => Tap(MainButton));

            bool hasRested = false;
            bool hasRun = false;
            bool hasSwapRest = false;
            for (int game = 0; ; game++)
            {
                Assert.Less(game, RoomMatch.SeriesGames, "시리즈가 세 판을 넘었다");
                OnlineDirector online = Match.Online;
                bool rests = online.RestsOnRun;
                bool runsFirst = online.Plan.FirstTeam == online.MyTeam;
                string tag = "party_g" + (game + 1) + "_";

                // 대진 카드: 사람 넷, 깃발, 몇째 판과 승수, 짝꿍이 고른 것
                yield return PlayUntil(() => online.Stage == MatchStage.Lineup && online.IsPicking && online.AllyItem == ItemKind.Box, "짝꿍이 고른 것");
                yield return null;
                yield return Fits(tag + "lineup", CardsCanvas, HudCanvas);

                for (int half = 0; half < OnlinePlan.TeamCount; half++)
                {
                    bool weRun = (half == 0) == runsFirst;
                    if (half == 1)
                    {
                        // 교대 카드: 우리가 달릴 차례인데 이 판에 달리는 사람이 짝꿍이면 그렇게 알린다
                        yield return PlayUntil(() => online.Stage == MatchStage.Swap && online.StageTime > 1.2f, "교대 카드");
                        yield return null;
                        Assert.AreEqual(weRun && rests, IsShown(SwapRest));
                        if (weRun && rests && !hasSwapRest)
                        {
                            hasSwapRest = true;
                            yield return Fits(tag + "swap_rest", CardsCanvas, HudCanvas);
                        }
                    }

                    if (!weRun) continue;
                    if (rests && !hasRested)
                    {
                        hasRested = true;
                        yield return PlayUntil(() => online.Stage == MatchStage.Sweep && online.Half == half && online.StageTime > 0.7f, "훑기의 알림");
                        yield return null;
                        Assert.IsTrue(online.IsResting);
                        yield return Fits(tag + "rest_banner", HudCanvas, OnlineCanvas);
                        yield return PlayUntil(() => online.Stage == MatchStage.Run && online.StageTime > 1.5f, "쉬는 턴의 달리기");
                        yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "이모트 줄");
                        yield return CaptureClock.Wait(ScreenSettle);
                        yield return Fits(tag + "rest_run", HudCanvas, OnlineCanvas);
                        yield return Tap(EmoteRow + "/HappyButton");
                        Assert.IsTrue(Find(MineBubble).GetComponent<EmoteBubble>().IsShown);
                        yield return Fits(tag + "rest_cheering", OnlineCanvas, HudCanvas);
                    }
                    else if (!rests && !hasRun)
                    {
                        hasRun = true;
                        yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Half == half && online.StageTime > 1.5f, "달리기");
                        yield return CaptureClock.Wait(ScreenSettle);
                        var cheer = Find(CheerBubble).GetComponent<EmoteBubble>();
                        Assert.IsTrue(mate.Match.SendEmote(EmoteKind.Happy));
                        yield return PlayUntil(() => cheer.IsShown || online.Stage != MatchStage.Run, "짝꿍의 응원");
                        Assert.IsTrue(cheer.IsShown);
                        yield return null;
                        yield return Fits(tag + "cheer", OnlineCanvas, HudCanvas);
                    }
                }

                yield return PlayPartyToResult(friends);
                yield return Lobby(() => room.State.Phase == RoomPhase.Result, "방의 결과 단계");

                // 이 시리즈에 동률이 나면 (같은 손 넷이라 자주 난다) 먼저 달린 편이 이긴다. 동률의 글은 아래 MateGone 시험이 늘 본다
                if (MatchRules.IsTie(Match.State.FirstRecord, Match.State.SecondRecord))
                {
                    Assert.AreEqual(Line("online.result.tie"), Shown(ResultDifference));
                    Assert.AreEqual(runsFirst, online.PlayerWon, "동률이면 먼저 달린 편이 이긴다");
                }

                bool isOver = room.State.Match.IsSeriesOver;
                Assert.AreEqual(isOver, IsShown(SeriesOverPlate));
                if (isOver)
                {
                    yield return Fits("party_result_series", ResultCanvas, HudCanvas);
                    break;
                }

                if (game == 0) yield return Fits("party_result_game", ResultCanvas, HudCanvas);
                friends[0].Room.AskVote(RoomVote.Again);
                yield return ShowsSoon(RematchButton, "online.result.next.friend");
                if (game == 0) yield return Fits("party_result_game_friend", ResultCanvas, HudCanvas);
                yield return Tap(RematchButton);
                yield return Lobby(() => room.State.Vote(room.MySeat) == RoomVote.Again, "내 다음 판");
                yield return OpenMatchScene(() => Ask(() =>
                {
                    friends[1].Room.AskVote(RoomVote.Again);
                    friends[2].Room.AskVote(RoomVote.Again);
                }));
            }

            Assert.IsTrue(hasRested, "쉬는 턴의 화면을 보지 못했다");
            Assert.IsTrue(hasRun, "응원을 받는 화면을 보지 못했다");
            Assert.IsTrue(hasSwapRest, "짝꿍이 달린다는 교대 카드를 보지 못했다 (방의 씨앗이 바뀌었으면 이 시험의 자리를 바꾼다)");
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator PartnerGone_OnEveryDevice_TheNoticeAndTheResultFit()
        {
            // 협동: 짝꿍이 달리는 도중에 나간다. 중계의 알림과 결과 카드의 한마디.
            RoomPeer friend = Rig.AddPeer();
            yield return Gather(friend);
            Room room = Desk.Room;
            yield return Tap(MoveButton);
            yield return Lobby(() => room.State.IsCoop && friend.Room.State.IsCoop, "같은 편");
            yield return AllReady(friend);
            yield return OpenMatchScene(() => Tap(MainButton));
            OnlineDirector online = Match.Online;
            yield return PlayUntil(() => online.Stage == MatchStage.Lineup && online.IsPicking && online.StageTime > 0.8f, "대진 카드");
            yield return null;
            yield return Fits("party_coop_lineup", CardsCanvas, HudCanvas);

            var said = new List<string>();
            System.Action<CommentaryShown> listen = shown => said.Add(shown.Text);
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe(listen);
            try
            {
                yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Session.Frame > 90, "달리기");

                // 나가기 창: 같은 편에 사람이 있으면 남는 것은 상대만이 아니다 (S7c)
                bus.Publish(new PauseRequested());
                yield return null;
                Assert.IsTrue(IsShown(MenuTeamNote));
                yield return Fits("party_menu_team", PauseCanvas, HudCanvas);
                bus.Publish(new PauseRequested());
                yield return null;
                Assert.IsFalse(IsShown(OnlineMenuCard));
                friend.Leave();
                yield return PlayUntil(() => WasSaid(said, CommentaryKind.AllyGone) || online.Stage == MatchStage.Result, "나감의 알림");
                Assert.IsTrue(WasSaid(said, CommentaryKind.AllyGone), "같은 편이 나갔다는 알림이 없다. 나온 줄: " + string.Join(" / ", said));
            }
            finally
            {
                bus.Unsubscribe(listen);
            }

            for (int i = 0; i < 20; i++) StepMatch();
            yield return CaptureClock.Wait(ScreenSettle);
            yield return Fits("party_ally_gone", HudCanvas, OnlineCanvas);
            yield return PlayUntil(() => online.Stage == MatchStage.Result, "결과");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");

            // 방장인 내가 함께 끝낸 사람 없이 끝낸 시리즈의 판: 세지 않는다고 말한다 (S7c)
            Assert.AreEqual(Line("online.result.NotCounted"), Shown(ResultNoteLine));
            yield return Fits("party_result_not_counted", ResultCanvas, HudCanvas);
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator UncountedGame_WithTheFriendStillInTheRoom_OnEveryDevice_OffersToPlayItAgain()
        {
            // 방장인 내가 함께 끝낸 사람 없이 끝낸 시리즈의 판인데 친구는 방에 남아 있다 (친구의 판만 접혔다. S7d):
            // 큰 단추가 "다시 하기", 작은 단추 둘이 방으로와 나가기, 세지 않는다는 한마디는 카드의 아래에 매달린다.
            RoomPeer friend = Rig.AddPeer();
            yield return Gather(friend);
            Room room = Desk.Room;
            yield return Tap(MoveButton);
            yield return Lobby(() => room.State.IsCoop && friend.Room.State.IsCoop, "같은 편");
            yield return AllReady(friend);
            yield return OpenMatchScene(() => Tap(MainButton));
            OnlineDirector online = Match.Online;
            yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Session.Frame > 90, "달리기");
            friend.IsFrozen = true;
            double thaw = Rig.Now + new RollbackTuning().GraceSeconds + 1.5;
            yield return PlayUntil(() => Rig.Now >= thaw, "친구가 멎은 동안");
            friend.IsFrozen = false;
            yield return PlayUntil(() => friend.Match != null && friend.Match.IsFolded, "친구의 판이 접힘");
            yield return PlayUntil(() => online.Stage == MatchStage.Result, "결과");
            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            Assert.AreEqual(Line("result.rematch"), Shown(RematchButton));
            Assert.IsTrue(IsShown(QuitButton));
            Assert.AreEqual(Line("online.result.NotCounted"), Shown(HungNote));
            yield return Fits("party_result_retry", ResultCanvas, HudCanvas);

            // 친구가 접힘 창에서 먼저 "다시 하기" 를 눌렀다
            Assert.AreEqual(RoomAnswer.Sent, friend.Room.AskVote(RoomVote.Again));
            yield return ShowsSoon(RematchButton, "online.result.retry.friend");
            yield return Fits("party_result_retry_friend", ResultCanvas, HudCanvas);

            // 작은 "방으로" 는 방을 고르는 단계로 돌린다 (방장은 따르지 않고 고른다): 친구도 방에 그대로 있다
            Assert.AreEqual(Line("online.result.toRoom"), Shown(ToTitleButton));
            yield return Tap(ToTitleButton);
            yield return Lobby(() => Services.Get<ISceneFlow>().CurrentScene == SceneNames.Title && IsShown(RoomCard), "방 화면");
            Assert.AreEqual(RoomPhase.Lobby, room.State.Phase);
            Assert.AreEqual(2, room.State.PeopleCount);
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator MateGone_WithTheRivalStillHere_OnEveryDevice_TheNoteHangsUnderTheButtons()
        {
            // 셋 (2 대 1): 내 짝꿍이 달리는 도중에 나가고 상대는 끝까지 한다. 다음 판을 고를 수 있어 작은 단추 둘이 한마디의 자리에 선다:
            // 한마디는 카드의 아래 가장자리에 매달린다 (S7c: 예전에는 단추에 밀려 사라졌다). 가장 작은 화면에서도 넘치지 않는다.
            RoomPeer rival = Rig.AddPeer();
            RoomPeer mate = Rig.AddPeer();
            yield return Gather(rival, mate);
            Room room = Desk.Room;
            Assert.AreEqual(RoomState.TeamOf(room.MySeat), RoomState.TeamOf(mate.Room.MySeat), "전제: 셋째가 내 편이다");
            yield return AllReady(rival, mate);
            yield return OpenMatchScene(() => Tap(MainButton));
            OnlineDirector online = Match.Online;
            MatchEnded ended = default;
            bool hasEnded = false;
            System.Action<MatchEnded> keep = result =>
            {
                ended = result;
                hasEnded = true;
            };
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe(keep);
            try
            {
                yield return PlayUntil(() => online.Stage == MatchStage.Run && online.Session.Frame > 90, "달리기");
                mate.Leave();
                yield return PlayUntil(() => online.IsAllyGone, "짝꿍이 나간 것을 안다");
                yield return PlayUntil(() => online.Stage == MatchStage.Result && rival.Match != null && rival.Match.Stage == MatchStage.Result, "두 기기의 결과");
            }
            finally
            {
                bus.Unsubscribe(keep);
            }

            yield return Lobby(() => IsShown(ResultButtons) && Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            Assert.IsTrue(IsShown(QuitButton), "전제: 상대가 남아 있어 다음을 고를 수 있다");
            Assert.IsFalse(IsShown(ResultNoteLine), "한마디가 작은 단추와 겹친다");
            Assert.IsTrue(IsShown(HungNote), "누가 나가 AI 가 이어 뛴 판인지가 보이지 않는다");
            Assert.AreEqual(Line("online.result.AllyGone"), Shown(HungNote));
            yield return Fits("party_result_hung_note", ResultCanvas, HudCanvas);

            // 온라인의 동률: 판정의 글이 "도전자" 를 말하지 않는다 (S7c. 온라인에는 도전자가 없고 먼저 달린 편이 이긴다).
            // 같은 결과를 동률로 다시 그려 본다 (진짜 동률은 손과 박자에 달려 늘 나지는 않는다). 결과 카드만 듣는 알림이라 방과 경기는 그대로다.
            Assert.IsTrue(hasEnded, "전제: 결과의 알림을 붙잡았다");
            bus.Publish(new MatchEnded(ended.PlayerWon, true, ended.Ours, ended.Theirs, ended.OurTrack, ended.TheirTrack));
            yield return ShowsSoon(ResultDifference, "online.result.tie");
            yield return Lobby(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "동률의 결과 단추");
            yield return Fits("party_result_tie", ResultCanvas, HudCanvas);
        }
    }
}
