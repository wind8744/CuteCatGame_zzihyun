using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    public sealed class LifecycleSaveTests : SceneTestBase
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string BackupSuffix = ".bak";
        private const string WorldSectionId = "world";

        [UnityTest]
        public IEnumerator UnityMessages_ExistWithExactSignaturesAndSave()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsNotNull(autoSave, "게임 씬에 AutoSave 가 없다");

            // Unity 는 이름과 매개변수로 메시지를 찾는다. 이름이 한 글자라도 틀리면 기기에서 저장되지 않는다.
            MethodInfo pause = typeof(AutoSave).GetMethod(
                "OnApplicationPause", PrivateInstance, null, new[] { typeof(bool) }, null);
            MethodInfo focus = typeof(AutoSave).GetMethod(
                "OnApplicationFocus", PrivateInstance, null, new[] { typeof(bool) }, null);
            MethodInfo quit = typeof(AutoSave).GetMethod(
                "OnApplicationQuit", PrivateInstance, null, System.Type.EmptyTypes, null);
            Assert.IsNotNull(pause, "OnApplicationPause(bool)");
            Assert.IsNotNull(focus, "OnApplicationFocus(bool)");
            Assert.IsNotNull(quit, "OnApplicationQuit()");
            Assert.AreEqual(typeof(void), pause.ReturnType);
            Assert.AreEqual(typeof(void), focus.ReturnType);
            Assert.AreEqual(typeof(void), quit.ReturnType);

            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            pause.Invoke(autoSave, new object[] { false });
            focus.Invoke(autoSave, new object[] { true });
            Assert.IsFalse(File.Exists(path), "복귀 알림은 저장하지 않는다");

            pause.Invoke(autoSave, new object[] { true });
            Assert.IsTrue(File.Exists(path), "일시정지에서 저장한다");

            Cycle.SetTime(2, 400);
            Now += 10;
            focus.Invoke(autoSave, new object[] { false });
            StringAssert.Contains("\"_day\":2", PlayModeTestHelpers.ReadSection(SaveDirectory, "clock"));

            Cycle.SetTime(5, 500);
            Now += 10;
            quit.Invoke(autoSave, null);
            StringAssert.Contains("\"_day\":5", PlayModeTestHelpers.ReadSection(SaveDirectory, "clock"));
        }

        [UnityTest]
        public IEnumerator NotifyPause_True_SavesAndFalseDoesNot()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = FindAutoSave();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);

            autoSave.NotifyPause(false);
            Assert.IsFalse(File.Exists(path), "일시정지에서 돌아올 때는 저장하지 않는다");

            autoSave.NotifyPause(true);
            Assert.IsTrue(File.Exists(path), "일시정지에 들어갈 때 저장한다");

            // 저장된 위치는 고양이가 지금 밟고 있는 칸이다.
            Vector2Int cell = PlayerCell;
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(World.CurrentRegion.Id, cell.x, cell.y),
                PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));
        }

        [UnityTest]
        public IEnumerator NotifyFocus_False_SavesAndTrueDoesNot()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = FindAutoSave();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);

            autoSave.NotifyFocus(true);
            Assert.IsFalse(File.Exists(path), "포커스를 얻을 때는 저장하지 않는다");

            autoSave.NotifyFocus(false);
            Assert.IsTrue(File.Exists(path), "포커스를 잃을 때 저장한다");
        }

        [UnityTest]
        public IEnumerator NotifyQuit_Saves()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = FindAutoSave();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            Assert.IsFalse(File.Exists(path), "전제: 아직 저장한 적이 없다");

            autoSave.NotifyQuit();

            Assert.IsTrue(File.Exists(path), "종료 알림에서 저장한다");
        }

        [UnityTest]
        public IEnumerator FocusLostThenPause_WritesOnce()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = FindAutoSave();
            string path = PlayModeTestHelpers.SaveFilePath(SaveDirectory);
            string backup = path + BackupSuffix;

            // iOS 에서 홈으로 나가면 두 알림이 잇달아 온다. 내용이 같은 둘째 저장은 건너뛴다.
            autoSave.NotifyFocus(false);
            autoSave.NotifyPause(true);
            Assert.IsTrue(File.Exists(path), "첫 알림에서 저장한다");
            Assert.IsFalse(File.Exists(backup), "둘째 알림이 같은 내용을 다시 썼다");

            // 2초 뒤에는 내용이 같아도 다시 써서 저장 시각이 낡지 않는다.
            Now += 2;
            autoSave.NotifyPause(true);
            Assert.IsTrue(File.Exists(backup), "2초 뒤의 저장이 건너뛰어졌다");
        }

        [UnityTest]
        public IEnumerator SaveNow_DirectoryBlocked_ReturnsFalseAndGameContinues()
        {
            yield return LoadGameFrozen();
            AutoSave autoSave = FindAutoSave();

            // 세이브 폴더가 만들어질 자리에 파일을 두어 쓰기가 실패하게 한다.
            PlayModeTestHelpers.BlockDirectoryWithFile(SaveDirectory);

            LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\] WriteFailed:"));
            bool saved = true;
            Assert.DoesNotThrow(() => saved = autoSave.SaveNow());
            Assert.IsFalse(saved, "쓰지 못했는데 저장했다고 돌려줬다");

            // 저장이 실패해도 게임은 계속된다.
            int minute = Cycle.MinuteOfDay;
            Cycle.Advance(0.5f);
            Assert.Greater(Cycle.MinuteOfDay, minute, "저장 실패 뒤에 시계가 멈췄다");
        }

        private static AutoSave FindAutoSave()
        {
            AutoSave autoSave = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsNotNull(autoSave, "게임 씬에 AutoSave 가 없다");
            return autoSave;
        }
    }
}
