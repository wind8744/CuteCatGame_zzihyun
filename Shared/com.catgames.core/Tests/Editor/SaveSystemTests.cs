using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    public sealed class SaveSystemTests
    {
        private const string TestRootFolderName = "catgames-core-tests";
        private const string SaveFolderName = "save";
        private const string SeedFolderName = "seed";
        private const string MainFileName = "save.json";
        private const string BackupSuffix = ".bak";
        private const string TempSuffix = ".tmp";
        private const long GoldenSavedAtUnix = 1795535276L;
        private const string GoldenClockJson = "{\"_day\":3,\"_minuteOfDay\":615}";
        private const string GoldenWorldJson = "{\"_regionId\":\"Farm\",\"_cellX\":16,\"_cellY\":1}";

        // 세이브 파일 형식의 골든 문자열 (버전 1). 고치지 않는다. 깨지면 형식 버전을 올리라는 신호다.
        private const string GoldenFileText = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        private const string OlderClockJson = "{\"_day\":2,\"_minuteOfDay\":500}";
        private const string NextClockJson = "{\"_day\":9,\"_minuteOfDay\":400}";
        private const string OlderWorldJson = "{\"_regionId\":\"Village\",\"_cellX\":4,\"_cellY\":2}";
        private const string NextWorldJson = "{\"_regionId\":\"Home\",\"_cellX\":2,\"_cellY\":3}";
        private const string CountV1Json = "{\"_count\":3}";
        private const string CountV2Json = "{\"_total\":3}";
        private const string FutureJson = "{\"_seeds\":[1,2,3],\"_note\":\"later\"}";
        private const string NonAsciiJson = "{\"_sound\":\"냥\"}";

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

        [Test]
        public void Constructor_EmptyDirectory_HasNoSave()
        {
            Directory.CreateDirectory(_directory);

            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsFalse(saves.HasSave);
            Assert.AreEqual(0L, saves.SavedAtUnix);
            Assert.AreEqual(Path.Combine(_directory, MainFileName), saves.FilePath);
            Assert.IsEmpty(Directory.GetFileSystemEntries(_directory), "읽기만 했는데 폴더에 무엇인가 생겼다");
        }

        [Test]
        public void Constructor_MissingDirectory_DoesNotCreateIt()
        {
            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsFalse(saves.HasSave);
            Assert.IsFalse(Directory.Exists(_directory), "만드는 것만으로 세이브 폴더가 생겼다");
        }

        [Test]
        public void Constructor_NullOrEmptyDirectory_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SaveSystem(null, () => _now));
            Assert.Throws<ArgumentException>(() => new SaveSystem(string.Empty, () => _now));
        }

        [Test]
        public void Save_WithoutSaveables_WritesNothing()
        {
            var saves = new SaveSystem(_directory, () => _now);

            Assert.IsFalse(saves.Save());
            Assert.IsFalse(Directory.Exists(_directory), "쓸 것이 없는데 세이브 폴더를 만들었다");
            Assert.IsFalse(File.Exists(saves.FilePath));
        }

        [Test]
        public void Save_ThenNewInstance_RestoresCapturedState()
        {
            var saves = new SaveSystem(_directory, () => _now);
            Assert.IsFalse(saves.Register(new FakeSaveable("clock", 1, GoldenClockJson)), "저장이 없는데 복원했다고 했다");
            Assert.IsTrue(saves.Save());
            Assert.IsTrue(saves.HasSave);
            Assert.AreEqual(1000L, saves.SavedAtUnix);

            var reloaded = new SaveSystem(_directory, () => _now);
            var reader = new FakeSaveable("clock", 1, null);

            Assert.IsTrue(reloaded.HasSave);
            Assert.AreEqual(1000L, reloaded.SavedAtUnix);
            Assert.IsTrue(reloaded.Register(reader));
            Assert.AreEqual(1, reader.RestoredVersion);
            Assert.AreEqual(GoldenClockJson, reader.RestoredJson);
        }

        [Test]
        public void Save_WritesExactGoldenText()
        {
            _now = GoldenSavedAtUnix;
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));
            saves.Register(new FakeSaveable("world", 1, GoldenWorldJson));

            Assert.IsTrue(saves.Save());

            Assert.AreEqual(GoldenFileText, File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_FileIsUtf8WithoutBom()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, NonAsciiJson));

            Assert.IsTrue(saves.Save());

            byte[] bytes = File.ReadAllBytes(saves.FilePath);
            byte[] expected = new UTF8Encoding(false).GetBytes(FileText(1000L, SectionText("clock", 1, NonAsciiJson)));
            Assert.AreEqual((byte)'{', bytes[0], "파일이 BOM 으로 시작한다");
            CollectionAssert.AreEqual(expected, bytes);
        }

        [Test]
        public void Save_Twice_KeepsPreviousFileAsBackup()
        {
            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, OlderClockJson);
            saves.Register(clock);
            Assert.IsTrue(saves.Save());
            string firstText = File.ReadAllText(saves.FilePath);

            clock.Json = NextClockJson;
            Assert.IsTrue(saves.Save());

            Assert.AreEqual(firstText, File.ReadAllText(saves.FilePath + BackupSuffix));
            Assert.AreEqual(FileText(1000L, SectionText("clock", 1, NextClockJson)), File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_LeavesNoTempFile()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));

            Assert.IsTrue(saves.Save());

            Assert.IsFalse(File.Exists(saves.FilePath + TempSuffix));
        }

        [Test]
        public void Save_WithStaleTempFile_Succeeds()
        {
            Directory.CreateDirectory(_directory);
            string temp = Path.Combine(_directory, MainFileName) + TempSuffix;
            File.WriteAllText(temp, "stale garbage that is longer than nothing");
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));

            Assert.IsTrue(saves.Save());

            Assert.IsFalse(File.Exists(temp));
            Assert.AreEqual(FileText(1000L, SectionText("clock", 1, GoldenClockJson)), File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_SameContentWithinInterval_SkipsWrite()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));
            Assert.IsTrue(saves.Save());
            string firstText = File.ReadAllText(saves.FilePath);

            Assert.IsFalse(saves.Save(), "같은 초에 같은 내용을 다시 썼다");
            _now += 1;
            Assert.IsFalse(saves.Save(), "1초 뒤에 같은 내용을 다시 썼다");

            Assert.IsFalse(File.Exists(saves.FilePath + BackupSuffix));
            Assert.AreEqual(firstText, File.ReadAllText(saves.FilePath));
            Assert.AreEqual(1000L, saves.SavedAtUnix);
        }

        [Test]
        public void Save_SameContentAfterInterval_WritesWithNewTimestamp()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));
            Assert.IsTrue(saves.Save());
            string firstText = File.ReadAllText(saves.FilePath);

            _now += SaveSystem.MinRewriteIntervalSeconds;
            Assert.IsTrue(saves.Save());

            Assert.AreEqual(1002L, saves.SavedAtUnix);
            Assert.AreEqual(FileText(1002L, SectionText("clock", 1, GoldenClockJson)), File.ReadAllText(saves.FilePath));
            Assert.AreEqual(firstText, File.ReadAllText(saves.FilePath + BackupSuffix));
        }

        [Test]
        public void Save_ChangedContentWithinInterval_Writes()
        {
            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, OlderClockJson);
            saves.Register(clock);
            Assert.IsTrue(saves.Save());

            clock.Json = NextClockJson;

            Assert.IsTrue(saves.Save(), "내용이 바뀌었는데 같은 초라고 건너뛰었다");
            Assert.AreEqual(FileText(1000L, SectionText("clock", 1, NextClockJson)), File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_ClockWentBackwards_Writes()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));
            Assert.IsTrue(saves.Save());

            _now -= 10;

            Assert.IsTrue(saves.Save(), "시계가 뒤로 갔을 때 같은 내용을 건너뛰었다");
            Assert.AreEqual(990L, saves.SavedAtUnix);
            Assert.AreEqual(FileText(990L, SectionText("clock", 1, GoldenClockJson)), File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_DirectoryBlockedByFile_ReturnsFalseAndLogsError()
        {
            // 세이브 폴더가 만들어질 자리에 파일을 둔다. 부모인 _root 는 SetUp 이 만들어 두었다.
            File.WriteAllText(_directory, "blocked");
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] WriteFailed:"));
            bool isWritten = true;
            Assert.DoesNotThrow(() => isWritten = saves.Save());

            Assert.IsFalse(isWritten);
            Assert.AreEqual(0L, saves.SavedAtUnix, "쓰지 못했는데 저장 시각이 바뀌었다");
            Assert.AreEqual("blocked", File.ReadAllText(_directory));
        }

        [Test]
        public void IsFailing_BlockedThenFreed_FollowsTheLastWrite()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));
            Assert.IsFalse(saves.IsFailing, "아직 쓴 적이 없다");

            File.WriteAllText(_directory, "blocked");
            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] WriteFailed:"));
            saves.Save();
            Assert.IsTrue(saves.IsFailing);

            File.Delete(_directory);
            Assert.IsTrue(saves.Save(), "자리가 나면 같은 내용도 다시 쓴다");
            Assert.IsFalse(saves.IsFailing);
        }

        [Test]
        public void Register_WithStoredSection_RestoresWithStoredVersionAndJson()
        {
            WriteGoodFile(Path.Combine(_directory, MainFileName), new FakeSaveable("clock", 2, OlderClockJson));
            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 2, NextClockJson);

            Assert.IsTrue(saves.Register(clock));

            Assert.AreEqual(1, clock.RestoreCount);
            Assert.AreEqual(2, clock.RestoredVersion);
            Assert.AreEqual(OlderClockJson, clock.RestoredJson);
        }

        [Test]
        public void Register_WithoutStoredSection_DoesNotRestore()
        {
            var empty = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, GoldenClockJson);
            Assert.IsFalse(empty.Register(clock));
            Assert.AreEqual(0, clock.RestoreCount);

            // 파일은 있어도 그 id 의 섹션이 없으면 복원하지 않는다.
            WriteGoodFile(Path.Combine(_directory, MainFileName), new FakeSaveable("clock", 1, OlderClockJson));
            var loaded = new SaveSystem(_directory, () => _now);
            var world = new FakeSaveable("world", 1, GoldenWorldJson);
            Assert.IsTrue(loaded.HasSave);
            Assert.IsFalse(loaded.Register(world));
            Assert.AreEqual(0, world.RestoreCount);
        }

        [Test]
        public void Register_StoredVersionOlder_LetsSaveableMigrate()
        {
            WriteGoodFile(Path.Combine(_directory, MainFileName), new FakeSaveable("counter", 1, CountV1Json));
            var saves = new SaveSystem(_directory, () => _now);
            var counter = new FakeSaveable("counter", 2, CountV2Json);

            Assert.IsTrue(saves.Register(counter));
            Assert.AreEqual(1, counter.RestoredVersion, "저장돼 있던 버전을 넘겨야 주인이 옛 형식을 읽는다");
            Assert.AreEqual(CountV1Json, counter.RestoredJson);

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(FileText(1000L, SectionText("counter", 2, CountV2Json)), File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Register_NullOrInvalidSaveable_Throws()
        {
            var saves = new SaveSystem(_directory, () => _now);

            Assert.Throws<ArgumentNullException>(() => saves.Register(null));
            Assert.Throws<ArgumentException>(() => saves.Register(new FakeSaveable(string.Empty, 1, GoldenClockJson)));
            Assert.Throws<ArgumentException>(() => saves.Register(new FakeSaveable("clock", 0, GoldenClockJson)));

            Assert.IsFalse(saves.Save(), "거절한 객체가 등록돼 있다");
            Assert.IsFalse(File.Exists(saves.FilePath));
        }

        [Test]
        public void Register_SameIdAgain_ReplacesEarlierSaveable()
        {
            var saves = new SaveSystem(_directory, () => _now);
            int earlierCaptures = 0;
            var earlier = new FakeSaveable("clock", 1, OlderClockJson) { OnCapture = () => earlierCaptures++ };
            var later = new FakeSaveable("clock", 1, GoldenClockJson);
            saves.Register(earlier);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[SaveSystem\] ReplacedSaveable:.*clock"));
            saves.Register(later);

            Assert.IsTrue(saves.Save());
            Assert.AreEqual(0, earlierCaptures, "자리를 내준 객체를 캡처했다");
            Assert.AreEqual(FileText(1000L, SectionText("clock", 1, GoldenClockJson)), File.ReadAllText(saves.FilePath));

            // 이전 객체의 해제가 뒤늦게 와도 새 객체의 등록은 남는다 (씬 전환).
            saves.Unregister(earlier);
            later.Json = NextClockJson;
            Assert.IsTrue(saves.Save());
            Assert.AreEqual(0, earlierCaptures);
            Assert.AreEqual(FileText(1000L, SectionText("clock", 1, NextClockJson)), File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Register_SameInstanceTwice_DoesNotRestoreAgain()
        {
            WriteGoodFile(Path.Combine(_directory, MainFileName), new FakeSaveable("clock", 1, OlderClockJson));
            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsTrue(saves.Register(clock));

            LogAssert.Expect(LogType.Warning, new Regex(@"\[SaveSystem\] AlreadyRegistered:.*clock"));
            Assert.IsFalse(saves.Register(clock));

            Assert.AreEqual(1, clock.RestoreCount);
        }

        [Test]
        public void Unregister_OneOfTwo_KeepsItsLastSectionInNextSave()
        {
            var saves = new SaveSystem(_directory, () => _now);
            var clock = new FakeSaveable("clock", 1, GoldenClockJson);
            var world = new FakeSaveable("world", 1, OlderWorldJson);
            saves.Register(clock);
            saves.Register(world);
            Assert.IsTrue(saves.Save());

            saves.Unregister(clock);
            clock.Json = NextClockJson;
            world.Json = GoldenWorldJson;
            Assert.IsTrue(saves.Save());

            string expected = FileText(1000L, SectionText("clock", 1, GoldenClockJson), SectionText("world", 1, GoldenWorldJson));
            Assert.AreEqual(expected, File.ReadAllText(saves.FilePath), "해제한 주인의 마지막 섹션이 그대로 남아야 한다");
        }

        [Test]
        public void Save_KeepsSectionsNobodyRegistered()
        {
            WriteGoodFile(
                Path.Combine(_directory, MainFileName),
                new FakeSaveable("future", 3, FutureJson),
                new FakeSaveable("clock", 1, OlderClockJson));
            var saves = new SaveSystem(_directory, () => _now);
            var world = new FakeSaveable("world", 1, GoldenWorldJson);
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsFalse(saves.Register(world));
            Assert.IsTrue(saves.Register(clock));

            Assert.IsTrue(saves.Save());

            string expected = FileText(
                1000L,
                SectionText("future", 3, FutureJson),
                SectionText("clock", 1, NextClockJson),
                SectionText("world", 1, GoldenWorldJson));
            Assert.AreEqual(expected, File.ReadAllText(saves.FilePath), "주인이 없는 섹션은 글자 그대로, 읽은 순서대로 다시 쓴다");
        }

        [Test]
        public void Save_CaptureReturnsNullOrEmpty_KeepsPreviousSection()
        {
            var saves = new SaveSystem(_directory, () => _now);
            var a = new FakeSaveable("a", 1, GoldenClockJson);
            var b = new FakeSaveable("b", 1, OlderWorldJson);
            saves.Register(a);
            saves.Register(b);
            Assert.IsTrue(saves.Save());

            a.Json = null;
            b.Json = GoldenWorldJson;
            _now += 5;
            Assert.IsTrue(saves.Save());
            string afterNull = FileText(1005L, SectionText("a", 1, GoldenClockJson), SectionText("b", 1, GoldenWorldJson));
            Assert.AreEqual(afterNull, File.ReadAllText(saves.FilePath), "null 을 돌려준 섹션은 직전 값을 유지한다");

            a.Json = string.Empty;
            b.Json = NextWorldJson;
            _now += 5;
            Assert.IsTrue(saves.Save());
            string afterEmpty = FileText(1010L, SectionText("a", 1, GoldenClockJson), SectionText("b", 1, NextWorldJson));
            Assert.AreEqual(afterEmpty, File.ReadAllText(saves.FilePath), "빈 문자열을 돌려준 섹션은 직전 값을 유지한다");
        }

        [Test]
        public void Save_CaptureThrows_LogsAndKeepsPreviousSection()
        {
            var saves = new SaveSystem(_directory, () => _now);
            var a = new FakeSaveable("a", 1, GoldenClockJson);
            var b = new FakeSaveable("b", 1, OlderWorldJson);
            saves.Register(a);
            saves.Register(b);
            Assert.IsTrue(saves.Save());

            a.ThrowOnCapture = true;
            b.Json = GoldenWorldJson;
            _now += 5;
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: capture boom"));
            Assert.IsTrue(saves.Save());

            string expected = FileText(1005L, SectionText("a", 1, GoldenClockJson), SectionText("b", 1, GoldenWorldJson));
            Assert.AreEqual(expected, File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_CalledFromCaptureState_IsRejected()
        {
            var saves = new SaveSystem(_directory, () => _now);
            var a = new FakeSaveable("a", 1, GoldenClockJson);
            var b = new FakeSaveable("b", 1, GoldenWorldJson);
            saves.Register(a);
            saves.Register(b);
            a.OnCapture = () => saves.Save();

            // 안쪽 Save 의 예외가 a 의 캡처 실패로 처리된다. 바깥 저장은 나머지 섹션으로 끝까지 간다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException"));
            Assert.IsTrue(saves.Save());
            Assert.AreEqual(FileText(1000L, SectionText("b", 1, GoldenWorldJson)), File.ReadAllText(saves.FilePath));

            // 거절한 뒤에도 다음 저장은 정상으로 돈다.
            a.OnCapture = null;
            Assert.IsTrue(saves.Save());
            string expected = FileText(1000L, SectionText("b", 1, GoldenWorldJson), SectionText("a", 1, GoldenClockJson));
            Assert.AreEqual(expected, File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Clear_DropsSectionsButLeavesFile()
        {
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));
            Assert.IsTrue(saves.Save());
            string text = File.ReadAllText(saves.FilePath);

            saves.Clear();

            Assert.IsFalse(saves.HasSave);
            Assert.AreEqual(0L, saves.SavedAtUnix);
            Assert.AreEqual(text, File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Clear_ThenSaveWithoutSaveables_WritesNothing()
        {
            WriteGoodFile(Path.Combine(_directory, MainFileName), new FakeSaveable("clock", 1, OlderClockJson));
            var saves = new SaveSystem(_directory, () => _now);
            string text = File.ReadAllText(saves.FilePath);
            Assert.IsTrue(saves.HasSave);

            saves.Clear();
            _now += 5;

            Assert.IsFalse(saves.Save());
            Assert.AreEqual(text, File.ReadAllText(saves.FilePath), "비운 상태를 파일에 덮어썼다");
            Assert.IsFalse(File.Exists(saves.FilePath + BackupSuffix));
        }

        [Test]
        public void Clear_ThenSave_ReplacesFileAndKeepsOldAsBackup()
        {
            WriteGoodFile(
                Path.Combine(_directory, MainFileName),
                new FakeSaveable("clock", 1, OlderClockJson),
                new FakeSaveable("future", 3, FutureJson));
            var saves = new SaveSystem(_directory, () => _now);
            string oldText = File.ReadAllText(saves.FilePath);

            saves.Clear();
            var clock = new FakeSaveable("clock", 1, NextClockJson);
            Assert.IsFalse(saves.Register(clock), "비운 뒤에는 복원할 섹션이 없다");
            Assert.AreEqual(0, clock.RestoreCount);
            _now += 5;
            Assert.IsTrue(saves.Save());

            Assert.AreEqual(FileText(1005L, SectionText("clock", 1, NextClockJson)), File.ReadAllText(saves.FilePath));
            Assert.AreEqual(oldText, File.ReadAllText(saves.FilePath + BackupSuffix));
        }

        [Test]
        public void Save_NegativeClock_WritesZeroTimestamp()
        {
            _now = -5L;
            var saves = new SaveSystem(_directory, () => _now);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));

            Assert.IsTrue(saves.Save());

            Assert.AreEqual(0L, saves.SavedAtUnix);
            StringAssert.Contains("\"_savedAtUnix\":0,", File.ReadAllText(saves.FilePath));
        }

        [Test]
        public void Save_DefaultClock_StampsCurrentUtcUnixSeconds()
        {
            long before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var saves = new SaveSystem(_directory);
            saves.Register(new FakeSaveable("clock", 1, GoldenClockJson));

            Assert.IsTrue(saves.Save());

            long after = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Assert.That(saves.SavedAtUnix, Is.InRange(before, after), "기본 시계가 UTC 유닉스 초가 아니다");
        }

        // SaveSystem 이 쓰는 파일의 글자를 만든다 (골든 문자열과 같은 형식). sections 는 SectionText 가 만든 조각이다.
        private static string FileText(long savedAtUnix, params string[] sections)
        {
            return "{\"_formatVersion\":1,\"_savedAtUnix\":" + savedAtUnix.ToString(CultureInfo.InvariantCulture)
                + ",\"_sections\":[" + string.Join(",", sections) + "]}";
        }

        // 섹션 하나의 글자. json 은 문자열 값으로 들어가므로 역슬래시와 따옴표가 이스케이프된다.
        private static string SectionText(string id, int version, string json)
        {
            string escaped = json.Replace("\\", "\\\\").Replace("\"", "\\\"");
            return "{\"_id\":\"" + id + "\",\"_version\":" + version.ToString(CultureInfo.InvariantCulture)
                + ",\"_json\":\"" + escaped + "\"}";
        }

        // 정상 세이브 파일을 path 에 만든다. 루트 아래 다른 폴더의 SaveSystem 으로 저장한 뒤 그 파일을 복사한다.
        private void WriteGoodFile(string path, params FakeSaveable[] owners)
        {
            string seed = Path.Combine(_root, SeedFolderName, Guid.NewGuid().ToString("N"));
            var saves = new SaveSystem(seed, () => _now);
            for (int i = 0; i < owners.Length; i++)
            {
                saves.Register(owners[i]);
            }

            Assert.IsTrue(saves.Save(), "정상 파일을 만들지 못했다");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.Copy(Path.Combine(seed, SaveSystem.FileName), path, true);
        }
    }
}
