#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Save;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>둘이서 (허브 §10.3): 시계에서 손가락으로 고르고, 차례마다 폰을 넘기고, 껐다 켜도 이어지고, 밤의 어느 것도 바꾸지 않는다.</summary>
    public sealed class DuoTests : MatchTestBase
    {
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator FirstNight_ByFingers_FromTheClockToTheResultAndBack()
        {
            PassTheFirstRun();
            yield return OpenGame();
            string night = Services.Get<NightBook>().CaptureState();
            yield return Press("DuoButton");
            Assert.AreEqual("10:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text, "먼저 치는 쪽이 크게 유리한 9시로 열지 않는다");
            foreach (int hour in Enumerable.Range(0, NightHours.Count).Select(NightHours.At))
            {
                yield return Press("Hour" + hour);
                Assert.AreEqual(hour + ":00", GameObject.Find("Clock").GetComponent<TMP_Text>().text, "첫 밤에도 다 고를 수 있다");
                AssertNoSoloWords("시계 " + hour);
            }

            yield return Press("Hour7");
            Assert.AreEqual("6:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text, "7시에는 당구대가 없다");
            yield return Press("Hour9");
            yield return Press("PlayButton");
            yield return WaitForStage(PlayStage.Pass);
            Assert.IsTrue(Play.IsDuo);
            Assert.AreEqual(Play.Setup.Tuning.PawReach, Play.Setup.ReachOf(MatchPlay.Me));
            Assert.AreEqual(Play.Setup.Tuning.PawReach, Play.Setup.ReachOf(MatchPlay.Rival));
            Assert.AreEqual(0.24, Play.Setup.Tuning.PawReach, 1e-9);
            PoolBot mind = MindOf(Play);
            var decided = new HashSet<(int, PlayStage)>();
            while (Play.Stage != PlayStage.Over)
            {
                yield return WaitForMe();
                if (Play.Stage == PlayStage.Over) break;
                Assert.IsFalse(Play.TryGetLook(out _, out _), "눈길이 보인다");
                decided.Add((Play.Turn, Play.Stage));
                Assert.AreEqual(Play.Stage == PlayStage.Pass && Play.Turn == 0, IsShown("PassLine0"));
                Assert.AreEqual(Play.Stage == PlayStage.Pass && Play.Turn == 1, IsShown("PassLine1"));
                Assert.AreEqual(Play.Stage == PlayStage.Seat && Play.Turn == 0, IsShown("DuoSeat0"));
                Assert.AreEqual(Play.Stage == PlayStage.Seat && Play.Turn == 1, IsShown("DuoSeat1"));
                Assert.IsFalse(IsShown("SeatPrompt"));
                yield return Decide(mind);
            }

            Assert.AreEqual(6, decided.Count, "두 편이 저마다 받고, 겨누고, 앉는다");
            int winner = Play.Match.Winner;
            yield return WaitUntil(() => GameObject.Find("AgainButton") != null, "결과");
            Assert.AreEqual(TextOf(GameText.DuoWonOf(winner)), GameObject.Find("Verdict").GetComponent<TMP_Text>().text);
            Assert.IsNull(GameObject.Find("NextButton"));
            AssertNoSoloWords("결과");
            MatchPlay last = Play;
            yield return Press("AgainButton");
            yield return WaitUntil(() => Play != null && Play != last && Play.Stage == PlayStage.Pass, "다음 판");
            Assert.AreEqual(1 - winner, Play.Turn, "진 쪽이 먼저 친다");
            yield return Press("MenuButton");
            Assert.IsNotNull(GameObject.Find("SoloText"), "둘이서의 시계로 돌아온다");
            Assert.IsNotNull(GameObject.Find("ResumeButton"));
            Assert.AreEqual(night, Services.Get<NightBook>().CaptureState(), "밤이 바뀌었다");
            Assert.IsFalse(Services.Get<MatchBook>().HasMatch);
            yield return Press("DuoButton");
            Assert.IsNotNull(GameObject.Find("PlayButton"));
            Assert.AreEqual("9:00", GameObject.Find("Clock").GetComponent<TMP_Text>().text);
        }

        /// <summary>때마다 처음 만난 자리에서 끄고 켜며 끝까지 친 판이, 끄지 않고 친 판과 같다. 하던 밤 판도 그대로 있다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Killed_InEveryStage_GoesOn_AndTheNightMatchWaits([Values(9, 6)] int hour)
        {
            const ulong Seed = 5;
            var whole = new List<ulong>();
            yield return OpenDuo(hour, Seed);
            yield return PlayOn(whole, () => false);

            FreshStart(SystemLanguage.English);
            PassTheFirstRun();
            yield return OpenMatch(9, 3);
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            ulong going = Play.Match.Fingerprint();
            string night = Services.Get<NightBook>().CaptureState();
            string match = Services.Get<MatchBook>().CaptureState();
            Assert.IsTrue(Night.OpenDuo(hour, Seed));
            yield return null;
            var states = new List<ulong>();
            var killed = new HashSet<PlayStage>();
            while (true)
            {
                yield return PlayOn(states, () => !killed.Contains(Play.Stage) && Play.StageTime > 0.15);
                if (!killed.Add(Play.Stage)) break;
                ulong before = Play.Match.Fingerprint();
                PlayStage stage = Play.Stage;
                ColdStart(SystemLanguage.English);
                yield return OpenGame();
                Assert.IsNotNull(Play, stage + " 에서 끈 판이 이어지지 않는다");
                Assert.IsTrue(Play.IsDuo, stage + " 에서 끄니 밤 판이 열렸다");
                Assert.AreEqual(before, Play.Match.Fingerprint(), stage.ToString());
                if (Play.Match.Phase == MatchPhase.Shot && Play.Match.ShotCount > 0) Assert.AreEqual(PlayStage.Pass, Play.Stage, "누구 차례인지부터 다시 말한다");
            }

            Assert.IsTrue(killed.IsSupersetOf(new[] { PlayStage.Opening, PlayStage.Pass, PlayStage.Aim, PlayStage.Roll, PlayStage.Hush, PlayStage.Tap, PlayStage.Seat, PlayStage.Over }), string.Join(",", killed));
            CollectionAssert.AreEqual(whole, states);
            Assert.AreEqual(night, Services.Get<NightBook>().CaptureState());
            Assert.AreEqual(match, Services.Get<MatchBook>().CaptureState());

            // 결과를 보고 떠나면 밤 판이 그 자리에 있다
            yield return WaitUntil(() => GameObject.Find("ClockButton") != null, "결과");
            yield return Press("ClockButton");
            Assert.IsFalse(Services.Get<DuoBook>().HasMatch);
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            Assert.IsFalse(Play.IsDuo);
            Assert.AreEqual(going, Play.Match.Fingerprint());
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Pass_TakesOnlyAFreshTap_AfterAMoment()
        {
            yield return OpenDuo(9);
            yield return WaitUntil(() => Play.Stage == PlayStage.Pass, "넘기기");
            var middle = new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f);
            yield return Touch(TouchPhase.Began, middle);
            yield return Touch(TouchPhase.Ended, middle);
            Assert.AreEqual(PlayStage.Pass, Play.Stage, "앞 사람의 두 번째 톡이 폰을 받는다");
            yield return TakeThePhone();
            Assert.AreEqual(PlayStage.Aim, Play.Stage);

            // 구르는 동안부터 쥐고 있던 손가락은 받은 것이 아니다
            Play.Shoot(0.4);
            yield return Touch(TouchPhase.Began, middle);
            yield return WaitUntil(() => Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Aim, "자리");
            if (Play.Stage == PlayStage.Seat) Play.Sit(Play.Match.SeatOf(Play.Turn));
            yield return WaitUntil(() => Play.Stage != PlayStage.Pass || Play.StageTime > 0.6, "넘기기");
            PlayStage before = Play.Stage;
            yield return Touch(TouchPhase.Ended, middle);
            Assert.AreEqual(before, Play.Stage);

            // 끊긴 손가락도 아니다
            yield return WaitUntil(() => Play.Stage == PlayStage.Pass && Play.StageTime > 0.6, "넘기기");
            yield return Touch(TouchPhase.Began, middle);
            yield return Touch(TouchPhase.Canceled, middle);
            Assert.AreEqual(PlayStage.Pass, Play.Stage);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator WholeMatches_NeverSpeakAsOnePlayer([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            FreshStart(language);
            var told = new HashSet<PlayMomentKind>();
            for (ulong seed = 0; seed < 12; seed++)
            {
                yield return OpenDuo(NightHours.At((int)seed % NightHours.Count), 40 + seed);
                Table.Happened += moment => told.Add(moment.Kind);
                PoolBot mind = MindOf(Play);
                PlayStage last = PlayStage.Opening;
                yield return PlayOn(new List<ulong>(), () =>
                {
                    if (last != Play.Stage) AssertNoSoloWords(Play.Stage.ToString());
                    last = Play.Stage;
                    return false;
                }, mind);
                yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
                AssertNoSoloWords("결과");
            }

            CollectionAssert.IsSubsetOf(new[] { PlayMomentKind.Again, PlayMomentKind.AgainLost, PlayMomentKind.TurnSpent, PlayMomentKind.CueSpared }, told, "전제: 줄이 다 나왔다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Frames_OfAWholeMatch_AllocateNothing([Values(9, 5)] int hour)
        {
            yield return OpenDuo(hour, 6);
            var allocations = new GameObject(nameof(FrameAllocations)).AddComponent<FrameAllocations>();
            Table.Happened += moment => allocations.LastMoment = moment.Kind;
            PoolBot mind = MindOf(Play);
            CueCatWarmUp.Once(TablePlan.Of(Play.Setup.Table), Table.Shapes);

            // 두 편이 한 번씩 친 뒤부터 잰다: 첫 샷은 JIT 와 소리의 준비가 섞인다
            while (Play.Match.ShotCount < 3)
            {
                yield return WaitForMe();
                yield return Decide(mind);
            }

            yield return WaitForMe();
            allocations.IsOn = true;
            for (int i = 0; i < 24 && Play.Match.Phase != MatchPhase.Over; i++)
            {
                yield return Decide(mind);
                yield return WaitUntil(() => Play.Match.Phase == MatchPhase.Over || Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Pass, "차례");
            }

            allocations.IsOn = false;
            TestContext.WriteLine(allocations.Report);
            Assert.Greater(allocations.Frames, 200);
            Assert.AreEqual(0, allocations.Count, allocations.Report);
        }

        [UnityTest]
        public IEnumerator Title_AfterADuoWasCut_OffersIt_AndNotAfterItWasLeft()
        {
            yield return OpenDuo(11, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount > 1 && Play.Stage == PlayStage.Pass);
            ulong going = Play.Match.Fingerprint();
            int[] scores = { Play.ScoreOf(0), Play.ScoreOf(1) };
            ColdStart(SystemLanguage.English);
            yield return OpenScene(SceneNames.Title);
            Assert.IsNotNull(GameObject.Find("ResumeText"));
            Assert.IsTrue(Object.FindObjectsByType<TMP_Text>().Any(text => text.text == string.Format(TextOf(GameText.DuoGoing), 11, scores[0], scores[1])));
            AssertNoSoloWords("타이틀");
            yield return OpenGame();
            Assert.AreEqual(going, Play.Match.Fingerprint());
            yield return Press("MenuButton");
            yield return OpenScene(SceneNames.Title);
            Assert.IsNotNull(GameObject.Find("StartButtonText"), "떠난 판은 시작이 여는 판이 아니다");
            yield return OpenGame();
            Assert.IsNull(Play);
            yield return Press("DuoButton");
            yield return Press("ResumeButton");
            Assert.AreEqual(going, Play.Match.Fingerprint(), "시계에서 이어 한다");
        }

        /// <summary>자리를 고르던 때에 떠났다 이어도 폰을 먼저 넘기고, 받은 바로 그 톡의 둘째는 자리를 고르지 않는다 (옆 당구대와 같다).</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Seat_AfterADuoWasCut_ComesAfterThePass()
        {
            yield return OpenDuo(9, 5);
            yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Seat);
            Assert.AreEqual(PlayStage.Seat, Play.Stage, "전제");
            ulong before = Play.Match.Fingerprint();
            int side = Play.Match.Shooter;
            int free = Enumerable.Range(0, Play.Setup.Table.PocketCount).First(i => Play.Match.CanSit(i) && i != Play.Match.SeatOf(side));
            ColdStart(SystemLanguage.English);
            yield return OpenGame();
            Assert.AreEqual(before, Play.Match.Fingerprint());
            Assert.AreEqual(PlayStage.Pass, Play.Stage, "폰을 안 넘기고 자리를 고른다");
            Assert.IsTrue(IsShown("PassLine" + side));
            Assert.IsFalse(IsShown("DuoSeat" + side));
            yield return TakeThePhone();
            Assert.AreEqual(PlayStage.Seat, Play.Stage);
            yield return Touch(TouchPhase.Began, SeatPixel(free));
            yield return Touch(TouchPhase.Ended, SeatPixel(free));
            Assert.Less(Play.StageTime, 0.4, "전제: 시험이 느려 이미 들을 때가 됐다");
            Assert.AreEqual((PlayStage.Seat, before), (Play.Stage, Play.Match.Fingerprint()), "너무 이른 톡이 자리를 고른다");
            Assert.IsTrue(IsShown("DuoSeat" + side));
            Assert.IsFalse(IsShown("PassLine" + side));
            yield return WaitUntil(() => Play.StageTime > 0.45, "잠깐");
            yield return Sit(free);
            Assert.AreEqual(PlayStage.Pass, Play.Stage);
            Assert.AreEqual(1 - side, Play.Match.Shooter, "앉으면 다음 편에게 폰이 간다");
        }

        /// <summary>끝난 둘이서 판을 두고 껐으면 시작은 그 결과를 연다. 하던 밤 판이 있어도 이어 하자고 말하지 않는다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Title_AfterAFinishedDuo_SaysWhatStartOpens()
        {
            PassTheFirstRun();
            yield return OpenMatch(9, 3);
            yield return PlayOn(new List<ulong>(), () => Services.Get<MatchBook>().HasShot && Play.Stage == PlayStage.Aim);
            Assert.IsTrue(Night.OpenDuo(11, 5));
            yield return PlayOn(new List<ulong>(), () => false);
            int winner = Play.Match.Winner;
            ColdStart(SystemLanguage.English);
            Assert.IsTrue(Services.Get<MatchBook>().IsUnfinished, "전제: 하던 밤 판이 있다");
            yield return OpenScene(SceneNames.Title);
            Assert.IsNotNull(GameObject.Find("StartButtonText"));
            Assert.IsNull(GameObject.Find("ResumeText"), "이어 하기라고 하고 끝난 판을 연다");
            yield return OpenGame();
            Assert.IsTrue(Play.IsDuo);
            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            Assert.AreEqual(TextOf(GameText.DuoWonOf(winner)), GameObject.Find("Verdict").GetComponent<TMP_Text>().text);
        }

        /// <summary>자리의 뜻은 판마다 두 편 각각의 첫 자리 고르기에 한 번씩 말한다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator SeatRule_IsToldOnceToEachSide_InEveryMatch()
        {
            yield return OpenDuo(10, 5);
            for (int match = 0; match < 2; match++)
            {
                Assert.IsTrue(Night.OpenDuo(10, 5 + (ulong)match));
                var told = new HashSet<int>();
                int seats = 0;
                while (Play.Stage != PlayStage.Over)
                {
                    yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Seat);
                    if (Play.Stage == PlayStage.Over) break;
                    int side = Play.Turn;
                    seats++;
                    if (told.Add(side))
                    {
                        yield return WaitUntil(() => IsShown("TipSitRule"), side + "번 편의 규칙");
                        Assert.IsFalse(IsShown("BoardLine"));
                        AssertNoSoloWords("규칙");
                    }
                    else
                    {
                        for (float until = Time.time + 0.3f; Time.time < until; Assert.IsFalse(IsShown("TipSitRule"), "두 번 말한다")) yield return null;
                    }

                    Play.Sit(MindOf(Play).ChooseSeat(Play.Match));
                    yield return null;
                    Assert.IsFalse(IsShown("TipSitRule"), "앉으면 걷힌다");
                }

                Assert.AreEqual(2, told.Count);
                Assert.Greater(seats, 3, "전제");
            }
        }
    }
}
#endif
