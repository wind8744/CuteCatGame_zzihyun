using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using CatGames.Net.TestSupport;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기의 대진 카드에서 소품을 고른다 (M2 S4d): 두 사람이 각자 고르고, 모두 "다 골랐다" 를 누르면 넘어가고, 시간이 다 되면 골라 둔 것으로 간다.
    /// 방장이 정한 차림 하나로 두 기기가 같은 세계를 차리고, 상대의 것은 닫힌 뒤에 드러난다. 고르다 나가거나 끊기거나 말이 사라져도 멈추지 않는다.
    /// </summary>
    public sealed class OnlinePickTests : OnlineTestBase
    {
        private const string Lineup = CardsCanvas + "/Lineup/Card";
        private const string PickRoot = Lineup + "/OnlinePick";
        private const string ReadyButton = PickRoot + "/ReadyButton";
        private const string MineChip = PickRoot + "/Mine";
        private const string RivalChip = PickRoot + "/Rival";
        private const string Choosing = "/Choosing";
        private const string Locked = "/Locked";
        private const string TimerTrack = PickRoot + "/TimerTrack";
        private const string Timer = TimerTrack + "/Timer";
        private const string Tray = Lineup + "/ItemTray";
        private const string Revealed = Lineup + "/Them/PickedItem";
        private const string OnlineCanvas = "UI_Online";
        private const string EmoteRow = OnlineCanvas + "/Emotes";
        private const string Waiting = OnlineCanvas + "/Waiting";
        private const float MinTouch = 150f;
        private const int Second = 60;

        private static float PickSeconds => Feel.ItemLineupSeconds;

        [UnityTest]
        public IEnumerator Picks_BothChooseAndLock_TheCardMovesOnEarly_AndBothDevicesSetTheSameTable(
            [Values(0, 60, 120, 200)] int roundTripMs, [Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions
            {
                RoundTripMs = roundTripMs, IsHost = isHost, RunsFirst = isHost,
                MyPick = ItemKind.Box, RemotePick = ItemKind.Vacuum, LockAt = 1.2f, RemoteLockAt = 1.7f,
            });
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;
            Assert.IsTrue(mine.IsPicking && theirs.IsPicking, "대진 카드에서 고르기가 열리지 않았다");

            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && theirs.Stage == MatchStage.Run, "전반의 달리기");

            Assert.Less(Bed.Now, PickSeconds * 0.6, "모두 잠갔는데 시간을 다 기다렸다");
            AssertTable(mine, theirs, ItemKind.Box, ItemKind.Vacuum);
            Assert.AreEqual(0, Bed.Link.Stats.Broken + Bed.Link.Stats.PicksDropped + Bed.RemoteLink.Stats.Broken + Bed.RemoteLink.Stats.PicksDropped, "멀쩡한 말이 버려졌다");

            // 후반의 차림도 같은 소품이다 (자리만 바뀐다)
            yield return PlayOnlineUntil(() => mine.Half == 1 && theirs.Half == 1 && mine.Stage == MatchStage.Run && theirs.Stage == MatchStage.Run, "후반의 달리기");
            AssertTable(mine, theirs, ItemKind.Box, ItemKind.Vacuum);
            yield return PlayOnlineToResult();
            for (int half = 0; half < OnlinePlan.TeamCount; half++) Assert.AreEqual(theirs.EndHash(half), mine.EndHash(half), "반 " + half + " 의 확정 세계");
        }

        [UnityTest]
        public IEnumerator PickCard_ShowsWhoIsReady_HidesTheRivalsPickUntilBothAreDone_AndLocksMine([Values] bool isHost)
        {
            // 저장에는 실 뭉치만 열려 있다: 온라인은 그와 무관하게 다섯이 모두 열린다 (결정 D6)
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, LockAt = -1f, RemoteLockAt = -1f, RemotePick = ItemKind.Cucumber });
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;
            Step(20);
            yield return null;

            Assert.IsTrue(IsShown(ReadyButton), "다 골랐다는 단추가 없다");
            Assert.IsTrue(IsShown(MineChip + Choosing) && !IsShown(MineChip + Locked), "내 표시가 고르는 중이 아니다");
            Assert.IsTrue(IsShown(RivalChip + Choosing) && !IsShown(RivalChip + Locked), "상대의 표시가 고르는 중이 아니다");
            Assert.IsTrue(IsShown(Timer), "남은 시간이 없다");
            Assert.IsFalse(IsShown(Revealed), "상대의 소품이 고르는 동안 보인다");
            Assert.AreEqual(ItemKind.None, mine.RivalItem, "상대의 소품을 고르는 동안 읽을 수 있다");
            Assert.AreEqual(ItemKind.Cucumber, theirs.PlayerItem, "전제: 상대는 이미 다른 것을 골랐다");
            foreach (ItemKind kind in Enum.GetValues(typeof(ItemKind)))
            {
                if (kind != ItemKind.None) Assert.IsFalse(IsShown(PickButtonPrefix + kind + "/Lock"), kind + " 에 자물쇠가 걸려 있다");
            }

            // 고른다: 잠그기 전에는 바꿀 수 있다
            yield return Tap(PickButtonPrefix + ItemKind.Vacuum);
            Assert.AreEqual(ItemKind.Vacuum, mine.PlayerItem);
            yield return Tap(PickButtonPrefix + ItemKind.Spring);
            Assert.AreEqual(ItemKind.Spring, mine.PlayerItem);
            Assert.IsFalse(mine.IsPickLocked);
            Step(30);
            Assert.AreEqual(ItemKind.None, theirs.RivalItem, "고르는 중인 내 것이 상대의 화면에 드러났다");
            Assert.IsFalse(theirs.IsRivalPickLocked);

            // 다 골랐다: 단추가 사라지고, 내 표시가 바뀌고, 줄이 더는 눌리지 않는다
            yield return Tap(ReadyButton);
            Assert.IsTrue(mine.IsPickLocked, "단추를 눌렀는데 잠기지 않았다");
            Assert.IsFalse(IsShown(ReadyButton), "잠근 뒤에도 단추가 있다");
            Assert.IsTrue(IsShown(MineChip + Locked) && !IsShown(MineChip + Choosing), "내 표시가 다 고름이 아니다");
            Assert.IsTrue(IsShown(RivalChip + Choosing), "상대는 아직 고르는 중이다");
            var tray = Find(Tray).GetComponent<CanvasGroup>();
            Assert.IsFalse(tray.interactable, "잠근 뒤에도 소품 줄이 눌린다");
            Assert.Less(tray.alpha, 1f, "잠근 줄이 옅어지지 않았다");
            Services.Get<EventBus>().Publish(new ItemPicked(ItemKind.Yarn));
            Assert.AreEqual(ItemKind.Spring, mine.PlayerItem, "잠근 뒤에 소품이 바뀌었다");
            Assert.IsTrue(mine.IsPicking, "상대가 고르는 동안은 기다린다");
            Step(30);
            Assert.IsTrue(theirs.IsRivalPickLocked, "내가 잠근 것을 상대가 모른다");
            Assert.AreEqual(ItemKind.None, theirs.RivalItem, "상대가 아직 고르는 중인데 내 것이 드러났다");
            Assert.AreEqual(MatchStage.Lineup, mine.Stage);
            Assert.IsFalse(mine.IsWaiting, "고르는 동안은 기다림의 표시가 아니다 (카드가 말한다)");

            // 상대도 잠근다: 닫히고, 서로의 것이 드러난다
            Assert.IsTrue(theirs.LockPick());
            Step(20);
            yield return null;
            Assert.IsFalse(mine.IsPicking || theirs.IsPicking, "모두 잠갔는데 닫히지 않았다");
            Assert.AreEqual(ItemKind.Cucumber, mine.RivalItem, "상대의 소품이 드러나지 않았다");
            Assert.AreEqual(ItemKind.Spring, theirs.RivalItem);
            Assert.IsTrue(IsShown(RivalChip + Locked) && !IsShown(RivalChip + Choosing), "상대의 표시가 다 고름이 아니다");
            Assert.IsTrue(IsShown(Revealed), "상대의 소품이 카드에 뜨지 않았다");
            Assert.AreEqual("SPR_Icon_" + ItemKind.Cucumber, Find(Revealed + "/Icon").GetComponent<Image>().sprite.name);
            Assert.IsFalse(IsShown(Timer), "닫힌 뒤에도 시간이 흐른다");
            Assert.AreEqual(MatchStage.Lineup, mine.Stage, "드러난 것을 볼 틈 없이 넘어갔다");

            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && theirs.Stage == MatchStage.Run, "전반의 달리기");
            AssertTable(mine, theirs, ItemKind.Spring, ItemKind.Cucumber);
        }

        [UnityTest]
        public IEnumerator Picks_NobodyLocks_TimeRunsOut_AndTheMatchGoesWithWhatWasPicked([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 120, IsHost = isHost, LockAt = -1f, RemoteLockAt = -1f, MyPick = ItemKind.Spring, RemotePick = ItemKind.Box });
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;

            // 시간이 얼마 안 남으면 남은 시간의 띠가 빨개진다
            Step((int)(PickSeconds * 0.9f * Second));
            yield return null;
            Assert.IsTrue(mine.IsPicking && !mine.IsPickLocked, "전제: 아직 고르는 중이다");
            var timer = Find(Timer).GetComponent<Image>();
            Assert.That(timer.fillAmount, Is.InRange(0.05f, 0.15f), "남은 시간의 띠");
            Assert.AreEqual((Color)new Color32(214, 64, 58, 255), timer.color, "얼마 안 남았는데 띠의 색이 그대로다");
            Assert.IsTrue(IsShown(ReadyButton));

            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && theirs.Stage == MatchStage.Run, "전반의 달리기");

            Assert.Greater(Bed.Now, PickSeconds, "시간이 다 되기 전에 넘어갔다");
            Assert.Less(Bed.Now, PickSeconds + 6.0, "시간이 다 된 뒤에도 한참 서 있었다");
            Assert.IsTrue(mine.IsPickLocked && theirs.IsPickLocked, "시간이 다 되면 골라 둔 것으로 잠근다");
            AssertTable(mine, theirs, ItemKind.Spring, ItemKind.Box);
        }

        [UnityTest]
        public IEnumerator Picks_OnlyILock_TheRivalRunsOutOfTime_AndIAmNotLeftGuessing([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, LockAt = 0.5f, RemoteLockAt = -1f, MyPick = ItemKind.Vacuum });
            OnlineDirector mine = Online;
            Step(3 * Second);
            yield return null;

            Assert.IsTrue(mine.IsPicking && mine.IsPickLocked && !mine.IsRivalPickLocked, "전제: 나만 잠갔다");
            Assert.IsTrue(IsShown(RivalChip + Choosing), "상대가 고르는 중이라는 표시가 없다");
            Assert.IsTrue(IsShown(Timer), "기다리는 동안 남은 시간이 보이지 않는다");
            Assert.Greater(mine.CardLeft, 0.5f);

            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && Bed.Remote.Stage == MatchStage.Run, "전반의 달리기");
            Assert.Greater(Bed.Now, PickSeconds);
            AssertTable(mine, Bed.Remote, ItemKind.Vacuum, ItemKind.Yarn);
        }

        [UnityTest]
        public IEnumerator Picks_OverABadLink_LateLostAndDoubledWords_StillEndAtOneTable([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 120, IsHost = isHost, LockAt = -1f, RemoteLockAt = -1f });
            Bed.Net.SetProfile(OnlineBed.GuestId, new FakeLinkProfile { Delay = 0.06, Jitter = 0.12, Loss = 0.35, Duplicate = 0.5, Reorder = 0.5, ReorderDelay = 0.3, Resend = 0.1 });
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;

            // 두 사람이 여러 번 마음을 바꾼 끝에 잠근다: 옛 말이 새 말 뒤에 닿고, 여럿은 사라진다
            var order = new[] { ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum, ItemKind.Yarn, ItemKind.Cucumber };
            for (int i = 0; i < order.Length; i++)
            {
                Assert.IsTrue(mine.PickItem(order[i]));
                Assert.IsTrue(theirs.PickItem(order[order.Length - 1 - i]));
                Step(9);
            }

            Assert.IsTrue(mine.LockPick() && theirs.LockPick());
            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && theirs.Stage == MatchStage.Run, "전반의 달리기");

            Assert.Less(Bed.Now, PickSeconds, "잠근 말이 되풀이로 닿지 않아 시간을 다 기다렸다");
            AssertTable(mine, theirs, ItemKind.Cucumber, ItemKind.Box);
            Assert.Greater(Bed.Net.Duplicated + Bed.Net.Lost, 10, "전제: 길이 나빴다");
            Assert.AreEqual(0, Bed.Link.Stats.Broken + Bed.RemoteLink.Stats.Broken, "겹치거나 늦은 말이 망가진 것으로 세였다");
            yield return PlayOnlineToResult();
            for (int half = 0; half < OnlinePlan.TeamCount; half++) Assert.AreEqual(theirs.EndHash(half), mine.EndHash(half), "반 " + half + " 의 확정 세계");
        }

        [UnityTest]
        public IEnumerator Picks_TheGuestsLastWordNeverArrives_TheHostsTableIsTheTruth_OnBothDevices()
        {
            // 손님인 내가 마지막에 바꾼 말이 방장에게 닿지 않는다. 방장은 마지막으로 들은 것으로 차리고, 나는 차림을 받아 그것을 따른다.
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = false, LockAt = -1f, RemoteLockAt = 0.5f });
            OnlineDirector mine = Online;
            OnlineDirector theirs = Bed.Remote;
            Assert.IsTrue(mine.PickItem(ItemKind.Box));
            while (mine.StageTime < PickSeconds - 0.5f) StepOnline(default);
            Assert.AreEqual(ItemKind.Box, Bed.RemoteLink.Picks.Pick(OnlineBed.GuestId), "전제: 방장이 상자를 들었다");
            Assert.IsTrue(mine.IsPicking && theirs.IsPicking, "전제: 아직 고르는 중이다");

            // 기한 직전에 길이 잠깐 (유예 3 초보다 짧게) 막힌 동안 바꾸고 잠근다. 방장이 기한에 닫은 뒤에야 길이 풀린다.
            Bed.Net.BlockBoth(OnlineBed.GuestId, Bed.Now + 0.5 + Feel.PickGraceSeconds + 0.4);
            Assert.IsTrue(mine.PickItem(ItemKind.Vacuum));
            Assert.IsTrue(mine.LockPick());
            Assert.AreEqual(ItemKind.Vacuum, mine.PlayerItem, "전제: 내 화면은 청소기다");
            int changes = 0;
            mine.PicksChanged += () => changes++;

            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run && theirs.Stage == MatchStage.Run, "전반의 달리기");

            AssertTable(mine, theirs, ItemKind.Box, ItemKind.Yarn);
            Assert.AreEqual(ItemKind.Box, mine.PlayerItem, "판은 상자인데 내 화면은 다른 소품이다");
            Assert.Greater(changes, 0, "내 소품이 바뀐 것을 화면에 알리지 않았다");
            yield return PlayOnlineToResult();
            for (int half = 0; half < OnlinePlan.TeamCount; half++) Assert.AreEqual(theirs.EndHash(half), mine.EndHash(half), "반 " + half + " 의 확정 세계");
        }

        [UnityTest]
        public IEnumerator Picks_TheRivalLeavesWhilePicking_TheHostGoesOnWithABrain_AndTheGuestFoldsAtOnce([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, LockAt = -1f, RemoteLockAt = -1f, RemotePick = ItemKind.Spring });
            OnlineDirector mine = Online;
            Step(Second);
            Assert.IsTrue(mine.IsPicking, "전제: 고르는 중이다");

            Bed.RemoteLeaves();
            Step(Second / 2);

            if (!isHost)
            {
                // 방장이 나갔다: 열어 줄 사람이 없다. 30 초의 기한을 기다리지 않는다.
                Assert.IsTrue(mine.IsFolded, "방장이 고르다 나갔는데 경기가 서 있다");
                Assert.AreEqual(SessionOutcome.HostLost, mine.FoldReason);
                Assert.IsFalse(mine.IsPicking, "접힌 뒤에도 고르는 중이다");
                yield break;
            }

            Assert.IsFalse(mine.IsFolded);
            Assert.IsTrue(mine.IsRivalPickLocked, "나간 상대를 기다린다");
            Assert.IsTrue(mine.IsPicking, "나는 아직 고를 수 있다");
            Assert.IsFalse(mine.CanEmote, "받을 사람이 없는데 이모트 줄이 살아 있다");
            Assert.IsTrue(mine.PickItem(ItemKind.Box) && mine.LockPick());
            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run, "전반의 달리기");

            Assert.Less(Bed.Now, PickSeconds * 0.75, "나간 상대의 시간을 다 기다렸다");
            Assert.IsTrue(mine.IsRivalGone, "상대의 자리가 두뇌로 넘어간 것을 알리지 않았다");
            Assert.AreEqual(-1, mine.Session.Setup.SeatOf(Bed.RemoteId), "나간 기기의 자리가 차림에 있다 (그 기기를 기다린다)");
            Assert.AreEqual(ItemKind.Box, mine.Session.Setup.Item(SeatOf(mine, true)));
            Assert.AreEqual(ItemKind.Spring, mine.Session.Setup.Item(SeatOf(mine, false)), "나간 사람이 골라 둔 소품을 두뇌가 든다");
            yield return PlayOnlineToResult();
            Assert.IsTrue(mine.HasFirstRecord && mine.HasSecondRecord);
        }

        [UnityTest]
        public IEnumerator Picks_TheRivalsDeviceDiesWhilePicking_NobodyWaitsForever([Values] bool isHost, [Values] bool notify)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, LockAt = 2f, RemoteLockAt = -1f, MyPick = ItemKind.Cucumber });
            OnlineDirector mine = Online;
            Step(Second);
            Bed.KillRemote(notify);

            if (!isHost)
            {
                // 방장의 기기가 꺼졌다. 전송이 알아챘으면 바로, 아니면 여는 기한 뒤에 접힌다.
                yield return PlayFoldedOrRunning(mine);
                Assert.IsTrue(mine.IsFolded, "방장 없이 턴이 열렸다");
                Assert.AreEqual(SessionOutcome.HostLost, mine.FoldReason);
                Assert.Less(Bed.Now, notify ? 2.0 : PickSeconds + Bed.Tuning.OpenWaitSeconds + 3.0, "접히기까지 너무 오래 걸렸다");
                yield break;
            }

            // 방장인 나: 전송이 알아챘으면 끊긴 상대를 잠근 것으로 치고, 아니면 기한과 장벽의 기한 뒤에 두뇌와 시작한다
            yield return PlayOnlineUntil(() => mine.Stage == MatchStage.Run, "전반의 달리기");
            Assert.Less(Bed.Now, notify ? PickSeconds * 0.75 : PickSeconds + Bed.Tuning.BarrierSeconds + 6.0, "끊긴 상대를 너무 오래 기다렸다");
            Assert.AreEqual(ItemKind.Cucumber, mine.Session.Setup.Item(SeatOf(mine, true)));
            yield return PlayOnlineToResult();
            Assert.IsTrue(mine.HasFirstRecord && mine.HasSecondRecord);
            Assert.IsTrue(mine.IsRivalGone);
        }

        [UnityTest]
        public IEnumerator Picks_ILeaveWhilePicking_TheRivalIsToldAtOnce([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, LockAt = -1f, RemoteLockAt = -1f });
            OnlineDirector theirs = Bed.Remote;
            Step(Second);

            Online.Leave();
            for (int i = 0; i < Second / 2; i++) Bed.StepRemoteOnly();

            if (isHost)
            {
                Assert.IsTrue(theirs.IsFolded, "방장인 내가 나갔는데 상대의 경기가 서 있다");
                Assert.AreEqual(SessionOutcome.HostLost, theirs.FoldReason);
                yield break;
            }

            Assert.IsFalse(theirs.IsFolded);
            Assert.IsTrue(theirs.IsRivalPickLocked, "나간 나를 상대가 기다린다");
            Assert.IsFalse(theirs.CanEmote);
        }

        [UnityTest]
        public IEnumerator Picks_WithNoItemsInTheMatch_TheCardIsTheOldThreeSeconds_AndNothingIsAsked()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, Item = ItemKind.None });
            Step(20);
            yield return null;

            Assert.IsFalse(Online.IsPicking, "소품이 없는 경기에서 고르기가 열렸다");
            Assert.IsFalse(IsShown(PickRoot) || IsShown(ReadyButton), "고를 것이 없는데 고르기의 화면이 떴다");
            Assert.AreEqual(0, Bed.Link.Stats.PicksSent);
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run, "전반의 달리기");
            Assert.That(Bed.Now, Is.InRange(Feel.LineupSeconds + Feel.SweepSeconds, Feel.LineupSeconds + Feel.SweepSeconds + 3.0), "소품 없는 경기의 대진 카드 시간이 달라졌다");
        }

        [UnityTest]
        public IEnumerator Solo_ThePickBar_StaysAsleep_AndThePickerWorksAsBefore()
        {
            yield return BootToTitle();
            yield return TouchStart();
            yield return WaitUntil(() => IsShown(Tray), "소품 줄");
            yield return null;

            Assert.IsFalse(IsShown(PickRoot), "혼자 하는 경기에 온라인의 고르기가 떴다");
            Assert.IsFalse(IsShown(ReadyButton) || IsShown(Revealed) || IsShown(MineChip + Choosing), "혼자 하는 경기는 온라인의 글을 깨우지 않는다 (글꼴에 글자를 청하지 않는다)");
            var tray = Find(Tray).GetComponent<CanvasGroup>();
            Assert.IsTrue(tray.interactable && tray.alpha == 1f, "혼자 하는 경기의 소품 줄이 잠겼다");
        }

        [UnityTest]
        public IEnumerator PickCard_AfterAnOnlineMatch_ASoloMatchIsBackToItsOwnCard()
        {
            // 같은 앱에서 온라인 경기 (잠근 채 끝났다) 뒤에 혼자 하는 경기를 연다: 줄이 잠긴 채, 단추가 뜬 채 남지 않는다
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, LockAt = 0.3f, RemoteLockAt = 0.4f });
            yield return PlayOnlineToResult();
            Match.enabled = true;
            yield return Tap(RematchButton);
            yield return WaitForScene(SceneNames.Title);
            yield return TouchStart();
            yield return WaitUntil(() => IsShown(Tray), "소품 줄");
            yield return null;

            Assert.IsFalse(IsShown(PickRoot) || IsShown(Revealed));
            var tray = Find(Tray).GetComponent<CanvasGroup>();
            Assert.IsTrue(tray.interactable && tray.alpha == 1f);
        }

        [UnityTest]
        public IEnumerator PickCard_TouchTargets_AreBigEnough_DoNotOverlap_AndTheWordsFit([Values(Korean, English)] string language)
        {
            yield return BootToTitle();
            yield return ChangeLanguage(language);
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, LockAt = -1f, RemoteLockAt = -1f, RemotePick = ItemKind.Vacuum });
            Step(20);
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "이모트 줄");
            PopIn pop = Find(Lineup).GetComponentInParent<PopIn>();
            if (pop != null) yield return WaitUntil(() => pop.transform.localScale == Vector3.one, "카드가 제자리에 서기");
            yield return null;

            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            float scale = Find(CardsCanvas).GetComponent<Canvas>().scaleFactor;
            Rect ready = PixelsOf(ReadyButton);
            Assert.GreaterOrEqual(ready.height / scale, MinTouch - 0.5f, "다 골랐다는 단추의 높이");
            Assert.GreaterOrEqual(ready.width / scale, MinTouch * 2f, "다 골랐다는 단추의 너비");
            Assert.IsTrue(Contains(screen, ready), "단추가 화면 밖이다");
            Assert.IsFalse(PixelsOf(Lineup).Overlaps(ready), "단추가 카드와 겹친다");
            Assert.IsFalse(PixelsOf(Waiting).Overlaps(ready), "단추가 기다림 표시의 자리와 겹친다");
            foreach (EmoteKind emote in Enum.GetValues(typeof(EmoteKind)))
            {
                Assert.IsFalse(PixelsOf(EmoteRow + "/" + emote + "Button").Overlaps(ready), "단추가 이모트 " + emote + " 와 겹친다");
            }

            // 카드 안의 표시들은 카드 안에 있고, 소품 줄·풀이·서로와 겹치지 않는다
            Rect card = PixelsOf(Lineup);
            Rect mineChip = PixelsOf(MineChip);
            Rect rivalChip = PixelsOf(RivalChip);
            Rect track = PixelsOf(TimerTrack);
            foreach (Rect rect in new[] { mineChip, rivalChip, track }) Assert.IsTrue(Contains(card, rect), "고르기의 표시가 카드 밖이다");
            Assert.IsFalse(mineChip.Overlaps(rivalChip) || mineChip.Overlaps(track) || rivalChip.Overlaps(track), "고르기의 표시끼리 겹친다");
            foreach (TMP_Text label in Find(Lineup).GetComponentsInChildren<TMP_Text>())
            {
                if (label.transform.IsChildOf(Find(PickRoot).transform) || !IsVisible(label)) continue;
                Rect other = PixelsOf(label.rectTransform, label.textBounds);
                if (other.width <= 0f) continue;
                Assert.IsFalse(other.Overlaps(mineChip) || other.Overlaps(rivalChip) || other.Overlaps(track), "카드의 글과 겹친다: " + label.text);
            }

            // 글: 고르는 중, 다 고름 (나와 상대), 단추. 넘치지도 작아지지도 않는다.
            AssertFits(PickRoot, 3);
            Assert.IsTrue(Online.LockPick());
            Assert.IsTrue(Bed.Remote.LockPick());
            Step(20);
            yield return null;
            Assert.IsTrue(IsShown(MineChip + Locked) && IsShown(RivalChip + Locked), "전제: 둘 다 잠갔다");
            AssertFits(PickRoot, 2);

            // 드러난 소품은 상대 고양이의 칸 안에 있다
            Assert.IsTrue(IsShown(Revealed));
            PopIn reveal = Find(Revealed).GetComponent<PopIn>();
            yield return WaitUntil(() => reveal.transform.localScale == Vector3.one, "드러난 소품이 제자리에 서기");
            Assert.IsTrue(Contains(PixelsOf(Lineup + "/Them"), PixelsOf(Revealed + "/Icon")), "드러난 소품이 상대의 칸 밖이다");
        }

        [UnityTest]
        public IEnumerator PickCard_SteadyFrames_AllocateNothing()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 120, Jitter = 0.01, Loss = 0.05, LockAt = -1f, RemoteLockAt = -1f, MyPick = ItemKind.Box, RemotePick = ItemKind.Spring });
            MatchRunner match = Match;
            OnlineBed bed = Bed;
            TestDelegate remote = () => bed.StepRemoteOnly();
            TestDelegate local = () => match.Advance(OnlineBed.Frame, default);
            for (int i = 0; i < 2 * Second; i++)
            {
                remote();
                local();
            }

            int remoteFrames = 0;
            int localFrames = 0;
            for (int i = 0; i < 4 * Second; i++)
            {
                if (Allocations(remote) > 0) remoteFrames++;
                if (Allocations(local) > 0) localFrames++;
            }

            Assert.IsTrue(Online.IsPicking, "재는 동안 고르기가 닫혔다");
            Assert.Greater(Bed.Link.Stats.PicksHeard, 0, "전제: 고르기의 말이 오갔다");
            Assert.AreEqual("0 0", remoteFrames + " " + localFrames, "고르는 동안 할당한 프레임의 수 (상대 기기와 가짜 채널, 내 경기와 화면)");
        }

        [UnityTest]
        public IEnumerator Picks_ThroughTheCard_WriteNothingToTheSaveFolder()
        {
            yield return BootToTitle();
            SeedEverythingOpen();
            Services.Get<CatGames.Core.Save.SaveSystem>().Save();
            yield return ReopenTitle();
            yield return null;
            Dictionary<string, string> before = Snapshot();
            Assert.Greater(before.Count, 0, "전제: 저장 파일이 있다");

            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, LockAt = -1f, RemoteLockAt = 1f, RemotePick = ItemKind.Box });
            Step(20);
            yield return Tap(PickButtonPrefix + ItemKind.Vacuum);
            yield return Tap(ReadyButton);
            Assert.IsTrue(Online.IsPickLocked && Online.PlayerItem == ItemKind.Vacuum, "전제: 카드에서 고르고 잠갔다");
            yield return PlayOnlineToResult();
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "경기가 끝난 때");

            Match.enabled = true;
            yield return Tap(RematchButton);
            yield return WaitForScene(SceneNames.Title);
            yield return null;
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "타이틀로 돌아온 뒤 (고른 소품이 혼자 하는 경기의 저장에 남지 않는다)");
        }

        // 두 기기의 계획과 지금 턴의 차림이 같은 소품이다
        private void AssertTable(OnlineDirector mine, OnlineDirector theirs, ItemKind myItem, ItemKind theirItem)
        {
            // 판의 팀 번호는 기기 번호와 같다 (OnlineBed)
            int myTeam = Bed.MyId;
            Assert.AreEqual(myItem, mine.PlayerItem, "내 기기가 아는 내 소품");
            Assert.AreEqual(theirItem, theirs.PlayerItem, "상대 기기가 아는 제 소품");
            Assert.AreEqual(theirItem, mine.RivalItem, "내 기기가 아는 상대의 소품");
            Assert.AreEqual(myItem, theirs.RivalItem, "상대 기기가 아는 내 소품");
            for (int team = 0; team < OnlinePlan.TeamCount; team++)
            {
                // 1:1 에서 팀의 달리는 자리가 그 팀의 사람이다
                int place = mine.Plan.Runner(team);
                Assert.AreEqual(mine.Plan.Item(place), theirs.Plan.Item(place), "팀 " + team + " 의 소품이 두 기기에서 다르다");
                Assert.AreEqual(team == myTeam ? myItem : theirItem, mine.Plan.Item(place), "팀 " + team + " 의 소품");
            }

            TurnSetup a = mine.Session.Setup;
            TurnSetup b = theirs.Session.Setup;
            for (int seat = 0; seat < a.SeatCount; seat++) Assert.AreEqual(a.Item(seat), b.Item(seat), "자리 " + seat + " 의 소품이 두 기기의 차림에서 다르다");
            Assert.AreEqual(myItem, a.Item(SeatOf(mine, true)), "차림에서 내 자리의 소품");
            Assert.AreEqual(theirItem, a.Item(SeatOf(mine, false)), "차림에서 상대 자리의 소품");
        }

        // 이번 턴에 그 기기의 사람 (isMine) 이나 그 상대가 앉은 자리
        private static int SeatOf(OnlineDirector device, bool isMine)
        {
            return device.PlayerRuns == isMine ? OnlinePlan.RunnerSeat : OnlinePlan.BlockerSeat;
        }

        private IEnumerator PlayFoldedOrRunning(OnlineDirector mine)
        {
            for (int i = 0; !mine.IsFolded && mine.Stage == MatchStage.Lineup; i++)
            {
                Assert.Less(i, 60 * Second, "접히지도 시작하지도 않는다");
                StepOnline(default);
                if (i % 120 == 119) yield return null;
            }
        }

        private void Step(int frames)
        {
            for (int i = 0; i < frames; i++) StepOnline(default);
        }

        // 그 뿌리 아래 켜져 있는 글이 least 개 넘게 있고, 넘치지 않고, 줄어들지 않았다
        private static void AssertFits(string root, int least)
        {
            Canvas.ForceUpdateCanvases();
            int count = 0;
            foreach (TMP_Text label in Find(root).GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Assert.IsFalse(string.IsNullOrEmpty(label.text) || label.text.Contains("No translation"), "글이 비었다: " + label.name);
                Assert.IsFalse(label.isTextOverflowing, "넘쳤다: " + label.text);
                Assert.GreaterOrEqual(label.fontSize, label.fontSizeMax * 0.8f, "글이 많이 줄었다: " + label.text);
                count++;
            }

            Assert.GreaterOrEqual(count, least, "켜져 있는 글의 수");
        }

        // 켜져 있어도 투명한 무리 (CanvasGroup) 안의 글은 보이지 않는다: 온라인에서 숨는 시작 안내가 그렇다
        private static bool IsVisible(TMP_Text label)
        {
            if (!label.gameObject.activeInHierarchy || label.color.a <= 0f) return false;
            foreach (CanvasGroup group in label.GetComponentsInParent<CanvasGroup>())
            {
                if (group.alpha <= 0f) return false;
            }

            return true;
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin - 0.5f && inner.xMax <= outer.xMax + 0.5f && inner.yMin >= outer.yMin - 0.5f && inner.yMax <= outer.yMax + 0.5f;
        }

        private static Rect PixelsOf(string path)
        {
            var rect = (RectTransform)Find(path).transform;
            return PixelsOf(rect, new Bounds(rect.rect.center, rect.rect.size));
        }

        private static Rect PixelsOf(RectTransform rect, Bounds local)
        {
            Vector2 min = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local.min));
            Vector2 max = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // 그 일이 낸 GC 할당의 수 (OnlineMatchTests 의 것과 같은 길)
        private static int Allocations(TestDelegate work)
        {
            UnityEngine.Profiling.Recorder recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            try
            {
                work();
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
            }

            return recorder.sampleBlockCount;
        }
    }
}
