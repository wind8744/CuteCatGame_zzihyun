using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.Sim;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>
    /// 저장 섹션 여섯 (허브 §16.4). 깨진 경우를 먼저 본다: 빈 파일, 잘린 파일, 쓸 수 없는 값, 더 새 버전, 저장 도중 꺼짐. 실제 저장 폴더는 쓰지 않는다.
    /// </summary>
    public sealed class SaveSectionTests
    {
        // 이 글은 저장 파일의 형식이다. 바뀌었다면 이미 깔린 게임의 진행을 읽을 수 있는지부터 따진다 (버전을 올리고 옮기는 길을 만든다).
        private const string Golden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSave.json";
        private const int GoldenDay = 9853;

        private ProgressBed _bed;

        [SetUp]
        public void SetUp()
        {
            _bed = new ProgressBed();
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

        [Test]
        public void Load_GoldenFile_RestoresEverything()
        {
            Directory.CreateDirectory(_bed.Folder);
            File.Copy(Golden, _bed.MainFile);
            _bed.Open();

            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.AreEqual(1, _bed.Course.MarkOf(1).BestStrokes);
            Assert.AreEqual(3, _bed.Course.MarkOf(1).StampCount);
            Assert.IsTrue(_bed.Course.MarkOf(2).IsSkipped);
            Assert.AreEqual(2, _bed.Course.MarkOf(3).BestStrokes);
            Assert.IsFalse(_bed.Course.MarkOf(3).HasTrick);
            Assert.AreEqual(4, _bed.Course.LastHole);
            Assert.IsFalse(_bed.Course.IsEndingSeen);
            Assert.IsTrue(_bed.Rules.Has(1) && !_bed.Rules.IsNew(1), "펴 본 조문");
            Assert.IsFalse(_bed.Rules.Has(2));
            Assert.IsTrue(_bed.Rules.IsNew(3));
            Assert.IsTrue(_bed.Rules.IsNew(RuleExtra.FirstDaily) && _bed.Rules.IsNew(RuleExtra.FirstSplash));
            Assert.IsFalse(_bed.Rules.Has(RuleExtra.EighthStroke));
            Assert.IsTrue(_bed.Rules.HasLearnedTap);
            Assert.IsFalse(_bed.Rules.HasLearnedPounce);
            Assert.AreEqual(BallKind.Yarn, _bed.Balls.Ball);
            Assert.AreEqual("Tuxedo", _bed.Balls.Fur);
            CollectionAssert.AreEqual(ShortRound, _bed.Ghosts.Find(1, ProgressBed.Stamp));
            CollectionAssert.AreEqual(LongRound, _bed.Ghosts.Find(3, ProgressBed.Stamp));
            Assert.IsTrue(_bed.Diary.TryGet(GoldenDay, out DailyMark day));
            Assert.AreEqual(3, day.BestStrokes);
            Assert.AreEqual(2, day.Tries);
        }

        [Test]
        public void Open_WithoutFile_IsTheFirstRunAndWritesNothing()
        {
            Assert.AreEqual(CourseProgress.NoHole, _bed.Course.LastHole);
            Assert.AreEqual(0, ProgressRules.CountStamps(_bed.Course.Marks));
            Assert.AreEqual(BallKind.Bell, _bed.Balls.Ball);
            Assert.AreEqual(string.Empty, _bed.Balls.Fur);
            Assert.IsFalse(_bed.Rules.HasNew);
            Assert.IsFalse(File.Exists(_bed.MainFile));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("null")]
        [TestCase("\0\0\0\0")]
        public void Load_BrokenMainWithBackup_LosesOnlyTheLastSave(string broken)
        {
            SaveTwice();
            File.WriteAllText(_bed.MainFile, broken);

            LogAssert.Expect(LogType.Error, new Regex("Corrupt"));
            _bed.Open();

            Assert.AreEqual(SaveLoadProblem.UsedBackup, _bed.Saves.LoadProblem);
            Assert.IsTrue(_bed.Course.MarkOf(1).IsHoled, "바로 앞의 저장에 있던 진행");
            Assert.IsFalse(_bed.Course.MarkOf(2).IsHoled, "마지막 저장 하나만 잃는다");
        }

        [Test]
        public void Load_MainCutAtAnyLength_NeverThrowsAndKeepsTheOriginal()
        {
            SaveTwice();
            string whole = _bed.ReadMain();
            string backup = File.ReadAllText(_bed.BackupFile);
            LogAssert.ignoreFailingMessages = true;
            for (int length = 0; length < whole.Length; length += 11)
            {
                string cut = whole.Substring(0, length);
                _bed.Wipe();
                File.WriteAllText(_bed.MainFile, cut);
                File.WriteAllText(_bed.BackupFile, backup);

                _bed.Open();
                Assert.IsTrue(_bed.Course.MarkOf(1).IsHoled, "잘린 길이 " + length);

                // 이어서 저장해도 잘린 원본이 어딘가에 남는다
                _bed.Flow.GoTo(3);
                _bed.Finish(2);
                Assert.IsTrue(_bed.HasFileWith(cut), "원본이 사라졌다. 길이 " + length);
                _bed.Open();
                Assert.IsTrue(_bed.Course.MarkOf(3).IsHoled);
            }
        }

        [Test]
        public void Load_BothFilesBroken_StartsFreshAndKeepsBothOriginals()
        {
            const string Cut = "{\"_formatVersion\":1,\"_sec";
            SaveTwice();
            File.WriteAllText(_bed.MainFile, Cut);
            File.WriteAllText(_bed.BackupFile, "xx");
            LogAssert.ignoreFailingMessages = true;

            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.Damaged, _bed.Saves.LoadProblem);
            Assert.AreEqual(1, _bed.Flow.ResumeHole);
            _bed.Flow.GoTo(1);
            _bed.Finish(1);

            Assert.IsTrue(_bed.HasFileWith(Cut) && _bed.HasFileWith("xx"));
            _bed.Open();
            Assert.IsTrue(_bed.Course.MarkOf(1).IsHoled);
        }

        [Test]
        public void Load_NewerFormat_StartsFreshAndTheNewerFileSurvivesSaving()
        {
            const string Newer = "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}";
            SaveTwice();
            File.WriteAllText(_bed.MainFile, Newer);
            LogAssert.ignoreFailingMessages = true;

            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.NewerVersion, _bed.Saves.LoadProblem);
            _bed.Flow.GoTo(1);
            _bed.Finish(1);

            Assert.IsTrue(_bed.HasFileWith(Newer), "더 새 버전의 저장을 덮었다");
        }

        // 섹션 하나가 더 새 버전이거나 읽을 수 없어도 나머지는 살고, 원본은 남는다
        [Test]
        public void Load_OneUnusableSection_KeepsTheOthersAndTheOriginal(
            [Values(CourseProgress.SectionId, Rulebook.SectionId, BallChoice.SectionId, GhostBook.SectionId, DailyDiary.SectionId)] string section,
            [Values] bool isNewer)
        {
            WriteGolden();
            string text = _bed.ReadMain();
            string pattern = "(\"_id\":\"" + section + "\",\"_version\":)1,\"_json\":\"((?:[^\"\\\\]|\\\\.)*)\"}";
            string bad = Regex.Replace(text, pattern, isNewer ? "${1}7,\"_json\":\"$2\"}" : "${1}1,\"_json\":\"{}\"}");
            Assert.AreNotEqual(text, bad, "전제: 섹션을 바꿨다");
            _bed.Wipe();
            File.WriteAllText(_bed.MainFile, bad);
            LogAssert.ignoreFailingMessages = true;

            _bed.Open();
            Assert.AreEqual(isNewer ? SaveLoadProblem.NewerVersion : SaveLoadProblem.Damaged, _bed.Saves.LoadProblem);
            Assert.AreEqual(section != CourseProgress.SectionId, _bed.Course.MarkOf(1).IsHoled);
            Assert.AreEqual(section != Rulebook.SectionId, _bed.Rules.Has(1));
            Assert.AreEqual(section != BallChoice.SectionId, _bed.Balls.Fur == "Tuxedo");
            Assert.AreEqual(section != GhostBook.SectionId, _bed.Ghosts.Find(1, ProgressBed.Stamp) != null);
            Assert.AreEqual(section != DailyDiary.SectionId, _bed.Diary.TryGet(GoldenDay, out _));

            _bed.Saves.Save();
            _bed.Balls.ChooseFur("GreyTabby");
            Assert.IsTrue(_bed.HasFileWith(bad), "읽지 못한 섹션이 든 원본을 덮었다");
        }

        [TestCase("{}")]
        [TestCase("{\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[],\"_ending\":0}")]
        [TestCase("{\"_holes\":[],\"_last\":0}")]
        [TestCase("{\"_holes\":[],\"_last\":0,\"_ending\":2}")]
        [TestCase("{\"_holes\":[],\"_last\":37,\"_ending\":0}")]
        [TestCase("{\"_holes\":[],\"_last\":-1,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":0,\"_best\":1,\"_skipped\":0,\"_par\":1,\"_trick\":1}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":37,\"_best\":1,\"_skipped\":0,\"_par\":1,\"_trick\":1}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_best\":-4,\"_skipped\":0,\"_par\":1,\"_trick\":1}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_best\":1000,\"_skipped\":0,\"_par\":0,\"_trick\":0}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_best\":1,\"_skipped\":0,\"_par\":2,\"_trick\":1}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_best\":0,\"_skipped\":1,\"_par\":1,\"_trick\":0}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_best\":0,\"_skipped\":0,\"_par\":0,\"_trick\":0}],\"_last\":0,\"_ending\":0}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_best\":1,\"_skipped\":0,\"_par\":1,\"_trick\":1},{\"_hole\":2,\"_best\":1,\"_skipped\":0,\"_par\":1,\"_trick\":1}],\"_last\":0,\"_ending\":0}")]
        public void Course_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.FinishThrough(1, 1);

            Assert.Throws<FormatException>(() => _bed.Course.RestoreState(CourseProgress.Version, json));

            Assert.IsTrue(_bed.Course.MarkOf(1).IsHoled, "앞의 진행이 사라졌다");
            Assert.IsFalse(_bed.Course.MarkOf(2).IsPassed, "반쯤 읽은 진행이 남았다");
        }

        [TestCase("{}")]
        [TestCase("{\"_articles\":[],\"_extras\":[],\"_tap\":0}")]
        [TestCase("{\"_articles\":[],\"_tap\":0,\"_pounce\":0}")]
        [TestCase("{\"_articles\":[],\"_extras\":[],\"_tap\":2,\"_pounce\":0}")]
        [TestCase("{\"_articles\":[{\"_number\":37,\"_read\":0}],\"_extras\":[],\"_tap\":0,\"_pounce\":0}")]
        [TestCase("{\"_articles\":[{\"_number\":2,\"_read\":3}],\"_extras\":[],\"_tap\":0,\"_pounce\":0}")]
        [TestCase("{\"_articles\":[{\"_number\":2,\"_read\":0},{\"_number\":2,\"_read\":1}],\"_extras\":[],\"_tap\":0,\"_pounce\":0}")]
        [TestCase("{\"_articles\":[{\"_number\":2,\"_read\":0}],\"_extras\":[{\"_number\":4,\"_read\":0}],\"_tap\":0,\"_pounce\":0}")]
        public void Rulebook_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.Rules.Add(1);

            Assert.Throws<FormatException>(() => _bed.Rules.RestoreState(Rulebook.Version, json));

            Assert.IsTrue(_bed.Rules.Has(1));
            Assert.IsFalse(_bed.Rules.Has(2));
        }

        [TestCase("{}")]
        [TestCase("{\"_fur\":\"Tuxedo\"}")]
        [TestCase("{\"_ball\":12,\"_fur\":\"Tuxedo\"}")]
        [TestCase("{\"_ball\":-1,\"_fur\":\"Tuxedo\"}")]
        public void Balls_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.Balls.ChooseFur("GreyTabby");

            Assert.Throws<FormatException>(() => _bed.Balls.RestoreState(BallChoice.Version, json));

            Assert.AreEqual("GreyTabby", _bed.Balls.Fur);
            Assert.AreEqual(BallKind.Bell, _bed.Balls.Ball);
        }

        [TestCase("{}")]
        [TestCase("{\"_holes\":[{\"_hole\":2}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"a\"}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"a\",\"_taps\":[]}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"\",\"_taps\":[{\"_direction\":1,\"_range\":1,\"_pounce\":0,\"_tick\":0,\"_toward\":0}]}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":40,\"_stamp\":\"a\",\"_taps\":[{\"_direction\":1,\"_range\":1,\"_pounce\":0,\"_tick\":0,\"_toward\":0}]}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"a\",\"_taps\":[{\"_direction\":65536,\"_range\":1,\"_pounce\":0,\"_tick\":0,\"_toward\":0}]}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"a\",\"_taps\":[{\"_direction\":1,\"_range\":1,\"_pounce\":3,\"_tick\":0,\"_toward\":0}]}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"a\",\"_taps\":[{\"_direction\":1,\"_range\":1,\"_pounce\":2,\"_tick\":-1,\"_toward\":0}]}]}")]
        [TestCase("{\"_holes\":[{\"_hole\":2,\"_stamp\":\"a\",\"_taps\":[{\"_direction\":1,\"_range\":1,\"_pounce\":2,\"_tick\":5}]}]}")]
        public void Ghosts_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.Ghosts.Offer(1, ProgressBed.Stamp, ShortRound);

            Assert.Throws<FormatException>(() => _bed.Ghosts.RestoreState(GhostBook.Version, json));

            Assert.IsNotNull(_bed.Ghosts.Find(1, ProgressBed.Stamp));
            Assert.IsNull(_bed.Ghosts.Find(2, "a"));
        }

        [TestCase("{}")]
        [TestCase("{\"_days\":[{\"_strokes\":1,\"_tries\":1}]}")]
        [TestCase("{\"_days\":[{\"_day\":9000,\"_strokes\":1}]}")]
        [TestCase("{\"_days\":[{\"_day\":9000,\"_strokes\":-1,\"_tries\":1}]}")]
        [TestCase("{\"_days\":[{\"_day\":9000,\"_strokes\":1000,\"_tries\":1}]}")]
        [TestCase("{\"_days\":[{\"_day\":9000,\"_strokes\":1,\"_tries\":0}]}")]
        [TestCase("{\"_days\":[{\"_day\":99999999,\"_strokes\":1,\"_tries\":1}]}")]
        [TestCase("{\"_days\":[{\"_day\":9000,\"_strokes\":1,\"_tries\":1},{\"_day\":9000,\"_strokes\":1,\"_tries\":1}]}")]
        [TestCase("{\"_days\":[{\"_day\":9001,\"_strokes\":1,\"_tries\":1},{\"_day\":9000,\"_strokes\":1,\"_tries\":1}]}")]
        public void Daily_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.Diary.Offer(GoldenDay, 2);

            Assert.Throws<FormatException>(() => _bed.Diary.RestoreState(DailyDiary.Version, json));

            Assert.IsTrue(_bed.Diary.TryGet(GoldenDay, out _));
            Assert.IsFalse(_bed.Diary.TryGet(9000, out _));
        }

        [TestCase("{}")]
        [TestCase("{\"_balls\":[1]}")]
        [TestCase("{\"_daily\":1}")]
        [TestCase("{\"_balls\":[1],\"_daily\":2}")]
        [TestCase("{\"_balls\":[0],\"_daily\":1}")]
        [TestCase("{\"_balls\":[12],\"_daily\":1}")]
        [TestCase("{\"_balls\":[1,1],\"_daily\":1}")]
        public void Seen_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            _bed.FinishThrough(HoleNumbers.CourseLength, 2);
            Assert.IsTrue(_bed.Seen.IsNew(BallKind.Yarn) && _bed.Seen.IsDailyNew, "전제");

            Assert.Throws<FormatException>(() => _bed.Seen.RestoreState(SeenNews.Version, json));

            Assert.IsTrue(_bed.Seen.IsNew(BallKind.Yarn));
            Assert.IsTrue(_bed.Seen.IsDailyNew);
        }

        // 새 표시의 섹션은 본 것이 생긴 뒤에만 생긴다. 앞의 다섯과 그 글(골든)은 그대로다.
        [Test]
        public void Seen_IsWrittenOnlyOnceSomethingWasSeen_InItsOwnSection()
        {
            WriteGolden();
            StringAssert.DoesNotContain(SeenNews.SectionId, _bed.ReadMain());
            _bed.Seen.SeeBalls();

            string text = _bed.ReadMain();
            StringAssert.Contains("{\"_id\":\"seen\",\"_version\":1,\"_json\":\"{\\\"_balls\\\":[1],\\\"_daily\\\":0}\"}", text);
            _bed.Open();
            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.IsFalse(_bed.Seen.HasNewBall);
        }

        [Test]
        public void Save_ValuesPastTheLimits_AreWrittenSoTheyCanBeReadAgain()
        {
            _bed.Flow.GoTo(1);
            _bed.Finish(HoleMark.MaxStrokes + 5);
            _bed.Diary.Offer(GoldenDay, HoleMark.MaxStrokes + 5);
            for (int i = 0; i <= DailyDiary.MaxTries; i++) _bed.Diary.CountTry(GoldenDay + 1);
            _bed.Saves.Save();
            _bed.Open();

            Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem);
            Assert.AreEqual(HoleMark.MaxStrokes, _bed.Course.MarkOf(1).BestStrokes);
            Assert.IsNull(_bed.Ghosts.Find(1, ProgressBed.Stamp), "너무 긴 판은 어제의 나가 되지 않는다");
        }

        [Test]
        public void UnownedSection_FromANewerGame_SurvivesSaving()
        {
            const string Json = "{\"_best\":2137}";
            var later = new SaveSystem(_bed.Folder, () => _bed.Now);
            later.Register(new Note(Json));
            later.Save();

            _bed.Open();
            _bed.FinishThrough(1, 1);

            var note = new Note("{}");
            Assert.IsTrue(new SaveSystem(_bed.Folder, () => _bed.Now).Register(note));
            Assert.AreEqual(Json, note.Json);
        }

        [Test]
        public void UnknownFur_FromANewerGame_IsKept()
        {
            _bed.Balls.RestoreState(BallChoice.Version, "{\"_ball\":0,\"_fur\":\"Galaxy\"}");
            _bed.FinishThrough(1, 1);

            StringAssert.Contains("Galaxy", _bed.ReadMain());
        }

        [Test]
        public void Killed_AtEveryPointOfAWrite_HasTheOldOrTheNewProgress()
        {
            // 쓰기의 차례: 임시 파일 → 백업 지우기 → 주 파일을 백업으로 → 임시를 주 파일로 (SaveSystem)
            SaveTwice();
            string old = _bed.ReadMain();
            string older = File.ReadAllText(_bed.BackupFile);
            _bed.Flow.GoTo(3);
            _bed.Finish(2);
            string next = _bed.ReadMain();
            Assert.AreNotEqual(old, next);

            (string Main, string Backup, string Temp, bool IsNew)[] points =
            {
                (old, older, string.Empty, false),
                (old, older, next.Substring(0, next.Length / 2), false),
                (old, older, next, false),
                (old, null, next, false),
                (null, old, next, false),
                (next, old, null, true),
            };
            for (int i = 0; i < points.Length; i++)
            {
                _bed.Wipe();
                if (points[i].Main != null) File.WriteAllText(_bed.MainFile, points[i].Main);
                if (points[i].Backup != null) File.WriteAllText(_bed.BackupFile, points[i].Backup);
                if (points[i].Temp != null) File.WriteAllText(_bed.TempFile, points[i].Temp);

                _bed.Open();
                Assert.IsTrue(_bed.Course.MarkOf(2).IsHoled, "자리 " + i + ": 앞서 넣은 것이 사라졌다");
                Assert.AreEqual(points[i].IsNew, _bed.Course.MarkOf(3).IsHoled, "자리 " + i);
                Assert.AreEqual(SaveLoadProblem.None, _bed.Saves.LoadProblem, "자리 " + i + ": 잃은 것이 없는데 겁을 준다");
                _bed.Flow.GoTo(4);
                _bed.Finish(2);
                _bed.Open();
                Assert.IsTrue(_bed.Course.MarkOf(4).IsHoled, "자리 " + i + ": 그 뒤의 저장이 안 된다");
            }
        }

        [Test]
        public void SavedInTheFuture_ClockMovedBack_StillLoadsAndSaves()
        {
            SaveTwice();
            _bed.Now = ProgressBed.Start - 86_400L * 400L;
            _bed.Open();
            Assert.IsTrue(_bed.Course.MarkOf(2).IsHoled);
            _bed.Flow.GoTo(3);
            _bed.Finish(2);
            _bed.Open();
            Assert.IsTrue(_bed.Course.MarkOf(3).IsHoled);
        }

        private static StrokeRecord[] ShortRound => new[] { new StrokeRecord(new ShotInput(100, 8800), 30, PounceInput.Bat(200)) };

        private static StrokeRecord[] LongRound => new[]
        {
            new StrokeRecord(new ShotInput(65535, 1000), 0, default),
            new StrokeRecord(new ShotInput(0, 11000), 7, PounceInput.Catch),
        };

        // 골든의 진행: 1 은 한 타, 2 는 넘어감, 3 은 두 타, 물에 한 번, 그날의 홀은 두 번째 판에 세 타
        private void WriteGolden()
        {
            _bed.Flow.GoTo(1);
            _bed.Flow.HasLearnedTap = true;
            _bed.Ledger.FinishHole(1, new HoleResult(1, 2, 1), ProgressBed.Stamp, ShortRound);
            _bed.Rules.MarkRead(1);
            _bed.Flow.GoTo(2);
            _bed.Flow.CountSplash();
            _bed.Ledger.SkipHole(2);
            _bed.Flow.GoTo(3);
            _bed.Ledger.FinishHole(3, new HoleResult(3, 2, 2), ProgressBed.Stamp, LongRound);
            _bed.Ledger.CountDailyTap(GoldenDay, 1);
            _bed.Ledger.CountDailyTap(GoldenDay, 1);
            _bed.Ledger.FinishDaily(GoldenDay, new HoleResult(5, 2, 3));
            _bed.Flow.GoTo(4);
            Assert.IsTrue(_bed.Balls.ChooseBall(BallKind.Yarn), "전제: 도장 다섯");
            _bed.Balls.ChooseFur("Tuxedo");
        }

        // 홀 1 까지의 저장이 백업에, 홀 2 까지의 것이 주 파일에 있다
        private void SaveTwice()
        {
            _bed.FinishThrough(2, 2);
        }

        private sealed class Note : ISaveable
        {
            public Note(string json)
            {
                Json = json;
            }

            public string Json { get; private set; }
            public string SaveId => "weather";
            public int SaveVersion => 1;

            public string CaptureState()
            {
                return Json;
            }

            public void RestoreState(int version, string json)
            {
                Json = json;
            }
        }
    }
}
