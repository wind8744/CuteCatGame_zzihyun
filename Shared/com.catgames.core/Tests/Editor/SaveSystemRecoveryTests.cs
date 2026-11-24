using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    public sealed class SaveSystemRecoveryTests
    {
        private const string TestRootFolderName = "catgames-core-tests";
        private const string SaveFolderName = "save";
        private const string SeedFolderName = "seed";
        private const string BackupSuffix = ".bak";
        private const string OlderClockJson = "{\"_day\":2,\"_minuteOfDay\":500}";
        private const string LatestClockJson = "{\"_day\":3,\"_minuteOfDay\":700}";
        private const string NextClockJson = "{\"_day\":9,\"_minuteOfDay\":400}";
        private const string CorruptAsideSuffix = ".corrupt-1000";
        private const string NewerAsideSuffix = ".newer-1000";
        private const string CorruptLogPattern = @"\[SaveSystem\] Corrupt:.*save\.json\.corrupt-1000";
        private const string BackupCorruptLogPattern = @"\[SaveSystem\] Corrupt:.*save\.json\.bak\.corrupt-1000";
        private const string NewerFormatLogPattern = @"\[SaveSystem\] NewerFormat:";
        private const string FormatVersionKey = "\"_formatVersion\":";
        private const string FormatVersionOne = "\"_formatVersion\":1";
        private const string SectionVersionOne = "\"_version\":1";
        private const string SectionVersionTwo = "\"_version\":2";
        private const string ValidSection = "{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{}\"}";
        private const string GoldenClockJson = "{\"_day\":3,\"_minuteOfDay\":615}";
        private const string GoldenWorldJson = "{\"_regionId\":\"Farm\",\"_cellX\":16,\"_cellY\":1}";
        private const long GoldenSavedAtUnix = 1795535276L;
        private const int ZeroFilledLength = 64;
        private const byte Utf8BomFirstByte = 0xEF;

        // M2 가 쓰는 세이브 파일의 글자 그대로다 (명세 3.4절). 앞으로 고치지 않는다: 나중 빌드가 이 파일을 읽는지 지킨다.
        private const string GoldenText = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        private string _root;
        private string _directory;
        private long _now;

        [SetUp]
        public void SetUp()
        {
            // 테스트마다 루트 폴더 하나를 만든다. 세이브 폴더(_directory)는 만들지 않는다: SaveSystem 이 첫 쓰기 때 만든다.
            _root = Path.Combine(Path.GetTempPath(), TestRootFolderName, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _directory = Path.Combine(_root, SaveFolderName);
            _now = 1000L;
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        [TestCase("Empty")]
        [TestCase("Spaces")]
        [TestCase("OpenBrace")]
        [TestCase("FirstHalf")]
        [TestCase("MissingLastChar")]
        [TestCase("NotJson")]
        [TestCase("RootArray")]
        [TestCase("EmptyObject")]
        [TestCase("FormatZero")]
        [TestCase("NoSections")]
        [TestCase("EmptySectionId")]
        [TestCase("SectionVersionNotNumber")]
        [TestCase("EmptySectionJson")]
        [TestCase("DuplicateSectionId")]
        public void Load_CorruptMain_UsesBackupAndSetsMainAside(string kind)
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string content = CreateCorruptContent(kind);
            WriteGoodFile(main + BackupSuffix, OlderClockJson);
            WriteRawFile(main, content);

            LogAssert.Expect(LogType.Error, new Regex(CorruptLogPattern));
            var saves = new SaveSystem(_directory, () => _now);

            AssertRecoveredFromBackup(saves, main);
            Assert.AreEqual(content, File.ReadAllText(main + CorruptAsideSuffix), "옮겨 둔 파일의 내용이 달라졌다");
        }

        [Test]
        public void Load_ZeroFilledMain_UsesBackup()
        {
            // 전원이 끊긴 뒤의 모습: 이름 교체만 남고 내용이 NUL 바이트로 채워져 있다.
            string main = Path.Combine(_directory, SaveSystem.FileName);
            var zeros = new byte[ZeroFilledLength];
            WriteGoodFile(main + BackupSuffix, OlderClockJson);
            Directory.CreateDirectory(_directory);
            File.WriteAllBytes(main, zeros);

            LogAssert.Expect(LogType.Error, new Regex(CorruptLogPattern));
            var saves = new SaveSystem(_directory, () => _now);

            AssertRecoveredFromBackup(saves, main);
            CollectionAssert.AreEqual(zeros, File.ReadAllBytes(main + CorruptAsideSuffix), "옮겨 둔 파일의 내용이 달라졌다");
        }

        [Test]
        public void Load_CorruptMainTwice_KeepsBothAsideFiles()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string first = CreateCorruptContent("NotJson");
            string second = CreateCorruptContent("OpenBrace");

            WriteRawFile(main, first);
            LogAssert.Expect(LogType.Error, new Regex(CorruptLogPattern));
            var firstSaves = new SaveSystem(_directory, () => _now);
            Assert.IsFalse(firstSaves.HasSave);

            // 같은 초에 한 번 더 깨진다. 먼저 옮겨 둔 파일을 덮지 않고 번호를 붙인다.
            WriteRawFile(main, second);
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] Corrupt:.*save\.json\.corrupt-1000-2"));
            var secondSaves = new SaveSystem(_directory, () => _now);
            Assert.IsFalse(secondSaves.HasSave);

            CollectionAssert.AreEqual(
                new[] { SaveSystem.FileName + CorruptAsideSuffix, SaveSystem.FileName + CorruptAsideSuffix + "-2" },
                GetSaveFolderEntryNames());
            Assert.AreEqual(first, File.ReadAllText(main + CorruptAsideSuffix), "먼저 옮겨 둔 파일을 덮었다");
            Assert.AreEqual(second, File.ReadAllText(main + CorruptAsideSuffix + "-2"));
        }

        [Test]
        public void Load_CorruptMainAndBackup_StartsEmptyAndKeepsBothAside()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            string mainContent = CreateCorruptContent("NotJson");
            string backupContent = CreateCorruptContent("EmptyObject");
            WriteRawFile(main, mainContent);
            WriteRawFile(backup, backupContent);

            // 주 파일, 백업 순으로 옮긴다.
            LogAssert.Expect(LogType.Error, new Regex(CorruptLogPattern));
            LogAssert.Expect(LogType.Error, new Regex(BackupCorruptLogPattern));
            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsFalse(saves.HasSave);
            Assert.AreEqual(0L, saves.SavedAtUnix);
            CollectionAssert.AreEqual(
                new[] { SaveSystem.FileName + BackupSuffix + CorruptAsideSuffix, SaveSystem.FileName + CorruptAsideSuffix },
                GetSaveFolderEntryNames());
            Assert.AreEqual(mainContent, File.ReadAllText(main + CorruptAsideSuffix));
            Assert.AreEqual(backupContent, File.ReadAllText(backup + CorruptAsideSuffix));
        }

        [Test]
        public void Load_MainMissing_UsesBackupSilently()
        {
            // 쓰는 도중(회전 뒤, 임시 파일을 놓기 전)에 죽은 정상 경로다. 오류가 아니다.
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            WriteGoodFile(backup, OlderClockJson);
            string backupText = File.ReadAllText(backup);

            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsTrue(saves.HasSave);
            Assert.AreEqual(_now, saves.SavedAtUnix);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));
            Assert.AreEqual(OlderClockJson, clock.RestoredJson);
            Assert.IsFalse(File.Exists(main));
            Assert.AreEqual(backupText, File.ReadAllText(backup));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Load_CorruptBackupWithReadableMain_SetsBackupAside()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            string content = CreateCorruptContent("NotJson");
            WriteGoodFile(main, LatestClockJson);
            WriteRawFile(backup, content);
            string mainText = File.ReadAllText(main);

            LogAssert.Expect(LogType.Error, new Regex(BackupCorruptLogPattern));
            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsTrue(saves.HasSave);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));
            Assert.AreEqual(LatestClockJson, clock.RestoredJson);
            Assert.AreEqual(mainText, File.ReadAllText(main), "멀쩡한 주 파일을 건드렸다");
            Assert.IsFalse(File.Exists(backup), "깨진 백업이 제자리에 남았다");
            Assert.AreEqual(content, File.ReadAllText(backup + CorruptAsideSuffix));
        }

        [Test]
        public void Save_AfterRecoveryFromBackup_KeepsGoodBackup()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            WriteGoodFile(backup, OlderClockJson);
            WriteRawFile(main, CreateCorruptContent("NotJson"));
            string backupText = File.ReadAllText(backup);

            LogAssert.Expect(LogType.Error, new Regex(CorruptLogPattern));
            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));

            // 깨진 주 파일은 이미 옮겨졌으므로 회전할 것이 없다. 깨진 파일이 백업 자리로 밀려 멀쩡한 백업을 지우면 안 된다.
            Assert.IsTrue(saves.Save());
            Assert.AreEqual(backupText, File.ReadAllText(backup), "복구에 쓴 백업은 한 세대 더 남는다");
            var reader = new FakeSaveable("clock", 1, null);
            Assert.IsTrue(new SaveSystem(_directory, () => _now).Register(reader));
            Assert.AreEqual(NextClockJson, reader.RestoredJson);
        }

        [Test]
        public void Load_NewerFormatMain_DoesNotFallBackAndTouchesNothing()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            WriteGoodFile(backup, OlderClockJson);
            string newerText = WriteFileWithFormatVersion(main, LatestClockJson, "2");
            string backupText = File.ReadAllText(backup);

            LogAssert.Expect(LogType.Error, new Regex(NewerFormatLogPattern));
            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsFalse(saves.HasSave, "더 새 형식의 주 파일에서는 백업으로 물러나지 않는다");
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsFalse(saves.Register(clock));
            Assert.AreEqual(0, clock.RestoreCount);
            CollectionAssert.AreEqual(
                new[] { SaveSystem.FileName, SaveSystem.FileName + BackupSuffix },
                GetSaveFolderEntryNames());
            Assert.AreEqual(newerText, File.ReadAllText(main), "더 새 형식의 파일을 읽는 단계에서 건드렸다");
            Assert.AreEqual(backupText, File.ReadAllText(backup));
        }

        [Test]
        public void Save_AfterNewerFormatMain_SetsMainAsideBeforeWriting()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            WriteGoodFile(backup, OlderClockJson);
            string newerText = WriteFileWithFormatVersion(main, LatestClockJson, "2");
            string backupText = File.ReadAllText(backup);

            LogAssert.Expect(LogType.Error, new Regex(NewerFormatLogPattern));
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, NextClockJson));

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(newerText, File.ReadAllText(main + NewerAsideSuffix), "더 새 형식의 파일은 덮어쓰기 전에 옮겨 둔다");
            StringAssert.Contains(FormatVersionOne, File.ReadAllText(main));
            Assert.AreEqual(backupText, File.ReadAllText(backup), "옮겨 둔 뒤에는 회전할 주 파일이 없다");
            var reader = new FakeSaveable("clock", 1, null);
            Assert.IsTrue(new SaveSystem(_directory, () => _now).Register(reader));
            Assert.AreEqual(NextClockJson, reader.RestoredJson);
        }

        [Test]
        public void Load_NewerFormatBackup_IsSetAsideBeforeFirstWrite()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            WriteGoodFile(main, LatestClockJson);
            string newerBackupText = WriteFileWithFormatVersion(backup, OlderClockJson, "7");
            string mainText = File.ReadAllText(main);

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] NewerFormat:.*save\.json\.bak"));
            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsTrue(saves.HasSave);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));
            Assert.AreEqual(LatestClockJson, clock.RestoredJson);
            Assert.AreEqual(newerBackupText, File.ReadAllText(backup), "더 새 형식의 백업을 읽는 단계에서 건드렸다");

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(newerBackupText, File.ReadAllText(backup + NewerAsideSuffix), "더 새 형식의 백업은 회전으로 지우기 전에 옮겨 둔다");
            Assert.AreEqual(mainText, File.ReadAllText(backup), "직전 주 파일이 새 백업이 된다");
        }

        [Test]
        public void Register_StoredVersionNewer_SkipsRestoreAndPreservesOriginalBeforeWrite()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteGoodFile(main, LatestClockJson);
            string original = File.ReadAllText(main).Replace(SectionVersionOne, SectionVersionTwo);
            StringAssert.Contains(SectionVersionTwo, original, "준비: 섹션 버전을 올리지 못했다");
            File.WriteAllText(main, original);

            var saves = new SaveSystem(_directory, () => _now);
            Assert.IsTrue(saves.HasSave);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] NewerSection:.*clock"));
            Assert.IsFalse(saves.Register(clock));
            Assert.AreEqual(0, clock.RestoreCount);
            Assert.AreEqual(original, File.ReadAllText(main), "저장하기 전에는 원본이 제자리에 있다");

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(original, File.ReadAllText(main + NewerAsideSuffix), "더 새 섹션이 든 원본은 덮어쓰기 전에 옮겨 둔다");
            var reader = new FakeSaveable("clock", 1, null);
            Assert.IsTrue(new SaveSystem(_directory, () => _now).Register(reader));
            Assert.AreEqual(1, reader.RestoredVersion);
            Assert.AreEqual(NextClockJson, reader.RestoredJson);
        }

        [Test]
        public void Register_RestoreThrows_LogsAndPreservesOriginalBeforeWrite()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteGoodFile(main, OlderClockJson);
            string original = File.ReadAllText(main);

            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, NextClockJson) { ThrowOnRestore = true };
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: restore boom"));
            Assert.IsFalse(saves.Register(clock));
            Assert.AreEqual(original, File.ReadAllText(main), "저장하기 전에는 원본이 제자리에 있다");

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(original, File.ReadAllText(main + CorruptAsideSuffix), "복원하지 못한 원본은 덮어쓰기 전에 옮겨 둔다");

            // 원본은 한 번만 옮긴다. 그 뒤의 저장은 이 실행이 쓴 파일을 회전할 뿐이다.
            clock.Json = LatestClockJson;
            _now += 5;
            Assert.IsTrue(saves.Save());
            CollectionAssert.AreEqual(
                new[] { SaveSystem.FileName, SaveSystem.FileName + BackupSuffix, SaveSystem.FileName + CorruptAsideSuffix },
                GetSaveFolderEntryNames());
            Assert.AreEqual(original, File.ReadAllText(main + CorruptAsideSuffix));
        }

        [Test]
        public void Save_AfterRestoreThrows_KeepsOriginalAsBackup()
        {
            // 복원되지 않은 섹션이 있어도 올린 파일은 지금의 진행이다. 사본만 남기고 원본은 회전으로 백업이 돼야
            // 새 파일을 놓기 전에 죽어도 직전 세대가 남는다.
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteGoodFile(main, OlderClockJson);
            string original = File.ReadAllText(main);

            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, NextClockJson) { ThrowOnRestore = true };
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: restore boom"));
            Assert.IsFalse(saves.Register(clock));

            Assert.IsTrue(saves.Save());

            Assert.AreEqual(original, File.ReadAllText(main + BackupSuffix), "원본이 백업 자리로 회전되지 않았다");
            Assert.AreEqual(original, File.ReadAllText(main + CorruptAsideSuffix), "원본의 사본이 남지 않았다");
            StringAssert.Contains("\\\"_day\\\":9", File.ReadAllText(main), "새 파일이 놓이지 않았다");
            CollectionAssert.AreEqual(
                new[] { SaveSystem.FileName, SaveSystem.FileName + BackupSuffix, SaveSystem.FileName + CorruptAsideSuffix },
                GetSaveFolderEntryNames());
        }

        [Test]
        public void Save_AfterRestoreThrowsFromBackup_KeepsBackupInPlace()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteGoodFile(main + BackupSuffix, OlderClockJson);
            string original = File.ReadAllText(main + BackupSuffix);

            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, NextClockJson) { ThrowOnRestore = true };
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: restore boom"));
            Assert.IsFalse(saves.Register(clock));

            Assert.IsTrue(saves.Save());

            Assert.AreEqual(original, File.ReadAllText(main + BackupSuffix), "올린 백업이 제자리에 남지 않았다");
            Assert.AreEqual(original, File.ReadAllText(main + BackupSuffix + CorruptAsideSuffix), "백업의 사본이 남지 않았다");
            Assert.IsTrue(File.Exists(main), "새 파일이 놓이지 않았다");
        }

        [Test]
        public void Load_FileWithBom_IsReadable()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteGoodFile(main, LatestClockJson);
            File.WriteAllText(main, File.ReadAllText(main), new UTF8Encoding(true));
            Assert.AreEqual(Utf8BomFirstByte, File.ReadAllBytes(main)[0], "준비: BOM 이 붙지 않았다");

            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsTrue(saves.HasSave, "BOM 이 붙은 파일을 깨진 것으로 보았다");
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));
            Assert.AreEqual(LatestClockJson, clock.RestoredJson);
            Assert.IsTrue(File.Exists(main));
        }

        [Test]
        public void Load_GoldenV1File_RestoresSections()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteRawFile(main, GoldenText);

            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsTrue(saves.HasSave);
            Assert.AreEqual(GoldenSavedAtUnix, saves.SavedAtUnix);
            var clock = new FakeSaveable("clock", 1, null);
            var world = new FakeSaveable("world", 1, null);
            Assert.IsTrue(saves.Register(clock));
            Assert.IsTrue(saves.Register(world));
            Assert.AreEqual(1, clock.RestoredVersion);
            Assert.AreEqual(GoldenClockJson, clock.RestoredJson);
            Assert.AreEqual(1, world.RestoredVersion);
            Assert.AreEqual(GoldenWorldJson, world.RestoredJson);
        }

        [Test]
        public void Load_UnreadableMain_UsesBackupAndSetsMainAsideBeforeWrite()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            string backup = main + BackupSuffix;
            WriteGoodFile(backup, OlderClockJson);
            WriteGoodFile(main, LatestClockJson);
            string mainText = File.ReadAllText(main);
            string backupText = File.ReadAllText(backup);

            // 다른 핸들이 공유 없이 쥐고 있는 동안에는 File.ReadAllText 가 IOException 을 던진다 (읽기 실패).
            SaveSystem saves;
            using (new FileStream(main, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] ReadFailed:"));
                saves = new SaveSystem(_directory, () => _now);
            }

            Assert.IsTrue(saves.HasSave, "읽지 못한 주 파일 대신 백업을 써야 한다");
            Assert.AreEqual(mainText, File.ReadAllText(main), "읽지 못한 파일을 읽는 단계에서 건드렸다");
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));
            Assert.AreEqual(OlderClockJson, clock.RestoredJson);

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(mainText, File.ReadAllText(main + ".unread-1000"), "읽지 못한 주 파일은 덮어쓰기 전에 옮겨 둔다");
            Assert.AreEqual(backupText, File.ReadAllText(backup), "복구에 쓴 백업은 한 세대 더 남는다");
            var reader = new FakeSaveable("clock", 1, null);
            Assert.IsTrue(new SaveSystem(_directory, () => _now).Register(reader));
            Assert.AreEqual(NextClockJson, reader.RestoredJson);
        }

        [Test]
        public void Save_SetAsideBlocked_ReturnsFalseAndOverwritesNothing()
        {
            string main = Path.Combine(_directory, SaveSystem.FileName);
            WriteGoodFile(main, OlderClockJson);
            string newerText = File.ReadAllText(main).Replace("\"_formatVersion\":1", "\"_formatVersion\":2");
            File.WriteAllText(main, newerText);

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] NewerFormat:"));
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, NextClockJson));

            // 치워 둘 이름 자리에 폴더를 둔다. 이름 고르기는 파일만 보므로 이 이름을 피하지 못하고 옮기기가 실패한다.
            string blocker = main + ".newer-1000";
            Directory.CreateDirectory(blocker);
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] AsideFailed:"));
            Assert.IsFalse(saves.Save());
            Assert.AreEqual(newerText, File.ReadAllText(main), "치워 두지 못했는데 덮어썼다");
            Assert.IsFalse(File.Exists(main + BackupSuffix), "치워 두지 못했는데 백업으로 밀었다");

            // 막힌 것이 풀리면 다음 저장에서 다시 시도한다.
            Directory.Delete(blocker);
            _now += 5;
            Assert.IsTrue(saves.Save());
            Assert.AreEqual(newerText, File.ReadAllText(main + ".newer-1005"));
        }

        // 정상 세이브 파일을 path 에 만든다. 루트 아래 다른 폴더의 SaveSystem 으로 저장한 뒤 그 파일을 복사한다.
        private void WriteGoodFile(string path, string clockJson)
        {
            string seed = Path.Combine(_root, SeedFolderName, Guid.NewGuid().ToString("N"));
            var saves = new SaveSystem(seed, () => _now);
            saves.Register(new FakeSaveable("clock", 1, clockJson));
            Assert.IsTrue(saves.Save(), "정상 파일을 만들지 못했다");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy(Path.Combine(seed, SaveSystem.FileName), path, true);
        }

        // 이 클래스가 쓴 파일이라면 생길 수 없는 내용을 종류 이름으로 만든다 ([TestCase] 의 인자는 결과의 테스트 이름이 된다).
        private static string CreateCorruptContent(string kind)
        {
            switch (kind)
            {
                case "Empty":
                    return string.Empty;
                case "Spaces":
                    return "   ";
                case "OpenBrace":
                    return "{";
                case "FirstHalf":
                    return GoldenText.Substring(0, GoldenText.Length / 2);
                case "MissingLastChar":
                    return GoldenText.Substring(0, GoldenText.Length - 1);
                case "NotJson":
                    return "not json";
                case "RootArray":
                    return "[]";
                case "EmptyObject":
                    return "{}";
                case "FormatZero":
                    return CreateEnvelope("0", ValidSection);
                case "NoSections":
                    return CreateEnvelope("1", string.Empty);
                case "EmptySectionId":
                    return CreateEnvelope("1", "{\"_id\":\"\",\"_version\":1,\"_json\":\"{}\"}");
                case "SectionVersionNotNumber":
                    return CreateEnvelope("1", "{\"_id\":\"clock\",\"_version\":\"x\",\"_json\":\"{}\"}");
                case "EmptySectionJson":
                    return CreateEnvelope("1", "{\"_id\":\"clock\",\"_version\":1,\"_json\":\"\"}");
                case "DuplicateSectionId":
                    return CreateEnvelope("1", ValidSection + "," + ValidSection);
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        // CreateEnvelope("1", ValidSection) 은 읽을 수 있는 파일이다. 종류마다 거기서 한 군데만 어긋나게 만든다.
        private static string CreateEnvelope(string formatVersion, string sections)
        {
            return "{" + FormatVersionKey + formatVersion + ",\"_savedAtUnix\":1000,\"_sections\":[" + sections + "]}";
        }

        // 깨진 주 파일이 제자리에서 치워지고 백업(OlderClockJson)으로 복구됐는지 본다.
        private static void AssertRecoveredFromBackup(SaveSystem saves, string main)
        {
            Assert.IsTrue(saves.HasSave, "깨진 주 파일 대신 백업을 써야 한다");
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));
            Assert.AreEqual(OlderClockJson, clock.RestoredJson);
            Assert.IsFalse(File.Exists(main), "깨진 주 파일이 제자리에 남았다");
        }

        // 세이브 폴더에 글자를 그대로 쓴다. 세이브 폴더는 첫 저장 전에는 없으므로 먼저 만든다.
        private void WriteRawFile(string path, string text)
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(path, text);
        }

        // 정상 파일을 만든 뒤 엔벨로프의 형식 버전만 바꿔 쓴다. 쓴 글자를 돌려준다.
        private string WriteFileWithFormatVersion(string path, string clockJson, string formatVersion)
        {
            WriteGoodFile(path, clockJson);
            string replacement = FormatVersionKey + formatVersion;
            string text = File.ReadAllText(path).Replace(FormatVersionOne, replacement);
            StringAssert.Contains(replacement, text, "준비: 형식 버전을 바꾸지 못했다");
            File.WriteAllText(path, text);
            return text;
        }

        // 세이브 폴더에 있는 것의 이름을 글자 순으로 돌려준다 (폴더 포함).
        private string[] GetSaveFolderEntryNames()
        {
            string[] entries = Directory.GetFileSystemEntries(_directory);
            for (int i = 0; i < entries.Length; i++)
            {
                entries[i] = Path.GetFileName(entries[i]);
            }

            Array.Sort(entries, StringComparer.Ordinal);
            return entries;
        }
    }
}
