using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>언제 꺼도 같은 판이 이어진다 (M1 S5a). 앱을 끄는 것은 메모리를 버리고 파일에서 다시 만드는 것이다: 끄기 전에 저장할 틈을 주지 않는다.</summary>
    public sealed class ResumeTests
    {
        private SaveBed _bed;

        [SetUp]
        public void SetUp()
        {
            _bed = new SaveBed();
        }

        [TearDown]
        public void TearDown()
        {
            _bed.Dispose();
        }

        // 구르는 중에 끄면 떨굼까지 건너뛰어 잇는다. 그래서 때마다 따로 친다: 한 판에서 그 때를 만날 때마다 끈다.
        private static readonly PlayStage[] s_stages =
        {
            PlayStage.Opening, PlayStage.Aim, PlayStage.Roll, PlayStage.Hush, PlayStage.Tap, PlayStage.Seat, PlayStage.RivalThink, PlayStage.RivalAim, PlayStage.RivalSeat, PlayStage.Over,
        };

        /// <summary>끄지 않고 친 판과, 한 때 (앞, 겨눔, 구르는 중, 앞발, 자리, 상대의 생각과 겨눔과 자리, 끝) 를 만날 때마다 끄고 켜며 친 판이 샷과 자리마다 같다.</summary>
        [Test]
        public void Killed_InEveryStage_GoesOnAsTheSameMatch([Values(9, 10, 11, 12, 1, 2, 3, 4, 5, 6)] int hour, [Values(0f, 0.5f)] float share)
        {
            var killed = new Dictionary<PlayStage, int>();
            for (ulong seed = 1; seed <= 3; seed++)
            {
                for (int first = 0; first < PoolMatch.Sides; first++)
                {
                    List<ulong> whole = PlayWhole(hour, seed, first);
                    foreach (PlayStage stage in s_stages) CollectionAssert.AreEqual(whole, PlayKilled(hour, seed, first, stage, share, killed), stage + ", 씨앗 " + seed + ", 먼저 " + first);
                }
            }

            foreach (PlayStage stage in s_stages)
            {
                Assert.Greater(killed.TryGetValue(stage, out int count) ? count : 0, 0, stage + " 에서는 꺼 보지 못했다");
            }

            TestContext.WriteLine(string.Join(", ", killed.Select(pair => pair.Key + " " + pair.Value)));
        }

        [Test]
        public void Killed_WhileRolling_CannotTakeTheShotBack()
        {
            _bed.OpenMatch(11, 4);
            while (_bed.Play.Stage != PlayStage.Aim) _bed.Step();
            ulong before = _bed.Play.Match.Fingerprint();
            _bed.Step();
            Assert.AreEqual(PlayStage.Roll, _bed.Play.Stage);
            ulong after = _bed.Play.Match.Fingerprint();
            Assert.AreNotEqual(before, after);

            // 한 틱도 흐르기 전에 끈다
            _bed.Open();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(after, _bed.Play.Match.Fingerprint());
            Assert.AreEqual(1, _bed.Play.Match.ShotCount);
            Assert.AreNotEqual(PlayStage.Roll, _bed.Play.Stage);
        }

        [Test]
        public void LastShot_KilledWhileItRolls_CountsTheMatchOnce([Values(true, false)] bool isWonByMe)
        {
            ulong seed = FindSeed(9, isWonByMe);
            _bed.OpenMatch(9, seed);
            while (_bed.Play.Match.Phase != MatchPhase.Over) _bed.Step();
            Assert.AreEqual(PlayStage.Roll, _bed.Play.Stage);
            for (int i = 0; i < 3; i++)
            {
                _bed.Open();
                AssertCounted(isWonByMe);
                Assert.IsTrue(_bed.TryResume(), "결과를 아직 못 봤다");
                Assert.AreEqual(PlayStage.Over, _bed.Play.Stage);
                _bed.Saves.Save();
            }

            _bed.Keeper.Leave();
            _bed.Open();
            Assert.IsFalse(_bed.Book.HasMatch, "다 본 판이 남았다");
            AssertCounted(isWonByMe);
        }

        [Test]
        public void Leave_InTheMiddle_KeepsTheMatch()
        {
            _bed.OpenMatch(12, 8);
            while (_bed.Play.Match.ShotCount < 3) _bed.Step();
            ulong left = _bed.Play.Match.Fingerprint();
            _bed.Keeper.Leave();
            _bed.Open();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(12, _bed.Book.Hour);
            Assert.AreEqual(left, _bed.Play.Match.Fingerprint());
        }

        [Test]
        public void OpeningAnotherHour_LeavesNothingOfTheOldMatch()
        {
            _bed.OpenMatch(5, 3);
            while (_bed.Play.Match.ShotCount < 6) _bed.Step();
            Assert.Greater(_bed.Book.Prints.Count, 0, "전제");
            _bed.OpenMatch(9, 21);
            string mixed = Section(MatchBook.SectionId);

            // 앞의 판이 없던 앱에서 같은 판을 연 것과 글자까지 같다
            using var clean = new SaveBed();
            clean.OpenMatch(9, 21);
            Assert.AreEqual(clean.Book.CaptureState(), _bed.Book.CaptureState());
            StringAssert.Contains(mixed, clean.ReadMain());
            _bed.Open();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(clean.Play.Match.Fingerprint(), _bed.Play.Match.Fingerprint());
            _bed.PlayToTheEnd();
            clean.PlayToTheEnd();
            Assert.AreEqual(clean.Play.Match.Fingerprint(), _bed.Play.Match.Fingerprint());

            // 밤에는 접은 판의 한 번 진 것만 더 있다
            Assert.AreEqual(1, _bed.Night.MarkOf(5).Losses);
            Assert.AreEqual(clean.Night.MarkOf(9), _bed.Night.MarkOf(9));
            Assert.AreEqual(clean.Night.First, _bed.Night.First);
        }

        // 질 것 같을 때마다 다시 여는 사람에게도 "다음 시간으로" 가 나온다 (허브 §8.2)
        [Test]
        public void Fold_AfterMyShot_CountsOneLoss_AndLeavesWhoGoesFirst([Values(true, false)] bool isFolded)
        {
            _bed.Night.Finish(9, true, new Footprint[0]);
            Assert.AreEqual(MatchPlay.Rival, _bed.Night.First, "전제");
            for (ulong i = 0; i < NightBook.LossesToSkip; i++)
            {
                Assert.IsFalse(_bed.Night.CanSkip);
                _bed.OpenMatch(10, 3 + i);
                PlayUntilMyShot();

                // 접겠다고 답하거나, 그냥 같은 시각을 새로 연다
                if (isFolded) _bed.Keeper.Fold();
                else _bed.OpenMatch(10, 90 + i);
                Assert.AreEqual((int)i + 1, _bed.Night.MarkOf(10).Losses);
                Assert.AreEqual(MatchPlay.Rival, _bed.Night.First);
            }

            _bed.Open();
            Assert.IsTrue(_bed.Night.CanSkip);
            Assert.IsFalse(_bed.Night.MarkOf(10).IsPassed);
        }

        [Test]
        public void Fold_BeforeMyShot_CountsNothing()
        {
            _bed.Night.Finish(9, true, new Footprint[0]);
            _bed.OpenMatch(10, 3);
            while (_bed.Play.Match.ShotCount == 0) _bed.Step();
            Assert.IsFalse(_bed.Book.HasShot, "상대만 쳤다");
            _bed.Keeper.Fold();
            _bed.Open();
            Assert.AreEqual(0, _bed.Night.MarkOf(10).Losses);
            Assert.IsFalse(_bed.Book.HasMatch);
        }

        [Test]
        public void Fold_AFinishedMatch_CountsItOnlyOnce()
        {
            _bed.OpenMatch(9, FindSeed(9, false));
            _bed.PlayToTheEnd();
            _bed.Keeper.Fold();
            _bed.OpenMatch(9, 4);
            Assert.AreEqual(1, _bed.Night.MarkOf(9).Losses);
        }

        [Test]
        public void Fold_AHardMatch_LeavesTheNightAlone()
        {
            _bed.OpenMatch(9, 3, true);
            PlayUntilMyShot();
            _bed.Open();
            Assert.IsTrue(_bed.Book.IsHard, "진심인 판으로 이어진다");
            string night = _bed.Night.CaptureState();
            _bed.Keeper.Fold();
            Assert.AreEqual(night, _bed.Night.CaptureState());
        }

        // 저장은 옆에 쓰고, 앞의 것을 백업으로 옮기고, 새것을 제자리에 놓는다. 그 사이 어디서 꺼져도 앞이나 뒤의 판이 온전하다.
        [Test]
        public void Killed_AtEveryPointOfAWrite_KeepsTheMatchBeforeOrAfter()
        {
            _bed.OpenMatch(3, 6);
            while (_bed.Play.Match.ShotCount < 2) _bed.Step();
            string old = _bed.ReadMain();
            ulong before = _bed.Play.Match.Fingerprint();
            while (_bed.Play.Match.Fingerprint() == before) _bed.Step();
            string fresh = _bed.ReadMain();
            ulong after = _bed.Play.Match.Fingerprint();

            foreach (int written in new[] { 0, 1, fresh.Length / 2, fresh.Length })
            {
                _bed.Wipe();
                File.WriteAllText(_bed.MainFile, old);
                File.WriteAllText(_bed.TempFile, fresh.Substring(0, written));
                AssertResumes(before, "옆에 쓰던 중 " + written);
            }

            _bed.Wipe();
            File.WriteAllText(_bed.BackupFile, old);
            File.WriteAllText(_bed.TempFile, fresh);
            AssertResumes(before, "앞의 것을 옮긴 뒤");

            _bed.Wipe();
            File.WriteAllText(_bed.BackupFile, old);
            File.WriteAllText(_bed.MainFile, fresh);
            AssertResumes(after, "다 쓴 뒤");
        }

        [Test]
        public void MatchThatNoLongerFits_IsRefused_AndTheNightStays()
        {
            _bed.Night.Finish(9, true, new Footprint[0]);
            _bed.OpenMatch(10, 5);

            // 데이터가 바뀌어 그 시각의 당구대가 달라진 셈이다: 9시의 공 일곱이 10시의 그림에 적혀 있다
            var other = new PoolMatch(_bed.SetupOf(9));
            _bed.Book.Begin(10, other);
            _bed.Saves.Save();
            _bed.Open();
            Assert.IsTrue(_bed.Book.HasMatch);
            Assert.IsFalse(_bed.TryResume());
            Assert.IsTrue(_bed.Night.MarkOf(9).IsWon);
        }

        [Test]
        public void Night_AfterThreeLossesInARow_CanGoOn_AndTheLoserGoesFirst()
        {
            var none = new Footprint[0];
            Assert.AreEqual(9, _bed.Night.Now);
            _bed.Night.Finish(9, false, none);
            _bed.Night.Finish(9, false, none);
            Assert.IsFalse(_bed.Night.CanSkip);
            Assert.IsFalse(_bed.Night.Skip());
            Restart();
            Assert.AreEqual(2, _bed.Night.MarkOf(9).Losses);
            _bed.Night.Finish(9, false, none);
            Restart();
            Assert.IsTrue(_bed.Night.Skip());
            Restart();
            Assert.IsTrue(_bed.Night.MarkOf(9).IsSkipped);
            Assert.AreEqual(10, _bed.Night.Now);
            Assert.IsFalse(_bed.Night.CanSkip, "다음 시각은 아직 지지 않았다");
            Assert.AreEqual(MatchPlay.Me, _bed.Night.First, "진 쪽이 먼저다");

            // 이기면 연패가 끊기고, 두고 온 시각도 채워진다
            _bed.Night.Finish(10, false, none);
            _bed.Night.Finish(10, true, none);
            _bed.Night.Finish(9, true, none);
            Restart();
            Assert.AreEqual(0, _bed.Night.MarkOf(10).Losses);
            Assert.IsTrue(_bed.Night.MarkOf(9).IsWon && !_bed.Night.MarkOf(9).IsSkipped);
            Assert.AreEqual(11, _bed.Night.Now);
            Assert.AreEqual(MatchPlay.Rival, _bed.Night.First, "이긴 뒤에는 상대가 먼저다");
        }

        [Test]
        public void Night_LosingEveryHour_StillReachesTheEnding()
        {
            for (int i = 0; i < NightHours.Count; i++)
            {
                Assert.AreEqual(NightHours.At(i), _bed.Night.Now);
                for (int loss = 0; loss < NightBook.LossesToSkip; loss++) _bed.Night.Finish(_bed.Night.Now, false, new[] { new Footprint(1, 2, 3) });
                Assert.IsTrue(_bed.Night.Skip());
            }

            Restart();
            Assert.AreEqual(NightHours.None, _bed.Night.Now);
            Assert.IsFalse(_bed.Night.CanSkip);
            Assert.AreEqual(1, _bed.Night.Prints.Count, "진 사람의 엔딩에도 발자국이 있다");
        }

        [Test]
        public void Prints_OfTheLastHour_AreKeptForTheEnding_ThroughAKill()
        {
            _bed.OpenMatch(5, 2);
            _bed.PlayToTheEnd();
            Assert.AreEqual(0, _bed.Night.Prints.Count, "6시가 아닌 판의 발자국은 남기지 않는다");
            _bed.OpenMatch(6, 2);
            int mine = 0;
            while (_bed.Play.Match.Phase != MatchPhase.Over)
            {
                if (_bed.Play.Stage == PlayStage.Aim)
                {
                    mine++;
                    if (mine == 2)
                    {
                        _bed.Open();
                        Assert.IsTrue(_bed.TryResume());
                        while (_bed.Play.Stage != PlayStage.Aim) _bed.Step();
                    }
                }

                _bed.Step();
            }

            Restart();
            Assert.Greater(mine, 1, "전제");
            Assert.AreEqual(mine * SaveBed.RunLength, _bed.Night.Prints.Count);

            // 다른 판을 쳐도 엔딩의 발자국은 그대로다
            _bed.OpenMatch(9, 3);
            _bed.PlayToTheEnd();
            Restart();
            Assert.AreEqual(mine * SaveBed.RunLength, _bed.Night.Prints.Count);
        }

        [Test]
        public void Tips_KilledOrLeftBeforeASeatIsTaken_AreToldAgain([Values(true, false)] bool isKilled)
        {
            _bed.OpenMatch(9, 7);
            while (_bed.Play.Stage != PlayStage.Seat) _bed.Step();
            _bed.Tips.Say(FirstTip.WhySit);
            Assert.IsFalse(_bed.Tips.IsTold(FirstTip.WhySit));

            // 앱을 뒤로 보내면 저장된다. 그 저장에도 아직 들지 않는다.
            _bed.Saves.Save();
            if (isKilled)
            {
                _bed.Open();
            }
            else
            {
                _bed.Tips.Withdraw();
                _bed.OpenMatch(9, 8);
                while (_bed.Play.Stage != PlayStage.Seat) _bed.Step();
                _bed.Step();
                _bed.Open();
            }

            Assert.IsFalse(_bed.Tips.IsTold(FirstTip.WhySit));
        }

        [Test]
        public void Tips_OnceASeatIsTaken_AreNotToldAgain()
        {
            _bed.OpenMatch(9, 7);
            while (_bed.Play.Stage != PlayStage.Seat) _bed.Step();
            _bed.Tips.Say(FirstTip.WhySit);
            _bed.Step();
            _bed.Open();
            Assert.IsTrue(_bed.Tips.IsTold(FirstTip.WhySit));
            Assert.IsFalse(_bed.Tips.IsTold(FirstTip.HoldToSee));
        }

        [Test]
        public void Save_OfAFullBook_IsQuick()
        {
            // 가장 무거운 저장: 발자국 400개가 판과 밤에 다 찼다
            var tooMany = Enumerable.Range(0, 1000).Select(i => new Footprint(i, i, i % 360)).ToArray();
            _bed.OpenMatch(6, 1);
            _bed.Book.AddPrints(tooMany);
            _bed.Night.Finish(6, false, _bed.Book.Prints);
            var clock = Stopwatch.StartNew();
            const int Times = 50;
            for (int i = 0; i < Times; i++)
            {
                _bed.Now += 10;
                Assert.IsTrue(_bed.Saves.Save());
            }

            // 샷마다 한 번 쓴다. 이 맥에서 한 프레임 (16.7 ms) 의 절반을 넘으면 기기에서 걸린다.
            const double Most = 8.0;
            double once = clock.Elapsed.TotalMilliseconds / Times;
            TestContext.WriteLine($"파일 {new FileInfo(_bed.MainFile).Length} 바이트, 한 번에 {once:F2} ms");
            Assert.Less(once, Most);
            _bed.Open();
            Assert.AreEqual(400, _bed.Book.Prints.Count);
            Assert.AreEqual(999, _bed.Book.Prints[399].X, "나중 것이 남는다");
        }

        [Test]
        public void Save_IntoAFolderThatCannotBeWritten_SaysSo_AndRecovers()
        {
            _bed.OpenMatch(9, 7);

            // 저장 폴더의 자리를 파일이 막고 있다: 어떤 계정으로 돌려도 쓸 수 없다
            Directory.Delete(_bed.Folder, true);
            File.WriteAllText(_bed.Folder, "막힌 자리");
            LogAssert.ignoreFailingMessages = true;
            while (_bed.Play.Match.ShotCount == 0) _bed.Step();
            Assert.IsTrue(_bed.Saves.IsFailing);
            ulong going = _bed.Play.Match.Fingerprint();

            File.Delete(_bed.Folder);
            Assert.IsTrue(_bed.Saves.Save());
            Assert.IsFalse(_bed.Saves.IsFailing);
            LogAssert.ignoreFailingMessages = false;
            _bed.Open();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(going, _bed.Play.Match.Fingerprint(), "못 쓰는 동안의 샷도 남는다");
        }

        /// <summary>둘이서는 어느 때에 떠났다 이어도 폰부터 넘긴다. 자리를 고르던 때였으면 그다음이 자리다 (허브 §10.3). 첫 샷 앞과 끝난 판은 넘길 것이 없다.</summary>
        [Test]
        public void Duo_CutInAnyStage_PassesThePhoneFirst()
        {
            var cut = new HashSet<(PlayStage, MatchPhase)>();
            _bed.OpenDuo(9, 3);
            while (_bed.Play.Stage != PlayStage.Over)
            {
                PlayStage stage = _bed.Play.Stage;
                MatchPhase phase = _bed.Play.Match.Phase;
                if (phase != MatchPhase.Over && _bed.Play.Match.ShotCount > 0 && cut.Add((stage, phase)))
                {
                    ulong before = _bed.Play.Match.Fingerprint();
                    int side = _bed.Play.Match.Shooter;
                    bool isSeating = phase == MatchPhase.Seat;
                    Restart();
                    Assert.IsTrue(_bed.TryResumeDuo());
                    MatchPlay play = _bed.Play;
                    Assert.AreEqual((PlayStage.Pass, side), (play.Stage, play.Turn), stage + " 에서 끈 판이 폰을 넘기지 않고 이어진다");
                    Assert.AreEqual(!isSeating, play.HasShot, "자리를 고를 편에게 아직 샷이 있다고 한다");
                    Assert.IsTrue(play.TakeOver());
                    Assert.AreEqual(isSeating ? PlayStage.Seat : PlayStage.Aim, play.Stage);
                    Assert.AreEqual(isSeating, play.IsBackAtSeat);
                    Assert.AreEqual(before, play.Match.Fingerprint());
                }

                _bed.Step();
            }

            Assert.IsTrue(cut.IsSupersetOf(new[] { (PlayStage.Seat, MatchPhase.Seat), (PlayStage.Roll, MatchPhase.Seat), (PlayStage.Pass, MatchPhase.Shot), (PlayStage.Aim, MatchPhase.Shot) }), string.Join(", ", cut));
        }

        private void PlayUntilMyShot()
        {
            while (!_bed.Book.HasShot) _bed.Step();
        }

        private void Restart()
        {
            _bed.Now += 10;
            _bed.Saves.Save();
            _bed.Open();
        }

        private void AssertResumes(ulong fingerprint, string where)
        {
            _bed.Open();
            Assert.IsTrue(_bed.TryResume(), where);
            Assert.AreEqual(fingerprint, _bed.Play.Match.Fingerprint(), where);
        }

        private void AssertCounted(bool isWonByMe)
        {
            Assert.AreEqual(isWonByMe, _bed.Night.MarkOf(9).IsWon);
            Assert.AreEqual(isWonByMe ? 0 : 1, _bed.Night.MarkOf(9).Losses);
            Assert.AreEqual(isWonByMe ? MatchPlay.Rival : MatchPlay.Me, _bed.Night.First);
        }

        private string Section(string id)
        {
            string text = _bed.ReadMain();
            int start = text.IndexOf("{\"_id\":\"" + id, System.StringComparison.Ordinal);
            int end = text.IndexOf("{\"_id\":", start + 1, System.StringComparison.Ordinal);
            return text.Substring(start, (end < 0 ? text.Length : end) - start);
        }

        private static ulong FindSeed(int hour, bool isWonByMe)
        {
            for (ulong seed = 1; seed < 400; seed++)
            {
                using var bed = new SaveBed();
                bed.OpenMatch(hour, seed);
                bed.PlayToTheEnd();
                if (bed.Play.Match.Winner == MatchPlay.Me == isWonByMe) return seed;
            }

            Assert.Fail("그렇게 끝나는 판이 없다");
            return 0;
        }

        private static SaveBed BedWithFirst(int first)
        {
            var bed = new SaveBed();
            if (first == MatchPlay.Rival) bed.Night.Finish(9, true, new Footprint[0]);
            return bed;
        }

        private static List<ulong> PlayWhole(int hour, ulong seed, int first)
        {
            using SaveBed bed = BedWithFirst(first);
            bed.OpenMatch(hour, seed);
            var states = new List<ulong>();
            while (bed.Play.Stage != PlayStage.Over)
            {
                Note(bed, states);
                bed.Step();
            }

            Note(bed, states);
            return states;
        }

        private static List<ulong> PlayKilled(int hour, ulong seed, int first, PlayStage target, float share, Dictionary<PlayStage, int> killed)
        {
            using SaveBed bed = BedWithFirst(first);
            bed.OpenMatch(hour, seed);
            var states = new List<ulong>();

            // 같은 샷의 같은 때에서는 한 번만 끈다. 되살아난 판은 그 때의 처음부터 다시 흐른다
            var seen = new HashSet<(int, int)>();
            while (true)
            {
                Note(bed, states);
                PlayStage stage = bed.Play.Stage;
                bool isHalfway = stage == PlayStage.Aim || stage == PlayStage.Seat || stage == PlayStage.Over || bed.Play.StageTime >= share * LengthOf(bed.Play);
                if (stage == target && isHalfway && seen.Add((bed.Play.Match.ShotCount, stage == PlayStage.Tap ? bed.Play.TapSide : 0)))
                {
                    ulong before = bed.Play.Match.Fingerprint();
                    int mine = bed.Play.Match.ScoreOf(0);
                    int theirs = bed.Play.Match.ScoreOf(1);
                    bed.Open();
                    Assert.IsTrue(bed.TryResume(), stage + " 에서 끈 판이 되살아나지 않는다");
                    Assert.AreEqual(before, bed.Play.Match.Fingerprint(), stage.ToString());
                    Assert.AreEqual(mine, bed.Play.ScoreOf(0), "보이는 점수");
                    Assert.AreEqual(theirs, bed.Play.ScoreOf(1));
                    killed[stage] = killed.TryGetValue(stage, out int count) ? count + 1 : 1;
                }

                if (bed.Play.Stage == PlayStage.Over) return states;
                bed.Step();
            }
        }

        // 구르는 동안은 샷마다 다르고 나머지는 이만큼이면 가운데쯤이다
        private static double LengthOf(MatchPlay play) => play.Stage == PlayStage.Roll ? play.Record.Duration : 0.4;

        private static void Note(SaveBed bed, List<ulong> states)
        {
            ulong now = bed.Play.Match.Fingerprint();
            if (states.Count == 0 || states[states.Count - 1] != now) states.Add(now);
        }
    }
}
