using System;
using System.IO;
using NUnit.Framework;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>서비스 등록: 빠진 것만 더하고, 게임 저장과 기기 설정을 주어진 폴더의 다른 자리에 둔다.</summary>
    public sealed class GameServicesTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "CatMakjaTests", Guid.NewGuid().ToString("N"));
            Services.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Services.Clear();
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [Test]
        public void EnsureRegistered_OnEmptyServices_RegistersAllUnderTheRoot()
        {
            GameServices.EnsureRegistered(_root);

            Assert.IsTrue(Services.IsRegistered<ISceneFlow>());
            Assert.IsTrue(Services.IsRegistered<EventBus>());
            Assert.IsTrue(Services.IsRegistered<ISystemLanguageSource>());
            Assert.IsTrue(Services.IsRegistered<IHaptics>());
            Assert.AreEqual(Path.Combine(_root, "Save", SaveSystem.FileName), Services.Get<SaveSystem>().FilePath);
            Assert.AreEqual(Path.Combine(_root, "Settings", SaveSystem.FileName), Services.Get<DeviceSettings>().FilePath);
        }

        [Test]
        public void EnsureRegistered_CalledAgain_KeepsTheSameServices()
        {
            GameServices.EnsureRegistered(_root);
            var bus = Services.Get<EventBus>();
            var saves = Services.Get<SaveSystem>();
            var settings = Services.Get<DeviceSettings>();
            var tone = Services.Get<CommentarySettings>();

            GameServices.EnsureRegistered(Path.Combine(_root, "Other"));

            Assert.AreSame(bus, Services.Get<EventBus>());
            Assert.AreSame(saves, Services.Get<SaveSystem>());
            Assert.AreSame(settings, Services.Get<DeviceSettings>());
            Assert.AreSame(tone, Services.Get<CommentarySettings>());
        }

        [Test]
        public void EnsureRegistered_WithSaveSystemAlreadyThere_DoesNotTouchTheRealFolder()
        {
            Services.Register(new SaveSystem(Path.Combine(_root, "Mine")));

            GameServices.EnsureRegistered();

            Assert.IsNull(Services.Get<DeviceSettings>().FilePath, "저장 폴더를 모르면 파일 없는 설정이어야 한다");
        }

        // 파일 하나를 SaveSystem 둘이 쓰면 나중에 쓴 쪽이 앞의 것을 지운다
        [Test]
        public void ToneAndDeviceSettings_ShareOneFile_AndNeitherLosesTheOther()
        {
            GameServices.EnsureRegistered(_root);
            Services.Get<CommentarySettings>().Choose(CommentaryTone.Excited);
            Services.Get<DeviceSettings>().SetLeftHanded(true);
            Services.Get<CommentarySettings>().Choose(CommentaryTone.Solemn);
            Services.Get<CommentarySettings>().Choose(CommentaryTone.Excited);

            Services.Clear();
            GameServices.EnsureRegistered(_root);

            Assert.AreEqual(CommentaryTone.Excited, Services.Get<CommentarySettings>().Tone);
            Assert.IsTrue(Services.Get<DeviceSettings>().IsLeftHanded);
        }

        [Test]
        public void EnsureRegistered_WithoutRootOrSaveSystem_Throws()
        {
            Assert.Throws<ArgumentException>(() => GameServices.EnsureRegistered(string.Empty));
        }
    }
}
