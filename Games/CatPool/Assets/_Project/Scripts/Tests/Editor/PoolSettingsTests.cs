using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.Core.Save;
using CatGames.Core.Settings;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>이 게임만의 설정 둘이 공통 설정과 한 파일에 산다. S7 앞의 파일도 읽는다.</summary>
    public sealed class PoolSettingsTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "PoolSettings", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void BothSections_InOneFile_SurviveEachOther()
        {
            var store = new SaveSystem(_folder);
            var device = new DeviceSettings(store);
            var pool = new PoolSettings(store);
            pool.SetFineAim(true);
            device.SetLeftHanded(true);
            pool.SetAlwaysFast(true);
            device.SetSfxVolume(0.4f);

            store = new SaveSystem(_folder);
            device = new DeviceSettings(store);
            pool = new PoolSettings(store);
            Assert.IsTrue(pool.IsFineAimOn && pool.IsAlwaysFast && device.IsLeftHanded);
            Assert.AreEqual(0.4f, device.SfxVolume, 0.001f);
            Assert.IsFalse(pool.CannotSave());
        }

        [Test]
        public void FileFromBeforeTheseSettings_KeepsItsOwnAndGetsTheDefaults()
        {
            var device = new DeviceSettings(new SaveSystem(_folder));
            device.SetLanguageCode("ko");
            device.SetReduceShake(true);

            var store = new SaveSystem(_folder);
            device = new DeviceSettings(store);
            var pool = new PoolSettings(store);
            Assert.IsFalse(pool.IsFineAimOn || pool.IsAlwaysFast);
            Assert.AreEqual("ko", device.LanguageCode);
            Assert.IsTrue(device.IsReduceShakeOn);
        }

        [TestCase("{}")]
        [TestCase("{\"_fineAim\":7}")]
        [TestCase("고양이가 밟았다")]
        public void UnusableValues_AreTheDefaults(string json)
        {
            var pool = new PoolSettings(null);
            pool.SetFineAim(true);
            LogAssert.ignoreFailingMessages = true;
            pool.RestoreState(PoolSettings.Version, json);
            Assert.IsFalse(pool.IsFineAimOn || pool.IsAlwaysFast);
        }
    }
}
