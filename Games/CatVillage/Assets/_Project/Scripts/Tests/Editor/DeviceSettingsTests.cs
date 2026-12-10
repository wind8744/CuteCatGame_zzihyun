using System;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core.Save;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>기기 설정(고른 언어)의 저장. 전부 임시 폴더만 읽고 쓴다.</summary>
    public sealed class DeviceSettingsTests
    {
        private const long FixedNowUnix = 1800000000L;
        private const string LanguageKorean = "ko";
        private const string LanguageEnglish = "en";
        private const string GameSaveFolderName = "Save";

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
        public void RestoreState_WithNewerVersion_LeavesUnset()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLanguageCode(LanguageEnglish);

            settings.RestoreState(DeviceSettings.Version + 1, "{\"_language\":\"ko\"}");

            Assert.IsNull(settings.LanguageCode);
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
        public void CaptureState_OfDto_HasOnlyLanguageField()
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLanguageCode(LanguageKorean);

            Assert.AreEqual("{\"_language\":\"ko\"}", settings.CaptureState());
        }

        private DeviceSettings CreateOnDisk()
        {
            string folder = Path.Combine(_root, GameServices.SettingsFolderName);
            return new DeviceSettings(new SaveSystem(folder, () => FixedNowUnix));
        }
    }
}
