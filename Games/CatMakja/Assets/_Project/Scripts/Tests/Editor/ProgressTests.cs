using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 저장 섹션 셋(profile, campaign, loadout)과 거기서 셈하는 해금 (허브 §14.2, M1 S5).
    /// 깨진 경우를 먼저 본다: 빈 파일, 잘린 파일, 쓸 수 없는 값, 더 새 버전, 저장 도중 꺼짐. 실제 저장 폴더는 쓰지 않는다.
    /// </summary>
    public sealed class ProgressTests
    {
        private const long Start = 1_700_000_000L;
        private const string Qualifier = "Qualifier";
        private const string Main = "Main";
        private const string Unknown = "weather";

        // 저장 파일의 글. 앞의 것은 campaign 섹션이 버전 1 이던 때의 글이라 고치지 않는다: 이미 깔린 게임이 가진 형식이다.
        private const string OldGolden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSave.json";
        private const string Golden = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSave2.json";

        private string _folder;
        private long _now;
        private CupAsset _cup;

        private string MainFile => Path.Combine(_folder, SaveSystem.FileName);
        private string BackupFile => MainFile + ".bak";

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CatMakjaTests", Guid.NewGuid().ToString("N"));
            _now = Start;
            _cup = MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.Cup);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Save_WholeFile_MatchesTheGoldenText()
        {
            // 이 글은 저장 파일의 형식이다. 바뀌었다면 이미 깔린 게임의 진행을 읽을 수 있는지부터 따진다 (버전을 올리고 옮기는 길을 만든다).
            Session session = Open();
            session.Profile.ChooseFur("Tuxedo");
            session.Profile.FinishPractice();
            session.Campaign.Win(Qualifier, true);
            session.Campaign.Lose(Main);
            session.Campaign.Lose(Main);
            session.Loadout.Choose(ItemKind.Box);

            string expected = File.ReadAllText(Golden).TrimEnd();
            Assert.AreEqual(expected, File.ReadAllText(MainFile));
        }

        // 옛 글(campaign 버전 1: 넘어진 횟수가 없다)도 지금 글도 같은 진행으로 읽힌다
        [TestCase(OldGolden)]
        [TestCase(Golden)]
        public void Load_GoldenFile_RestoresEverything(string golden)
        {
            Directory.CreateDirectory(_folder);
            File.Copy(golden, MainFile);

            Session session = Open();

            Assert.AreEqual(SaveLoadProblem.None, session.Saves.LoadProblem);
            Assert.AreEqual("Tuxedo", session.Profile.Fur);
            Assert.IsTrue(session.Profile.IsPracticeDone);
            Assert.IsTrue(session.Campaign.IsWon(Qualifier));
            Assert.IsTrue(session.Campaign.IsGentleWin(Qualifier));
            Assert.IsFalse(session.Campaign.IsWon(Main));
            Assert.AreEqual(2, session.Campaign.LossesIn(Main));
            Assert.AreEqual(2, session.Campaign.StumblesIn(Main), "옛 저장은 진 횟수를 넘어진 횟수로 옮겨 읽는다");
            Assert.IsTrue(session.Board.OffersGentle(1), "두 번 진 판의 순한 맛 제안이 남아 있다");
            Assert.IsFalse(session.Campaign.IsEndingSeen);
            Assert.AreEqual(ItemKind.Box, session.Loadout.Item);
            Assert.AreEqual(1, session.Board.Next);
        }

        [Test]
        public void Load_OldCampaign_ThenSaving_WritesTheNewFormatWithNothingLost()
        {
            Directory.CreateDirectory(_folder);
            File.Copy(OldGolden, MainFile);

            Open().Saves.Save();

            Assert.AreEqual(File.ReadAllText(Golden).TrimEnd(), File.ReadAllText(MainFile), "옛 저장을 읽고 다시 쓰면 지금 형식의 같은 진행이다");
        }

        [Test]
        public void Stumble_CountsTowardHelpOnly_AndAWinClearsIt()
        {
            Session session = Open();
            session.Campaign.Stumble(Main);
            session.Campaign.Lose(Main);

            Session reopened = Open();
            Assert.AreEqual(1, reopened.Campaign.LossesIn(Main), "넘어진 것은 패배 기록이 아니다");
            Assert.AreEqual(2, reopened.Campaign.StumblesIn(Main));

            reopened.Campaign.Win(Main, false);
            Assert.AreEqual(0, Open().Campaign.StumblesIn(Main));
        }

        [Test]
        public void Open_WithoutFile_IsTheFirstRunAndWritesNothing()
        {
            Session session = Open();

            Assert.IsFalse(session.Profile.HasFur);
            Assert.IsFalse(session.Profile.IsPracticeDone);
            Assert.AreEqual(0, session.Board.Next);
            Assert.AreEqual(ItemKind.Yarn, session.Loadout.Item);
            Assert.IsFalse(File.Exists(MainFile));
        }

        [Test]
        public void Cup_RelaunchedAfterEveryMatch_EndsTheSameAsPlayingThrough()
        {
            // 판마다 껐다 켠 것과 켜 둔 것의 저장이 글자까지 같다
            bool[] results = { true, false, false, true, true, false, true, true, false, true, true };
            string through = Play(results, false);
            string relaunched = Play(results, true);

            Assert.AreEqual(through, relaunched);
            Session last = Open();
            Assert.IsTrue(last.Board.IsChampion);
            Assert.AreEqual(0, last.Board.LockedItems);
        }

        [Test]
        public void Unlocks_FollowTheWonRounds()
        {
            Session session = Open();
            var gains = new[] { ItemKind.Box, ItemKind.Spring, ItemKind.Cucumber, ItemKind.Vacuum };
            for (int i = 0; i < gains.Length; i++)
            {
                Assert.IsTrue(session.Board.IsOpen(i));
                if (i + 1 < gains.Length) Assert.IsFalse(session.Board.IsOpen(i + 1), "앞의 판을 이겨야 열린다");
                Assert.AreEqual(ItemKind.Yarn, session.Board.Allowed(gains[i]), "아직 못 얻은 소품은 들 수 없다");
                session.Campaign.Win(_cup.GetRound(i).RoundName, false);
                Assert.AreEqual(gains[i], session.Board.Allowed(gains[i]));
            }

            Assert.IsTrue(session.Board.IsChampion);
            Assert.AreEqual(ItemKind.Yarn, session.Board.Allowed(ItemKind.None));
        }

        [Test]
        public void GentleMark_ClearsOnNormalWinAndNeverComesBack()
        {
            Session session = Open();
            session.Campaign.Win(Qualifier, true);
            Assert.IsTrue(session.Campaign.IsGentleWin(Qualifier));
            session.Campaign.Lose(Qualifier);
            Assert.IsTrue(session.Campaign.IsWon(Qualifier), "이긴 판을 다시 져도 이긴 것은 그대로다");

            session.Campaign.Win(Qualifier, false);
            Assert.IsFalse(session.Campaign.IsGentleWin(Qualifier));
            session.Campaign.Win(Qualifier, true);
            Assert.IsFalse(session.Campaign.IsGentleWin(Qualifier));
            Assert.AreEqual(0, session.Campaign.LossesIn(Qualifier));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("null")]
        [TestCase("\0\0\0\0")]
        public void Load_BrokenMainWithBackup_LosesOnlyTheLastSave(string broken)
        {
            SaveTwice();
            File.WriteAllText(MainFile, broken);

            ExpectLog(LogType.Error, "Corrupt");
            Session session = Open();

            Assert.AreEqual(SaveLoadProblem.UsedBackup, session.Saves.LoadProblem);
            Assert.AreEqual("Tuxedo", session.Profile.Fur);
            Assert.IsTrue(session.Campaign.IsWon(Qualifier), "바로 앞의 저장에 있던 진행");
            Assert.IsFalse(session.Campaign.IsWon(Main), "마지막 저장 하나만 잃는다");
        }

        [Test]
        public void Load_MainCutAtAnyLength_NeverThrowsAndKeepsTheOriginal()
        {
            SaveTwice();
            string whole = File.ReadAllText(MainFile);
            string backup = File.ReadAllText(BackupFile);
            LogAssert.ignoreFailingMessages = true;
            for (int length = 0; length < whole.Length; length += 7)
            {
                foreach (string aside in Directory.GetFiles(_folder)) File.Delete(aside);
                string cut = whole.Substring(0, length);
                File.WriteAllText(MainFile, cut);
                File.WriteAllText(BackupFile, backup);

                Session session = Open();
                Assert.IsTrue(session.Campaign.IsWon(Qualifier), "잘린 길이 " + length);

                // 이어서 저장해도 잘린 원본이 어딘가에 남는다
                session.Campaign.Win(Main, false);
                Assert.IsTrue(Array.Exists(Directory.GetFiles(_folder), file => File.ReadAllText(file) == cut), "원본이 사라졌다. 길이 " + length);
                Assert.IsTrue(Open().Campaign.IsWon(Main));
            }
        }

        [Test]
        public void Load_BothFilesBroken_StartsFreshAndKeepsBothOriginals()
        {
            SaveTwice();
            File.WriteAllText(MainFile, "{\"_formatVersion\":1,\"_sec");
            File.WriteAllText(BackupFile, "xx");
            LogAssert.ignoreFailingMessages = true;

            Session session = Open();
            Assert.AreEqual(SaveLoadProblem.Damaged, session.Saves.LoadProblem);
            Assert.IsFalse(session.Profile.HasFur);
            session.Profile.ChooseFur("GreyTabby");

            string[] texts = Array.ConvertAll(Directory.GetFiles(_folder), File.ReadAllText);
            CollectionAssert.Contains(texts, "{\"_formatVersion\":1,\"_sec");
            CollectionAssert.Contains(texts, "xx");
            Assert.AreEqual("GreyTabby", Open().Profile.Fur);
        }

        [Test]
        public void Load_NewerFormat_StartsFreshAndTheNewerFileSurvivesSaving()
        {
            const string Newer = "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}";
            SaveTwice();
            File.WriteAllText(MainFile, Newer);
            LogAssert.ignoreFailingMessages = true;

            Session session = Open();
            Assert.AreEqual(SaveLoadProblem.NewerVersion, session.Saves.LoadProblem);
            session.Profile.FinishPractice();

            Assert.IsTrue(Array.Exists(Directory.GetFiles(_folder, "*.newer-*"), file => File.ReadAllText(file) == Newer), "더 새 버전의 저장을 덮었다");
        }

        [TestCase(PlayerProfile.SectionId)]
        [TestCase(CampaignProgress.SectionId)]
        [TestCase(ItemLoadout.SectionId)]
        public void Load_NewerSection_KeepsTheOriginalAndTheOtherSections(string section)
        {
            SaveTwice();
            string text = File.ReadAllText(MainFile);
            string newer = Regex.Replace(text, "(\"_id\":\\s*\"" + section + "\",\\s*\"_version\":\\s*)\\d+", "${1}7");
            Assert.AreNotEqual(text, newer, "전제: 섹션의 버전을 바꿨다");
            File.WriteAllText(MainFile, newer);
            LogAssert.ignoreFailingMessages = true;

            Session session = Open();
            Assert.AreEqual(SaveLoadProblem.NewerVersion, session.Saves.LoadProblem);
            Assert.AreEqual(section != PlayerProfile.SectionId, session.Profile.HasFur);
            Assert.AreEqual(section != CampaignProgress.SectionId, session.Campaign.IsWon(Qualifier));
            Assert.AreEqual(section != ItemLoadout.SectionId, session.Loadout.Item == ItemKind.Box);

            session.Saves.Save();
            session.Campaign.Lose(Main);
            Assert.IsTrue(Array.Exists(Directory.GetFiles(_folder), file => File.ReadAllText(file) == newer), "더 새 섹션이 든 원본을 덮었다");
        }

        [TestCase("{}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"Qualifier\"}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"Qualifier\",\"_won\":2,\"_gentle\":0,\"_losses\":0,\"_stumbles\":0}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"Qualifier\",\"_won\":0,\"_gentle\":1,\"_losses\":0,\"_stumbles\":0}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"Qualifier\",\"_won\":1,\"_gentle\":0,\"_losses\":-3,\"_stumbles\":0}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"\",\"_won\":1,\"_gentle\":0,\"_losses\":0,\"_stumbles\":0}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"A\",\"_won\":1,\"_gentle\":0,\"_losses\":0,\"_stumbles\":0},{\"_id\":\"A\",\"_won\":0,\"_gentle\":0,\"_losses\":0,\"_stumbles\":0}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[{\"_id\":\"Qualifier\",\"_won\":1,\"_gentle\":0,\"_losses\":0,\"_stumbles\":-2}],\"_ending\":0}")]
        [TestCase("{\"_rounds\":[]}")]
        [TestCase("{\"_ending\":0}")]
        public void Campaign_UnusableValues_ThrowAndLeaveTheStateAlone(string json)
        {
            Session session = Open();
            session.Campaign.Win(Main, false);

            Assert.Throws<FormatException>(() => session.Campaign.RestoreState(CampaignProgress.Version, json));

            Assert.IsTrue(session.Campaign.IsWon(Main), "반쯤 읽은 진행이 남았다");
            Assert.IsFalse(session.Campaign.IsWon(Qualifier));
        }

        [Test]
        public void Profile_AndLoadout_UnusableValues_Throw()
        {
            Session session = Open();
            Assert.Throws<FormatException>(() => session.Profile.RestoreState(1, "{\"_fur\":\"Tuxedo\"}"));
            Assert.Throws<FormatException>(() => session.Profile.RestoreState(1, "{\"_fur\":\"Tuxedo\",\"_practice\":5}"));
            Assert.Throws<FormatException>(() => session.Loadout.RestoreState(1, "{}"));
            Assert.IsFalse(session.Profile.HasFur);
            Assert.AreEqual(ItemKind.Yarn, session.Loadout.Item);
        }

        [Test]
        public void UnknownNames_FromANewerGame_AreShownAsDefaultAndKeptInTheFile()
        {
            Session session = Open();
            session.Profile.RestoreState(1, "{\"_fur\":\"Galaxy\",\"_practice\":1}");
            session.Loadout.RestoreState(1, "{\"_item\":\"Laser\"}");
            session.Campaign.RestoreState(1, "{\"_rounds\":[{\"_id\":\"Moon\",\"_won\":1,\"_gentle\":1,\"_losses\":4}],\"_ending\":0}");

            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            Assert.AreSame(furs.GetLook(furs.GetId(0)), furs.GetLook(session.Profile.Fur));
            Assert.AreEqual(ItemKind.Yarn, session.Loadout.Item);

            session.Campaign.Win(Qualifier, false);
            string text = File.ReadAllText(MainFile);
            StringAssert.Contains("Galaxy", text);
            StringAssert.Contains("Laser", text);
            StringAssert.Contains("Moon", text);
        }

        [Test]
        public void UnownedSection_FromTheNextStep_SurvivesSaving()
        {
            // 다음 버전이 새 섹션을 더한 저장을 이 빌드가 열고 저장해도 그 섹션이 남는다
            var later = new SaveSystem(_folder, () => _now);
            later.Register(new Note(Unknown, "{\"_best\":2137}"));
            later.Save();

            Session session = Open();
            session.Campaign.Win(Qualifier, false);

            var note = new Note(Unknown, "{}");
            Assert.IsTrue(new SaveSystem(_folder, () => _now).Register(note));
            Assert.AreEqual("{\"_best\":2137}", note.Json);
        }

        [Test]
        public void Killed_AtEveryPointOfAWrite_HasTheOldOrTheNewProgress()
        {
            // 쓰기의 차례: 임시 파일 → 백업 지우기 → 주 파일을 백업으로 → 임시를 주 파일로 (SaveSystem)
            SaveTwice();
            string old = File.ReadAllText(MainFile);
            string older = File.ReadAllText(BackupFile);
            Session session = Open();
            session.Campaign.Lose(Main);
            string next = File.ReadAllText(MainFile);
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
                foreach (string file in Directory.GetFiles(_folder)) File.Delete(file);
                if (points[i].Main != null) File.WriteAllText(MainFile, points[i].Main);
                if (points[i].Backup != null) File.WriteAllText(BackupFile, points[i].Backup);
                if (points[i].Temp != null) File.WriteAllText(MainFile + ".tmp", points[i].Temp);

                Session reopened = Open();
                Assert.IsTrue(reopened.Campaign.IsWon(Main), "자리 " + i + ": 앞서 이긴 것이 사라졌다");
                Assert.AreEqual(points[i].IsNew ? 1 : 0, reopened.Campaign.LossesIn(Main), "자리 " + i);
                Assert.AreEqual(SaveLoadProblem.None, reopened.Saves.LoadProblem, "자리 " + i + ": 잃은 것이 없는데 겁을 준다");
                reopened.Campaign.Win("Semifinal", false);
                Assert.IsTrue(Open().Campaign.IsWon("Semifinal"), "자리 " + i + ": 그 뒤의 저장이 안 된다");
            }
        }

        [Test]
        public void SavedInTheFuture_ClockMovedBack_StillLoadsAndSaves()
        {
            SaveTwice();
            _now = Start - 86_400L * 400L;
            Session session = Open();
            Assert.IsTrue(session.Campaign.IsWon(Main));
            session.Campaign.Win("Semifinal", false);
            Assert.IsTrue(Open().Campaign.IsWon("Semifinal"));
        }

        // 정해진 승패로 대회를 치른다. 판은 언제나 다음에 할 것이고, 켜 둔 것과 껐다 켠 것의 시각은 같게 흐른다.
        private string Play(bool[] results, bool relaunches)
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            _now = Start;
            Session session = Open();
            session.Profile.ChooseFur("GreyTabby");
            session.Profile.FinishPractice();
            CupRun run = null;
            foreach (bool won in results)
            {
                _now += 60L;
                if (session.Board.IsChampion) break;

                // 결승의 가운데서 끄면 그 승수는 없던 일이 된다 (허브 §14.2). 여기서는 판과 판 사이에서만 끈다.
                if (run == null)
                {
                    if (relaunches) session = Open();
                    run = new CupRun(session.Board, session.Campaign, session.Board.Next, false);
                }

                run.Record(won);
                if (run.Next == Core.ResultNext.NextGame) run.NextGame();
                else run = null;
            }

            session.Campaign.FinishEnding();
            return File.ReadAllText(MainFile);
        }

        private void SaveTwice()
        {
            Session session = Open();
            session.Profile.ChooseFur("Tuxedo");
            session.Loadout.Choose(ItemKind.Box);
            session.Campaign.Win(Qualifier, false);
            _now += 10L;
            session.Campaign.Win(Main, false);
        }

        private Session Open()
        {
            return new Session(new SaveSystem(_folder, () => _now), _cup);
        }

        private static void ExpectLog(LogType type, string text)
        {
            LogAssert.Expect(type, new Regex(text));
        }

        /// <summary>앱을 켠 것 하나.</summary>
        private sealed class Session
        {
            public Session(SaveSystem saves, CupAsset cup)
            {
                Saves = saves;
                Profile = new PlayerProfile(saves);
                Campaign = new CampaignProgress(saves);
                Loadout = new ItemLoadout(saves);
                Board = new CupBoard(cup, Campaign);
            }

            public SaveSystem Saves { get; }
            public PlayerProfile Profile { get; }
            public CampaignProgress Campaign { get; }
            public ItemLoadout Loadout { get; }
            public CupBoard Board { get; }
        }

        /// <summary>이 빌드가 모르는 섹션의 주인.</summary>
        private sealed class Note : ISaveable
        {
            public Note(string id, string json)
            {
                SaveId = id;
                Json = json;
            }

            public string Json { get; private set; }
            public string SaveId { get; }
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
