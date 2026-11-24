using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 모든 PlayMode 픽스처의 부모. 테스트마다 빈 임시 세이브 폴더의 SaveSystem 을 씬보다 먼저 Services 에 올리고,
    /// 끝나면 씬의 오브젝트를 전부 파괴해 이전 씬의 구독자와 흐름을 끊는다. 어떤 테스트도 실제 저장 폴더를 읽거나 쓰지 않는다.
    /// </summary>
    public abstract class SceneTestBase
    {
        /// <summary>테스트용 시계의 시작 값 (UTC 유닉스 초).</summary>
        protected const long StartUnixSeconds = 1800000000L;

        /// <summary>시계가 흐르는지 볼 때 쓰는 배속. 한 프레임에 게임 6분을 넘지 않는다.</summary>
        protected const float FastTimeScale = 8f;

        protected const string HudCanvasName = "UI_Hud";
        protected const string SleepConfirmName = "UI_SleepConfirm";
        protected const string DaySummaryName = "UI_DaySummary";
        protected const string PrimaryButtonName = "PrimaryButton";
        protected const string SecondaryButtonName = "SecondaryButton";

        private const int TestFrameRate = 60;
        private const string TestDevicePrefix = "Test";

        /// <summary>이 테스트의 세이브 폴더. 테스트가 끝나면 지운다.</summary>
        protected string SaveDirectory { get; private set; }

        /// <summary>SaveSystem 이 읽는 시계 (UTC 유닉스 초). 테스트가 직접 민다.</summary>
        protected long Now { get; set; }

        protected WorldController World { get; private set; }

        protected DayCycle Cycle { get; private set; }

        protected PlayerController Player { get; private set; }

        protected CatMover Mover { get; private set; }

        protected ModalPanel SleepConfirm { get; private set; }

        protected ModalPanel SummaryPanel { get; private set; }

        /// <summary>고양이가 지금 밟고 있는 칸.</summary>
        protected Vector2Int PlayerCell => World.CurrentRegion.WorldToCell(Player.transform.position);

        [UnitySetUp]
        public IEnumerator PrepareIsolatedRun()
        {
            // Boot 씬을 거쳤는지에 따라 프레임 속도가 달라지지 않게 고정한다.
            Application.targetFrameRate = TestFrameRate;
            Time.timeScale = 1f;
            Now = StartUnixSeconds;
            SaveDirectory = Path.Combine(
                Application.temporaryCachePath, "PlayModeTests", Guid.NewGuid().ToString("N"));
            RestartSaveSystem();
            yield break;
        }

        [UnityTearDown]
        public IEnumerator CleanUpIsolatedRun()
        {
            // 정리하기 전에 읽어 둔다: 테스트가 끝난 시점에 올라 있는 SaveSystem 이 읽고 쓰는 파일.
            string registeredPath = Services.TryGet(out SaveSystem saves) ? saves.FilePath : null;

            Time.timeScale = 1f;
            RemoveTestDevices();
            yield return PlayModeTestHelpers.DestroySceneObjects();
            if (Directory.Exists(SaveDirectory))
            {
                Directory.Delete(SaveDirectory, true);
            }
            else if (File.Exists(SaveDirectory))
            {
                // 쓰기 실패를 만들려고 폴더 자리에 파일을 둔 테스트가 있다.
                File.Delete(SaveDirectory);
            }

            // 정리를 끝낸 뒤에 단언한다. 여기서 실패해도 다음 테스트는 깨끗한 상태에서 시작한다.
            Assert.IsNotNull(registeredPath, "테스트가 끝났을 때 SaveSystem 이 등록돼 있지 않았다");
            Assert.IsTrue(
                registeredPath.StartsWith(SaveDirectory, StringComparison.Ordinal),
                "테스트가 끝났을 때 이 테스트의 임시 폴더가 아닌 SaveSystem 이 올라 있었다: " + registeredPath);
        }

        /// <summary>같은 폴더를 다시 읽는 새 SaveSystem 으로 바꿔 끼운다. 등록이 비는 순간이 없다.</summary>
        protected SaveSystem RestartSaveSystem()
        {
            var saves = new SaveSystem(SaveDirectory, () => Now);
            Services.Unregister<SaveSystem>();
            Services.Register(saves);
            return saves;
        }

        /// <summary>
        /// 앱을 처음 켠 것처럼 Services 를 비우고, 이 테스트의 임시 폴더를 읽는 SaveSystem 만 다시 올린다.
        /// 테스트는 Services.Clear() 를 직접 부르지 않고 이 메서드를 쓴다 (비운 채로 씬을 불러오면 실제 저장 폴더의 것이 등록된다).
        /// </summary>
        protected SaveSystem ResetServicesForColdStart()
        {
            Services.Clear();
            return RestartSaveSystem();
        }

        /// <summary>
        /// 앱을 껐다 켠 것을 흉내 낸다: 씬의 오브젝트를 저장 없이 파괴하고, 같은 폴더를 다시 읽고, 씬을 불러온다.
        /// 깨진 파일을 읽으면 오류 로그가 나므로 테스트 본문에서 부른다.
        /// </summary>
        protected IEnumerator Relaunch(string sceneName)
        {
            yield return PlayModeTestHelpers.DestroySceneObjects();
            RestartSaveSystem();
            if (sceneName == SceneNames.Game)
            {
                yield return LoadGame();
            }
            else
            {
                yield return PlayModeTestHelpers.LoadScene(sceneName);
            }
        }

        /// <summary>
        /// [정지] 시계의 자연 진행을 멈춘다 (Time.timeScale = 0). 씬을 불러오기 전에 부른다.
        /// 페이드와 패널은 실제 시간과 프레임으로 돌므로 흐름은 그대로 진행된다. 고양이는 걷지 못한다.
        /// </summary>
        protected static void FreezeTime()
        {
            Time.timeScale = 0f;
        }

        /// <summary>Game 씬을 불러오고 BindGame 까지 한다.</summary>
        protected IEnumerator LoadGame()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Game);
            yield return BindGame();
        }

        /// <summary>[정지] 로 Game 씬을 불러온다 (FreezeTime 뒤 LoadGame).</summary>
        protected IEnumerator LoadGameFrozen()
        {
            FreezeTime();
            yield return LoadGame();
        }

        /// <summary>이미 떠 있는 Game 씬에서 World, Cycle, Player, Mover, 두 패널을 찾고 첫 지역이 뜰 때까지 기다린다.</summary>
        protected IEnumerator BindGame()
        {
            World = Object.FindAnyObjectByType<WorldController>();
            Cycle = Object.FindAnyObjectByType<DayCycle>();
            Player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(World, "게임 씬에 WorldController 가 없다");
            Assert.IsNotNull(Cycle, "게임 씬에 DayCycle 이 없다");
            Assert.IsNotNull(Player, "게임 씬에 PlayerController 가 없다");
            Mover = Player.GetComponent<CatMover>();
            SleepConfirm = PlayModeTestHelpers.FindPanel(HudCanvasName, SleepConfirmName);
            SummaryPanel = PlayModeTestHelpers.FindPanel(HudCanvasName, DaySummaryName);
            yield return PlayModeTestHelpers.WaitUntil(() => World.CurrentRegion != null, "첫 지역이 뜸");
        }

        /// <summary>
        /// 날짜와 분을 정확히 비교한다. [정지] 가 아니면 실패한다 (얼리지 않으면 느린 프레임 둘에 분이 넘어간다).
        /// 정확한 분을 단언하는 곳은 전부 이 메서드를 쓴다.
        /// </summary>
        protected void AssertClock(int day, int minuteOfDay)
        {
            Assert.AreEqual(0f, Time.timeScale, "정확한 분은 [정지] 에서만 단언한다 (FreezeTime 이나 LoadGameFrozen 을 먼저 부른다)");
            Assert.AreEqual(day, Cycle.Day, "날짜");
            Assert.AreEqual(minuteOfDay, Cycle.MinuteOfDay, "분");
        }

        /// <summary>잠자기를 요청한다 (침대에 도착한 것과 같다. isForced 면 하루의 끝).</summary>
        protected static void RequestSleep(bool isForced)
        {
            Services.Get<EventBus>().Publish(new SleepRequested(isForced));
        }

        private static void RemoveTestDevices()
        {
            var leftovers = new List<InputDevice>();
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device.name.StartsWith(TestDevicePrefix, StringComparison.Ordinal))
                {
                    leftovers.Add(device);
                }
            }

            for (int i = 0; i < leftovers.Count; i++)
            {
                InputSystem.RemoveDevice(leftovers[i]);
            }
        }
    }
}
