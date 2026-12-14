using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 지금 계절에 심을 수 없는 씨앗이 심기지 않고 안내만 뜨는지, 계절마다 심기는 씨앗이 제품 결정의 표와 같은지 Game 씬에서 확인한다.
    /// 탭은 화면 탭과 같은 경로(RequestTapAt)로 낸다. 걸어가서 하는 하나만 [8배속] 이고 나머지는 [정지] 다.
    /// </summary>
    public sealed class SeasonPlantingTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";

        private const string SeedsSuffix = "Seeds";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string PumpkinCropId = "Pumpkin";
        private const string TomatoCropId = "Tomato";
        private const string RadishCropId = "Radish";
        private const string CabbageCropId = "Cabbage";
        private const string NoCrop = "";

        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string TomatoSeedsItemId = "TomatoSeeds";
        private const string CatnipItemId = "Catnip";

        // 안내의 글자가 든 곳 (Notice 아래).
        private const string NoticeLabelPath = "Plate/Label";

        private const int FirstDay = 1;
        private const int LastSpringDay = 28;
        private const int MidMorningMinute = 600;

        // 가방에 든 씨앗의 수 (시작 물품, 더 넣는 호박 씨앗, 여섯 씨앗 가방 모두 여섯 개씩)와 하나 심은 뒤의 수.
        private const int SeedCount = 6;
        private const int SeedCountAfterPlanting = 5;

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 저장의 물 표시.
        private const int Dry = 0;

        // 닿았다고 보는 거리 (칸). PlayerController 와 같은 값이다.
        private const int InteractRange = 1;

        // 글자의 폭을 사각형과 견줄 때 봐주는 오차 (캔버스 단위).
        private const float LayoutTolerance = 0.5f;

        // Farm 의 흙 여섯 (S1 ~ S6). Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int[] _soils =
        {
            new Vector2Int(5, 10), new Vector2Int(6, 10), new Vector2Int(7, 10),
            new Vector2Int(8, 10), new Vector2Int(9, 10), new Vector2Int(10, 10),
        };

        // 여섯 씨앗 가방의 씨앗이 심는 작물 (S1 ~ S6 에 차례로 심어 본다).
        private readonly string[] _cropIds =
        {
            CatnipCropId, CarrotCropId, PumpkinCropId, TomatoCropId, RadishCropId, CabbageCropId,
        };

        // N: S1 ~ S3 에 닿는 풀밭. N2: S4 ~ S6 에 닿는 풀밭.
        private readonly Vector2Int _besideFirstSoils = new Vector2Int(6, 9);
        private readonly Vector2Int _besideLastSoils = new Vector2Int(9, 9);

        // 어느 흙에도 닿지 않는 칸과, 갈지 않은 흙.
        private readonly Vector2Int _farCell = new Vector2Int(12, 9);
        private readonly Vector2Int _untilledSoil = new Vector2Int(7, 11);

        [UnityTest]
        public IEnumerator TapTilledSoil_OutOfSeasonSeed_ShowsNoticeAndKeepsSeed()
        {
            yield return LoadSpringSoil(true, _besideFirstSoils, NoCrop, 0);
            EventBus bus = Services.Get<EventBus>();
            int refusedCount = 0;
            Action<SeedOutOfSeason> onRefused = message => refusedCount++;
            bus.Subscribe(onRefused);
            try
            {
                SelectItem(PumpkinSeedsItemId);

                // 닿는 칸이라 이 호출 안에서 끝난다. 심기지 않아도 탭은 받아들여진 것이다.
                Assert.IsTrue(UseCell(_soils[0]), "철 지난 씨앗의 탭이 받아들여지지 않았다");

                Assert.IsFalse(PlotAt(FarmRegionId, _soils[0]).HasCrop, "봄에 호박이 심겼다");
                Assert.AreEqual(SeedCount, Bag.CountOf(PumpkinSeedsItemId), "심기지 않았는데 씨앗이 줄었다");
                Assert.IsTrue(Notice.IsVisible, "안내가 뜨지 않았다");
                Assert.AreEqual(OutOfSeasonText, Notice.Text);
                Assert.AreEqual(1, refusedCount, "SeedOutOfSeason 이 한 번이 아니다");
            }
            finally
            {
                bus.Unsubscribe(onRefused);
            }
        }

        [UnityTest]
        public IEnumerator TapTilledSoil_InSeasonSeed_PlantsWithoutNotice()
        {
            yield return LoadSpringSoil(true, _besideFirstSoils, NoCrop, 0);
            EventBus bus = Services.Get<EventBus>();
            int refusedCount = 0;
            Action<SeedOutOfSeason> onRefused = message => refusedCount++;
            bus.Subscribe(onRefused);
            try
            {
                SelectItem(CarrotSeedsItemId);

                Assert.IsTrue(UseCell(_soils[0]), "제철 씨앗의 탭");

                Assert.AreEqual(CarrotCropId, PlotAt(FarmRegionId, _soils[0]).CropId, "봄에 당근이 심기지 않았다");
                Assert.AreEqual(SeedCountAfterPlanting, Bag.CountOf(CarrotSeedsItemId), "심었는데 씨앗이 하나 줄지 않았다");
                Assert.IsFalse(Notice.IsVisible, "제철 씨앗을 심었는데 안내가 떴다");
                Assert.AreEqual(0, refusedCount, "제철 씨앗에 SeedOutOfSeason 이 나갔다");
            }
            finally
            {
                bus.Unsubscribe(onRefused);
            }
        }

        [UnityTest]
        public IEnumerator Plant_SpringDay_AcceptsOnlyCatnipAndCarrot()
        {
            yield return PlantEverySeedOn(FirstDay, CatnipCropId, CarrotCropId);
        }

        [UnityTest]
        public IEnumerator Plant_SummerDay_AcceptsOnlyCatnipAndTomato()
        {
            yield return PlantEverySeedOn(PlayModeTestHelpers.FirstSummerDay, CatnipCropId, TomatoCropId);
        }

        [UnityTest]
        public IEnumerator Plant_AutumnDay_AcceptsOnlyCarrotPumpkinAndCabbage()
        {
            yield return PlantEverySeedOn(PlayModeTestHelpers.FirstAutumnDay, CarrotCropId, PumpkinCropId, CabbageCropId);
        }

        [UnityTest]
        public IEnumerator Plant_WinterDay_AcceptsOnlyRadishAndCabbage()
        {
            yield return PlantEverySeedOn(PlayModeTestHelpers.FirstWinterDay, RadishCropId, CabbageCropId);
        }

        // S5 에서 지움: 탭 걷기가 주제다 (멀리 탭하면 걸어가서 한다). 새 조작은 걸어가지 않는다 (M10d 분류표 B). 대신하는 시험: TapTilledSoil_OutOfSeasonSeed_ShowsNoticeAndKeepsSeed.
        [UnityTest]
        public IEnumerator TapTilledSoil_OutOfSeasonSeedFromAfar_WalksThenShowsNotice()
        {
            yield return LoadSpringSoil(false, _farCell, NoCrop, 0);
            Time.timeScale = FastTimeScale;
            SelectItem(PumpkinSeedsItemId);

            Assert.IsTrue(TapCell(_soils[0]), "닿지 않는 곳의 철 지난 씨앗 탭이 받아들여지지 않았다");
            Assert.IsFalse(Notice.IsVisible, "도착하기 전에 안내가 떴다");

            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible, "걸어가 도착해 안내가 뜸");

            Assert.AreEqual(OutOfSeasonText, Notice.Text);
            Vector2Int cell = PlayerCell;
            Assert.AreNotEqual(_soils[0], cell, "고양이가 흙 위에 올라섰다");
            Assert.LessOrEqual(Mathf.Abs(cell.x - _soils[0].x), InteractRange, "고양이가 흙에 닿는 칸에 있지 않다 (x)");
            Assert.LessOrEqual(Mathf.Abs(cell.y - _soils[0].y), InteractRange, "고양이가 흙에 닿는 칸에 있지 않다 (y)");
            Assert.IsFalse(PlotAt(FarmRegionId, _soils[0]).HasCrop, "봄에 호박이 심겼다");
            Assert.AreEqual(SeedCount, Bag.CountOf(PumpkinSeedsItemId), "심기지 않았는데 씨앗이 줄었다");
        }

        [UnityTest]
        public IEnumerator TapUntilledSoil_OutOfSeasonSeed_TillsInsteadOfPlanting()
        {
            yield return LoadSpringSoil(true, _besideFirstSoils, NoCrop, 0);
            EventBus bus = Services.Get<EventBus>();
            int refusedCount = 0;
            Action<SeedOutOfSeason> onRefused = message => refusedCount++;
            bus.Subscribe(onRefused);
            try
            {
                SelectItem(PumpkinSeedsItemId);

                // 갈린 빈 흙은 철 지난 씨앗으로도 "할 일이 있다". 가서 시도하고 안내가 뜬다.
                Assert.IsTrue(Farm.CanUseAt(_soils[0]), "갈린 빈 흙에 철 지난 씨앗으로 할 일이 없다고 답했다");
                // M10c: 씨앗을 들고 누른 맨흙은 갈기다 (심기가 아니다).
                Assert.AreEqual(FarmAction.Till, Farm.GetAction(_untilledSoil), "씨앗을 들고 누른 맨흙이 갈기가 아니다");

                // 묻기만 해서는 안내가 나지 않는다.
                Assert.AreEqual(0, refusedCount, "묻기만 했는데 SeedOutOfSeason 이 나갔다");
                Assert.IsFalse(Notice.IsVisible, "묻기만 했는데 안내가 떴다");
            }
            finally
            {
                bus.Unsubscribe(onRefused);
            }
        }

        [UnityTest]
        public IEnumerator TapRipeCrop_HoldingOutOfSeasonSeed_Harvests()
        {
            yield return LoadSpringSoil(true, _besideFirstSoils, CatnipCropId, CatnipDays);
            EventBus bus = Services.Get<EventBus>();
            int refusedCount = 0;
            Action<SeedOutOfSeason> onRefused = message => refusedCount++;
            bus.Subscribe(onRefused);
            try
            {
                SelectItem(PumpkinSeedsItemId);

                Assert.IsTrue(UseCell(_soils[0]), "다 자란 칸의 탭");

                // 다 자란 칸은 무엇을 들었든 수확이다.
                Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어오지 않았다");
                Assert.IsFalse(PlotAt(FarmRegionId, _soils[0]).HasCrop, "수확한 칸에 작물이 남았다");
                Assert.AreEqual(0, refusedCount, "수확에 SeedOutOfSeason 이 나갔다");
            }
            finally
            {
                bus.Unsubscribe(onRefused);
            }
        }

        [UnityTest]
        public IEnumerator Plant_AcrossSeasonBoundary_FollowsTheCurrentDay()
        {
            yield return LoadSixSoils(LastSpringDay);
            EventBus bus = Services.Get<EventBus>();
            int refusedCount = 0;
            Action<SeedOutOfSeason> onRefused = message => refusedCount++;
            bus.Subscribe(onRefused);
            try
            {
                // 봄의 마지막 날에는 당근이 심긴다.
                SelectItem(CarrotSeedsItemId);
                Assert.IsTrue(UseCell(_soils[0]), "봄의 당근 심기");
                Assert.AreEqual(CarrotCropId, PlotAt(FarmRegionId, _soils[0]).CropId, "봄의 마지막 날에 당근이 심기지 않았다");

                Cycle.SetTime(PlayModeTestHelpers.FirstSummerDay, MidMorningMinute);

                // SetTime 은 밭을 정리하지 않는다.
                FarmPlot first = PlotAt(FarmRegionId, _soils[0]);
                Assert.AreEqual(CarrotCropId, first.CropId, "SetTime 이 철 지난 작물을 지웠다");
                Assert.AreEqual(0, first.GrowthDays, "SetTime 이 작물을 키웠다");

                // 여름이 된 지금은 당근이 심기지 않는다. 오늘은 ClockChanged 가 정한다.
                Assert.IsTrue(UseCell(_soils[1]), "여름의 당근 탭");
                Assert.IsFalse(PlotAt(FarmRegionId, _soils[1]).HasCrop, "여름에 당근이 심겼다");
                Assert.AreEqual(1, refusedCount, "여름의 당근에 SeedOutOfSeason 이 한 번이 아니다");

                SelectItem(TomatoSeedsItemId);
                Assert.IsTrue(UseCell(_soils[1]), "여름의 토마토 심기");
                Assert.AreEqual(TomatoCropId, PlotAt(FarmRegionId, _soils[1]).CropId, "여름에 토마토가 심기지 않았다");
                Assert.AreEqual(1, refusedCount, "제철 씨앗에 SeedOutOfSeason 이 나갔다");
            }
            finally
            {
                bus.Unsubscribe(onRefused);
            }
        }

        [UnityTest]
        public IEnumerator Notice_OutOfSeasonText_FitsPlateAndHides()
        {
            yield return LoadSpringSoil(true, _besideFirstSoils, NoCrop, 0);
            SelectItem(PumpkinSeedsItemId);
            Assert.IsTrue(UseCell(_soils[0]), "철 지난 씨앗의 탭");
            Assert.IsTrue(Notice.IsVisible, "전제: 안내가 떴다");
            Assert.AreEqual(OutOfSeasonText, Notice.Text);

            Transform labelTransform = Notice.transform.Find(NoticeLabelPath);
            Assert.IsNotNull(labelTransform, NoticeName + " 아래에 없다: " + NoticeLabelPath);
            Assert.IsTrue(labelTransform.TryGetComponent(out TMP_Text label), NoticeLabelPath + " 에 글자가 없다");
            Canvas.ForceUpdateCanvases();
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, "안내의 글자가 세로로 넘친다");
            Assert.LessOrEqual(
                label.GetPreferredValues().x, label.rectTransform.rect.width + LayoutTolerance, "안내의 글자가 가로로 넘친다");

            // 다른 안내와 같은 시간 뒤에 사라진다.
            Notice.Advance(PlayModeTestHelpers.FindLoadedAsset<GameSettings>().NoticeSeconds);
            Assert.IsFalse(Notice.IsVisible, "안내가 떠 있는 시간이 지났는데 사라지지 않았다");
        }

        // 봄의 첫날 10:00 의 Farm. S1 하나만 갈려 있고 (cropId 가 있으면 그 작물이 마른 채로 심겨 있다)
        // 가방은 시작 물품 뒤에 호박 씨앗(봄에는 철 지난 씨앗)을 넣은 것이다.
        private IEnumerator LoadSpringSoil(bool isFrozen, Vector2Int catCell, string cropId, int growthDays)
        {
            string farm = PlayModeTestHelpers.FarmJson(
                0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soils[0].x, _soils[0].y, cropId, growthDays, Dry));
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, SeedCount));
            yield return LoadGameOnDay(isFrozen, FirstDay, MidMorningMinute, FarmRegionId, catCell, farm, bag, null);
        }

        // [정지] 로, 그날 10:00 의 Farm. S1 ~ S6 이 전부 갈린 빈 흙이고 가방에는 씨앗 여섯 가지가 여섯 개씩 있다. 고양이는 N 에 선다.
        private IEnumerator LoadSixSoils(int day)
        {
            var plots = new string[_soils.Length];
            for (int i = 0; i < _soils.Length; i++)
            {
                plots[i] = PlayModeTestHelpers.PlotJson(FarmRegionId, _soils[i].x, _soils[i].y, NoCrop, 0, Dry);
            }

            yield return LoadGameOnDay(
                true,
                day,
                MidMorningMinute,
                FarmRegionId,
                _besideFirstSoils,
                PlayModeTestHelpers.FarmJson(0, plots),
                PlayModeTestHelpers.AllSeedsBagJson(),
                null);
        }

        // 그날, 씨앗 여섯 가지를 S1 ~ S6 에 하나씩 심어 본다. plantedCropIds 의 작물만 심기고 나머지는 안내만 낸다.
        private IEnumerator PlantEverySeedOn(int day, params string[] plantedCropIds)
        {
            yield return LoadSixSoils(day);
            EventBus bus = Services.Get<EventBus>();
            int refusedCount = 0;
            Action<SeedOutOfSeason> onRefused = message => refusedCount++;
            bus.Subscribe(onRefused);
            try
            {
                int half = _soils.Length / 2;
                for (int i = 0; i < _soils.Length; i++)
                {
                    // 닿는 칸에 서서 탭한다. 그 호출 안에서 끝난다.
                    StandAt(i < half ? _besideFirstSoils : _besideLastSoils);
                    SelectItem(_cropIds[i] + SeedsSuffix);
                    Assert.IsTrue(UseCell(_soils[i]), _cropIds[i] + " 씨앗의 탭이 받아들여지지 않았다");
                }

                for (int i = 0; i < _soils.Length; i++)
                {
                    bool isPlanted = Array.IndexOf(plantedCropIds, _cropIds[i]) >= 0;
                    Assert.AreEqual(
                        isPlanted ? _cropIds[i] : NoCrop,
                        PlotAt(FarmRegionId, _soils[i]).CropId,
                        _cropIds[i] + " 씨앗을 쓴 칸의 작물");
                    Assert.AreEqual(
                        isPlanted ? SeedCountAfterPlanting : SeedCount,
                        Bag.CountOf(_cropIds[i] + SeedsSuffix),
                        _cropIds[i] + " 씨앗의 수");
                }

                Assert.AreEqual(
                    _soils.Length - plantedCropIds.Length, refusedCount, "심기지 않은 씨앗마다 SeedOutOfSeason 이 한 번씩이 아니다");
            }
            finally
            {
                bus.Unsubscribe(onRefused);
            }
        }
    }
}
