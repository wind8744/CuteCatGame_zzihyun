using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 마우스로 계절의 실제 입력 경로(포인터 누름 -> UI 판정 -> 월드 탭 -> 걸어가서 상호작용)를 검증한다:
    /// 철 지난 씨앗의 탭이 걸어가서 안내를 띄우고, 화면을 덮은 비의 무늬가 월드 탭을 가리지 않는다.
    /// 화면 좌표는 누르기 직전에 구한다. 포인터 기기는 이 마우스 하나다. 둘 다 [8배속] 이다.
    /// </summary>
    public sealed class SeasonInputTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string MouseDeviceName = "TestMouse";

        // UI_Hud 의 자식 가운데 바탕 클래스에 이름이 없는 것.
        private const string ClockName = "Clock";

        private const string NoCrop = "";

        private const int FirstDay = 1;
        private const int MidMorningMinute = 600;

        // 가방에 넣어 두는 호박 씨앗의 수 (시작 물품의 씨앗과 같은 수).
        private const int StarterSeedCount = 6;

        // 저장의 물 표시.
        private const int Dry = 0;

        // 닿았다고 보는 거리 (칸). PlayerController 와 같은 값이다.
        private const int InteractRange = 1;

        // Farm 의 흙 (S1) 과, 그 흙에 닿지 않는 길 위의 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _farFromSoil = new Vector2Int(9, 8);

        // Village 의 스폰 Start 와, 거기서 왼쪽으로 세 칸 위로 한 칸인 풀.
        private readonly Vector2Int _start = new Vector2Int(7, 12);
        private readonly Vector2Int _grass = new Vector2Int(4, 13);

        private Mouse _mouse;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        [SetUp]
        public void SetUp()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            _mouse = InputSystem.AddDevice<Mouse>(MouseDeviceName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        // 누를 점이 시계, 날씨, 재화, 핫바, 안내의 사각형 밖이어야 월드 탭으로 간다.
        private static void AssertOutsideHud(Vector2 point)
        {
            GameObject hud = GameObject.Find(HudCanvasName);
            Assert.IsTrue(hud != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            string[] names = { ClockName, WeatherName, CoinsName, HotbarName, NoticeName };
            for (int i = 0; i < names.Length; i++)
            {
                Transform child = hud.transform.Find(names[i]);
                Assert.IsTrue(child != null, HudCanvasName + " 아래에 없다: " + names[i]);
                Assert.IsFalse(
                    RectTransformUtility.RectangleContainsScreenPoint((RectTransform)child, point, null),
                    "전제: 누를 좌표가 " + names[i] + " 의 밖이다");
            }
        }
    }
}
