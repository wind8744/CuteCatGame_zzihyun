using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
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

        // UI_Hud 아래의 핫바와 안내.
        protected const string HotbarName = "Hotbar";
        protected const string NoticeName = "Notice";

        // 지역 프리팹의 Grid 아래에 있는 밭 그림 층. FarmTileNameAt 에 넘긴다.
        protected const string FarmSoilLayerName = "FarmSoil";
        protected const string FarmCropsLayerName = "FarmCrops";

        // LoadGameWithFarm 이 심는 시각 (1일째 10:00).
        protected const int SeededDay = 1;
        protected const int SeededMinute = 600;

        private const int TestFrameRate = 60;
        private const string TestDevicePrefix = "Test";

        // 씬이 옛것이면 농사의 컴포넌트가 없다. 그때 무엇을 해야 하는지 단언 메시지에 붙인다.
        private const string RebuildHint = ". 빌더를 다시 돌렸는가 (PlaceholderWorldBuilder.Build 가 Game 씬에 넣는다)";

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

        /// <summary>밭의 주인.</summary>
        protected FarmController Farm { get; private set; }

        /// <summary>가방(= 핫바에 보이는 것)의 주인.</summary>
        protected InventoryController Bag { get; private set; }

        protected HotbarHud Hotbar { get; private set; }

        protected NoticeHud Notice { get; private set; }

        /// <summary>Game 씬의 AutoSave. 주기 저장을 넘기거나 SaveNow 를 부를 때 쓴다.</summary>
        protected AutoSave Saver { get; private set; }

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

        /// <summary>
        /// 이미 떠 있는 Game 씬에서 World, Cycle, Player, Mover, Farm, Bag, Hotbar, Notice, Saver, 두 패널을 찾고
        /// 첫 지역이 뜰 때까지 기다린다. 하나라도 없으면 실패한다.
        /// </summary>
        protected IEnumerator BindGame()
        {
            World = Object.FindAnyObjectByType<WorldController>();
            Cycle = Object.FindAnyObjectByType<DayCycle>();
            Player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(World, "게임 씬에 WorldController 가 없다");
            Assert.IsNotNull(Cycle, "게임 씬에 DayCycle 이 없다");
            Assert.IsNotNull(Player, "게임 씬에 PlayerController 가 없다");
            Mover = Player.GetComponent<CatMover>();

            // 농사의 컴포넌트는 빌더가 씬에 넣는다. 씬이 옛것이면 모든 PlayMode 테스트가 여기서 멈춘다.
            Farm = Object.FindAnyObjectByType<FarmController>();
            Bag = Object.FindAnyObjectByType<InventoryController>();
            Hotbar = Object.FindAnyObjectByType<HotbarHud>();
            Notice = Object.FindAnyObjectByType<NoticeHud>();
            Saver = Object.FindAnyObjectByType<AutoSave>();
            Assert.IsNotNull(Farm, "게임 씬에 FarmController 가 없다" + RebuildHint);
            Assert.IsNotNull(Bag, "게임 씬에 InventoryController 가 없다" + RebuildHint);
            Assert.IsNotNull(Hotbar, "게임 씬에 켜진 HotbarHud 가 없다" + RebuildHint);
            Assert.IsNotNull(Notice, "게임 씬에 켜진 NoticeHud 가 없다" + RebuildHint);
            Assert.IsNotNull(Saver, "게임 씬에 AutoSave 가 없다" + RebuildHint);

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

        /// <summary>
        /// 저장을 심고 Game 씬을 불러온다: clock (SeededDay, SeededMinute), world (regionId, catCell), farm, inventory.
        /// inventoryJson 이 null 이면 그 섹션을 쓰지 않는다 (시작 물품). isFrozen 이면 [정지] 다.
        /// 읽을 때 Error 나 Exception 로그를 내는 저장이면 부르기 전에 테스트 본문에서 LogAssert.Expect 를 둔다.
        /// </summary>
        protected IEnumerator LoadGameWithFarm(bool isFrozen, string regionId, Vector2Int catCell, string farmJson, string inventoryJson)
        {
            if (isFrozen)
            {
                FreezeTime();
            }

            var sections = new List<string>
            {
                "clock", PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                "world", PlayModeTestHelpers.WorldJson(regionId, catCell.x, catCell.y),
                "farm", farmJson,
            };
            if (inventoryJson != null)
            {
                sections.Add("inventory");
                sections.Add(inventoryJson);
            }

            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());

            // 심은 파일은 다른 SaveSystem 이 썼다. 같은 폴더를 다시 읽어야 보인다 (Relaunch 가 한다).
            yield return Relaunch(SceneNames.Game);
        }

        /// <summary>고양이를 지금 지역의 그 칸 중심에 놓고 카메라를 바로 맞춘다. [정지] 에서도 된다.</summary>
        protected void StandAt(Vector2Int cell)
        {
            Mover.Teleport(World.CurrentRegion.CellToWorld(cell));

            // [정지] 에서는 카메라가 스스로 따라오지 않는다. 화면 좌표를 구하기 전에 여기서 맞춘다.
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            camera.GetComponent<CameraFollow>().SnapToTarget();
        }

        /// <summary>핫바의 칸을 탭한 것과 같다: 버스에 HotbarSlotTapped 를 낸다.</summary>
        protected static void TapSlot(int index)
        {
            Services.Get<EventBus>().Publish(new HotbarSlotTapped(index));
        }

        /// <summary>그 아이템이 든 첫 칸이 골라져 있게 한다 (이미 골라져 있으면 그대로). 그 아이템이 없으면 실패한다.</summary>
        protected void SelectItem(string itemId)
        {
            for (int i = 0; i < Bag.SlotCount; i++)
            {
                if (Bag.GetItemId(i) == itemId)
                {
                    if (Bag.SelectedIndex != i)
                    {
                        TapSlot(i);
                    }

                    Assert.AreEqual(i, Bag.SelectedIndex, "칸이 골라지지 않았다: " + itemId);
                    return;
                }
            }

            Assert.Fail("가방에 아이템이 없다: " + itemId);
        }

        /// <summary>화면 탭과 같은 경로: Player.RequestTapAt(지금 지역의 칸 중심). 탭이 받아들여졌으면 true.</summary>
        protected bool TapCell(Vector2Int cell)
        {
            return Player.RequestTapAt(World.CurrentRegion.CellToWorld(cell));
        }

        /// <summary>그 칸의 밭 기록 (떠 있지 않은 지역도 찾는다). 없으면 실패한다.</summary>
        protected FarmPlot PlotAt(string regionId, Vector2Int cell)
        {
            bool isFound = Farm.TryGetPlot(regionId, cell, out FarmPlot plot);
            Assert.IsTrue(
                isFound,
                "밭 기록이 없다: " + regionId + " (" + cell.x.ToString(CultureInfo.InvariantCulture)
                + ", " + cell.y.ToString(CultureInfo.InvariantCulture) + ")");
            return plot;
        }

        /// <summary>
        /// 지금 지역의 밭 그림 층(FarmSoilLayerName, FarmCropsLayerName)에서 그 칸의 타일 이름. 타일이 없으면 null.
        /// </summary>
        protected string FarmTileNameAt(string layerName, Vector2Int cell)
        {
            Transform layer = World.CurrentRegion.transform.Find("Grid/" + layerName);
            Assert.IsNotNull(layer, "지역에 밭 그림 층이 없다: " + layerName);
            TileBase tile = layer.GetComponent<Tilemap>().GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile != null ? tile.name : null;
        }

        /// <summary>
        /// 강제 취침을 요청하고 정산 패널이 열릴 때까지 기다린다 (RequestSleep(true)). 고양이는 집의 침대 옆으로 옮겨진다.
        /// </summary>
        protected IEnumerator SleepToSummary()
        {
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(
                () => SummaryPanel.IsOpen, "강제 취침의 정산 패널이 열림 (잠자기 흐름이나 지역 전환 중에 한 요청은 무시된다)");
        }

        /// <summary>정산 패널을 버튼으로 닫고 흐름이 끝날 때까지(!Cycle.IsBusy) 기다린다.</summary>
        protected IEnumerator DismissSummary()
        {
            Assert.IsTrue(SummaryPanel.IsOpen, "닫을 정산 패널이 열려 있지 않다");
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 닫은 뒤 잠자기 흐름이 끝남");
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
