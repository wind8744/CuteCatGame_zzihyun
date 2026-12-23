using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 타이틀에서 시작한 새 게임의 첫 자리와 남은 작물 (M10f S2). 아래의 상수가 SO_NewGameSettings_Main 의 값의 원본이다. 반복 실행해도 같은 결과다.
    /// 시작을 바꾸려면 상수 셋(지역, 칸, 작물의 칸)만 고치고 빌더를 다시 돌린다. 코드와 씬은 그대로다:
    /// 밭 옆 (Farm, (4, 11)), 마을의 시작 지점 (NoRegion), 집의 침대 옆 (Home, (1, 4)). 작물은 시작 지역과 따로라 어느 쪽에서든 그대로 남길 수 있다.
    /// </summary>
    internal static class PlaceholderNewGame
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_NewGameSettings_Main.asset";

        /// <summary>시작 지역의 값으로 쓰면 월드의 시작 지점에서 시작한다. 작물의 지역의 값으로 쓰면 남은 작물이 없다.</summary>
        internal const string NoRegion = "";

        // 밭의 왼쪽 풀밭에서 처음 보는 쪽(오른쪽)이 곧 첫 작물이다. 첫 누름이 수확이 된다.
        internal const string StartRegionId = PlaceholderRegions.FarmId;
        internal static Vector2Int StartCell => new Vector2Int(4, 11);

        // 전에 살던 고양이가 남긴 다 자란 캣닙.
        internal const string CropRegionId = PlaceholderRegions.FarmId;
        internal const string CropId = "Catnip";

        /// <summary>남은 작물의 칸. 밭의 가운데 줄의 왼쪽 넷이다 (거두며 오른쪽으로 걷는다).</summary>
        internal static Vector2Int[] CreateCropCells()
        {
            return new[] { new Vector2Int(5, 11), new Vector2Int(6, 11), new Vector2Int(7, 11), new Vector2Int(8, 11) };
        }

        /// <summary>표가 지도와 맞는지 본다. 어긋나면 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] specs)
        {
            Validate(specs, StartRegionId, StartCell, CropRegionId, CropId, CreateCropCells());
        }

        /// <summary>받은 표로 같은 것을 본다. 테스트가 다른 시작 자리와 틀린 표를 넣어 본다.</summary>
        internal static void Validate(
            PlaceholderRegions.RegionSpec[] specs, string startRegionId, Vector2Int startCell, string cropRegionId, string cropId,
            Vector2Int[] cropCells)
        {
            if (startRegionId != NoRegion && !PlaceholderRegions.IsWalkableCell(FindSpec(specs, startRegionId), startCell.x, startCell.y))
            {
                throw Invalid("새 게임의 첫 칸을 걸을 수 없다: " + startRegionId + " " + startCell);
            }

            if (cropRegionId == NoRegion)
            {
                return;
            }

            if (!Array.Exists(PlaceholderFarming.CreateCropSpecs(), crop => crop.Id == cropId))
            {
                throw Invalid("남은 작물이 작물 표에 없다: " + cropId);
            }

            // 처음부터 열린 흙만이다. 넓혀야 열리는 칸이면 밭이 기록을 받지 않는다.
            List<Vector2Int> soil = PlaceholderRegions.FindSoilCells(FindSpec(specs, cropRegionId));
            var seen = new HashSet<Vector2Int>();
            for (int i = 0; i < cropCells.Length; i++)
            {
                if (!soil.Contains(cropCells[i]))
                {
                    throw Invalid("남은 작물의 칸이 처음부터 열린 흙이 아니다: " + cropRegionId + " " + cropCells[i]);
                }

                if (!seen.Add(cropCells[i]))
                {
                    throw Invalid("남은 작물의 칸이 겹친다: " + cropCells[i]);
                }
            }
        }

        /// <summary>SO_NewGameSettings_Main 을 만든다. 지역과 작물의 에셋이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
        {
            NewGameSettings settings = LoadOrCreateAsset<NewGameSettings>(SettingsAssetPath);
            SetRegion(settings, "_startRegion", StartRegionId);
            SetVector2Int(settings, "_startCell", StartCell);
            SetRegion(settings, "_cropRegion", CropRegionId);
            if (!LoadRequiredAsset<ItemCatalog>(PlaceholderFarming.CatalogAssetPath).TryGetCrop(CropId, out CropDefinition crop))
            {
                throw Invalid("남은 작물이 카탈로그에 없다: " + CropId);
            }

            SetObject(settings, "_crop", crop);
            SetVector2IntArray(settings, "_cropCells", new List<Vector2Int>(CreateCropCells()));
        }

        private static void SetRegion(NewGameSettings settings, string propertyName, string regionId)
        {
            if (regionId == NoRegion)
            {
                ClearObject(settings, propertyName);
                return;
            }

            if (!LoadRequiredAsset<WorldDefinition>(PlaceholderWorldBuilder.WorldAssetPath).TryGetRegion(regionId, out RegionDefinition region))
            {
                throw Invalid("새 게임의 지역이 월드에 없다: " + regionId);
            }

            SetObject(settings, propertyName, region);
        }

        private static PlaceholderRegions.RegionSpec FindSpec(PlaceholderRegions.RegionSpec[] specs, string regionId)
        {
            return Array.Find(specs, spec => spec.Id == regionId) ?? throw Invalid("새 게임의 지역이 지도에 없다: " + regionId);
        }

        private static InvalidOperationException Invalid(string message)
        {
            return new InvalidOperationException("[PlaceholderNewGame] " + message);
        }
    }
}
