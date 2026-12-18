using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Core.Save;
using CatGames.Core.Settings;
using NUnit.Framework;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>기기 설정(언어, 좌우 반전, 음량, 진동, 흔들림 줄이기, 조준 보정)의 저장과 옛 버전 읽기. 전부 임시 폴더만 읽고 쓴다.</summary>
    public sealed class DeviceSettingsTests
    {
        private const long FixedNowUnix = 1800000000L;
        private const string LanguageKorean = "ko";
        private const string LanguageEnglish = "en";
        private const string GameSaveFolderName = "Save";
        private const string SettingsFolderName = "Settings";
        private const float HalfVolume = 0.5f;
        private const float QuarterVolume = 0.25f;
        private const string VersionTwoJson = "{\"_language\":\"ko\",\"_leftHanded\":true}";
        private const string NewerAsideSuffix = ".newer-" + "1800000000";

        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Application.temporaryCachePath, "DeviceSettingsTests", Guid.NewGuid().ToString("N"));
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
        public void LanguageCode_WithoutSave_IsNull()
        {
            DeviceSettings settings = CreateOnDisk();

            Assert.IsNull(settings.LanguageCode);
        }

        [Test]
        public void SetLanguageCode_WithCode_WritesFile()
        {
            DeviceSettings settings = CreateOnDisk();

            settings.SetLanguageCode(LanguageKorean);

            Assert.IsTrue(File.Exists(settings.FilePath), "설정 파일이 쓰이지 않았다");
            string text = File.ReadAllText(settings.FilePath);
            StringAssert.Contains(DeviceSettings.SectionId, text);
            StringAssert.Contains(LanguageKorean, text);
        }

        [Test]
        public void SetLanguageCode_ThenNewInstance_RestoresCode()
        {
            CreateOnDisk().SetLanguageCode(LanguageKorean);

            DeviceSettings reopened = CreateOnDisk();

            Assert.AreEqual(LanguageKorean, reopened.LanguageCode);
        }

        [Test]
        public void SetLanguageCode_ChangedThreeTimesQuickly_KeepsLast()
        {
            DeviceSettings settings = CreateOnDisk();

            settings.SetLanguageCode(LanguageKorean);
            settings.SetLanguageCode(LanguageEnglish);
            settings.SetLanguageCode(LanguageKorean);

            Assert.AreEqual(LanguageKorean, CreateOnDisk().LanguageCode, "같은 초 안에 세 번 바꾼 마지막 값이 파일에 없다");
        }

        [Test]
        public void SetLanguageCode_WithEmpty_Throws()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();

            Assert.Throws<ArgumentException>(() => settings.SetLanguageCode(string.Empty));
            Assert.Throws<ArgumentException>(() => settings.SetLanguageCode(null));
        }

        [Test]
        public void Constructor_WithNullStore_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DeviceSettings(null));
        }

        [Test]
        public void CreateVolatile_AfterSet_HasNoFile()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();

            settings.SetLanguageCode(LanguageKorean);

            Assert.AreEqual(LanguageKorean, settings.LanguageCode);
            Assert.IsNull(settings.FilePath);
            Assert.IsFalse(Directory.Exists(_root), "파일 없는 설정이 폴더를 만들었다");
        }

        [Test]
        public void Create_WithNewerVersionFile_LeavesUnsetAndKeepsFileAside()
        {
            // SaveSystem 이 더 새 버전의 섹션을 복원하지 않고 파일을 보존한다. DeviceSettings 는 그 값을 보지 못한다.
            string folder = Path.Combine(_root, SettingsFolderName);
            var writer = new SaveSystem(folder, () => FixedNowUnix);
            writer.Register(new VersionedSettingsSaveable(DeviceSettings.Version + 1, "{\"_language\":\"ko\"}"));
            writer.Save();
            string newerText = File.ReadAllText(Path.Combine(folder, SaveSystem.FileName));

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] NewerSection:.*" + DeviceSettings.SectionId));
            DeviceSettings settings = new DeviceSettings(new SaveSystem(folder, () => FixedNowUnix));

            Assert.IsNull(settings.LanguageCode, "더 새 버전의 값을 읽었다");
            Assert.AreEqual(newerText, File.ReadAllText(settings.FilePath), "읽는 단계에서 파일을 건드렸다");

            settings.SetLanguageCode(LanguageEnglish);

            Assert.AreEqual(
                newerText, File.ReadAllText(settings.FilePath + NewerAsideSuffix), "더 새 버전의 파일은 덮어쓰기 전에 옮겨 둔다");
            StringAssert.Contains(LanguageEnglish, File.ReadAllText(settings.FilePath));
        }

        [Test]
        public void IsLeftHanded_WithoutSave_IsFalse()
        {
            Assert.IsFalse(CreateOnDisk().IsLeftHanded, "처음에는 오른손 조작이다");
        }

        [Test]
        public void SetLeftHanded_ThenNewInstance_RestoresItAndLanguage()
        {
            DeviceSettings settings = CreateOnDisk();
            settings.SetLanguageCode(LanguageKorean);
            settings.SetLeftHanded(true);

            DeviceSettings reopened = CreateOnDisk();

            Assert.IsTrue(reopened.IsLeftHanded, "왼손 조작이 저장되지 않았다");
            Assert.AreEqual(LanguageKorean, reopened.LanguageCode, "언어가 함께 남지 않았다");

            reopened.SetLeftHanded(false);
            Assert.IsFalse(CreateOnDisk().IsLeftHanded, "오른손으로 되돌린 것이 저장되지 않았다");
        }

        [Test]
        public void RestoreState_VersionOne_KeepsLanguageAndIsRightHanded()
        {
            // 버전 1 의 섹션(M10d R2 전)에는 좌우 반전이 없다. 언어는 그대로 읽고 오른손 조작으로 둔다.
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLeftHanded(true);

            settings.RestoreState(1, "{\"_language\":\"ko\",\"_leftHanded\":true}");

            Assert.AreEqual(LanguageKorean, settings.LanguageCode);
            Assert.IsFalse(settings.IsLeftHanded, "버전 1 의 섹션에서 왼손 조작을 읽었다");
        }

        [Test]
        public void RestoreState_WithBrokenJson_LeavesUnset()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLanguageCode(LanguageEnglish);

            settings.RestoreState(DeviceSettings.Version, "this is not json");

            Assert.IsNull(settings.LanguageCode);
        }

        [Test]
        public void FilePath_OnStore_IsInsideSettingsFolder()
        {
            DeviceSettings settings = CreateOnDisk();

            Assert.AreEqual(
                Path.Combine(_root, SettingsFolderName, SaveSystem.FileName),
                settings.FilePath);
        }

        [Test]
        public void Save_OfSettings_DoesNotTouchGameSaveFolder()
        {
            string gameFolder = Path.Combine(_root, GameSaveFolderName);

            CreateOnDisk().SetLanguageCode(LanguageKorean);

            Assert.IsFalse(Directory.Exists(gameFolder), "기기 설정이 게임 저장 폴더를 만들었다");
            Assert.IsFalse(new SaveSystem(gameFolder, () => FixedNowUnix).HasSave, "설정만 있는데 게임 저장이 있다고 나온다 (Continue 가 켜진다)");
        }

        [Test]
        public void CaptureState_OfDto_HasEveryFieldInOrder()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLanguageCode(LanguageKorean);
            settings.SetLeftHanded(true);

            // 필드 이름이 파일의 키다. 이 글자가 바뀌면 옛 파일을 못 읽는다.
            Assert.AreEqual(
                "{\"_language\":\"ko\",\"_leftHanded\":true,\"_musicVolume\":1.0,\"_sfxVolume\":1.0,\"_vibration\":true,\"_reduceShake\":false,\"_aimAssist\":true}",
                settings.CaptureState());
        }

        [Test]
        public void NewSettings_WithoutSave_HaveDefaults()
        {
            DeviceSettings settings = CreateOnDisk();

            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.MusicVolume);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.SfxVolume);
            Assert.AreEqual(DeviceSettings.DefaultVibration, settings.IsVibrationOn);
            Assert.AreEqual(DeviceSettings.DefaultReduceShake, settings.IsReduceShakeOn);
            Assert.AreEqual(DeviceSettings.DefaultAimAssist, settings.IsAimAssistOn);
        }

        [Test]
        public void VersionTwoFile_OpenedByVersionThree_KeepsValuesAndDefaultsTheRest()
        {
            // 버전 2 를 쓰던 앱(첫 게임 M10d R2 – M11)이 남긴 파일을 그대로 만든다.
            string folder = Path.Combine(_root, SettingsFolderName);
            var writer = new SaveSystem(folder, () => FixedNowUnix);
            writer.Register(new VersionedSettingsSaveable(2, VersionTwoJson));
            writer.Save();
            string versionTwoText = File.ReadAllText(Path.Combine(folder, SaveSystem.FileName));

            DeviceSettings settings = CreateOnDisk();

            Assert.AreEqual(LanguageKorean, settings.LanguageCode);
            Assert.IsTrue(settings.IsLeftHanded);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.MusicVolume);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.SfxVolume);
            Assert.AreEqual(DeviceSettings.DefaultVibration, settings.IsVibrationOn);
            Assert.AreEqual(DeviceSettings.DefaultReduceShake, settings.IsReduceShakeOn);
            Assert.AreEqual(DeviceSettings.DefaultAimAssist, settings.IsAimAssistOn);
            Assert.AreEqual(versionTwoText, File.ReadAllText(settings.FilePath), "읽는 단계에서 파일을 건드렸다");

            settings.SetSfxVolume(HalfVolume);
            DeviceSettings reopened = CreateOnDisk();

            Assert.AreEqual(LanguageKorean, reopened.LanguageCode, "버전 3 으로 다시 쓴 뒤에도 언어가 남아야 한다");
            Assert.IsTrue(reopened.IsLeftHanded, "버전 3 으로 다시 쓴 뒤에도 왼손 조작이 남아야 한다");
            Assert.AreEqual(HalfVolume, reopened.SfxVolume);
            Assert.AreEqual(DeviceSettings.DefaultVolume, reopened.MusicVolume);
        }

        [Test]
        public void RestoreState_VersionTwoWithLaterFields_IgnoresThem()
        {
            // 버전 2 의 섹션에 버전 3 의 키가 있어도 (손으로 고친 파일) 그 버전에 없던 값은 읽지 않는다.
            DeviceSettings settings = DeviceSettings.CreateVolatile();

            settings.RestoreState(2, "{\"_language\":\"en\",\"_leftHanded\":false,\"_musicVolume\":0.0,\"_vibration\":false,\"_aimAssist\":false}");

            Assert.AreEqual(LanguageEnglish, settings.LanguageCode);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.MusicVolume);
            Assert.AreEqual(DeviceSettings.DefaultVibration, settings.IsVibrationOn);
            Assert.AreEqual(DeviceSettings.DefaultAimAssist, settings.IsAimAssistOn);
        }

        [Test]
        public void FeelSettings_SetThenNewInstance_AreRestored()
        {
            DeviceSettings settings = CreateOnDisk();
            settings.SetMusicVolume(QuarterVolume);
            settings.SetSfxVolume(HalfVolume);
            settings.SetVibration(false);
            settings.SetReduceShake(true);
            settings.SetAimAssist(false);

            DeviceSettings reopened = CreateOnDisk();

            Assert.AreEqual(QuarterVolume, reopened.MusicVolume);
            Assert.AreEqual(HalfVolume, reopened.SfxVolume);
            Assert.IsFalse(reopened.IsVibrationOn);
            Assert.IsTrue(reopened.IsReduceShakeOn);
            Assert.IsFalse(reopened.IsAimAssistOn);
            Assert.IsNull(reopened.LanguageCode, "음량만 바꿨는데 언어가 생겼다");
        }

        [Test]
        public void SetVolume_OutOfRange_IsClampedAndNaNThrows()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();

            settings.SetMusicVolume(2f);
            settings.SetSfxVolume(-1f);

            Assert.AreEqual(1f, settings.MusicVolume);
            Assert.AreEqual(0f, settings.SfxVolume);
            Assert.Throws<ArgumentException>(() => settings.SetMusicVolume(float.NaN));
            Assert.Throws<ArgumentException>(() => settings.SetSfxVolume(float.NaN));
            Assert.AreEqual(1f, settings.MusicVolume, "던진 뒤에도 값은 그대로다");
        }

        [Test]
        public void RestoreState_VersionThreeWithMissingKeys_UsesDefaults()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();

            settings.RestoreState(DeviceSettings.Version, "{\"_language\":\"en\"}");

            Assert.AreEqual("en", settings.LanguageCode);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.MusicVolume);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.SfxVolume);
            Assert.AreEqual(DeviceSettings.DefaultVibration, settings.IsVibrationOn);
            Assert.AreEqual(DeviceSettings.DefaultReduceShake, settings.IsReduceShakeOn);
            Assert.AreEqual(DeviceSettings.DefaultAimAssist, settings.IsAimAssistOn);
        }

        [Test]
        public void RestoreState_WithOutOfRangeVolume_IsClamped()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();

            settings.RestoreState(DeviceSettings.Version, "{\"_musicVolume\":3.0,\"_sfxVolume\":-2.0}");

            Assert.AreEqual(1f, settings.MusicVolume);
            Assert.AreEqual(0f, settings.SfxVolume);
        }

        [Test]
        public void RestoreState_WithBrokenJson_ResetsEveryValueToDefault()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLeftHanded(true);
            settings.SetMusicVolume(QuarterVolume);
            settings.SetAimAssist(false);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[DeviceSettings\] BrokenJson"));

            settings.RestoreState(DeviceSettings.Version, "{broken");

            Assert.IsFalse(settings.IsLeftHanded);
            Assert.AreEqual(DeviceSettings.DefaultVolume, settings.MusicVolume);
            Assert.AreEqual(DeviceSettings.DefaultAimAssist, settings.IsAimAssistOn);
        }

        private DeviceSettings CreateOnDisk()
        {
            string folder = Path.Combine(_root, SettingsFolderName);
            return new DeviceSettings(new SaveSystem(folder, () => FixedNowUnix));
        }

        // 다른 버전의 앱이 쓴 설정 섹션.
        private sealed class VersionedSettingsSaveable : ISaveable
        {
            private readonly string _json;

            public VersionedSettingsSaveable(int version, string json)
            {
                SaveVersion = version;
                _json = json;
            }

            public string SaveId => DeviceSettings.SectionId;

            public int SaveVersion { get; }

            public string CaptureState()
            {
                return _json;
            }

            public void RestoreState(int version, string json)
            {
            }
        }
    }
}
