using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>PlayMode 테스트의 격리 장치가 실제로 걸려 있는지, 실제 앱의 서비스 등록이 동작하는지 본다.</summary>
    public sealed class TestIsolationTests : SceneTestBase
    {
        private const int ExpectedFrameRate = 60;
        private const string DataRootFolderName = "root";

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
            SaveSystem saves = Services.Get<SaveSystem>();
            Assert.AreEqual(Path.Combine(root, GameServices.SaveFolderName, SaveSystem.FileName), saves.FilePath);
            Assert.IsFalse(saves.HasSave);

            // 다시 불러도 이미 있는 것을 바꿔 끼우지 않는다. 이미 있으면 루트는 쓰이지 않는다.
            GameServices.EnsureRegistered(null);
            Assert.AreSame(saves, Services.Get<SaveSystem>());
            yield break;
        }
    }
}
