using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>옆 당구대도 언제 꺼도 같은 판이 이어진다 (M2 §7, S4). 끄는 것은 메모리를 버리고 파일에서 다시 만드는 것이다: 끄기 전에 저장할 틈을 주지 않는다 (ResumeTests 와 같다).</summary>
    public sealed class CaromResumeTests
    {
        private static readonly CaromStage[] s_soloFour = { CaromStage.Opening, CaromStage.Aim, CaromStage.Roll, CaromStage.Hush, CaromStage.Paws, CaromStage.Seat, CaromStage.RivalThink, CaromStage.RivalAim, CaromStage.RivalSeat, CaromStage.Over };
        private static readonly CaromStage[] s_soloThree = { CaromStage.Opening, CaromStage.Aim, CaromStage.Roll, CaromStage.Hush, CaromStage.RivalThink, CaromStage.RivalAim, CaromStage.Over };
        private static readonly CaromStage[] s_duoFour = { CaromStage.Opening, CaromStage.Pass, CaromStage.Aim, CaromStage.Roll, CaromStage.Hush, CaromStage.Paws, CaromStage.Seat, CaromStage.Over };
        private static readonly CaromStage[] s_duoThree = { CaromStage.Opening, CaromStage.Pass, CaromStage.Aim, CaromStage.Roll, CaromStage.Hush, CaromStage.Over };

        private CaromBed _bed;

        [SetUp]
        public void SetUp()
        {
            _bed = new CaromBed();
        }

        [TearDown]
        public void TearDown()
        {
            _bed.Dispose();
        }

        /// <summary>끄지 않고 친 판과, 한 때를 만날 때마다 끄고 켜며 친 판이 샷과 자리마다 같고, 얻은 것도 같다.</summary>
        [Test]
        public void Killed_InEveryStage_GoesOnAsTheSameMatch([Values] CaromGame game, [Values(0, 1, 2)] int rival, [Values(0f, 0.5f)] float share)
        {
            var cell = new CaromCell(game, rival, 0);

            // 까미는 한 수를 오래 본다: 판 둘이면 모든 때를 만난다
            int seeds = rival == 2 ? 1 : 3;
            CheckKills(game == CaromGame.Four ? s_soloFour : s_soloThree, share, seeds, (bed, seed, first) => bed.Open(cell, seed, first));
        }

        [Test]
        public void Duo_KilledInEveryStage_GoesOnAsTheSameMatch([Values] CaromGame game, [Values(0f, 0.5f)] float share)
        {
            var deal = new CaromDeal(game, 2, 3, 2);
            CheckKills(game == CaromGame.Four ? s_duoFour : s_duoThree, share, 3, (bed, seed, first) => bed.OpenDuo(deal, seed, first));
        }

        [Test]
        public void Killed_WhileRolling_CannotTakeTheShotBack([Values] CaromGame game)
        {
            _bed.Open(new CaromCell(game, 1, 0), 4, CaromPlay.Me);
            while (_bed.Play.Stage != CaromStage.Aim) _bed.Step();
            ulong before = _bed.Play.Match.Fingerprint();
            _bed.Step();
            Assert.AreEqual(CaromStage.Roll, _bed.Play.Stage);
            ulong after = _bed.Play.Match.Fingerprint();
            Assert.AreNotEqual(before, after);

            // 한 틱도 흐르기 전에 끈다
            _bed.Restart();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(after, _bed.Play.Match.Fingerprint());
            Assert.AreEqual(1, _bed.Play.Match.ShotCount);
            Assert.AreNotEqual(CaromStage.Roll, _bed.Play.Stage);
        }

        /// <summary>판을 끝낸 샷이 구르는 동안 꺼도 구슬은 한 번, 다음에 먼저 칠 쪽도 한 번 적힌다.</summary>
        [Test]
        public void LastShot_KilledWhileItRolls_GivesTheBeadOnce([Values] CaromGame game, [Values(true, false)] bool isWonByMe)
        {
            var cell = new CaromCell(game, 0, 0);
            var next = new CaromCell(game, 0, 1);
            _bed.Open(cell, FindSeed(cell, isWonByMe), CaromPlay.Me);
            int writes = CountWritesOfTheLastShot();
            Assert.AreEqual(1, writes, "판과 구슬이 한 번의 쓰기가 아니다");
            Assert.AreEqual(CaromStage.Roll, _bed.Play.Stage);
            for (int i = 0; i < 3; i++)
            {
                _bed.Restart();
                AssertCounted(cell, next, isWonByMe);
                Assert.IsTrue(_bed.TryResume(), "결과를 아직 못 봤다");
                Assert.AreEqual(CaromStage.Over, _bed.Play.Stage);
                Assert.AreEqual(isWonByMe, _bed.Book.Solo.IsBeadNew, "처음 얻은 구슬이라는 것도 남는다");
                _bed.Keeper.Reopen();
            }

            _bed.Keeper.Leave();
            _bed.Restart();
            Assert.IsNull(_bed.Book.Solo, "다 본 판이 남았다");
            AssertCounted(cell, next, isWonByMe);
            if (!isWonByMe) return;

            // 얻은 칸을 다시 이겨도 새 구슬이 아니다
            _bed.Open(cell, FindSeed(cell, true), CaromPlay.Me);
            _bed.PlayToTheEnd();
            Assert.IsFalse(_bed.Book.Solo.IsBeadNew);
            AssertCounted(cell, next, true);
        }

        [Test]
        public void Three_SeatTakenWhileAiming_IsWrittenOnlyWithTheShot()
        {
            _bed.Open(new CaromCell(CaromGame.Three, 0, 0), 3, CaromPlay.Me);
            while (_bed.Play.Stage != CaromStage.Aim) _bed.Step();
            string before = _bed.Saved.ReadMain();
            int old = _bed.Play.Match.SeatOf(CaromPlay.Me);
            int other = Enumerable.Range(0, _bed.Play.Setup.Table.SeatCount).First(_bed.Play.CanMoveTo);
            Assert.IsTrue(_bed.Play.Sit(other));
            Assert.AreEqual(before, _bed.Saved.ReadMain());
            _bed.Restart();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(old, _bed.Play.Match.SeatOf(CaromPlay.Me), "아직 친 것이 아니라 옮기기 앞이다");
            while (_bed.Play.Stage != CaromStage.Aim) _bed.Step();
            _bed.Play.Sit(other);
            Assert.IsTrue(_bed.Play.Shoot(0.5));
            _bed.Restart();
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(other, _bed.Play.Match.SeatOf(CaromPlay.Me));
        }

        /// <summary>둘이서는 혼자의 것을 아무것도 건드리지 않는다. 밤과 하던 밤 판도 그대로다.</summary>
        [Test]
        public void Duo_LeavesEverythingElseAlone([Values] CaromGame game)
        {
            SaveBed saved = _bed.Saved;
            saved.Night.Finish(9, true, new Footprint[0]);
            saved.OpenMatch(10, 5);
            saved.OpenDuo(9, 3);
            _bed.Open(new CaromCell(game, 0, 0), 7, CaromPlay.Me);
            while (_bed.Play.Match.ShotCount < 2) _bed.Step();
            ulong solo = _bed.Play.Match.Fingerprint();
            string[] others = Others();
            int longest = _bed.Book.LongestIn(game);
            int first = _bed.Book.FirstIn(game);

            _bed.OpenDuo(new CaromDeal(game, 2, 2, 3), 8, CaromPlay.Me);
            _bed.PlayToTheEnd();
            int winner = _bed.Play.Match.Winner;
            _bed.Restart();
            CollectionAssert.AreEqual(others, Others());
            Assert.AreEqual((longest, first), (_bed.Book.LongestIn(game), _bed.Book.FirstIn(game)));
            Assert.AreEqual(1 - winner, _bed.Book.DuoFirst, "진 쪽이 먼저 친다");
            Assert.IsFalse(Enumerable.Range(0, CaromCell.Count).Any(i => _bed.Book.HasBead(CaromCell.At(game, i))));
            Assert.IsFalse(_bed.Book.IsThreeTold, "둘이서는 쿠션 셋을 제 손으로 골랐다");

            // 결과를 보고 떠나면 혼자 하던 판이 다시 앞에 온다
            Assert.IsTrue(_bed.Book.Latest.IsDuo);
            Assert.IsTrue(_bed.TryResume());
            _bed.Keeper.Leave();
            _bed.Restart();
            Assert.IsNull(_bed.Book.Duo);
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(solo, _bed.Play.Match.Fingerprint());
        }

        [Test]
        public void Leave_InTheMiddle_KeepsTheMatch_ButALeftDuoDoesNotOpenByItself([Values(true, false)] bool isDuo)
        {
            if (isDuo) _bed.OpenDuo(new CaromDeal(CaromGame.Four, 4, 4, 2), 8, CaromPlay.Me);
            else _bed.Open(new CaromCell(CaromGame.Four, 1, 0), 8, CaromPlay.Me);
            while (_bed.Play.Match.ShotCount < 2) _bed.Step();
            ulong left = _bed.Play.Match.Fingerprint();
            _bed.Keeper.Leave();
            _bed.Restart();
            Assert.AreEqual(isDuo, _bed.Book.Latest == null);
            CaromGoing going = isDuo ? _bed.Book.Duo : _bed.Book.Solo;
            Assert.IsTrue(going.IsUnfinished);
            Assert.IsTrue(_bed.TryResume(going));
            Assert.AreEqual(left, _bed.Play.Match.Fingerprint());
        }

        [Test]
        public void Killed_AtEveryPointOfAWrite_KeepsTheMatchBeforeOrAfter()
        {
            _bed.Open(new CaromCell(CaromGame.Four, 0, 0), 6, CaromPlay.Me);
            while (_bed.Play.Match.ShotCount < 2) _bed.Step();
            SaveBed saved = _bed.Saved;
            string old = saved.ReadMain();
            ulong before = _bed.Play.Match.Fingerprint();
            while (_bed.Play.Match.Fingerprint() == before) _bed.Step();
            string fresh = saved.ReadMain();
            ulong after = _bed.Play.Match.Fingerprint();
            foreach (int written in new[] { 0, 1, fresh.Length / 2, fresh.Length })
            {
                saved.Wipe();
                File.WriteAllText(saved.MainFile, old);
                File.WriteAllText(saved.TempFile, fresh.Substring(0, written));
                AssertResumes(before, "옆에 쓰던 중 " + written);
            }

            saved.Wipe();
            File.WriteAllText(saved.BackupFile, old);
            File.WriteAllText(saved.TempFile, fresh);
            AssertResumes(before, "앞의 것을 옮긴 뒤");
            saved.Wipe();
            File.WriteAllText(saved.BackupFile, old);
            File.WriteAllText(saved.MainFile, fresh);
            AssertResumes(after, "다 쓴 뒤");
        }

        /// <summary>디스크가 차서 못 쓰는 동안 이긴 판의 구슬은 다시 쓸 수 있게 되면 한 번 남고, 그 전에 꺼지면 판도 구슬도 없던 때로 돌아간다 (반쪽은 없다).</summary>
        [Test]
        public void Save_IntoAFolderThatCannotBeWritten_KeepsMatchAndBeadTogether([Values(true, false)] bool isKilledBefore)
        {
            var cell = new CaromCell(CaromGame.Four, 0, 0);
            SaveBed saved = _bed.Saved;
            _bed.Open(cell, FindSeed(cell, true), CaromPlay.Me);
            ulong opened = _bed.Play.Match.Fingerprint();
            string kept = saved.Folder + ".kept";
            Directory.Move(saved.Folder, kept);
            File.WriteAllText(saved.Folder, "막힌 자리");
            LogAssert.ignoreFailingMessages = true;
            _bed.PlayToTheEnd();
            Assert.IsTrue(saved.Saves.IsFailing);
            ulong over = _bed.Play.Match.Fingerprint();
            File.Delete(saved.Folder);
            Directory.Move(kept, saved.Folder);

            // 앱이 뒤로 물러날 때 한 번 더 쓴다
            if (!isKilledBefore) Assert.IsTrue(saved.Saves.Save());
            LogAssert.ignoreFailingMessages = false;
            _bed.Restart();
            Assert.AreEqual(!isKilledBefore, _bed.Book.HasBead(cell));
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(isKilledBefore ? opened : over, _bed.Play.Match.Fingerprint());
        }

        [Test]
        public void ThreeCushions_AreToldUntilMyFirstShotInSuchAMatch()
        {
            _bed.Open(new CaromCell(CaromGame.Three, 0, 0), 2, CaromPlay.Me);
            while (_bed.Play.Match.ShotCount < 1) _bed.Step();
            Assert.IsFalse(_bed.Book.IsThreeTold, "모찌의 판은 쿠션 둘이다");
            _bed.Open(new CaromCell(CaromGame.Three, 1, 0), 2, CaromPlay.Me);
            Assert.IsFalse(_bed.Book.IsThreeTold);
            while (_bed.Play.Match.ShotCount < 1) _bed.Step();
            _bed.Restart();
            Assert.IsTrue(_bed.Book.IsThreeTold);
        }

        /// <summary>폰은 치는 쪽이 바뀔 때만 넘긴다: 이어 치는 동안은 안 묻는다. 껐다 켜면 이어 치던 때라도 누구 차례인지부터 묻는다 (M2 §5.11).</summary>
        [Test]
        public void Duo_AsksForThePhone_WhenTheTurnChanges_AndAfterARestart([Values] CaromGame game)
        {
            _bed.OpenDuo(new CaromDeal(game, 6, 6, 2), 3, CaromPlay.Me);
            int last = CaromMatch.NoSide;
            int kept = 0;
            for (int turn = 0; turn < 30 && _bed.Play.Stage != CaromStage.Over; turn++)
            {
                while (_bed.Play.Stage != CaromStage.Pass && _bed.Play.Stage != CaromStage.Aim && _bed.Play.Stage != CaromStage.Over) _bed.Step();
                if (_bed.Play.Stage == CaromStage.Over) break;
                int shooter = _bed.Play.Match.Shooter;
                Assert.AreEqual(shooter != last, _bed.Play.Stage == CaromStage.Pass, "샷 " + _bed.Play.Match.ShotCount);
                if (shooter == last)
                {
                    kept++;
                    _bed.Restart();
                    Assert.IsTrue(_bed.TryResume());
                    Assert.AreEqual(CaromStage.Pass, _bed.Play.Stage);
                }

                last = shooter;
                while (_bed.Play.Stage != CaromStage.Roll) _bed.Step();
            }

            Assert.Greater(kept, 0, "전제: 이어 친 샷이 있다");
        }

        // 둘이서는 누가 폰을 들고 있는지 모르니 늘 넘기기부터다. 자리를 고르던 때였으면 그다음이 자리다 (M2 §5.11). 첫 샷 앞과 끝난 판은 넘길 것이 없다.
        private static void AssertPhoneComesFirst(CaromPlay play, CaromStage killedIn)
        {
            bool isSeating = play.Match.Phase == CaromPhase.Seat;
            if (!play.IsDuo)
            {
                Assert.AreEqual(isSeating && play.Match.Shooter == CaromPlay.Me, play.IsBackAtSeat, killedIn.ToString());
                return;
            }

            if (play.Match.Phase == CaromPhase.Over || play.Match.ShotCount == 0) return;
            Assert.AreEqual(CaromStage.Pass, play.Stage, killedIn + " 에서 끈 판이 폰을 넘기지 않고 이어진다");
            Assert.IsTrue(play.TakeOver());
            Assert.AreEqual(isSeating ? CaromStage.Seat : CaromStage.Aim, play.Stage, killedIn.ToString());
            Assert.AreEqual(isSeating, play.IsBackAtSeat);
        }

        private delegate void Opener(CaromBed bed, ulong seed, int first);

        private static void CheckKills(CaromStage[] stages, float share, int seeds, Opener open)
        {
            var killed = new Dictionary<CaromStage, int>();
            for (ulong seed = 1; seed <= (ulong)seeds; seed++)
            {
                for (int first = 0; first < CaromMatch.Sides; first++)
                {
                    List<ulong> whole = Play(open, seed, first, null, 0f, killed, out string book);
                    foreach (CaromStage stage in stages)
                    {
                        CollectionAssert.AreEqual(whole, Play(open, seed, first, stage, share, killed, out string after), stage + ", 씨앗 " + seed + ", 먼저 " + first);
                        Assert.AreEqual(book, after, "얻은 것: " + stage + ", 씨앗 " + seed);
                    }
                }
            }

            foreach (CaromStage stage in stages) Assert.Greater(killed.TryGetValue(stage, out int count) ? count : 0, 0, stage + " 에서는 꺼 보지 못했다");
            TestContext.WriteLine(string.Join(", ", killed.Select(pair => pair.Key + " " + pair.Value)));
        }

        /// <param name="target">만날 때마다 끌 때. null 이면 끄지 않는다.</param>
        /// <param name="book">판을 떠난 뒤 저장 섹션의 글: 구슬, 가장 긴 이어 치기, 다음에 먼저 칠 쪽.</param>
        private static List<ulong> Play(Opener open, ulong seed, int first, CaromStage? target, float share, Dictionary<CaromStage, int> killed, out string book)
        {
            using var bed = new CaromBed();
            open(bed, seed, first);
            var states = new List<ulong>();

            // 같은 샷의 같은 때에서는 한 번만 끈다. 되살아난 판은 그 때의 처음부터 다시 흐른다.
            var seen = new HashSet<int>();
            while (true)
            {
                ulong now = bed.Play.Match.Fingerprint();
                if (states.Count == 0 || states[states.Count - 1] != now) states.Add(now);
                CaromStage stage = bed.Play.Stage;
                bool isWaiting = stage == CaromStage.Aim || stage == CaromStage.Seat || stage == CaromStage.Pass || stage == CaromStage.Over;

                // 상대의 생각은 답이 나오는 대로 끝난다: 가운데가 없다
                double length = stage == CaromStage.Roll ? bed.Play.Match.LastShot.Ticks * bed.Play.Setup.TickTime : stage == CaromStage.RivalThink ? 0.0 : 0.3;
                if (stage == target && (isWaiting || bed.Play.StageTime >= share * length) && seen.Add(bed.Play.Match.ShotCount))
                {
                    (int, int) scores = (bed.Play.Match.ScoreOf(0), bed.Play.Match.ScoreOf(1));
                    bed.Restart();
                    Assert.IsTrue(bed.TryResume(), stage + " 에서 끈 판이 되살아나지 않는다");
                    bed.Keeper.Reopen();

                    // 삼구의 상대가 겨누며 옮긴 자리는 샷과 함께 적힌다 (M2 §7). 되살리면 옮기기 바로 앞이고, 같은 자리로 다시 옮긴다.
                    if (stage == CaromStage.RivalAim && bed.Play.Setup.Game == CaromGame.Three && now != bed.Play.Match.Fingerprint())
                    {
                        states.RemoveAt(states.Count - 1);
                        now = states[states.Count - 1];
                    }

                    Assert.AreEqual(now, bed.Play.Match.Fingerprint(), stage.ToString());
                    AssertPhoneComesFirst(bed.Play, stage);
                    Assert.AreEqual(scores, (bed.Play.ScoreOf(0), bed.Play.ScoreOf(1)), "보이는 점수");
                    killed[stage] = killed.TryGetValue(stage, out int count) ? count + 1 : 1;
                }

                if (bed.Play.Stage == CaromStage.Over) break;
                bed.Step();
            }

            bed.Keeper.Leave();
            book = bed.Book.CaptureState();
            return states;
        }

        // 마지막 샷을 치는 걸음에 저장 파일이 몇 번 바뀌나. 백업은 늘 바로 앞의 파일이라, 한 번이면 백업이 치기 앞의 글이다.
        private int CountWritesOfTheLastShot()
        {
            SaveBed saved = _bed.Saved;
            while (true)
            {
                saved.Now++;
                string before = saved.ReadMain();
                _bed.Step();
                if (_bed.Play.Match.Phase == CaromPhase.Over) return File.ReadAllText(saved.BackupFile) == before ? 1 : 2;
            }
        }

        private string[] Others()
        {
            SaveBed saved = _bed.Saved;
            return new ISaveable[] { saved.Night, saved.Book, saved.Duo, saved.OneShots, saved.Looks, saved.Tips }.Select(section => section.CaptureState()).ToArray();
        }

        private void AssertResumes(ulong fingerprint, string where)
        {
            _bed.Restart();
            Assert.IsTrue(_bed.TryResume(), where);
            Assert.AreEqual(fingerprint, _bed.Play.Match.Fingerprint(), where);
        }

        private void AssertCounted(CaromCell cell, CaromCell next, bool isWonByMe)
        {
            Assert.AreEqual(isWonByMe, _bed.Book.HasBead(cell));
            Assert.AreEqual(isWonByMe, _bed.Book.IsOpen(next));
            Assert.AreEqual(isWonByMe ? CaromPlay.Rival : CaromPlay.Me, _bed.Book.FirstIn(cell.Game));
            Assert.AreEqual(isWonByMe ? 1 : 0, Enumerable.Range(0, CaromCell.Count).Count(i => _bed.Book.HasBead(CaromCell.At(cell.Game, i))));
        }

        private static ulong FindSeed(CaromCell cell, bool isWonByMe)
        {
            for (ulong seed = 1; seed < 400; seed++)
            {
                using var bed = new CaromBed();
                bed.Open(cell, seed, CaromPlay.Me);
                bed.PlayToTheEnd();
                if (bed.Play.Match.Winner == CaromPlay.Me == isWonByMe) return seed;
            }

            Assert.Fail("그렇게 끝나는 판이 없다");
            return 0;
        }
    }
}
