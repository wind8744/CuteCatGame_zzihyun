using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 공방의 표와 그 검증, 임시 그림 (M11b). 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// 가공품(치즈, 절임 달걀, 숙성 치즈)의 표와 아이콘 셋, 설비(치즈 통, 절임 항아리, 숙성 선반)의 표와
    /// 그 에셋(SO_Station_*, SO_AtelierSettings_Main)이다. 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// 공방을 짓고 넓히는 값과 표지판의 칸은 PlaceholderExpansion 에 있다.
    /// 월드의 자리 (S11): 공방은 목장의 길 아래 풀밭에 선다. 오두막은 왼쪽 (x 5–7, y 4–6 을 막는다), 설비는 그 오른쪽의 한 줄 (y 5) 에 한 칸씩 띄워 선다.
    /// 표지판은 그 줄의 맨 왼쪽 (9, 5) 에 서고, 끝 단계에서 물러난 그 칸에 숙성 선반이 선다: 표지판 곁에 선 고양이의 둘레 (여덟 칸) 에는 어느 단계에도
    /// 새로 막히는 칸이 없다 (사는 순간 갇히지 않는다. ValidateLayout 이 본다). 표지판과 치즈 통 (12, 5) 의 사이는 두 칸이다: 설비를 마주 보고 서는 칸이
    /// 표지판의 곁이 아니다 (한 칸이면, 치즈 통을 다 채운 다음의 누름이 등 뒤의 표지판을 열어 사는 창이 뜬다. 실측). 오두막과 설비의 그림은 Art/Pipeline 의 make_atelier.py 가 그린다.
    /// 설비 위의 칸의 점 (빔, 익는 중, 다 됨) 과 그 뒤의 판은 여기서 코드로 그린다.
    /// </summary>
    internal static class PlaceholderAtelier
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_AtelierSettings_Main.asset";

        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string AgedCheeseId = "AgedCheese";

        // 가공품을 출하해서 파는 값 (설계 §2.4). 재료 값(우유 80, 달걀 30, 치즈 150)의 두 배쯤이다. 수치 단계에서 다시 맞춘다.
        private const int CheeseSellPrice = 150;
        private const int PickledEggSellPrice = 70;
        private const int AgedCheeseSellPrice = 300;

        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        private const string MilkId = "Milk";
        private const string EggId = "Egg";

        // 걸리는 밤의 수 (설계 §2.4).
        private const int CheeseVatNights = 1;
        private const int PickleJarNights = 1;
        private const int AgingShelfNights = 2;

        // 공방의 1 단계와 2 단계의 칸의 수 (설계 §2.4). 숙성 선반은 2 단계에 온다.
        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;
        private const int NotThereYet = 0;

        /// <summary>공방이 서는 지역.</summary>
        internal const string RegionId = PlaceholderRegions.RanchId;

        /// <summary>Game 씬의 오두막과 설비 오브젝트의 이름. 테스트가 이 이름으로 찾는다.</summary>
        internal const string HutObjectName = "AtelierHut";
        internal const string StationObjectPrefix = "Station_";
        internal const string StationPictureName = "Picture";
        internal const string StationSpriteName = "Sprite";
        internal const string StationPlateName = "Plate";
        internal const string StationDotPrefix = "Dot";

        /// <summary>칸의 점 셋과 그 뒤의 판 (여기서 코드로 그린다).</summary>
        internal const string DotEmptySpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_AtelierDot_Empty.png";
        internal const string DotBusySpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_AtelierDot_Busy.png";
        internal const string DotReadySpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_AtelierDot_Ready.png";
        internal const string DotPlateSpritePath = PlaceholderStickPaw.SpritesFolder + "/SPR_AtelierDot_Plate.png";

        /// <summary>점 사이의 거리, 그림의 꼭대기에서 점의 가운데까지, 판의 크기 (점들보다 넓은 몫과 높이). 월드 단위.</summary>
        internal const float DotSpacing = 0.27f;
        internal const float DotLift = 0.12f;
        internal const float PlateExtraWidth = 0.1f;
        internal const float PlateHeight = 0.34f;

        // 오두막의 발 (앞 벽의 가운데) 이 서는 칸과 오두막이 막는 칸들 (왼쪽 아래 칸과 크기). 그림의 폭은 2.4 칸 (1 단계), 3.2 칸 (2 단계) 이다.
        private const int HutCellX = 6;
        private const int HutCellY = 4;
        private const int HutBlockMinX = 5;
        private const int HutBlockMinY = 4;
        private const int HutBlockWidth = 3;
        private const int HutBlockHeight = 3;

        // 설비의 칸 (설비의 표의 순서: 치즈 통, 절임 항아리, 숙성 선반). 숙성 선반의 칸은 표지판의 칸과 같다 (PlaceholderExpansion.AtelierSignCell).
        private const int StationRowY = 5;
        private const int CheeseVatCellX = 12;
        private const int PickleJarCellX = 14;
        private const int AgingShelfCellX = 9;

        // 설비의 발이 칸의 가운데보다 내려서는 거리 (월드 단위). 가장 키 큰 설비 (1.48 칸) 의 점과 판이 위의 길 (y 7) 을 덮지 않는다.
        private const float StationDrop = 0.25f;

        // 집들이 선물이 익고 있는 설비 (사용자 결정 Q8: 지은 다음 아침에 꺼내기부터 배운다).
        private const string HousewarmingStationId = CheeseVatId;

        // 설비끼리, 설비와 오두막은 이 칸 수 (체비쇼프 거리) 이상 떨어진다 (한 칸씩 띄운다). 설비와 동물·산출물의 칸은 세 칸 이상이다
        // (어느 칸도 설비와 동물 둘의 곁이 아니다. 축사의 표지판과 같은 수).
        private const int MinStationGap = 2;
        private const int MinAnimalDistance = 3;
        private const int MinPortalDistance = 2;

        // 두 칸이 이 맨해튼 거리면 둘 다의 곁 (네 방향) 인 칸이 있다: 곧게 한 칸을 사이에 뒀거나 대각선으로 붙었다.
        private const int SharedStandDistance = 2;

        private const char GrassSymbol = 'g';
        private const char PathSymbol = 'p';

        private const string StationSpritePrefix = "/SPR_AtelierStation_";
        private const string HutSpritePrefix = "/SPR_AtelierHut_Level";
        private const string SpriteExtension = ".png";

        // 점의 그림: 한 변 (px, 100 px = 1 칸), 가장자리를 부드럽게 하는 표본 수, 점마다의 반지름. 다 된 점이 가장 크고 빈 칸은 속이 빈 고리다
        // (색을 못 가려도 크기와 모양으로 읽힌다).
        private const int DotCanvasSize = 28;
        private const int DotSupersample = 4;
        private const float ReadyRadius = 12f;
        private const float BusyRadius = 9f;
        private const float EmptyRadius = 8f;
        private const float EmptyHoleRadius = 4.5f;
        private const float ReadyGlintRadius = 3.5f;
        private const float ReadyGlintOffset = 4f;

        // 판의 그림: 폭과 높이 (px). 양 끝이 반원인 알약이고 가로로만 늘린다 (양 끝의 테두리 폭이 높이의 반).
        private const int PlateCanvasWidth = 40;
        private const int PlateCanvasHeight = 34;

        private static readonly Color32 s_dotReady = new Color32(126, 206, 122, 255);
        private static readonly Color32 s_dotBusy = new Color32(255, 212, 96, 255);
        private static readonly Color32 s_dotEmpty = new Color32(246, 238, 216, 255);
        private static readonly Color32 s_dotGlint = new Color32(240, 255, 236, 255);
        private static readonly Color32 s_plate = new Color32(74, 52, 40, 224);

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string StationAssetPrefix = "/SO_Station_";
        private const string AssetExtension = ".asset";

        /// <summary>
        /// 가공품의 표: id, 출하해서 파는 값. 이 순서로 카탈로그의 끝 (가구의 뒤) 에 붙는다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static GoodSpec[] CreateGoods()
        {
            return new[]
            {
                new GoodSpec(CheeseId, CheeseSellPrice),
                new GoodSpec(PickledEggId, PickledEggSellPrice),
                new GoodSpec(AgedCheeseId, AgedCheeseSellPrice),
            };
        }

        /// <summary>
        /// 설비의 표: id, 넣는 재료, 나오는 가공품, 밤의 수, 공방의 단계마다의 칸의 수, 일꾼이 맡는가. 줄의 순서가 설비의 번호다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다. 숙성 선반은 손으로만 쓴다 (일꾼은 넣지도 꺼내지도 않는다. 치즈를 바로 팔지 묵힐지는 플레이어가 고른다).
        /// </summary>
        internal static StationSpec[] CreateStations()
        {
            return new[]
            {
                new StationSpec(CheeseVatId, MilkId, CheeseId, CheeseVatNights, new[] { FirstLevelSlots, SecondLevelSlots }, true),
                new StationSpec(PickleJarId, EggId, PickledEggId, PickleJarNights, new[] { FirstLevelSlots, SecondLevelSlots }, true),
                new StationSpec(AgingShelfId, CheeseId, AgedCheeseId, AgingShelfNights, new[] { NotThereYet, SecondLevelSlots }, false),
            };
        }

        /// <summary>설비의 표의 단계의 수 (칸의 수가 적힌 가장 긴 줄). 공방을 짓고 넓히는 값의 수와 같아야 한다.</summary>
        internal static int FindMaxLevel()
        {
            return FindMaxLevel(CreateStations());
        }

        private static int FindMaxLevel(StationSpec[] stations)
        {
            int max = 0;
            for (int i = 0; i < stations.Length; i++)
            {
                max = Mathf.Max(max, stations[i].SlotCounts.Length);
            }

            return max;
        }

        /// <summary>공방이 그 단계일 때 그 설비의 칸의 수. 0 단계와 아직 없는 단계는 0 이다.</summary>
        internal static int CountSlotsAt(StationSpec station, int level)
        {
            return level < 1 || level > station.SlotCounts.Length ? 0 : station.SlotCounts[level - 1];
        }

        /// <summary>그 아이템이 공방의 가공품이면 true. id 가 없거나 모르는 id 면 false.</summary>
        internal static bool IsGood(string itemId)
        {
            return FindGood(CreateGoods(), itemId) != null;
        }

        /// <summary>그 가공품의 아이콘. 모르는 id 면 InvalidOperationException.</summary>
        internal static Color32[] PaintIcon(string itemId)
        {
            switch (itemId)
            {
                case CheeseId:
                    return PaintCheeseIcon();
                case PickledEggId:
                    return PaintPickledEggIcon();
                case AgedCheeseId:
                    return PaintAgedCheeseIcon();
                default:
                    throw Invalid("공방의 가공품이 아닌 아이템의 그림을 그릴 수 없다: " + itemId);
            }
        }

        /// <summary>설비가 서는 칸. 설비의 표와 같은 순서다.</summary>
        internal static Vector2Int[] CreateStationCells()
        {
            return new[]
            {
                new Vector2Int(CheeseVatCellX, StationRowY),
                new Vector2Int(PickleJarCellX, StationRowY),
                new Vector2Int(AgingShelfCellX, StationRowY),
            };
        }

        /// <summary>오두막의 발 (앞 벽의 가운데) 이 서는 칸.</summary>
        internal static Vector2Int HutCell => new Vector2Int(HutCellX, HutCellY);

        /// <summary>오두막이 서 있는 동안 막는 칸들.</summary>
        internal static List<Vector2Int> CreateHutBlockedCells()
        {
            var cells = new List<Vector2Int>();
            for (int y = HutBlockMinY; y < HutBlockMinY + HutBlockHeight; y++)
            {
                for (int x = HutBlockMinX; x < HutBlockMinX + HutBlockWidth; x++)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }

            return cells;
        }

        /// <summary>그 설비의 월드 그림 (Art/Pipeline 의 make_atelier.py 가 그린다).</summary>
        internal static string GetStationSpritePath(string stationId)
        {
            return PaintedRegions.VillageFolder + StationSpritePrefix + stationId + SpriteExtension;
        }

        /// <summary>공방이 그 단계 (1 부터) 일 때의 오두막의 그림.</summary>
        internal static string GetHutSpritePath(int level)
        {
            return PaintedRegions.VillageFolder + HutSpritePrefix + level + SpriteExtension;
        }

        /// <summary>설비 하나가 가질 수 있는 가장 많은 칸의 수 (씬의 점의 수).</summary>
        internal static int FindMaxSlots()
        {
            StationSpec[] stations = CreateStations();
            int max = 0;
            for (int i = 0; i < stations.Length; i++)
            {
                for (int level = 0; level < stations[i].SlotCounts.Length; level++)
                {
                    max = Mathf.Max(max, stations[i].SlotCounts[level]);
                }
            }

            return max;
        }

        /// <summary>그 설비의 에셋 경로.</summary>
        internal static string GetStationAssetPath(string stationId)
        {
            return PlaceholderWorldBuilder.DataFolder + StationAssetPrefix + stationId + AssetExtension;
        }

        /// <summary>표가 서로, 그리고 농사·낚시·축사·요리의 표와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate()
        {
            GoodSpec[] goods = CreateGoods();
            ValidateGoods(goods);
            ValidateStations(CreateStations(), goods);
            ValidateArt(goods);
        }

        /// <summary>
        /// 공방의 자리가 지도와 맞는지 확인한다 (지금의 표로). 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.
        /// </summary>
        internal static void ValidateLayout(PlaceholderRegions.RegionSpec[] specs)
        {
            ValidateLayout(
                specs, CreateStations(), CreateStationCells(), CreateHutBlockedCells(), HutCell, PlaceholderExpansion.AtelierSignCell,
                HousewarmingStationId);
        }

        /// <summary>
        /// 공방의 자리의 규칙 (테스트가 틀린 표로도 부른다). 오두막, 설비, 표지판이 서는 칸은 모두 지도의 빈 풀이고 서 있는 동안 막힌다. 그래서:
        /// - 설비와 표지판은 UI 에 가리지 않는 줄에 있고, 설비끼리와 오두막 사이는 한 칸씩 띄우고, 동물·산출물·포털에서 떨어져 있다.
        /// - 표지판의 칸에 설비가 서려면 그 설비는 끝 단계에야 생겨야 한다 (표지판이 물러난 자리다).
        /// - 표지판의 둘레 여덟 칸에는 어느 단계에도 새로 막히는 칸이 없다 (표지판 곁에서 사는 고양이가 막힌 칸 안에 서게 되지 않는다).
        /// - 어느 단계에서도 기본 스폰에서 모든 동물과 산출물의 칸에 닿고, 서 있는 표지판과 설비마다 마주 서는 칸 (네 방향) 하나에 닿는다.
        /// - 표지판과 설비가 같은 서는 칸을 나눠 갖지 않는다 (둘 사이가 곧게 한 칸이거나 대각선으로 붙은 자리가 아니다).
        /// - 집들이 선물의 설비는 지은 단계 (1) 에 칸이 있다.
        /// </summary>
        internal static void ValidateLayout(
            PlaceholderRegions.RegionSpec[] specs, StationSpec[] stations, Vector2Int[] stationCells, List<Vector2Int> hutCells, Vector2Int hutCell,
            Vector2Int signCell, string housewarmingStationId)
        {
            PlaceholderRegions.RegionSpec region = Array.Find(specs, spec => spec.Id == RegionId);
            if (region == null)
            {
                throw Invalid("공방이 서는 지역이 없다: " + RegionId);
            }

            if (stationCells.Length != stations.Length)
            {
                throw Invalid("설비의 칸의 수가 설비의 수와 다르다: " + stationCells.Length + " != " + stations.Length);
            }

            if (hutCells.Count == 0 || !hutCells.Contains(hutCell))
            {
                throw Invalid("오두막의 발의 칸이 오두막이 막는 칸에 없다: " + hutCell);
            }

            int levels = FindMaxLevel(stations);
            int maxCellY = region.Rows.Length - 1 - PlaceholderRanch.TopCoveredRows;
            var standing = new List<Vector2Int>(stationCells) { signCell };
            for (int i = 0; i < standing.Count; i++)
            {
                Vector2Int cell = standing[i];
                string label = i < stationCells.Length ? "설비 " + stations[i].Id : "공방의 표지판";
                if (cell.y < PlaceholderRanch.MinRanchCellY || cell.y > maxCellY)
                {
                    throw Invalid(label + " 이 UI 에 가리는 줄에 있다 (y 는 " + PlaceholderRanch.MinRanchCellY + " 이상 " + maxCellY + " 이하): " + cell);
                }

                if (hutCells.Contains(cell) || MinDistance(cell, hutCells) < MinStationGap)
                {
                    throw Invalid(label + " 이 오두막에 붙어 있다: " + cell);
                }

                for (int other = i + 1; other < standing.Count; other++)
                {
                    bool sharesSignCell = other == standing.Count - 1 && cell == signCell;
                    if (!sharesSignCell && Chebyshev(cell, standing[other]) < MinStationGap)
                    {
                        throw Invalid(label + " 이 다른 설비나 표지판에 붙어 있다: " + cell + " / " + standing[other]);
                    }
                }
            }

            for (int i = 0; i < stations.Length; i++)
            {
                // 표지판이 서 있는 단계 (끝 단계의 앞) 에 같은 칸의 설비가 있으면 둘이 겹친다.
                if (stationCells[i] == signCell && levels >= 2 && stations[i].SlotCounts[levels - 2] > 0)
                {
                    throw Invalid("표지판의 칸에 서는 설비가 끝 단계보다 먼저 생긴다: " + stations[i].Id);
                }
            }

            // 표지판이 서 있는 동안, 설비를 마주 보고 서는 칸 (네 방향) 은 표지판의 곁 (네 방향) 이 아니다: 설비에 할 일이 없을 때의 누름이
            // 곁의 표지판을 열지 않게 (동작 버튼은 앞에 할 일이 없으면 곁의 대상을 고른다).
            for (int i = 0; i < stations.Length; i++)
            {
                if (stationCells[i] != signCell && Manhattan(stationCells[i], signCell) == SharedStandDistance)
                {
                    throw Invalid("설비 " + stations[i].Id + " 를 마주 보고 서는 칸이 표지판의 곁이다: " + stationCells[i]);
                }
            }

            int housewarming = Array.FindIndex(stations, station => station.Id == housewarmingStationId);
            if (housewarming < 0 || stations[housewarming].SlotCounts[0] < 1)
            {
                throw Invalid("집들이 선물의 설비가 지은 단계에 칸이 없다: " + housewarmingStationId);
            }

            // 표지판의 둘레에는 어느 단계에도 새로 막히는 칸이 없다 (표지판의 칸 자체는 설비가 이어받아도 된다).
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var near = new Vector2Int(signCell.x + dx, signCell.y + dy);
                    if (near != signCell && (hutCells.Contains(near) || Array.IndexOf(stationCells, near) >= 0))
                    {
                        throw Invalid("표지판 곁의 칸이 공방이 서면 막힌다 (사는 고양이가 갇힌다): " + near);
                    }
                }
            }

            var blocked = new List<Vector2Int>(hutCells);
            blocked.AddRange(standing);
            List<Vector2Int> portals = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Portal);
            PlaceholderRanch.SpotSpec[] spots = PlaceholderRanch.CreateSpots();
            PlaceholderWilds.SpotSpec[] wilds = PlaceholderWilds.CreateSpots();
            PlaceholderPets.PetSpec[] pets = PlaceholderPets.CreateSpecs();
            for (int i = 0; i < blocked.Count; i++)
            {
                Vector2Int cell = blocked[i];
                if (SymbolAt(region, cell) != GrassSymbol)
                {
                    throw Invalid("공방이 서는 칸이 지도의 빈 풀이 아니다: " + cell);
                }

                for (int portal = 0; portal < portals.Count; portal++)
                {
                    if (Chebyshev(cell, portals[portal]) < MinPortalDistance)
                    {
                        throw Invalid("공방이 서는 칸이 포털 " + portals[portal] + " 에 너무 가깝다: " + cell);
                    }
                }

                for (int spot = 0; spot < spots.Length; spot++)
                {
                    if (Chebyshev(cell, spots[spot].AnimalCell) < MinAnimalDistance
                        || Chebyshev(cell, spots[spot].ProductCell) < MinAnimalDistance)
                    {
                        throw Invalid("공방이 서는 칸이 동물의 자리 " + spot + " 에 너무 가깝다: " + cell);
                    }
                }

                for (int wild = 0; wild < wilds.Length; wild++)
                {
                    if (wilds[wild].RegionId == region.Id && wilds[wild].Cell == cell)
                    {
                        throw Invalid("공방이 서는 칸이 채집 자리다: " + cell);
                    }
                }

                for (int pet = 0; pet < pets.Length; pet++)
                {
                    if (pets[pet].RegionId == region.Id && pets[pet].WildCell == cell)
                    {
                        throw Invalid("공방이 서는 칸이 야생 동물의 자리다: " + pets[pet].Id + " " + cell);
                    }
                }
            }

            // 단계마다의 길: 0 단계는 표지판만, 그 뒤로는 오두막과 그 단계의 설비, 끝 단계의 앞까지는 표지판도 선다.
            Vector2Int spawn = PlaceholderRanch.FindDefaultSpawnCell(region);
            Vector2Int[] sides = { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up };
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            for (int level = 0; level <= levels; level++)
            {
                WalkGrid grid = PlaceholderRegions.CreateWalkGrid(region);
                var targets = new List<Vector2Int>();
                if (level < levels)
                {
                    grid.SetWalkable(signCell, false);
                    targets.Add(signCell);
                }

                for (int i = 0; level > 0 && i < hutCells.Count; i++)
                {
                    grid.SetWalkable(hutCells[i], false);
                }

                for (int i = 0; level > 0 && i < stations.Length; i++)
                {
                    if (stations[i].SlotCounts[level - 1] > 0)
                    {
                        grid.SetWalkable(stationCells[i], false);
                        targets.Add(stationCells[i]);
                    }
                }

                for (int i = 0; i < spots.Length; i++)
                {
                    if (!pathfinder.TryFindPath(grid, spawn, spots[i].AnimalCell, path)
                        || !pathfinder.TryFindPath(grid, spawn, spots[i].ProductCell, path))
                    {
                        throw Invalid("공방이 " + level + " 단계일 때 동물의 자리 " + i + " 로 가는 길을 막는다");
                    }
                }

                for (int i = 0; i < targets.Count; i++)
                {
                    bool hasReachableStand = false;
                    for (int side = 0; side < sides.Length && !hasReachableStand; side++)
                    {
                        Vector2Int stand = targets[i] + sides[side];
                        char symbol = SymbolAt(region, stand);
                        hasReachableStand = (symbol == GrassSymbol || symbol == PathSymbol || symbol == PlaceholderRegions.FlowerPatchSymbol)
                            && grid.IsWalkable(stand) && pathfinder.TryFindPath(grid, spawn, stand, path);
                    }

                    if (!hasReachableStand)
                    {
                        throw Invalid("공방이 " + level + " 단계일 때 " + targets[i] + " 에 마주 서는 칸까지 기본 스폰에서 길이 없다");
                    }
                }
            }
        }

        /// <summary>칸의 점 셋과 판의 그림을 쓰고 임포트한다. 같은 입력이면 같은 바이트다.</summary>
        internal static void BuildArt()
        {
            EnsureFolder(PlaceholderStickPaw.SpritesFolder);
            WriteSprite(DotEmptySpritePath, PaintDot(EmptyRadius, EmptyHoleRadius, s_dotEmpty, false), DotCanvasSize, DotCanvasSize, 0);
            WriteSprite(DotBusySpritePath, PaintDot(BusyRadius, 0f, s_dotBusy, false), DotCanvasSize, DotCanvasSize, 0);
            WriteSprite(DotReadySpritePath, PaintDot(ReadyRadius, 0f, s_dotReady, true), DotCanvasSize, DotCanvasSize, 0);
            WriteSprite(DotPlateSpritePath, PaintPlate(), PlateCanvasWidth, PlateCanvasHeight, PlateCanvasHeight / 2);
        }

        /// <summary>
        /// 설비(SO_Station_*)와 공방의 표(SO_AtelierSettings_Main)의 에셋을 표의 값으로 다시 쓴다. 아이템 에셋이 먼저 있어야 한다.
        /// </summary>
        internal static void BuildDataAssets()
        {
            StationSpec[] stations = CreateStations();
            var definitions = new List<Object>();
            Object housewarming = null;
            for (int i = 0; i < stations.Length; i++)
            {
                StationSpec spec = stations[i];
                var station = LoadOrCreateAsset<StationDefinition>(GetStationAssetPath(spec.Id));
                SetString(station, "_id", spec.Id);
                SetObject(station, "_sprite", LoadRequiredAsset<Sprite>(GetStationSpritePath(spec.Id)));
                SetObject(station, "_ingredient", LoadItem(spec.IngredientId));
                SetObject(station, "_product", LoadItem(spec.ProductId));
                SetInt(station, "_nights", spec.Nights);
                SetIntArray(station, "_slotCounts", spec.SlotCounts);
                SetBool(station, "_workerLoads", spec.WorkerLoads);
                definitions.Add(station);
                if (spec.Id == HousewarmingStationId)
                {
                    housewarming = station;
                }
            }

            var hutSprites = new List<Object>();
            for (int level = 1; level <= FindMaxLevel(); level++)
            {
                hutSprites.Add(LoadRequiredAsset<Sprite>(GetHutSpritePath(level)));
            }

            var settings = LoadOrCreateAsset<AtelierSettings>(SettingsAssetPath);
            SetString(settings, "_regionId", RegionId);
            SetObjectArray(settings, "_stations", definitions);
            SetVector2IntArray(settings, "_stationCells", new List<Vector2Int>(CreateStationCells()));
            SetFloat(settings, "_stationDrop", StationDrop);
            SetVector2Int(settings, "_hutCell", HutCell);
            SetVector2IntArray(settings, "_hutBlockedCells", CreateHutBlockedCells());
            SetObjectArray(settings, "_hutSprites", hutSprites);
            SetObject(settings, "_housewarmingStation", housewarming);
        }

        // ------------------------------------------------------------------ 검증

        private static void ValidateGoods(GoodSpec[] goods)
        {
            PlaceholderFarming.CropSpec[] crops = PlaceholderFarming.CreateCropSpecs();
            var ids = new HashSet<string>();
            for (int i = 0; i < goods.Length; i++)
            {
                GoodSpec good = goods[i];
                RequireAsciiId(good.Id, i);
                if (!ids.Add(good.Id))
                {
                    throw Invalid("가공품 id 가 겹친다: " + good.Id);
                }

                if (good.SellPrice < 1)
                {
                    throw Invalid("가공품의 파는 값이 1 보다 작다: " + good.Id + " = " + good.SellPrice);
                }

                // 아이콘을 그리는 갈래가 하나여야 한다: 작물의 색 표도, 물고기·채집물, 축사, 요리의 표도 아닌 여기의 그림이다.
                for (int cropIndex = 0; cropIndex < crops.Length; cropIndex++)
                {
                    if (crops[cropIndex].ProduceId == good.Id)
                    {
                        throw Invalid("가공품이 작물의 수확물이기도 하다: " + good.Id + " ← " + crops[cropIndex].Id);
                    }
                }

                if (PlaceholderWilds.IsWild(good.Id) || PlaceholderRanch.IsProduct(good.Id) || PlaceholderCooking.IsDish(good.Id))
                {
                    throw Invalid("가공품이 다른 표의 아이템이기도 하다: " + good.Id);
                }
            }
        }

        /// <summary>설비의 표가 가공품의 표와 아이템 표에 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다 (테스트가 틀린 표로도 부른다).</summary>
        internal static void ValidateStations(StationSpec[] stations, GoodSpec[] goods)
        {
            if (stations.Length == 0)
            {
                throw Invalid("설비의 표가 비어 있다");
            }

            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();
            int levels = FindMaxLevel();
            var ids = new HashSet<string>();
            var products = new HashSet<string>();
            for (int i = 0; i < stations.Length; i++)
            {
                StationSpec station = stations[i];
                RequireAsciiId(station.Id, i);
                if (!ids.Add(station.Id))
                {
                    throw Invalid("설비 id 가 겹친다: " + station.Id);
                }

                // 재료는 얻을 수 있는 수확물 종류의 아이템이어야 한다. 가구나 씨앗을 넣는 설비는 없다.
                PlaceholderFarming.ItemSpec ingredient = FindItem(items, station.IngredientId);
                if (ingredient == null || ingredient.Kind != ItemKind.Produce)
                {
                    throw Invalid("설비의 재료가 아이템 표의 수확물이 아니다: " + station.Id + " ← " + station.IngredientId);
                }

                GoodSpec product = FindGood(goods, station.ProductId);
                if (product == null)
                {
                    throw Invalid("설비가 만드는 것이 가공품의 표에 없다: " + station.Id + " → " + station.ProductId);
                }

                // 가공품 하나를 두 설비가 만들면 저장된 칸의 아이템으로 설비를 가릴 수 없고, 도감의 얻는 길도 둘이 된다.
                if (!products.Add(station.ProductId))
                {
                    throw Invalid("가공품 하나를 두 설비가 만든다: " + station.ProductId);
                }

                if (station.IngredientId == station.ProductId)
                {
                    throw Invalid("설비의 재료와 결과가 같다: " + station.Id);
                }

                // 가공은 손해가 아니어야 한다: 밤을 기다린 것이 재료를 바로 판 것보다 싸면 넣을 까닭이 없다.
                if (product.SellPrice <= ingredient.SellPrice)
                {
                    throw Invalid(
                        "가공품이 재료보다 비싸지 않다: " + station.ProductId + " " + product.SellPrice + " <= "
                        + station.IngredientId + " " + ingredient.SellPrice);
                }

                if (station.Nights < 1)
                {
                    throw Invalid("설비의 밤의 수가 1 보다 작다: " + station.Id + " = " + station.Nights);
                }

                ValidateSlotCounts(station, levels);
            }

            // 가공품마다 만드는 설비가 있어야 한다 (얻을 길이 없는 아이템은 도감의 칸을 채울 수 없다).
            for (int i = 0; i < goods.Length; i++)
            {
                if (!products.Contains(goods[i].Id))
                {
                    throw Invalid("가공품을 만드는 설비가 없다: " + goods[i].Id);
                }
            }
        }

        // 칸의 수는 단계마다 적고, 넓혀서 줄지 않고, 끝 단계에는 칸이 있다.
        private static void ValidateSlotCounts(StationSpec station, int levels)
        {
            if (station.SlotCounts.Length != levels)
            {
                throw Invalid("설비의 칸의 수가 모든 단계에 적혀 있지 않다: " + station.Id + " = " + station.SlotCounts.Length + " != " + levels);
            }

            for (int level = 0; level < levels; level++)
            {
                if (station.SlotCounts[level] < 0)
                {
                    throw Invalid("설비의 칸의 수가 음수다: " + station.Id);
                }

                if (level > 0 && station.SlotCounts[level] < station.SlotCounts[level - 1])
                {
                    throw Invalid("공방을 넓혔는데 설비의 칸이 준다: " + station.Id);
                }
            }

            if (station.SlotCounts[levels - 1] < 1)
            {
                throw Invalid("끝 단계에도 칸이 없는 설비다: " + station.Id);
            }
        }

        // 가공품의 아이콘 셋이 서로, 그리고 재료인 축사의 산출물의 아이콘과 달라야 한다.
        private static void ValidateArt(GoodSpec[] goods)
        {
            var names = new List<string>();
            var paintings = new List<Color32[]>();
            for (int i = 0; i < goods.Length; i++)
            {
                names.Add("Icon_" + goods[i].Id);
                paintings.Add(PaintIcon(goods[i].Id));
            }

            PlaceholderRanch.ProductSpec[] products = PlaceholderRanch.CreateProducts();
            for (int i = 0; i < products.Length; i++)
            {
                names.Add("Icon_" + products[i].Id);
                paintings.Add(PlaceholderRanch.PaintIcon(products[i].Id));
            }

            for (int i = 0; i < paintings.Count; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("임시 그림 둘이 같다: " + names[i] + ", " + names[other]);
                    }
                }
            }
        }

        // id 는 저장 파일과 에셋 이름에 들어간다. 영어 글자와 숫자만 쓴다.
        private static void RequireAsciiId(string id, int index)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw Invalid(index + "번째 줄에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid("id 에 영어 글자와 숫자가 아닌 글자가 있다: " + id);
                }
            }
        }

        private static GoodSpec FindGood(GoodSpec[] goods, string itemId)
        {
            for (int i = 0; i < goods.Length; i++)
            {
                if (goods[i].Id == itemId)
                {
                    return goods[i];
                }
            }

            return null;
        }

        private static PlaceholderFarming.ItemSpec FindItem(PlaceholderFarming.ItemSpec[] items, string itemId)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Id == itemId)
                {
                    return items[i];
                }
            }

            return null;
        }

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        // 지도의 그 칸의 글자. 지도 밖이면 '\0'.
        private static char SymbolAt(PlaceholderRegions.RegionSpec region, Vector2Int cell)
        {
            int row = region.Rows.Length - 1 - cell.y;
            if (row < 0 || row >= region.Rows.Length || cell.x < 0 || cell.x >= region.Rows[row].Length)
            {
                return '\0';
            }

            return region.Rows[row][cell.x];
        }

        private static int Chebyshev(Vector2Int a, Vector2Int b)
        {
            return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        private static int Manhattan(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        // 그 칸에서 칸들까지의 가장 가까운 거리 (체비쇼프). 칸들이 비면 int.MaxValue.
        private static int MinDistance(Vector2Int cell, List<Vector2Int> cells)
        {
            int min = int.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                min = Mathf.Min(min, Chebyshev(cell, cells[i]));
            }

            return min;
        }

        // 점 하나: 반지름 radius 의 동그라미에서 반지름 hole 의 속을 뺀다 (0 이면 꽉 찬 점). hasGlint 면 왼쪽 위에 작은 빛이 든다.
        private static Color32[] PaintDot(float radius, float hole, Color32 fill, bool hasGlint)
        {
            var pixels = new Color32[DotCanvasSize * DotCanvasSize];
            int samples = DotSupersample * DotSupersample;
            float center = DotCanvasSize * 0.5f;
            var glint = new Vector2(center - ReadyGlintOffset, center + ReadyGlintOffset);
            for (int y = 0; y < DotCanvasSize; y++)
            {
                for (int x = 0; x < DotCanvasSize; x++)
                {
                    int fillHits = 0;
                    int glintHits = 0;
                    for (int sy = 0; sy < DotSupersample; sy++)
                    {
                        for (int sx = 0; sx < DotSupersample; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / DotSupersample, y + (sy + 0.5f) / DotSupersample);
                            float distance = Vector2.Distance(p, new Vector2(center, center));
                            if (distance > radius || distance < hole)
                            {
                                continue;
                            }

                            if (hasGlint && Vector2.Distance(p, glint) <= ReadyGlintRadius)
                            {
                                glintHits++;
                            }
                            else
                            {
                                fillHits++;
                            }
                        }
                    }

                    int hits = fillHits + glintHits;
                    if (hits == 0)
                    {
                        continue;
                    }

                    pixels[y * DotCanvasSize + x] = new Color32(
                        (byte)((fill.r * fillHits + s_dotGlint.r * glintHits) / hits),
                        (byte)((fill.g * fillHits + s_dotGlint.g * glintHits) / hits),
                        (byte)((fill.b * fillHits + s_dotGlint.b * glintHits) / hits),
                        (byte)(hits * byte.MaxValue / samples));
                }
            }

            return pixels;
        }

        // 점들의 뒤의 판: 양 끝이 반원인 짙은 알약. 풀밭 위에서도 점이 읽힌다.
        private static Color32[] PaintPlate()
        {
            var pixels = new Color32[PlateCanvasWidth * PlateCanvasHeight];
            int samples = DotSupersample * DotSupersample;
            float radius = PlateCanvasHeight * 0.5f;
            for (int y = 0; y < PlateCanvasHeight; y++)
            {
                for (int x = 0; x < PlateCanvasWidth; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < DotSupersample; sy++)
                    {
                        for (int sx = 0; sx < DotSupersample; sx++)
                        {
                            float px = x + (sx + 0.5f) / DotSupersample;
                            float py = y + (sy + 0.5f) / DotSupersample;
                            float nearestX = Mathf.Clamp(px, radius, PlateCanvasWidth - radius);
                            if (Vector2.Distance(new Vector2(px, py), new Vector2(nearestX, radius)) <= radius)
                            {
                                hits++;
                            }
                        }
                    }

                    if (hits > 0)
                    {
                        pixels[y * PlateCanvasWidth + x] = new Color32(s_plate.r, s_plate.g, s_plate.b, (byte)(s_plate.a * hits / samples));
                    }
                }
            }

            return pixels;
        }

        // 그림을 쓰고 스프라이트로 임포트한다 (피벗 가운데, 압축 없음). sideBorder 가 0 보다 크면 양옆에 그만큼의 테두리를 두어 가로로 늘려 쓴다.
        private static void WriteSprite(string path, Color32[] pixels, int width, int height, int sideBorder)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PaintedArtRules.PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = new Vector4(sideBorder, 0f, sideBorder, 0f);
            if (sideBorder > 0)
            {
                // 늘려 쓰는 그림은 네모 그물이어야 한다 (꼭 맞춘 그물은 테두리를 자를 수 없다).
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
            }

            importer.SaveAndReimport();
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderAtelier] " + problem);
        }

        // ------------------------------------------------------------------ 그림

        // 노란 치즈 조각. 구멍 둘.
        private static Color32[] PaintCheeseIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "..........ooo...",
                "........ooyyo...",
                "......ooyyyyo...",
                "....ooyyyyyyo...",
                "..ooyyyyyyyyo...",
                "..oooooooooooo..",
                "..oyyyyyyyhhyo..",
                "..oyhhyyyyhhyo..",
                "..oyhhyyyyyyyo..",
                "..oyyyyyyyyyyo..",
                "..oooooooooooo..",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + CheeseId, rows, "oyh",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(250, 208, 96, 255),
                    new Color32(226, 168, 60, 255),
                });
        }

        // 유리병 속의 달걀 둘과 연두색 절임 물, 갈색 뚜껑.
        private static Color32[] PaintPickledEggIcon()
        {
            string[] rows =
            {
                "................",
                ".....oooooo.....",
                ".....occcco.....",
                ".....oooooo.....",
                "....ojjjjjjo....",
                "...ojjjjjjjjo...",
                "...ojjeejjjjo...",
                "...ojeeeejjjo...",
                "...ojeeeejjjo...",
                "...ojjeejeejo...",
                "...ojjjjeeeeo...",
                "...ojjjjeeeeo...",
                "...ojjjjjeejo...",
                "....ojjjjjjo....",
                ".....oooooo.....",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + PickledEggId, rows, "ocje",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(170, 120, 80, 255),
                    new Color32(196, 226, 170, 255), new Color32(252, 244, 222, 255),
                });
        }

        // 둥근 숙성 치즈 한 덩이. 주황 껍질과 잘라 낸 조각의 노란 속.
        private static Color32[] PaintAgedCheeseIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "....oooooooo....",
                "..oorrrrrrrroo..",
                ".orrrrrrrrrrrro.",
                ".orrrrrrrrrrrro.",
                ".oorrrrrrrrrroo.",
                ".orooooooooyyyo.",
                ".orrrrrrrroyyyo.",
                ".orrrrrrrroyyyo.",
                ".orrrrrrrroyyyo.",
                "..oorrrrrroyoo..",
                "....oooooooo....",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_" + AgedCheeseId, rows, "ory",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(222, 140, 64, 255),
                    new Color32(252, 224, 130, 255),
                });
        }

        /// <summary>가공품의 표의 한 줄.</summary>
        internal sealed class GoodSpec
        {
            public GoodSpec(string id, int sellPrice)
            {
                Id = id;
                SellPrice = sellPrice;
            }

            public string Id { get; }
            public int SellPrice { get; }
        }

        /// <summary>설비의 표의 한 줄. SlotCounts 의 i 번째가 공방의 i + 1 단계의 칸의 수다.</summary>
        internal sealed class StationSpec
        {
            public StationSpec(string id, string ingredientId, string productId, int nights, int[] slotCounts, bool workerLoads)
            {
                Id = id;
                IngredientId = ingredientId;
                ProductId = productId;
                Nights = nights;
                SlotCounts = slotCounts;
                WorkerLoads = workerLoads;
            }

            public string Id { get; }
            public string IngredientId { get; }
            public string ProductId { get; }
            public int Nights { get; }
            public int[] SlotCounts { get; }
            public bool WorkerLoads { get; }
        }
    }
}
