using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭의 작물 그림을 폰 화면 셋에서 PNG 로 남긴다 (M10f 작물 그림): 여섯 작물 × 네 단계를 마른 흙과 젖은 흙에 늘어놓은 것,
    /// 다 넓힌 밭을 다 자란 작물로 채우고 고양이가 그 안에 선 것. 사람이 단계가 갈리는지, 너무 빽빽한지, 고양이와 꺾쇠가 보이는지 볼 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class CropCaptureTests : SceneTestBase
    {
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string FilePrefix = "m10f-crops-";
        private const string NoCrop = "";
        private const int FullLevel = 2;
        private const int NoonMinute = 720;
        private const int NightMinute = 1380;
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;

        // 다 넓힌 밭 (x 5–14, y 9–12).
        private readonly RectInt _field = new RectInt(5, 9, 10, 4);

        // 밭의 왼쪽 밖과, 밭 한가운데.
        private readonly Vector2Int _besideField = new Vector2Int(4, 9);
        private readonly Vector2Int _insideField = new Vector2Int(9, 10);

        // 작물 id 와 다 자라는 날수. 단계의 줄은 위에서부터 씨앗, 새싹, 자라는 중, 다 자람이다.
        private readonly (string Id, int Days)[] _crops =
        {
            ("Catnip", 2), ("Carrot", 3), ("Pumpkin", 4), ("Tomato", 4), ("Radish", 2), ("Cabbage", 5),
        };

        [UnityTest]
        public IEnumerator Capture_EveryStage_OnDryAndWetSoil([Values(0, 1)] int watered, [ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireCaptureDirectory();
            var plots = new List<string>();
            for (int x = _field.xMin; x < _field.xMax; x++)
            {
                for (int y = _field.yMin; y < _field.yMax; y++)
                {
                    // 오른쪽 네 줄은 빈 갈린 흙이다: 씨앗을 심은 칸과 견준다.
                    int column = x - _field.xMin;
                    var stage = (CropStage)(_field.yMax - 1 - y);
                    int growth = column < _crops.Length ? GrowthAt(_crops[column].Days, stage) : -1;
                    plots.Add(PlayModeTestHelpers.PlotJson(FarmId, x, y, growth < 0 ? NoCrop : _crops[column].Id, Mathf.Max(0, growth), watered));
                }
            }

            yield return LoadField(plots, _besideField, Vector2Int.right);
            yield return Shoot(directory, watered == 0 ? "stages-dry" : "stages-wet", screen);
        }

        [UnityTest]
        public IEnumerator Capture_FullField_WithTheCatInside([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireCaptureDirectory();
            var plots = new List<string>();
            for (int x = _field.xMin; x < _field.xMax; x++)
            {
                for (int y = _field.yMin; y < _field.yMax; y++)
                {
                    // 두 칸마다 다른 작물. 윗줄 둘은 젖은 흙이다.
                    (string id, int days) = _crops[((x - _field.xMin) / 2 + (y - _field.yMin)) % _crops.Length];
                    plots.Add(PlayModeTestHelpers.PlotJson(FarmId, x, y, id, days, y > _insideField.y ? 1 : 0));
                }
            }

            yield return LoadField(plots, _insideField, Vector2Int.right);
            yield return Shoot(directory, "full", screen);
            Cycle.SetTime(SeededDay, NightMinute);
            yield return Shoot(directory, "full-night", screen);
        }

        /// <summary>찍는 화면 셋: SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        private IEnumerator LoadField(List<string> plots, Vector2Int stand, Vector2Int facing)
        {
            // 시각을 직접 정해 찍으므로 [정지] 로 불러온다.
            yield return LoadGameWithFarm(
                true, FarmId, stand, PlayModeTestHelpers.FarmLevelJson(FullLevel, 0, plots.ToArray()), PlayModeTestHelpers.StarterBagJson());
            Cycle.SetTime(SeededDay, NoonMinute);
            StandFacing(stand, facing);
            yield return null;
        }

        private static IEnumerator Shoot(string directory, string name, Vector3Int screen)
        {
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return null;
                view.Save(Path.Combine(directory, FilePrefix + name + "-" + screen.x + ".png"));
            }
            finally
            {
                view.End();
            }
        }

        // 그 단계가 처음 보이는 성장일. 짧은 작물이 건너뛰는 단계면 -1 이다.
        private static int GrowthAt(int daysToGrow, CropStage stage)
        {
            for (int growth = 0; growth <= daysToGrow; growth++)
            {
                if (CropDefinition.GetStage(growth, daysToGrow) == stage)
                {
                    return growth;
                }
            }

            return -1;
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
