using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.Core.Save;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>고른 중계 말투의 저장: 기기 설정과 한 파일을 나눠 쓰며 서로의 값을 잃지 않는가, 옛 파일과 깨진 값이 기본값으로 읽히는가.</summary>
    public sealed class CommentarySettingsTests
    {
        private const long Now = 1800000000L;

        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CatMakjaTests", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Tone_OnANewDevice_IsSolemn_AndWritesNothing()
        {
            Assert.AreEqual(CommentaryTone.Solemn, Open(out _).Tone);
            Assert.IsFalse(File.Exists(Path.Combine(_folder, SaveSystem.FileName)), "읽기만 했는데 파일이 생겼다");
        }

        [Test]
        public void Choose_ThenRelaunch_KeepsTheLastTone()
        {
            CommentarySettings settings = Open(out _);
            settings.Choose(CommentaryTone.Excited);
            Assert.AreEqual(CommentaryTone.Excited, Open(out _).Tone);

            settings.Choose(CommentaryTone.Solemn);
            settings.Choose(CommentaryTone.Excited);
            settings.Choose(CommentaryTone.Solemn);
            Assert.AreEqual(CommentaryTone.Solemn, Open(out _).Tone, "같은 초에 여러 번 바꾼 마지막 값이다");
        }

        [Test]
        public void SettingsFileFromBeforeTheTones_ReadsAsSolemn_AndKeepsEverySetting()
        {
            // 말투가 없던 때의 앱이 쓴 파일
            var old = new DeviceSettings(Store());
            old.SetLanguageCode("ko");
            old.SetLeftHanded(true);
            old.SetMusicVolume(0.3f);
            StringAssert.DoesNotContain(CommentarySettings.SectionId, FileText());

            CommentarySettings settings = Open(out DeviceSettings device);
            Assert.AreEqual(CommentaryTone.Solemn, settings.Tone);
            settings.Choose(CommentaryTone.Excited);

            Assert.AreEqual(CommentaryTone.Excited, Open(out device).Tone);
            Assert.AreEqual("ko", device.LanguageCode);
            Assert.IsTrue(device.IsLeftHanded);
            Assert.AreEqual(0.3f, device.MusicVolume, 1e-4f);
        }

        [Test]
        public void DeviceSettings_ChangedAfterTheTone_DoNotLoseIt()
        {
            CommentarySettings settings = Open(out DeviceSettings device);
            settings.Choose(CommentaryTone.Excited);
            device.SetVibration(false);

            Assert.AreEqual(CommentaryTone.Excited, Open(out device).Tone);
            Assert.IsFalse(device.IsVibrationOn);
        }

        // 말투를 모르는 옛 앱으로 돌아가 설정을 바꿔도, 다시 새 앱을 열면 고른 것이 남아 있다
        [Test]
        public void AppWithoutTheTones_SavingTheSameFile_CarriesTheSection()
        {
            Open(out _).Choose(CommentaryTone.Excited);
            new DeviceSettings(Store()).SetLeftHanded(true);

            Assert.AreEqual(CommentaryTone.Excited, Open(out DeviceSettings device).Tone);
            Assert.IsTrue(device.IsLeftHanded);
        }

        [TestCase("{}")]
        [TestCase("{\"_tone\":\"\"}")]
        [TestCase("{\"_tone\":\"Whisper\"}")]
        [TestCase("{\"_other\":3}")]
        public void SectionWithoutAKnownTone_ReadsAsSolemn_AndCanBeChosenAgain(string json)
        {
            Write(CommentarySettings.Version, json);

            CommentarySettings settings = Open(out _);
            Assert.AreEqual(CommentaryTone.Solemn, settings.Tone);
            settings.Choose(CommentaryTone.Excited);
            Assert.AreEqual(CommentaryTone.Excited, Open(out _).Tone);
        }

        [Test]
        public void BrokenSection_ReadsAsSolemn_AndLeavesTheDeviceSettings()
        {
            new DeviceSettings(Store()).SetLeftHanded(true);
            Write(CommentarySettings.Version, "{broken");
            LogAssert.Expect(LogType.Warning, new Regex("BrokenJson"));

            CommentarySettings settings = Open(out DeviceSettings device);

            Assert.AreEqual(CommentaryTone.Solemn, settings.Tone);
            Assert.IsTrue(device.IsLeftHanded);
        }

        [Test]
        public void SectionFromANewerApp_ReadsAsSolemn_AndTheFileIsKeptAside()
        {
            Write(CommentarySettings.Version + 1, "{\"_tone\":\"Excited\"}");
            LogAssert.ignoreFailingMessages = true;

            CommentarySettings settings = Open(out _);
            settings.Choose(CommentaryTone.Excited);

            Assert.AreEqual(CommentaryTone.Excited, Open(out _).Tone);
            Assert.Greater(Directory.GetFiles(_folder, "*newer*").Length, 0, "더 새 앱이 쓴 파일을 버렸다");
        }

        [Test]
        public void WithoutAStore_TheToneIsKeptInMemoryOnly()
        {
            var settings = new CommentarySettings(null);
            settings.Choose(CommentaryTone.Excited);
            Assert.AreEqual(CommentaryTone.Excited, settings.Tone);
            Assert.IsFalse(Directory.Exists(_folder));
        }

        private SaveSystem Store()
        {
            return new SaveSystem(_folder, () => Now);
        }

        // 게임과 같은 차례로 한 파일에 둘을 등록한다 (GameServices)
        private CommentarySettings Open(out DeviceSettings device)
        {
            SaveSystem store = Store();
            device = new DeviceSettings(store);
            return new CommentarySettings(store);
        }

        private void Write(int version, string json)
        {
            SaveSystem store = Store();
            store.Register(new RawSection(version, json));
            store.Save();
        }

        private string FileText()
        {
            return File.ReadAllText(Path.Combine(_folder, SaveSystem.FileName));
        }

        // 적힌 글을 그대로 쓰는 섹션
        private sealed class RawSection : ISaveable
        {
            private readonly string _json;

            public RawSection(int version, string json)
            {
                SaveVersion = version;
                _json = json;
            }

            public string SaveId => CommentarySettings.SectionId;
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
