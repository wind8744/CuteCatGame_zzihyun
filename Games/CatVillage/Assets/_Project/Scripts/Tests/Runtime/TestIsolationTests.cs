using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Haptics;
using CatGames.Core.Scenes;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>PlayMode 테스트의 격리 장치가 실제로 걸려 있는지, 실제 앱의 서비스 등록이 동작하는지 본다.</summary>
    public sealed class TestIsolationTests : SceneTestBase
    {
        private const int ExpectedFrameRate = 60;
        private const string DataRootFolderName = "root";
        private const long FixedNowUnix = 1700000000L;
        private const string ProbeSectionId = "probe";

        [UnityTest]
        public IEnumerator SaveSystem_UsesTemporaryFolder()
        {
            SaveSystem before = Services.Get<SaveSystem>();
            StringAssert.StartsWith(SaveDirectory, before.FilePath);
            StringAssert.StartsWith(Application.temporaryCachePath, SaveDirectory);

            yield return LoadGame();

            Assert.AreSame(before, Services.Get<SaveSystem>(), "씬이 SaveSystem 을 바꿔 끼웠다");
        }

        [UnityTest]
        public IEnumerator Setup_FixesFrameRateAndTimeScale()
        {
            Assert.AreEqual(ExpectedFrameRate, Application.targetFrameRate);
            Assert.AreEqual(1f, Time.timeScale);
            yield break;
        }

        [UnityTest]
        public IEnumerator EnsureRegistered_EmptyServices_RegistersSaveSystemUnderGivenRoot()
        {
            // 실제 앱의 등록 분기(SaveSystem 이 아직 없을 때)를 임시 루트로 실행한다.
            // Services.Clear() 를 직접 부르는 테스트는 이것 하나다. 씬은 불러오지 않는다.
            string root = Path.Combine(SaveDirectory, DataRootFolderName);
            Services.Clear();
            GameServices.EnsureRegistered(root);

            Assert.IsTrue(Services.IsRegistered<ISceneFlow>());
            Assert.IsTrue(Services.IsRegistered<EventBus>());

            // 씬 테스트는 시계를 먼저 올리므로 실제 앱이 시계를 올리는 줄을 타지 않는다. 그 줄은 여기서만 실행된다.
            Assert.IsTrue(Services.IsRegistered<WallClock>(), "실제 앱의 등록 경로가 WallClock 을 올리지 않았다");
            WallClock wallClock = Services.Get<WallClock>();
            SaveSystem saves = Services.Get<SaveSystem>();
            Assert.AreEqual(Path.Combine(root, GameServices.SaveFolderName, SaveSystem.FileName), saves.FilePath);
            Assert.IsFalse(saves.HasSave);

            Assert.IsTrue(Services.IsRegistered<IHaptics>(), "실제 앱의 등록 경로가 IHaptics 를 올리지 않았다");

            // 다시 불러도 이미 있는 것을 바꿔 끼우지 않는다. 이미 있으면 루트는 쓰이지 않는다.
            GameServices.EnsureRegistered(null);
            Assert.AreSame(saves, Services.Get<SaveSystem>());
            Assert.AreSame(wallClock, Services.Get<WallClock>());

            // 저장 시각은 올라 있는 시계에서 나온다: 시계만 먼저 올린 채로 등록하면 SaveSystem 이 그 시계로 찍는다.
            Services.Clear();
            Services.Register(new WallClock(() => FixedNowUnix));
            GameServices.EnsureRegistered(root);
            SaveSystem stamped = Services.Get<SaveSystem>();
            stamped.Register(new TestSaveable(ProbeSectionId, 1, "{}"));
            Assert.IsTrue(stamped.Save(), "임시 루트에 저장하지 못했다");
            Assert.AreEqual(FixedNowUnix, stamped.SavedAtUnix, "SaveSystem 이 등록된 WallClock 이 아닌 시계로 저장 시각을 찍었다");

            // 세이브만 먼저 올라 있어도 시계는 따로 올린다 (등록이 SaveSystem 분기의 밖이다).
            Services.Clear();
            var preRegistered = new SaveSystem(Path.Combine(root, GameServices.SaveFolderName), () => FixedNowUnix);
            Services.Register(preRegistered);
            GameServices.EnsureRegistered(null);
            Assert.IsTrue(Services.IsRegistered<WallClock>(), "SaveSystem 이 먼저 올라 있으면 WallClock 을 올리지 않는다");
            Assert.AreSame(preRegistered, Services.Get<SaveSystem>(), "먼저 올라 있던 SaveSystem 을 바꿔 끼웠다");
            yield break;
        }

        [UnityTest]
        public IEnumerator EnsureRegistered_WithDataRoot_PutsDeviceSettingsUnderSettingsFolder()
        {
            // 기기 설정은 게임 저장과 다른 폴더(Settings)의 파일이다. 실제 앱의 등록 분기를 임시 루트로 실행한다.
            string root = Path.Combine(SaveDirectory, DataRootFolderName);
            Services.Clear();
            GameServices.EnsureRegistered(root);

            DeviceSettings settings = Services.Get<DeviceSettings>();
            Assert.AreEqual(Path.Combine(root, GameServices.SettingsFolderName, SaveSystem.FileName), settings.FilePath);
            Assert.IsNull(settings.LanguageCode, "고른 적이 없는데 언어가 있다");
            Assert.IsInstanceOf<DeviceLanguageSource>(Services.Get<ISystemLanguageSource>());
            Assert.AreNotEqual(Services.Get<SaveSystem>().FilePath, settings.FilePath, "기기 설정이 게임 저장과 같은 파일이다");
            yield break;
        }

        [UnityTest]
        public IEnumerator EnsureRegistered_WithSaveSystemOnly_RegistersVolatileDeviceSettings()
        {
            // 테스트가 SaveSystem 만 먼저 올린 경우: 데이터 루트가 없으므로 파일 없는 설정이 올라간다.
            Services.Clear();
            Services.Register(new SaveSystem(Path.Combine(SaveDirectory, DataRootFolderName, GameServices.SaveFolderName), () => FixedNowUnix));
            GameServices.EnsureRegistered(null);

            Assert.IsTrue(Services.IsRegistered<DeviceSettings>());
            Assert.IsNull(Services.Get<DeviceSettings>().FilePath, "파일 없는 설정이어야 한다");
            yield break;
        }

        [UnityTest]
        public IEnumerator Locale_InAnySceneTest_IsEnglish()
        {
            // 테스트는 영어 기기에서 돈다: 이 개발 머신이 한국어여도 화면 글자를 영어로 단언할 수 있어야 한다.
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);

            Assert.AreEqual("en", LocalizationSettings.SelectedLocale.Identifier.Code);
        }
    }
}
