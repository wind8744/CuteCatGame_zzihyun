using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Save;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 타이틀에서 시작한 새 게임의 시작 (M10f S2): 밭 옆에서 다 자란 캣닙 넷 앞에 서고 첫 누름이 수확이다.
    /// 이어하기와 게임 씬을 바로 여는 길은 그대로이고, 새 게임을 두 번 해도 앞 판이 새지 않고, 첫 저장 전과 뒤에 꺼도 이어진다.
    /// 시작 자리는 SO_NewGameSettings_Main 의 값만 바꿔 옮긴다. 첫 화면은 SE·19.5:9·4:3 에서 밭이 다 보이고 고양이가 쉬는 스틱 원판을 비킨다.
    /// </summary>
    public sealed class NewGameStartTests : SoundTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameButtonName = "NewGameButton";
        private const string ContinueButtonName = "ContinueButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string HomeId = PlayModeTestHelpers.HomeRegionId;
        private const string CatnipId = "Catnip";
        private const string TilledTileName = "TILE_SoilTilled";
        private const string RestHintPath = StickZoneName + "/RestHint";
        private const string DoorPrefix = "SFX_Door";
        private const string StepPrefix = "SFX_Step";
        private const string FilePrefix = "m10f-s2-first-";
        private const string PngExtension = ".png";
        private const int LeftoverCount = 4;
        private const int DaysToGrow = 2;
        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int SavedDay = 3;
        private const int SavedMinute = 615;

        // 4:3 화면 (iPad 가로). 노치가 없다.
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;

        // 첫 지역의 소리와 연출을 지켜보는 실제 시간 (초).
        private const float WatchSeconds = 1f;
        private const float HalfCell = 0.5f;

        // 처음부터 열린 농장의 흙 (x 5–10, y 10–12).
        private readonly RectInt _field = new RectInt(5, 10, 6, 3);
        private readonly Vector2Int _stand = new Vector2Int(4, 11);
        private readonly Vector2Int _firstCrop = new Vector2Int(5, 11);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 12);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _savedStand = new Vector2Int(16, 1);
        private readonly Vector2Int _savedSoil = new Vector2Int(9, 12);

        // 테스트가 바꾼 시작의 에셋과 되돌릴 값 (메모리의 값만 바꾸고 저장하지 않는다).
        private readonly List<KeyValuePair<FieldInfo, object>> _originalFields = new List<KeyValuePair<FieldInfo, object>>();
        private NewGameSettings _changedSettings;

        [TearDown]
        public void TearDown()
        {
            StopListening();
            for (int i = 0; i < _originalFields.Count; i++)
            {
                _originalFields[i].Key.SetValue(_changedSettings, _originalFields[i].Value);
            }

            if (_changedSettings != null)
            {
                _changedSettings.hideFlags = HideFlags.None;
            }

            _originalFields.Clear();
            _changedSettings = null;
        }

        [UnityTest]
        public IEnumerator Title_NewGame_StandsInFrontOfFourGrownCatnip()
        {
            FreezeTime();
            yield return StartFromTitle();

            AssertClock(FirstDay, WakeMinute);
            AssertFreshStart();
            Assert.AreEqual(0, Economy.Coins, "새 게임의 재화");
            Assert.AreEqual(0, Farm.DryPlotCount, "다 자란 작물이 물 줄 칸으로 세어졌다");
            Assert.IsFalse(Services.IsRegistered<NewGameChoice>(), "새 게임의 고르기가 남아 있다");

            // 첫 프레임부터 보는 쪽이 작물이고 버튼은 수확이다.
            yield return null;
            Assert.AreEqual(Vector2Int.right, Player.Facing, "처음 보는 쪽");
            Assert.AreEqual(ActionKind.Harvest, Player.Offer.Kind, "첫 제안");
            Assert.AreEqual(_firstCrop, Player.Offer.Cell, "첫 제안의 칸");
        }

        [UnityTest]
        public IEnumerator Title_NewGame_FirstPressHarvestsAndLeavesSoilToPlant()
        {
            FreezeTime();
            yield return StartFromTitle();
            yield return null;

            yield return TouchActionButton();
            Assert.AreEqual(1, Bag.CountOf(CatnipId), "첫 누름이 수확이 아니다");
            FarmPlot plot = PlotAt(FarmId, _firstCrop);
            Assert.IsFalse(plot.HasCrop, "거둔 칸에 작물이 남았다");
            Assert.IsFalse(plot.IsWatered, "거둔 칸이 젖어 있다");
            Assert.AreEqual(LeftoverCount, Farm.PlotCount, "거둔 칸의 흙이 사라졌다");

            // 나머지를 거두는 동안에는 씨앗을 권하지 않는다 (M10f 고침 1). 목표 판이 거두기 1/4 를 보이고 있다.
            yield return null;
            Assert.IsFalse(Player.Offer.HasAction, "목표는 거두기인데 버튼은 " + Player.Offer.Kind);
        }

        [UnityTest]
        public IEnumerator FirstSave_ThenRelaunchAndContinue_KeepsPlaceAndCrops()
        {
            FreezeTime();
            yield return StartFromTitle();
            Assert.IsTrue(Saver.SaveNow(), "첫 저장이 쓰이지 않았다");

            // 아무것도 하지 않고 꺼도 같은 밭 앞이다.
            yield return ContinueAfterRelaunch();
            AssertFreshStart();

            // 하나 거두고 옮겨 선 뒤 꺼도, 거둔 것이 다시 자라 있지 않다.
            yield return null;
            Assert.IsTrue(Act(), "전제: 거둔다");
            StandAt(_savedStand);
            Assert.IsTrue(Saver.SaveNow(), "둘째 저장이 쓰이지 않았다");
            yield return ContinueAfterRelaunch();
            Assert.AreEqual(_savedStand, PlayerCell, "이어하기가 떠난 자리가 아니라 새 게임의 첫 자리에서 시작했다");
            Assert.AreEqual(LeftoverCount, Farm.PlotCount);
            Assert.IsFalse(PlotAt(FarmId, _firstCrop).HasCrop, "거둔 캣닙이 이어하기에서 다시 생겼다");
            Assert.AreEqual(1, Bag.CountOf(CatnipId));
        }

        [UnityTest]
        public IEnumerator QuitBeforeFirstSave_WithoutOldSave_StartsOverTheSameWay()
        {
            FreezeTime();
            yield return StartFromTitle();
            yield return null;
            Assert.IsTrue(Act(), "전제: 하나 거뒀다");
            Assert.IsFalse(File.Exists(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "전제: 아직 저장하지 않았다");

            // 저장 없이 꺼졌다. 이어할 것이 없고, 다시 시작하면 처음과 같다.
            yield return Relaunch(SceneNames.Title);
            Assert.IsFalse(Title().Find(ContinueButtonName).gameObject.activeSelf, "저장이 없는데 이어하기가 있다");
            yield return StartFromTitle(false);
            AssertFreshStart();
        }

        [UnityTest]
        public IEnumerator QuitBeforeFirstSave_WithOldSave_ContinuesTheOldRunUntouched()
        {
            FreezeTime();
            SeedOldRun();
            yield return StartFromTitle();
            AssertFreshStart();

            // 첫 저장 전에 꺼지면 앞 판이 디스크에 그대로다. 이어하기는 앞 판이고 남은 작물이 끼어들지 않는다.
            yield return ContinueAfterRelaunch();
            AssertOldRun();
        }

        [UnityTest]
        public IEnumerator NewGameTwice_SecondStartHasNothingOfTheFirst()
        {
            FreezeTime();
            yield return StartFromTitle();
            yield return null;
            Assert.IsTrue(Act(), "전제: 하나 거뒀다");
            StandAt(_savedStand);
            Assert.IsTrue(Saver.SaveNow());

            // 앱을 끄지 않고 타이틀로 돌아가 다시 새 게임이다 (메모리의 섹션과 서비스가 그대로인 길).
            yield return StartFromTitle();
            AssertFreshStart();
            Assert.AreEqual(0, Bag.CountOf(CatnipId), "앞 판의 수확물이 남았다");
            Assert.AreEqual(0, Farm.HarvestedToday, "앞 판의 수확 수가 남았다");
        }

        [UnityTest]
        public IEnumerator Continue_FromTitle_AfterNewGameRun_IsNotANewGame()
        {
            FreezeTime();
            yield return StartFromTitle();
            StandAt(_savedStand);
            Assert.IsTrue(Saver.SaveNow());

            // 같은 앱에서 타이틀 → 이어하기. 고르기가 남아 있으면 첫 자리로 돌아간다.
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return ClickContinue();
            Assert.AreEqual(_savedStand, PlayerCell);
            Assert.AreEqual(LeftoverCount, Farm.PlotCount);
        }

        [UnityTest]
        public IEnumerator Continue_WithChoiceLeftBehind_KeepsSavedPlaceAndField()
        {
            FreezeTime();
            SeedOldRun();

            // 고르기가 잘못 남았어도 복원된 섹션 (자리, 밭) 이 이긴다. 읽는 쪽마다의 조건이다.
            // 안내는 여기서 보지 않는다: 이 옛 저장에는 안내의 섹션이 없어 남은 고르기를 새 게임으로 읽는다. 타이틀의 이어하기가 고르기를 먼저 내리므로 실제로 이 길로 오지는 않는다.
            Services.Register(new NewGameChoice("GreyTabby"));
            yield return LoadGame();
            AssertOldRun();
            Assert.IsFalse(Services.IsRegistered<NewGameChoice>(), "이어하기가 남은 고르기를 내리지 않았다");
        }

        [UnityTest]
        public IEnumerator GameOpenedDirectly_KeepsVillageStartAndBareField()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual(VillageId, World.CurrentRegion.Id);
            Assert.AreEqual(_villageStart, PlayerCell);
            Assert.AreEqual(0, Farm.PlotCount, "타이틀을 거치지 않았는데 남은 작물이 있다");
            Assert.IsFalse(Object.FindAnyObjectByType<GuideController>().IsOn, "타이틀을 거치지 않았는데 안내가 켜졌다");
        }

        [UnityTest]
        public IEnumerator StartSettings_ChangedToVillageOrHome_MoveTheStartWithoutCode([Values("village", "home", "bare")] string choice)
        {
            // 시작 자리는 사용자가 고른다. 에셋의 값만으로 마을, 집의 침대 옆, 작물 없는 밭이 된다.
            yield return LoadGameFrozen();
            var world = PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
            _changedSettings = PlayModeTestHelpers.FindLoadedAsset<NewGameSettings>();

            // 씬이 바뀌는 동안 에셋이 내려가면 바꾼 값을 잃는다.
            _changedSettings.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (choice == "village")
            {
                Change("_startRegion", null);
            }
            else if (choice == "home")
            {
                Assert.IsTrue(world.TryGetRegion(HomeId, out RegionDefinition home));
                Change("_startRegion", home);
                Change("_startCell", _bedSide);
            }
            else
            {
                Change("_cropRegion", null);
            }

            yield return StartFromTitle();
            AssertAtNewGameStart();
            string region = choice == "village" ? VillageId : choice == "home" ? HomeId : FarmId;
            Vector2Int cell = choice == "village" ? _villageStart : choice == "home" ? _bedSide : _stand;
            Assert.AreEqual(region, World.CurrentRegion.Id);
            Assert.AreEqual(cell, PlayerCell);
            Assert.AreEqual(choice == "bare" ? 0 : LeftoverCount, Farm.PlotCount, "남은 작물은 시작 자리와 따로다");
            Assert.IsTrue(Player.enabled);
        }

        [UnityTest]
        public IEnumerator Title_NewGame_FirstRegionIsQuiet()
        {
            // 첫 지역이 농장이어도 문 소리, 걸음, 안내, 획득 표시가 나지 않는다. 시간은 흐른다.
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ListenToSounds();
            yield return StartFromTitle(false);
            yield return PlayModeTestHelpers.WaitForRealSeconds(WatchSeconds);

            string played = string.Join(", ", PlayedClips);
            TestContext.Out.WriteLine("played: " + played);
            Assert.IsFalse(PlayedClips.Any(clip => clip.StartsWith(DoorPrefix, StringComparison.Ordinal)), "문 소리가 났다: " + played);
            Assert.IsFalse(PlayedClips.Any(clip => clip.StartsWith(StepPrefix, StringComparison.Ordinal)), "걸음 소리가 났다: " + played);
            Assert.IsFalse(Notice.IsVisible, "첫 화면에 안내가 떠 있다");
            Assert.IsFalse(Cycle.IsBusy);
            Assert.IsTrue(Player.enabled);
            Assert.AreEqual(_stand, PlayerCell, "가만히 있는데 자리가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator FirstScreen_ShowsTheWholeFieldAndKeepsTheCatOffTheStick([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            FreezeTime();
            yield return StartFromTitle();
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return null;
                Transform hud = GameObject.Find(HudCanvasName).transform;
                StickRestHint hint = Object.FindAnyObjectByType<StickRestHint>();
                Assert.IsTrue(hint.IsShown, "전제: 첫 걸음 전의 원판이 보인다");
                Assert.IsFalse(hint.IsCoveringWatched, "원판이 고양이를 덮는다");

                Rect cat = CellRect(view, _stand);
                Rect disc = view.RectOf((RectTransform)hud.Find(RestHintPath));
                var nearest = new Vector2(
                    Mathf.Clamp(disc.center.x, cat.xMin, cat.xMax), Mathf.Clamp(disc.center.y, cat.yMin, cat.yMax));
                float gap = Vector2.Distance(nearest, disc.center) - disc.width * 0.5f;
                TestContext.Out.WriteLine(screen + " cat " + cat + " disc " + disc + " gap " + gap / view.PixelsPerCanvasUnit());
                Assert.Greater(gap, 0f, "고양이의 칸이 쉬는 스틱 원판과 겹친다");

                // 밭 전체가 화면 안이고, 동작 뭉치와 위 띠 밑이 아니다.
                Rect field = Rect.MinMaxRect(
                    CellRect(view, _field.min).xMin, CellRect(view, _field.min).yMin,
                    CellRect(view, _field.max - Vector2Int.one).xMax, CellRect(view, _field.max - Vector2Int.one).yMax);
                Assert.IsTrue(
                    view.SafeArea.Contains(field.min) && view.SafeArea.Contains(field.max), "밭이 화면 밖으로 나간다: " + field);
                foreach (string name in new[] { ActionButtonName, HotbarName, CoinsName, WeatherName })
                {
                    Rect other = view.RectOf((RectTransform)hud.Find(name));
                    Assert.IsFalse(field.Overlaps(other), "밭이 " + name + " 에 가린다: " + field + " / " + other);
                }
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_FirstScreen_InEveryScreenAndLocale([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string size = screen.x == PhoneView.SmallWidth ? "se-" : screen.x == TabletWidth ? "tablet-" : "wide-";
            FreezeTime();
            yield return StartFromTitle();
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                foreach (string code in new[] { "ko", "en" })
                {
                    SelectLocale(code);
                    yield return null;
                    yield return null;
                    view.Save(Path.Combine(directory, FilePrefix + size + code + PngExtension));
                }
            }
            finally
            {
                view.End();
            }
        }

        /// <summary>첫 화면을 보는 화면 셋: SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        // 타이틀 → (저장이 있으면 확인) → 털 고르기 → Game.
        private IEnumerator StartFromTitle(bool loadsTitle = true)
        {
            if (loadsTitle)
            {
                yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            }

            bool hasSave = Services.Get<SaveSystem>().HasSave;
            PlayModeTestHelpers.Click(Title(), NewGameButtonName);
            if (hasSave)
            {
                ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);
                yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
                PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            }

            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();
        }

        private IEnumerator ContinueAfterRelaunch()
        {
            yield return Relaunch(SceneNames.Title);
            yield return ClickContinue();
        }

        private IEnumerator ClickContinue()
        {
            PlayModeTestHelpers.Click(Title(), ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();
        }

        private static Transform Title()
        {
            return GameObject.Find(TitleCanvasName).transform;
        }

        // 밭 옆의 첫 자리와 다 자란 캣닙 넷. 다른 기록은 없다.
        private void AssertFreshStart()
        {
            AssertAtNewGameStart();
            Assert.AreEqual(FarmId, World.CurrentRegion.Id);
            Assert.AreEqual(_stand, PlayerCell);
            Assert.AreEqual(LeftoverCount, Farm.PlotCount, "밭의 기록 수");
            for (int i = 0; i < LeftoverCount; i++)
            {
                var cell = new Vector2Int(_firstCrop.x + i, _firstCrop.y);
                FarmPlot plot = PlotAt(FarmId, cell);
                Assert.AreEqual(CatnipId, plot.CropId, "작물 " + cell);
                Assert.AreEqual(DaysToGrow, plot.GrowthDays, "성장일 " + cell);
                Assert.IsTrue(Farm.IsMature(plot), "다 자라지 않았다 " + cell);
                Assert.IsNotNull(FarmTileNameAt(FarmCropsLayerName, cell), "작물이 그려지지 않았다 " + cell);
                Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, cell), "흙의 그림 " + cell);
            }
        }

        // 앞 판: 3일째 10:15, 농장의 집 앞, 밭에는 갈린 칸 하나.
        private void SeedOldRun()
        {
            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                "clock",
                PlayModeTestHelpers.ClockJson(SavedDay, SavedMinute),
                "world",
                PlayModeTestHelpers.WorldJson(FarmId, _savedStand.x, _savedStand.y),
                "farm",
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, _savedSoil.x, _savedSoil.y, string.Empty, 0, 0)));
            RestartSaveSystem();
        }

        private void AssertOldRun()
        {
            AssertClock(SavedDay, SavedMinute);
            Assert.AreEqual(FarmId, World.CurrentRegion.Id);
            Assert.AreEqual(_savedStand, PlayerCell, "앞 판의 자리가 아니다");
            Assert.AreEqual(1, Farm.PlotCount, "앞 판의 밭에 남은 작물이 끼어들었다");
            Assert.IsFalse(PlotAt(FarmId, _savedSoil).HasCrop);
        }

        private void Change(string fieldName, object value)
        {
            FieldInfo field = typeof(NewGameSettings).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "NewGameSettings 에 필드가 없다: " + fieldName);
            _originalFields.Add(new KeyValuePair<FieldInfo, object>(field, field.GetValue(_changedSettings)));
            field.SetValue(_changedSettings, value);
        }

        // 그 칸이 이 화면에서 차지하는 픽셀 사각형.
        private Rect CellRect(PhoneView view, Vector2Int cell)
        {
            Vector3 center = World.CurrentRegion.CellToWorld(cell);
            Vector2 min = view.ScreenPointOf(center - new Vector3(HalfCell, HalfCell));
            Vector2 max = view.ScreenPointOf(center + new Vector3(HalfCell, HalfCell));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
