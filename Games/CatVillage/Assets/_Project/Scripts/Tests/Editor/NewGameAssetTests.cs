using System;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>새 게임의 시작 (M10f S2) 의 에셋과 빌더의 검증: 밭 옆의 첫 칸, 다 자란 캣닙 넷, 다른 시작 자리로 바꿔도 맞는 표, 틀린 표를 막는 것.</summary>
    public sealed class NewGameAssetTests
    {
        private const string SettingsPath = "Assets/_Project/Data/SO_NewGameSettings_Main.asset";
        private const string FarmId = "Farm";
        private const string VillageId = "Village";
        private const string HomeId = "Home";
        private const string CatnipId = "Catnip";
        private const int BaseLevel = 0;

        // 다음 아침의 첫 재화 (설계 §3.2): 캣닙 25 × 4.
        private const int FirstIncome = 100;

        private static readonly Vector2Int[] s_catnip =
        {
            new Vector2Int(5, 11), new Vector2Int(6, 11), new Vector2Int(7, 11), new Vector2Int(8, 11),
        };

        [Test]
        public void NewGame_StartsBesideTheFieldFacingTheFirstLeftoverCrop()
        {
            NewGameSettings settings = Load();
            Assert.AreEqual(FarmId, settings.StartRegion.Id);
            Assert.AreEqual(new Vector2Int(4, 11), settings.StartCell);

            // 처음 보는 쪽은 오른쪽이다 (PlayerController 의 처음 값).
            Assert.AreEqual(settings.StartCell + Vector2Int.right, settings.GetCropCell(0), "첫 누름이 수확이 되는 칸");
            Region region = Object.Instantiate(settings.StartRegion.Prefab);
            try
            {
                Assert.IsTrue(region.WalkGrid.IsWalkable(settings.StartCell), "첫 칸을 걸을 수 없다");
                Assert.IsFalse(region.TryGetPortalAt(settings.StartCell, out _), "첫 칸이 다른 지역으로 가는 문이다");
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        [Test]
        public void NewGame_LeftoverCrops_AreSpringCatnipOnOpenSoilWorthOneHundred()
        {
            NewGameSettings settings = Load();
            Assert.AreEqual(FarmId, settings.CropRegion.Id);
            Assert.AreEqual(CatnipId, settings.Crop.Id);
            Assert.IsTrue(settings.Crop.CanGrowIn(Season.Spring), "첫날의 계절에 자라는 작물이다");
            Assert.AreEqual(s_catnip.Length, settings.CropCellCount);
            for (int i = 0; i < s_catnip.Length; i++)
            {
                Assert.AreEqual(s_catnip[i], settings.GetCropCell(i));
                Assert.IsTrue(settings.CropRegion.IsSoil(s_catnip[i], BaseLevel), "처음부터 열린 흙이 아니다: " + s_catnip[i]);
            }

            Assert.AreEqual(FirstIncome, settings.Crop.Produce.SellPrice * settings.Crop.HarvestCount * settings.CropCellCount);
        }

        [Test]
        public void Validate_OtherStarts_AreAccepted()
        {
            // 사용자가 고를 수 있는 다른 시작: 월드의 시작 지점(마을), 마을의 칸, 집의 침대 옆, 작물 없음.
            Assert.DoesNotThrow(() => Check(PlaceholderNewGame.NoRegion, Vector2Int.zero, FarmId, CatnipId, s_catnip));
            Assert.DoesNotThrow(() => Check(VillageId, new Vector2Int(7, 12), FarmId, CatnipId, s_catnip));
            Assert.DoesNotThrow(() => Check(HomeId, new Vector2Int(1, 4), FarmId, CatnipId, s_catnip));
            Assert.DoesNotThrow(() => Check(FarmId, new Vector2Int(4, 11), PlaceholderNewGame.NoRegion, CatnipId, s_catnip));
        }

        [Test]
        public void Validate_WrongTable_Throws()
        {
            var stand = new Vector2Int(4, 11);
            Assert.DoesNotThrow(() => Check(FarmId, stand, FarmId, CatnipId, s_catnip), "준비: 고치기 전의 표는 맞다");
            AssertThrows(FarmId, Vector2Int.zero, FarmId, CatnipId, s_catnip, "나무 위의 첫 칸");
            AssertThrows("Moon", stand, FarmId, CatnipId, s_catnip, "없는 지역");
            AssertThrows(FarmId, stand, FarmId, "Moonflower", s_catnip, "없는 작물");
            AssertThrows(FarmId, stand, FarmId, CatnipId, new[] { stand }, "풀밭의 작물");
            AssertThrows(FarmId, stand, FarmId, CatnipId, new[] { new Vector2Int(11, 11) }, "넓혀야 열리는 흙의 작물");
            AssertThrows(FarmId, stand, FarmId, CatnipId, new[] { s_catnip[0], s_catnip[0] }, "겹친 칸");
        }

        private static void AssertThrows(string startRegion, Vector2Int start, string cropRegion, string crop, Vector2Int[] cells, string what)
        {
            Assert.Throws<InvalidOperationException>(() => Check(startRegion, start, cropRegion, crop, cells), what);
        }

        private static void Check(string startRegion, Vector2Int start, string cropRegion, string crop, Vector2Int[] cells)
        {
            PlaceholderNewGame.Validate(PlaceholderRegions.CreateSpecs(), startRegion, start, cropRegion, crop, cells);
        }

        private static NewGameSettings Load()
        {
            var settings = AssetDatabase.LoadAssetAtPath<NewGameSettings>(SettingsPath);
            Assert.IsNotNull(settings, "에셋이 없다. 월드 빌더를 다시 돌린다: " + SettingsPath);
            return settings;
        }
    }
}
