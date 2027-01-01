using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatPool.Core;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Settings;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>서비스 등록과 저장의 자리. 임시 폴더만 쓴다.</summary>
    public sealed class GameServicesTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Application.temporaryCachePath, "EditModeTests", Guid.NewGuid().ToString("N"));
            Services.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Services.Clear();
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [Test]
        public void EnsureRegistered_WithRoot_KeepsSaveAndSettingsInTheirFolders()
        {
            GameServices.EnsureRegistered(_root);

            Assert.AreEqual(Path.Combine(_root, GameServices.SaveFolderName), Path.GetDirectoryName(Services.Get<SaveSystem>().FilePath));
            Assert.AreEqual(Path.Combine(_root, GameServices.SettingsFolderName), Path.GetDirectoryName(Services.Get<DeviceSettings>().FilePath));
        }

        [Test]
        public void Settings_AfterRestart_AreRestored()
        {
            GameServices.EnsureRegistered(_root);
            Services.Get<DeviceSettings>().SetLanguageCode("ko");
            Services.Clear();
            GameServices.EnsureRegistered(_root);

            Assert.AreEqual("ko", Services.Get<DeviceSettings>().LanguageCode);
        }

        [Test]
        public void EnsureRegistered_WithSaveAlreadyThere_LeavesItAndTouchesNoRealFolder()
        {
            var saves = new SaveSystem(Path.Combine(_root, GameServices.SaveFolderName));
            Services.Register(saves);
            GameServices.EnsureRegistered();

            Assert.AreSame(saves, Services.Get<SaveSystem>());
            Assert.IsNull(Services.Get<DeviceSettings>().FilePath);
        }

        [Test]
        public void EnsureRegistered_WithoutRootOrSave_Throws()
        {
            Assert.Throws<ArgumentException>(() => GameServices.EnsureRegistered(null));
        }
    }
}
