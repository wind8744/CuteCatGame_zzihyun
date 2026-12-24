using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>기기 설정 파일의 섹션 golf (허브 §16.4): 공통 설정과 한 파일에 살고, 바꾸면 곧바로 남고, 읽을 수 없는 값은 기본값이다.</summary>
    public sealed class GolfSettingsTests
    {
        private const string Golden =
            "{\"_formatVersion\":1,\"_savedAtUnix\":1700000000,\"_sections\":[{\"_id\":\"golf\",\"_version\":1,\"_json\":\"{\\\"_forward\\\":1,\\\"_autoSlow\\\":0,\\\"_slower\\\":1,\\\"_ghost\\\":0}\"}]}";

        private string _folder;

        private string MainFile => Path.Combine(_folder, SaveSystem.FileName);

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CatGolfTests", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Defaults_AreTheOnesInTheHub()
        {
            var settings = new GolfSettings(null);

            Assert.IsFalse(settings.IsPullForward);
            Assert.IsTrue(settings.IsAutoSlowOn);
            Assert.IsFalse(settings.IsSlowerOn);
            Assert.IsTrue(settings.IsGhostOn);
        }

        [Test]
        public void EveryChange_IsSavedAtOnceAndTold()
        {
            var settings = new GolfSettings(Store());
            int told = 0;
            settings.Changed += () => told++;
            settings.SetPullForward(true);
            Assert.IsTrue(new GolfSettings(Store()).IsPullForward);
            settings.SetAutoSlow(false);
            Assert.IsFalse(new GolfSettings(Store()).IsAutoSlowOn);
            settings.SetSlower(true);
            Assert.IsTrue(new GolfSettings(Store()).IsSlowerOn);
            settings.SetGhost(false);
            settings.SetGhost(false);

            Assert.IsFalse(new GolfSettings(Store()).IsGhostOn);
            Assert.AreEqual(4, told, "같은 값으로 바꾼 것은 알리지 않는다");
            Assert.AreEqual(Golden, File.ReadAllText(MainFile));
        }

        [Test]
        public void SharesTheFileWithTheDeviceSettings()
        {
            SaveSystem store = Store();
            var device = new DeviceSettings(store);
            var golf = new GolfSettings(store);
            golf.SetPullForward(true);
            device.SetLeftHanded(true);
            device.SetLanguageCode("en");

            store = Store();
            Assert.IsTrue(new GolfSettings(store).IsPullForward);
            device = new DeviceSettings(store);
            Assert.IsTrue(device.IsLeftHanded);
            Assert.AreEqual("en", device.LanguageCode);
        }

        [TestCase("{}")]
        [TestCase("{\"_forward\":2,\"_autoSlow\":-7,\"_slower\":9,\"_ghost\":5}")]
        [TestCase("null")]
        public void UnusableValues_AreTheDefaults(string json)
        {
            var settings = new GolfSettings(null);
            settings.SetPullForward(true);
            settings.RestoreState(GolfSettings.Version, json);

            Assert.IsFalse(settings.IsPullForward);
            Assert.IsTrue(settings.IsAutoSlowOn);
            Assert.IsFalse(settings.IsSlowerOn);
            Assert.IsTrue(settings.IsGhostOn);
        }

        [Test]
        public void BrokenText_IsTheDefaults_NotAnError()
        {
            var settings = new GolfSettings(null);
            settings.SetGhost(false);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("BrokenJson"));
            settings.RestoreState(GolfSettings.Version, "{\"_ghost\":");

            Assert.IsTrue(settings.IsGhostOn);
        }

        [Test]
        public void Services_ShareOneSettingsFileAndOneClock()
        {
            Services.Clear();
            try
            {
                long now = ProgressBed.Start;
                GameServices.EnsureRegistered(_folder, () => now, () => TimeZoneInfo.Utc);
                Services.Get<GolfSettings>().SetGhost(false);
                Services.Get<DeviceSettings>().SetVibration(false);
                int today = Services.Get<DayClock>().Today;
                now += 86_400L;
                Assert.AreEqual(today + 1, Services.Get<DayClock>().Today);

                Services.Clear();
                GameServices.EnsureRegistered(_folder, () => now, () => TimeZoneInfo.Utc);
                Assert.IsFalse(Services.Get<GolfSettings>().IsGhostOn);
                Assert.IsFalse(Services.Get<DeviceSettings>().IsVibrationOn);
                Assert.AreEqual(ProgressBed.Start, new SaveSystem(Path.GetDirectoryName(Services.Get<DeviceSettings>().FilePath)).SavedAtUnix, "저장도 같은 시계를 본다");
            }
            finally
            {
                Services.Clear();
            }
        }

        private SaveSystem Store()
        {
            return new SaveSystem(_folder, () => ProgressBed.Start);
        }
    }
}
