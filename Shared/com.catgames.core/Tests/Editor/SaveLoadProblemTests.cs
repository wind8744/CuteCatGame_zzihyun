using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>읽을 때 생긴 일을 게임에 알리는 값 (SaveSystem.LoadProblem). 파일을 어떻게 다루는지는 SaveSystemRecoveryTests 가 본다.</summary>
    public sealed class SaveLoadProblemTests
    {
        private const string Section = "clock";
        private const string Json = "{\"_day\":3}";
        private const string NewerFormat = "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}";
        private const string BackupSuffix = ".bak";

        private string _directory;
        private string _main;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "catgames-core-tests", Guid.NewGuid().ToString("N"));
            _main = Path.Combine(_directory, SaveSystem.FileName);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [Test]
        public void LoadProblem_NoFileOrHealthyFile_IsNone()
        {
            Assert.AreEqual(SaveLoadProblem.None, new SaveSystem(_directory).LoadProblem);
            WriteTwice();

            Assert.AreEqual(SaveLoadProblem.None, RestoreInto(new FakeSaveable(Section, 1, Json)).LoadProblem);
        }

        [Test]
        public void LoadProblem_MainMissingWithBackup_IsNone()
        {
            WriteTwice();
            File.Delete(_main);

            Assert.AreEqual(SaveLoadProblem.None, RestoreInto(new FakeSaveable(Section, 1, Json)).LoadProblem);
        }

        [Test]
        public void LoadProblem_BrokenMainWithBackup_IsUsedBackup()
        {
            WriteTwice();
            File.WriteAllText(_main, "{");

            ExpectError("Corrupt");
            Assert.AreEqual(SaveLoadProblem.UsedBackup, RestoreInto(new FakeSaveable(Section, 1, Json)).LoadProblem);
        }

        [Test]
        public void LoadProblem_BrokenMainAndNoBackup_IsDamaged()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_main, string.Empty);

            ExpectError("Corrupt");
            Assert.AreEqual(SaveLoadProblem.Damaged, new SaveSystem(_directory).LoadProblem);
        }

        [Test]
        public void LoadProblem_NewerFormat_IsNewerVersionEvenWithBackup()
        {
            WriteTwice();
            File.WriteAllText(_main, NewerFormat);

            ExpectError("NewerFormat");
            Assert.AreEqual(SaveLoadProblem.NewerVersion, new SaveSystem(_directory).LoadProblem);
        }

        [Test]
        public void LoadProblem_SectionFromNewerVersion_AppearsOnRegister()
        {
            var writer = new SaveSystem(_directory);
            writer.Register(new FakeSaveable(Section, 2, Json));
            writer.Save();
            var saves = new SaveSystem(_directory);
            Assert.AreEqual(SaveLoadProblem.None, saves.LoadProblem);

            ExpectError("NewerSection");
            saves.Register(new FakeSaveable(Section, 1, Json));

            Assert.AreEqual(SaveLoadProblem.NewerVersion, saves.LoadProblem);
        }

        [Test]
        public void LoadProblem_SectionThatCannotBeRestored_IsDamaged()
        {
            WriteTwice();

            LogAssert.Expect(LogType.Exception, new Regex("restore boom"));
            SaveSystem saves = RestoreInto(new FakeSaveable(Section, 1, Json) { ThrowOnRestore = true });

            Assert.AreEqual(SaveLoadProblem.Damaged, saves.LoadProblem);
        }

        private static void ExpectError(string code)
        {
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] " + code + ":"));
        }

        private SaveSystem RestoreInto(FakeSaveable owner)
        {
            var saves = new SaveSystem(_directory);
            saves.Register(owner);
            return saves;
        }

        // 두 번 써서 백업까지 만든다
        private void WriteTwice()
        {
            var saves = new SaveSystem(_directory);
            var owner = new FakeSaveable(Section, 1, "{\"_day\":2}");
            saves.Register(owner);
            saves.Save();
            owner.Json = Json;
            saves.Save();
            Assert.IsTrue(File.Exists(_main + BackupSuffix));
        }
    }
}
