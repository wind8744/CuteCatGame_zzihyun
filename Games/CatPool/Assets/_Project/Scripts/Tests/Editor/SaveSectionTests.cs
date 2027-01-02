using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 저장 섹션 일곱 (허브 §17, M2 §7). 깨진 경우를 먼저 본다: 빈 파일, 잘린 파일, 엉뚱한 글, 더 새 버전, 쓸 수 없는 값. 실제 저장 폴더는 쓰지 않는다.
    /// </summary>
    public sealed class SaveSectionTests
    {
        // 이 글은 저장 파일의 형식이다. 바뀌었다면 이미 깔린 게임의 진행을 읽을 수 있는지부터 따진다 (버전을 올리고 옮기는 길을 만든다).
        private const string Golden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSave.json";
        private const string OlderGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveS5a.json";

        // S9 가 둘이서의 섹션을 더하기 앞의 저장
        private const string WithoutDuoGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveS8.json";

        // 끝난 판이 밤을 옮겼는지를 적기 앞의 저장
        private const string WithoutMovedGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveS10.json";

        // 옆 당구대의 섹션을 더하기 앞, M1 이 만든 저장
        private const string WithoutCaromGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveM1.json";
        private const int GoldenDay = 9861;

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

        [Test]
        public void Save_WholeFile_MatchesTheGoldenText()
        {
            WriteGolden();

            Assert.AreEqual(File.ReadAllText(Golden).TrimEnd(), _bed.ReadMain());
        }

        [TestCase(Golden)]
        [TestCase(WithoutCaromGolden)]
        [TestCase(WithoutMovedGolden)]
        public void Load_GoldenFile_RestoresEverything(string golden)
        {
            Directory.CreateDirectory(_bed.Folder);
            File.Copy(golden, _bed.MainFile);
            _bed.Open();

            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.IsTrue(_bed.Night.MarkOf(9).IsWon && _bed.Night.MarkOf(9).IsHardWon);
            Assert.IsTrue(_bed.Night.MarkOf(10).IsSkipped);
            Assert.AreEqual(3, _bed.Night.MarkOf(10).Losses);
            Assert.AreEqual(1, _bed.Night.MarkOf(6).Losses);
            Assert.AreEqual(11, _bed.Night.Now);
            Assert.AreEqual(MatchPlay.Me, _bed.Night.First);
            Assert.IsTrue(_bed.Night.IsEndingSeen);
            CollectionAssert.AreEqual(new[] { new Footprint(500, 40, 90), new Footprint(480, 1100, 359) }, _bed.Night.Prints);
            Assert.AreEqual(9, _bed.Book.Hour);
            Assert.IsFalse(_bed.Book.HasMoved);
            CollectionAssert.AreEqual(new[] { new Footprint(12, 34, 56) }, _bed.Book.Prints);
            Assert.IsTrue(_bed.OneShots.MarkOf(1).IsSolved);
            Assert.AreEqual(2, _bed.OneShots.MarkOf(1).Tries);
            Assert.IsFalse(_bed.OneShots.MarkOf(36).IsSolved);
            Assert.IsTrue(_bed.OneShots.MarkOfDay(GoldenDay).IsSolved);
            Assert.AreEqual((FurChoice.Tuxedo, ChalkChoice.Orange, ClothChoice.DawnViolet), (_bed.Looks.Fur, _bed.Looks.Chalk, _bed.Looks.Cloth));
            Assert.IsTrue(_bed.Tips.IsTold(FirstTip.HoldToSee) && !_bed.Tips.IsTold(FirstTip.WhySit));

            // 하던 판까지 이어진다
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(PlayStage.Seat, _bed.Play.Stage);
            Assert.AreEqual(1, _bed.Play.ScoreOf(MatchPlay.Rival));
            Assert.AreEqual(1.0 / 3.0, _bed.Play.Match.Balls.X(BallSet.Cue));
            Assert.AreEqual(ulong.MaxValue, _bed.Play.Match.Seed);

            // 둘이서 하던 판은 따로 있다
            Assert.AreEqual((3, MatchPlay.Rival, true), (_bed.Duo.Hour, _bed.Duo.First, _bed.Duo.IsOpen));
            Assert.IsTrue(_bed.TryResumeDuo());
            Assert.AreEqual((PlayStage.Pass, MatchPlay.Rival), (_bed.Play.Stage, _bed.Play.Turn));
            Assert.AreEqual(2, _bed.Play.ScoreOf(MatchPlay.Me));

            // 옆 당구대의 것은 M2 의 저장에만 있다
            Assert.AreEqual(golden == Golden, _bed.Carom.Solo != null);
            if (golden != Golden) return;
            Assert.IsTrue(_bed.Carom.HasBead(new CaromCell(CaromGame.Four, 0, 0)) && !_bed.Carom.HasBead(new CaromCell(CaromGame.Three, 0, 0)));
            Assert.IsTrue(_bed.Carom.IsTaught(CaromGame.Four) && !_bed.Carom.IsTaught(CaromGame.Three));
            Assert.AreEqual(new CaromCell(CaromGame.Four, 1, 1), _bed.Carom.Solo.Cell);
            Assert.AreEqual(new CaromDeal(CaromGame.Four, 4, 4, 2), _bed.Carom.Solo.Deal);
            Assert.AreEqual((CaromPhase.Seat, ulong.MaxValue, 1.0 / 3.0), (_bed.Carom.Solo.State.Phase, _bed.Carom.Solo.State.Seed, _bed.Carom.Solo.State.Xs[0]));
            Assert.AreEqual(new CaromDeal(CaromGame.Three, 2, 6, 3), _bed.Carom.Duo.Deal);
            Assert.AreEqual(1, _bed.Carom.Duo.State.Scores[1]);
            Assert.AreSame(_bed.Carom.Duo, _bed.Carom.Latest, "나중에 하던 판");
        }

        [TestCase(OlderGolden)]
        [TestCase(WithoutDuoGolden)]
        public void Load_FileFromBeforeTheDuo_KeepsTheNightAndTheMatch(string golden)
        {
            Directory.CreateDirectory(_bed.Folder);
            File.Copy(golden, _bed.MainFile);
            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.AreEqual((false, false, MatchPlay.Me), (_bed.Duo.HasMatch, _bed.Duo.IsOpen, _bed.Duo.First));
            string night = _bed.Night.CaptureState();
            string match = _bed.Book.CaptureState();

            // 둘이서 한 판을 다 치고 다시 켜도 밤과 하던 판이 글자까지 그대로다
            _bed.OpenDuo(6, 4);
            _bed.PlayToTheEnd();
            int winner = _bed.Play.Match.Winner;
            _bed.Open();
            Assert.AreEqual(night, _bed.Night.CaptureState());
            Assert.AreEqual(match, _bed.Book.CaptureState());
            Assert.AreEqual(1 - winner, _bed.Duo.First, "진 쪽이 먼저 친다");
            Assert.IsTrue(_bed.TryResume());
        }

        [Test]
        public void Duo_LeftAndFinished_IsClearedButKeepsWhoGoesFirst()
        {
            _bed.OpenDuo(9, 1);
            Assert.IsTrue(_bed.Duo.IsOpen);
            _bed.Duo.Leave();
            Assert.AreEqual((false, true), (_bed.Duo.IsOpen, _bed.Duo.IsUnfinished), "하던 판은 남는다");
            _bed.PlayToTheEnd();
            int first = _bed.Duo.First;
            Assert.AreEqual(1 - _bed.Play.Match.Winner, first);
            _bed.Duo.Leave();
            Assert.IsFalse(_bed.Duo.HasMatch);
            _bed.Saves.Save();
            _bed.Open();
            Assert.AreEqual((false, first), (_bed.Duo.HasMatch, _bed.Duo.First));
            _bed.OpenDuo(9, 2);
            Assert.AreEqual(first, _bed.Play.Match.Shooter);
        }

        [TestCase("\"_first\":1,", "")]
        [TestCase("\"_first\":1,", "\"_first\":2,")]
        [TestCase("\"_open\":1,", "")]
        [TestCase("\"_open\":1,", "\"_open\":7,")]
        [TestCase("\"_match\":", "\"_mitch\":")]
        [TestCase("\"_hour\":3,", "\"_hour\":7,")]
        [TestCase("\"_phase\":0,", "")]
        [TestCase("\"_seats\":[1,4],", "\"_seats\":[],")]
        [TestCase("{\"_on\":1,", "{")]
        public void Duo_UnusableValues_ThrowAndLeaveTheStateAlone(string good, string bad)
        {
            WriteGolden();
            string json = _bed.Duo.CaptureState();
            string broken = json.Replace(good, bad);
            Assert.AreNotEqual(json, broken, "전제: " + json);
            _bed.OpenDuo(11, 2);

            Assert.Throws<FormatException>(() => _bed.Duo.RestoreState(DuoBook.Version, broken));

            Assert.AreEqual(11, _bed.Duo.Hour);
            Assert.AreEqual(2UL, _bed.Duo.State.Seed);
        }

        [Test]
        public void Open_WithoutFile_IsTheFirstRunAndWritesNothing()
        {
            Assert.AreEqual(NightHours.First, _bed.Night.Now);
            Assert.AreEqual(MatchPlay.Me, _bed.Night.First);
            Assert.IsFalse(_bed.Book.HasMatch);
            Assert.AreEqual(FurChoice.Cheese, _bed.Looks.Fur);
            Assert.IsFalse(File.Exists(_bed.MainFile));
        }

        // 빈 파일, 잘린 파일, 엉뚱한 글. 백업은 바로 앞의 샷이라 잃는 것이 샷 하나다.
        [TestCase("")]
        [TestCase("{\"_formatVersion\":1,\"_sec")]
        [TestCase("null")]
        [TestCase("고양이가 키보드를 밟았다")]
        [TestCase("[1,2,3]")]
        [TestCase("\0\0\0\0")]
        public void Load_BrokenMainWithBackup_GoesOnFromTheSaveBefore(string broken)
        {
            ulong before = SaveTwoStates();
            File.WriteAllText(_bed.MainFile, broken);

            LogAssert.Expect(LogType.Error, new Regex("Corrupt"));
            _bed.Open();

            Assert.AreEqual(SaveLoadProblem.UsedBackup, _bed.Saves.LoadProblem);
            Assert.IsTrue(_bed.Night.MarkOf(9).IsWon);
            Assert.IsTrue(_bed.TryResume());
            Assert.AreEqual(before, _bed.Play.Match.Fingerprint());
            _bed.PlayToTheEnd();
            Assert.IsTrue(_bed.HasFileWith(broken), "깨진 원본이 사라졌다");
        }

        [Test]
        public void Load_MainCutAtAnyLength_NeverThrowsAndKeepsTheOriginal()
        {
            ulong before = SaveTwoStates();
            string whole = _bed.ReadMain();
            string backup = File.ReadAllText(_bed.BackupFile);
            LogAssert.ignoreFailingMessages = true;
            for (int length = 0; length < whole.Length; length += 23)
            {
                string cut = whole.Substring(0, length);
                _bed.Wipe();
                File.WriteAllText(_bed.MainFile, cut);
                File.WriteAllText(_bed.BackupFile, backup);
                _bed.Open();
                Assert.IsTrue(_bed.TryResume(), "잘린 길이 " + length);
                Assert.AreEqual(before, _bed.Play.Match.Fingerprint(), "잘린 길이 " + length);
                _bed.Now += 10;
                _bed.Saves.Save();
                Assert.IsTrue(_bed.HasFileWith(cut), "원본이 사라졌다. 길이 " + length);
            }
        }

        [Test]
        public void Load_BothFilesBroken_StartsFreshAndKeepsBothOriginals()
        {
            const string Cut = "{\"_formatVersion\":1,\"_sec";
            SaveTwoStates();
            File.WriteAllText(_bed.MainFile, Cut);
            File.WriteAllText(_bed.BackupFile, "xx");
            LogAssert.ignoreFailingMessages = true;
            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.Damaged, _bed.Saves.LoadProblem);
            Assert.AreEqual(NightHours.First, _bed.Night.Now);
            Assert.IsFalse(_bed.TryResume());
            _bed.OpenMatch(9, 1);
            Assert.IsTrue(_bed.HasFileWith(Cut) && _bed.HasFileWith("xx"));
            _bed.Open();
            Assert.IsTrue(_bed.TryResume());
        }

        [Test]
        public void Load_NewerFormat_StartsFreshAndTheNewerFileSurvivesSaving()
        {
            const string Newer = "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}";
            SaveTwoStates();
            File.WriteAllText(_bed.MainFile, Newer);
            LogAssert.ignoreFailingMessages = true;
            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.NewerVersion, _bed.Saves.LoadProblem);
            _bed.OpenMatch(9, 1);
            Assert.IsTrue(_bed.HasFileWith(Newer), "더 새 버전의 저장을 덮었다");
        }

        // 섹션 하나가 비었거나, 잘렸거나, 엉뚱한 글이거나, 더 새 버전이어도 나머지 여섯은 살고 원본은 남는다
        [Test]
        public void Load_OneUnusableSection_KeepsTheOthersAndTheOriginal(
            [Values(NightBook.SectionId, MatchBook.SectionId, OneShotBook.SectionId, LooksChoice.SectionId, FirstTips.SectionId, DuoBook.SectionId, CaromBook.SectionId)] string section,
            [Values("{}", "{\\\"_hour\\\":9,\\\"_se", "야옹", "newer")] string broken)
        {
            bool isNewer = broken == "newer";
            WriteGolden();
            string text = _bed.ReadMain();
            string pattern = "(\"_id\":\"" + section + "\",\"_version\":)1,\"_json\":\"((?:[^\"\\\\]|\\\\.)*)\"}";
            string bad = Regex.Replace(text, pattern, match => match.Groups[1].Value + (isNewer ? "7,\"_json\":\"" + match.Groups[2].Value : "1,\"_json\":\"" + broken) + "\"}");
            Assert.AreNotEqual(text, bad, "전제: 섹션을 바꿨다");
            _bed.Wipe();
            File.WriteAllText(_bed.MainFile, bad);
            LogAssert.ignoreFailingMessages = true;

            _bed.Open();
            Assert.AreEqual(isNewer ? SaveLoadProblem.NewerVersion : SaveLoadProblem.Damaged, _bed.Saves.LoadProblem);
            Assert.AreEqual(section != NightBook.SectionId, _bed.Night.MarkOf(9).IsWon);
            Assert.AreEqual(section != MatchBook.SectionId, _bed.Book.HasMatch);
            Assert.AreEqual(section != OneShotBook.SectionId, _bed.OneShots.MarkOf(1).IsSolved);
            Assert.AreEqual(section != LooksChoice.SectionId, _bed.Looks.Fur == FurChoice.Tuxedo);
            Assert.AreEqual(section != FirstTips.SectionId, _bed.Tips.IsTold(FirstTip.HoldToSee));
            Assert.AreEqual(section != DuoBook.SectionId, _bed.Duo.HasMatch);
            Assert.AreEqual(section != CaromBook.SectionId, _bed.Carom.HasBead(new CaromCell(CaromGame.Four, 0, 0)) && _bed.Carom.Duo != null);
            Assert.AreEqual(section != MatchBook.SectionId, _bed.TryResume());

            if (_bed.Play == null) _bed.OpenMatch(9, 1);
            _bed.PlayToTheEnd();
            Assert.IsTrue(_bed.HasFileWith(bad), "읽지 못한 섹션이 든 원본을 덮었다");
        }

        [TestCase("{}")]
        [TestCase("{\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[],\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[],\"_first\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[],\"_first\":2,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[],\"_first\":0,\"_ending\":3,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[{\"_hour\":9}],\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[{\"_hour\":7,\"_won\":1,\"_skipped\":0,\"_hard\":0,\"_losses\":0}],\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[{\"_hour\":11,\"_won\":1,\"_skipped\":1,\"_hard\":0,\"_losses\":0}],\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[{\"_hour\":11,\"_won\":0,\"_skipped\":0,\"_hard\":0,\"_losses\":-1}],\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[{\"_hour\":11,\"_won\":0,\"_skipped\":0,\"_hard\":0,\"_losses\":1000}],\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        [TestCase("{\"_hours\":[{\"_hour\":11,\"_won\":1,\"_skipped\":0,\"_hard\":0,\"_losses\":0},{\"_hour\":11,\"_won\":1,\"_skipped\":0,\"_hard\":0,\"_losses\":0}],\"_first\":0,\"_ending\":0,\"_prints\":[]}")]
        public void Night_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.Night.Finish(9, true, new Footprint[0]);

            Assert.Throws<FormatException>(() => _bed.Night.RestoreState(NightBook.Version, json));

            Assert.IsTrue(_bed.Night.MarkOf(9).IsWon);
            Assert.IsFalse(_bed.Night.MarkOf(11).IsPassed);
        }

        // 발자국은 엔딩의 그림일 뿐이다. 그것 때문에 열 시각의 기록을 잃지 않는다.
        [TestCase(",\"_prints\":[500,40,90]", "")]
        [TestCase("[500,40,90]", "[1,2]")]
        [TestCase("[500,40,90]", "[1,2,360]")]
        [TestCase("[500,40,90]", "[-1,2,3]")]
        [TestCase("[500,40,90]", "[500,40,90,1,99999,3]")]
        public void Night_UnusablePrints_AreDroppedAndTheNightStays(string good, string bad)
        {
            _bed.Night.Finish(9, true, new Footprint[0]);
            _bed.Night.Finish(6, false, new[] { new Footprint(500, 40, 90) });
            _bed.Night.SeeEnding();
            _bed.Saves.Save();
            string whole = _bed.ReadMain();
            string broken = whole.Replace(good.Replace("\"", "\\\""), bad.Replace("\"", "\\\""));
            Assert.AreNotEqual(whole, broken, "전제");
            _bed.Wipe();
            File.WriteAllText(_bed.MainFile, broken);

            LogAssert.Expect(LogType.Warning, new Regex("발자국"));
            _bed.Open();

            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.IsTrue(_bed.Night.MarkOf(9).IsWon && _bed.Night.IsEndingSeen);
            Assert.AreEqual(1, _bed.Night.MarkOf(6).Losses);
            Assert.AreEqual(0, _bed.Night.Prints.Count);
        }

        [Test]
        public void Match_UnusablePrints_AreDroppedAndTheMatchGoesOn()
        {
            WriteGolden();
            string broken = _bed.Book.CaptureState().Replace("[12,34,56]", "[12,34]");
            LogAssert.Expect(LogType.Warning, new Regex("발자국"));
            _bed.Book.RestoreState(MatchBook.Version, broken);
            Assert.AreEqual(9, _bed.Book.Hour);
            Assert.AreEqual(0, _bed.Book.Prints.Count);
            Assert.IsTrue(_bed.TryResume());
        }

        // S5b 가 두 키를 더하기 앞의 저장
        [Test]
        public void Load_FileWithoutTheNewerKeys_RestoresEverything()
        {
            Directory.CreateDirectory(_bed.Folder);
            File.Copy(OlderGolden, _bed.MainFile);
            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.IsFalse(_bed.Book.IsHard);
            Assert.IsTrue(_bed.Book.HasShot, "발자국이 있으니 내가 친 판이다");
            Assert.IsTrue(_bed.TryResume());
        }

        // 하던 판의 글에서 키 하나를 빼거나 값 하나를 망가뜨린다
        [TestCase("\"_hour\":9,", "")]
        [TestCase("\"_hour\":9,", "\"_hour\":8,")]
        [TestCase("\"_seed\":\"18446744073709551615\",", "")]
        [TestCase("\"_seed\":\"18446744073709551615\",", "\"_seed\":\"-4\",")]
        [TestCase("\"_phase\":1,", "")]
        [TestCase("\"_shooter\":0,", "")]
        [TestCase("\"_shots\":1,", "")]
        [TestCase("\"_run\":1,", "")]
        [TestCase("\"_winner\":-1,", "")]
        [TestCase("\"_lastScorer\":1,", "")]
        [TestCase("\"_seats\":[1,4],", "")]
        [TestCase("\"_seats\":[1,4],", "\"_seats\":[1],")]
        [TestCase("\"_scores\":[0,1],", "")]
        [TestCase("\"_hard\":0", "\"_hard\":2")]
        [TestCase("\"_struck\":1", "\"_struck\":5")]
        [TestCase("{\"_on\":0,", "{\"_on\":4,")]
        [TestCase("{\"_on\":0,", "{")]
        public void Match_UnusableValues_ThrowAndLeaveTheStateAlone(string good, string bad)
        {
            WriteGolden();
            string json = _bed.Book.CaptureState();
            string broken = json.Replace(good, bad);
            Assert.AreNotEqual(json, broken, "전제: " + json);
            _bed.OpenMatch(11, 2);

            Assert.Throws<FormatException>(() => _bed.Book.RestoreState(MatchBook.Version, broken));

            Assert.AreEqual(11, _bed.Book.Hour);
            Assert.AreEqual(2UL, _bed.Book.State.Seed);
        }

        [TestCase("{}")]
        [TestCase("{\"_problems\":[]}")]
        [TestCase("{\"_days\":[]}")]
        [TestCase("{\"_problems\":[{\"_number\":37,\"_solved\":0,\"_tries\":1}],\"_days\":[]}")]
        [TestCase("{\"_problems\":[{\"_number\":2,\"_solved\":2,\"_tries\":1}],\"_days\":[]}")]
        [TestCase("{\"_problems\":[{\"_number\":2,\"_solved\":1,\"_tries\":0}],\"_days\":[]}")]
        [TestCase("{\"_problems\":[{\"_number\":2,\"_solved\":1}],\"_days\":[]}")]
        [TestCase("{\"_problems\":[],\"_days\":[{\"_solved\":1,\"_tries\":1}]}")]
        [TestCase("{\"_problems\":[],\"_days\":[{\"_number\":5,\"_solved\":1,\"_tries\":1},{\"_number\":5,\"_solved\":1,\"_tries\":1}]}")]
        public void OneShots_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.OneShots.Solve(3);

            Assert.Throws<FormatException>(() => _bed.OneShots.RestoreState(OneShotBook.Version, json));

            Assert.IsTrue(_bed.OneShots.MarkOf(3).IsSolved);
            Assert.AreEqual(0, _bed.OneShots.MarkOf(2).Tries);
        }

        [TestCase("{}")]
        [TestCase("{\"_fur\":1,\"_chalk\":1}")]
        [TestCase("{\"_fur\":3,\"_chalk\":0,\"_cloth\":0}")]
        [TestCase("{\"_fur\":0,\"_chalk\":5,\"_cloth\":0}")]
        [TestCase("{\"_fur\":0,\"_chalk\":0,\"_cloth\":-2}")]
        public void Looks_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.Looks.Fur = FurChoice.Grey;

            Assert.Throws<FormatException>(() => _bed.Looks.RestoreState(LooksChoice.Version, json));

            Assert.AreEqual((FurChoice.Grey, ChalkChoice.Blue), (_bed.Looks.Fur, _bed.Looks.Chalk));
        }

        [TestCase("{}")]
        [TestCase("{\"_told\":-5}")]
        public void Tips_UnusableValues_Throw(string json)
        {
            Assert.Throws<FormatException>(() => _bed.Tips.RestoreState(FirstTips.Version, json));
        }

        [Test]
        public void OneShots_MoreDaysThanTheyKeep_DropTheFarthest()
        {
            // 시계를 멀리 돌렸던 날이 있어도 지금의 날들이 남는다
            _bed.OneShots.SolveDay(100000);
            for (int day = 0; day < OneShotBook.MostDays; day++) _bed.OneShots.TryDay(day);
            _bed.Saves.Save();
            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.IsFalse(_bed.OneShots.MarkOfDay(100000).IsSolved);
            Assert.AreEqual(1, _bed.OneShots.MarkOfDay(0).Tries);
        }

        /// <summary>다 읽히기 전에 밀린 말은 앉아도 한 말이 되지 않는다. 함께 띄운 다른 말은 된다.</summary>
        [Test]
        public void Tips_WithdrawnOne_IsStillUntoldAfterSettling()
        {
            _bed.Tips.Say(FirstTip.FillSlots);
            _bed.Tips.Say(FirstTip.WhySit);
            _bed.Tips.Withdraw(FirstTip.FillSlots);
            _bed.Tips.Settle();
            _bed.Saves.Save();
            _bed.Open();
            Assert.AreEqual((false, true), (_bed.Tips.IsTold(FirstTip.FillSlots), _bed.Tips.IsTold(FirstTip.WhySit)));
        }

        [Test]
        public void OneShots_AfterSolving_StopCounting()
        {
            _bed.OneShots.Try(5);
            _bed.OneShots.Try(5);
            _bed.OneShots.Solve(5);
            _bed.OneShots.Try(5);
            Assert.AreEqual(2, _bed.OneShots.MarkOf(5).Tries);
            Assert.IsTrue(_bed.OneShots.MarkOf(5).IsSolved);
        }

        // 앞의 저장과 마지막 저장이 한 수 차이인 폴더를 만들고, 앞의 것의 지문을 준다
        private ulong SaveTwoStates()
        {
            _bed.Night.Finish(9, true, new Footprint[0]);
            _bed.OpenMatch(10, 5);
            while (_bed.Play.Match.ShotCount < 3) _bed.Step();
            ulong before = _bed.Play.Match.Fingerprint();
            while (_bed.Play.Match.Fingerprint() == before) _bed.Step();
            return before;
        }

        private void WriteGolden()
        {
            var none = new Footprint[0];
            _bed.Night.Finish(9, true, none);
            _bed.Night.FinishHard(9, true);
            for (int i = 0; i < NightBook.LossesToSkip; i++) _bed.Night.Finish(10, false, none);
            _bed.Night.Skip();
            _bed.Night.Finish(6, false, new[] { new Footprint(500, 40, 90), new Footprint(480, 1100, 359) });
            _bed.Night.SeeEnding();
            _bed.OneShots.Try(1);
            _bed.OneShots.Try(1);
            _bed.OneShots.Solve(1);
            _bed.OneShots.Try(36);
            _bed.OneShots.SolveDay(GoldenDay);
            _bed.Looks.Fur = FurChoice.Tuxedo;
            _bed.Looks.Chalk = ChalkChoice.Orange;
            _bed.Looks.Cloth = ClothChoice.DawnViolet;
            _bed.Tips.Tell(FirstTip.HoldToSee);

            // 판을 손으로 놓는다: 물리의 수치가 바뀌어도 이 글은 그대로다
            PoolMatch duo = Lay(3, MatchPhase.Shot, MatchPlay.Rival, 2, 0);
            _bed.Duo.Begin(3, duo);
            _bed.Duo.RestoreState(DuoBook.Version, _bed.Duo.CaptureState().Replace("\"_first\":0", "\"_first\":1"));
            _bed.Book.Begin(9, Lay(9, MatchPhase.Seat, MatchPlay.Me, 0, 1));
            _bed.Book.AddPrints(new[] { new Footprint(12, 34, 56) });
            LayCarom();
            _bed.Now += 10;
            _bed.Saves.Save();
        }

        // 사구의 구슬 하나, 나비와 하던 사구, 둘이서 하던 삼구
        private void LayCarom()
        {
            CaromBook book = _bed.Carom;
            book.Teach(CaromGame.Four);
            book.RestoreState(CaromBook.Version, new Regex(Regex.Escape("\"_beads\":[0")).Replace(book.CaptureState(), "\"_beads\":[1", 1));
            book.Begin(new CaromGoing(new CaromCell(CaromGame.Four, 1, 1), new CaromDeal(CaromGame.Four, 4, 4, 2), LayCarom(4, CaromPhase.Seat, CaromPlay.Me, 1, 0)));
            var deal = new CaromDeal(CaromGame.Three, 2, 6, 3);
            book.Choose(deal);
            book.Begin(new CaromGoing(deal, LayCarom(3, CaromPhase.Shot, CaromPlay.Rival, 0, 1)));
        }

        private static CaromState LayCarom(int balls, CaromPhase phase, int shooter, int mine, int theirs)
        {
            var state = new CaromState(balls) { Seed = ulong.MaxValue, Phase = phase, Shooter = shooter, ShotCount = 2, RunLength = phase == CaromPhase.Seat ? 0 : 1 };
            state.Seats[0] = 1;
            state.Seats[1] = 4;
            state.Scores[0] = mine;
            state.Scores[1] = theirs;
            for (int ball = 0; ball < balls; ball++)
            {
                state.Xs[ball] = (ball + 1) / (ball + 3.0);
                state.Ys[ball] = 0.3 + ball / 7.0;
            }

            return state;
        }

        private PoolMatch Lay(int hour, MatchPhase phase, int shooter, int mine, int theirs)
        {
            MatchSetup setup = _bed.SetupOf(hour);
            var match = new PoolMatch(setup);
            var state = new MatchState(setup.BallCount)
            {
                Seed = ulong.MaxValue,
                Phase = phase,
                Shooter = shooter,
                ShotCount = 1,
                RunLength = phase == MatchPhase.Seat ? 1 : 0,
                LastScorer = theirs > 0 ? MatchPlay.Rival : MatchPlay.Me,
            };
            state.Seats[0] = 1;
            state.Seats[1] = 4;
            state.Scores[0] = mine;
            state.Scores[1] = theirs;
            for (int ball = 0; ball < setup.BallCount; ball++)
            {
                state.IsOn[ball] = ball < setup.BallCount - mine - theirs;
                state.Xs[ball] = state.IsOn[ball] ? (ball + 1) / (ball + 3.0) : 0.0;
                state.Ys[ball] = state.IsOn[ball] ? 0.3 + ball / 7.0 : 0.0;
            }

            Assert.IsTrue(match.TryRestore(state), "전제");
            return match;
        }
    }
}
