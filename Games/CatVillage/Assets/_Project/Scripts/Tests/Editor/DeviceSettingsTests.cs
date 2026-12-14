using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>기기 설정(고른 언어, 좌우 반전)의 저장. 전부 임시 폴더만 읽고 쓴다.</summary>
    public sealed class DeviceSettingsTests
    {
        private const long FixedNowUnix = 1800000000L;
        private const string LanguageKorean = "ko";
        private const string LanguageEnglish = "en";
        private const string GameSaveFolderName = "Save";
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
            string folder = Path.Combine(_root, GameServices.SettingsFolderName);
            var writer = new SaveSystem(folder, () => FixedNowUnix);
            writer.Register(new NewerSettingsSaveable());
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
                Path.Combine(_root, GameServices.SettingsFolderName, SaveSystem.FileName),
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
        public void CaptureState_OfDto_HasOnlyLanguageAndHandFields()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLanguageCode(LanguageKorean);
            settings.SetLeftHanded(true);

            Assert.AreEqual("{\"_language\":\"ko\",\"_leftHanded\":true}", settings.CaptureState());
        }

        private DeviceSettings CreateOnDisk()
        {
            string folder = Path.Combine(_root, GameServices.SettingsFolderName);
            return new DeviceSettings(new SaveSystem(folder, () => FixedNowUnix));
        }

        // 미래 버전의 앱이 쓴 설정 섹션 (버전이 지금 것보다 하나 크다).
        private sealed class NewerSettingsSaveable : ISaveable
        {
            public string SaveId => DeviceSettings.SectionId;

            public int SaveVersion => DeviceSettings.Version + 1;

            public string CaptureState()
            {
                return "{\"_language\":\"ko\"}";
            }

            public void RestoreState(int version, string json)
            {
            }
        }
    }
}
