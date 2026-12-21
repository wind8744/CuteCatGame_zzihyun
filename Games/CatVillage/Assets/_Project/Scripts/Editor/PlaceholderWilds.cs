using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 낚시와 채집의 표(물고기, 채집물, 채집 자리, 수치)와 그 검증, 임시 그림(아이콘 열하나, 찌, 느낌표), 데이터 에셋.
    /// 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다). 아이템 에셋과 아이콘 파일은 PlaceholderFarming 이 만든다.
    /// 물 칸은 지도가 원본이고 (PlaceholderRegions.FindWaterCells), 채집 자리는 지도에 없는 칸 목록이라 여기가 원본이다.
    /// </summary>
    internal static class PlaceholderWilds
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_WildSettings_Main.asset";
        internal const string SpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Wilds";
        internal const string BobberSpritePath = SpritesFolder + "/SPR_Fishing_Bobber.png";
        internal const string AlertSpritePath = SpritesFolder + "/SPR_Fishing_Alert.png";

        /// <summary>Foraging 아래의 스프라이트 수. 한 지역의 채집 자리 수의 상한이다.</summary>
        internal const int SpotPoolSize = 4;

        /// <summary>찌와 채집물의 정렬 순서. 작물 층(3) 위, 주민(9)과 고양이(10) 아래다.</summary>
        internal const int WildSortingOrder = 4;

        /// <summary>느낌표의 정렬 순서. 고양이(10) 위다.</summary>
        internal const int AlertSortingOrder = 11;

        // 작은 물건의 배율 (M10b S4f). 그림은 16 px 한 칸이라 0.6 칸의 고양이 옆에서 컸다.
        // 보이는 크기: 채집물 약 0.4 칸, 찌의 공 약 0.23 칸(물결 0.6 칸), 느낌표 키 약 0.5 칸.

        /// <summary>땅에 놓인 채집물의 배율. 고양이(0.6 칸)보다 작고 주울 것으로 눈에 띄는 크기다.</summary>
        internal const float ForageScale = 0.5f;

        // 채집물은 모두 땅에 난 모습을 그 크기로 따로 그렸다 (make_icons.py 의 GROUND. 클로버·버섯은 M11c S22b, 나머지 넷은 M11c 병합 뒤).
        // 화풍 아이콘은 칸을 꽉 채워 ForageScale 로 줄여도 0.56 칸이라 닭보다 컸다. ForageScale 은 따로 그린 것이 없는 채집물이 생길 때의 물러섬이다.
        private const string CloverId = "Clover";
        private const string MushroomId = "Mushroom";

        /// <summary>찌의 배율.</summary>
        internal const float BobberScale = 0.6f;

        /// <summary>느낌표의 월드 배율. 찌의 자식이라 빌더가 찌의 배율로 나눠 놓는다.</summary>
        internal const float AlertScale = 0.6f;

        /// <summary>느낌표의 가운데가 찌의 가운데(물 칸의 가운데) 위로 떠 있는 월드 높이 (칸). 찌의 공(윗변 0.15) 위에 조금 떨어져 뜬다.</summary>
        internal const float AlertOffsetY = 0.5f;

        // 낚시와 채집의 수치 (SO_WildSettings_Main). 빌더를 쓰는 동안은 에셋이 아니라 이 상수가 원본이다.
        internal const int Seed = 612;
        private const int ForageAppearPercent = 60;
        private const float MinWaitSeconds = 4f;
        private const float MaxWaitSeconds = 10f;
        private const float BiteSeconds = 1.2f;
        private const int RainWaitPercent = 75;

        // 물 칸에 닿는 거리 (칸). PlayerController 의 값과 같아야 한다.
        private const int CastRange = 2;

        // 주사위의 자리가 낚시의 것과 겹치지 않으려면 채집 자리가 이 수보다 적어야 한다 (WildSettings 의 자리 쓰임).
        private const int MaxForageSpots = 500;

        // 핫바의 판에 가리지 않는 가장 낮은 줄. 이보다 아래의 칸은 손가락으로 누를 수 없다.
        private const int MinForageCellY = 2;

        // 한 계절에 나는 물고기와 채집물의 가짓수의 하한 (각각).
        private const int MinKindsPerSeason = 2;

        // 채집물의 무게. 그 계절의 채집물은 전부 같은 확률로 난다.
        private const int ForageWeight = 1;

        // 지도에 직접 적힌 풀. 채집 자리는 이 글자의 칸에만 둔다.
        private const char GrassSymbol = 'g';

        // 어느 지역에서나 나는 것의 지역 칸.
        private const string AnyRegion = "";

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string WildAssetPrefix = "/SO_Wild_";
        private const string AssetExtension = ".asset";

        /// <summary>
        /// 물고기 다섯, 채집물 여섯의 표: id, 나는 계절, 지역(빈 글자면 어디서나), 무게, 파는 값, 그림의 색 둘.
        /// 이 순서가 카탈로그에 붙는 순서이고, 물고기끼리·채집물끼리의 순서가 주사위로 고르는 순서다.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다. 물고기의 색은 몸과 지느러미, 채집물의 색은 몸과 곁들임이다.
        /// </summary>
        internal static WildSpec[] CreateSpecs()
        {
            return new[]
            {
                WildSpec.Fish(
                    "Minnow", Seasons(Season.Spring, Season.Summer, Season.Autumn), AnyRegion, 60, 3,
                    new Color32(170, 190, 200, 255), new Color32(120, 140, 150, 255)),
                WildSpec.Fish(
                    "Carp", Seasons(Season.Spring, Season.Autumn), PlaceholderRegions.FarmId, 40, 7,
                    new Color32(230, 150, 70, 255), new Color32(200, 100, 50, 255)),
                WildSpec.Fish(
                    "Catfish", Seasons(Season.Summer), PlaceholderRegions.VillageId, 40, 9,
                    new Color32(110, 100, 90, 255), new Color32(70, 60, 55, 255)),
                WildSpec.Fish(
                    "Trout", Seasons(Season.Autumn, Season.Winter), PlaceholderRegions.VillageId, 40, 8,
                    new Color32(150, 180, 130, 255), new Color32(220, 120, 130, 255)),
                WildSpec.Fish(
                    "Smelt", Seasons(Season.Winter), AnyRegion, 60, 4,
                    new Color32(200, 220, 240, 255), new Color32(150, 180, 220, 255)),
                WildSpec.Forage(
                    "Dandelion", Seasons(Season.Spring), 8,
                    new Color32(250, 215, 70, 255), new Color32(90, 160, 80, 255)),
                WildSpec.Forage(
                    CloverId, Seasons(Season.Spring, Season.Summer), 10,
                    new Color32(80, 170, 90, 255), new Color32(50, 120, 60, 255)),
                WildSpec.Forage(
                    "Berry", Seasons(Season.Summer), 15,
                    new Color32(200, 50, 90, 255), new Color32(70, 140, 70, 255)),
                WildSpec.Forage(
                    "Acorn", Seasons(Season.Autumn), 12,
                    new Color32(170, 120, 70, 255), new Color32(110, 80, 50, 255)),
                WildSpec.Forage(
                    MushroomId, Seasons(Season.Autumn, Season.Winter), 18,
                    new Color32(200, 80, 70, 255), new Color32(240, 230, 210, 255)),
                WildSpec.Forage(
                    "Pinecone", Seasons(Season.Winter), 10,
                    new Color32(130, 95, 65, 255), new Color32(90, 65, 45, 255)),
            };
        }

        /// <summary>
        /// 채집 자리 여덟 곳. 이 순서가 자리의 번호이고 주사위의 입력이다 (순서를 바꾸면 모든 날의 채집물이 바뀐다).
        /// 전부 지도의 풀이고 핫바의 판에 가리지 않는 줄(y 2 이상)이다. 둘째 칸은 지도를 넓히기 전(M10b S4g)의 같은 자리로,
        /// 옛 저장의 채집 기록을 옮기는 데 쓴다.
        /// </summary>
        internal static SpotSpec[] CreateSpots()
        {
            return new[]
            {
                new SpotSpec(PlaceholderRegions.VillageId, new Vector2Int(2, 19), new Vector2Int(1, 11)),
                new SpotSpec(PlaceholderRegions.VillageId, new Vector2Int(21, 19), new Vector2Int(10, 12)),
                new SpotSpec(PlaceholderRegions.VillageId, new Vector2Int(11, 4), new Vector2Int(16, 6)),
                new SpotSpec(PlaceholderRegions.VillageId, new Vector2Int(31, 6), new Vector2Int(22, 2)),
                new SpotSpec(PlaceholderRegions.FarmId, new Vector2Int(2, 12), new Vector2Int(1, 10)),
                new SpotSpec(PlaceholderRegions.FarmId, new Vector2Int(14, 13), new Vector2Int(11, 10)),
                new SpotSpec(PlaceholderRegions.FarmId, new Vector2Int(12, 5), new Vector2Int(10, 4)),
                new SpotSpec(PlaceholderRegions.FarmId, new Vector2Int(26, 10), new Vector2Int(18, 6)),
            };
        }

        /// <summary>그 아이템이 물고기나 채집물이면 true.</summary>
        internal static bool IsWild(string itemId)
        {
            return FindSpec(CreateSpecs(), itemId) != null;
        }

        internal static string GetWildAssetPath(string itemId)
        {
            return PlaceholderWorldBuilder.DataFolder + WildAssetPrefix + itemId + AssetExtension;
        }

        /// <summary>표가 서로, 그리고 지도와 주민의 일과와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            WildSpec[] specs = CreateSpecs();
            SpotSpec[] spots = CreateSpots();

            ValidateSpecs(specs);
            ValidateRegionIds(specs, regions);
            ValidateSeasonVariety(specs);
            ValidatePonds(specs, regions);
            ValidateSpots(spots, regions);
            ValidateSpotsAwayFromResidents(spots);
            ValidateSpotsReachable(spots, regions);
            ValidateWaterReachable(regions);
            ValidateArt(specs);
        }

        /// <summary>그 물고기나 채집물의 아이콘. 물고기는 전부 같은 윤곽에 자기 색을, 채집물은 저마다의 작은 그림을 쓴다.</summary>
        internal static Color32[] PaintIcon(string itemId)
        {
            WildSpec spec = FindSpec(CreateSpecs(), itemId);
            if (spec == null)
            {
                throw Invalid("물고기도 채집물도 아닌 아이템의 그림을 그릴 수 없다: " + itemId);
            }

            return spec.IsFish ? PaintFish(spec) : PaintForage(spec);
        }

        /// <summary>물에 뜬 찌: 위 절반이 빨갛고 아래 절반이 흰 공과 그 아래의 물결 한 줄.</summary>
        internal static Color32[] PaintBobber()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                "................",
                "......rrrr......",
                ".....rrrrrr.....",
                ".....rrrrrr.....",
                ".....wwwwww.....",
                ".....wwwwww.....",
                "......wwww......",
                "................",
                "..vv..vv..vv..vv",
                "vv..vv..vv..vv..",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "FishingBobber", rows, "rwv",
                new[]
                {
                    new Color32(220, 70, 60, 255), new Color32(250, 250, 250, 255), new Color32(200, 230, 250, 255),
                });
        }

        /// <summary>입질을 알리는 느낌표. 핫바의 선택 테두리와 같은 노란색에 어두운 윤곽이다.</summary>
        internal static Color32[] PaintAlert()
        {
            string[] rows =
            {
                "................",
                "......oooo......",
                "......oyyo......",
                "......oyyo......",
                "......oyyo......",
                "......oyyo......",
                "......oyyo......",
                "......oyyo......",
                "......oyyo......",
                "......oooo......",
                "................",
                "......oooo......",
                "......oyyo......",
                "......oyyo......",
                "......oooo......",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "FishingAlert", rows, "oy",
                new[] { PlaceholderFarming.CreateOutlineColor(), new Color32(255, 214, 102, 255) });
        }

        /// <summary>찌와 느낌표의 스프라이트를 만든다. 아이콘 열하나는 PlaceholderFarming.BuildArt 가 아이템의 아이콘으로 만든다.</summary>
        internal static void BuildArt()
        {
            PlaceholderArt.CreateSprite(BobberSpritePath, PaintBobber());
            PlaceholderArt.CreateSprite(AlertSpritePath, PaintAlert());
        }

        /// <summary>SO_Wild_&lt;Id&gt; 열하나와 SO_WildSettings_Main 을 만들고 표의 값으로 모든 필드를 다시 쓴다. 아이템 에셋이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
        {
            WildSpec[] specs = CreateSpecs();
            var fish = new List<Object>();
            var forageItems = new List<Object>();
            for (int i = 0; i < specs.Length; i++)
            {
                WildSpec spec = specs[i];
                var item = LoadRequiredAsset<ItemDefinition>(
                    PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + spec.Id + AssetExtension);
                var wild = LoadOrCreateAsset<WildItemDefinition>(GetWildAssetPath(spec.Id));
                SetObject(wild, "_item", item);
                SetGroundSprite(wild, spec);
                SetBoolArray(wild, "_inSeason", spec.InSeason);
                SetString(wild, "_regionId", spec.RegionId);
                SetInt(wild, "_weight", spec.Weight);
                if (spec.IsFish)
                {
                    fish.Add(wild);
                }
                else
                {
                    forageItems.Add(wild);
                }
            }

            SpotSpec[] spots = CreateSpots();
            var spotRegionIds = new string[spots.Length];
            var spotCells = new List<Vector2Int>();
            var previousCells = new List<Vector2Int>();
            for (int i = 0; i < spots.Length; i++)
            {
                spotRegionIds[i] = spots[i].RegionId;
                spotCells.Add(spots[i].Cell);
                previousCells.Add(spots[i].PreviousCell);
            }

            var settings = LoadOrCreateAsset<WildSettings>(SettingsAssetPath);
            SetInt(settings, "_seed", Seed);
            SetInt(settings, "_forageAppearPercent", ForageAppearPercent);
            SetObjectArray(settings, "_forageItems", forageItems);
            SetStringArray(settings, "_forageRegionIds", spotRegionIds);
            SetVector2IntArray(settings, "_forageCells", spotCells);
            SetVector2IntArray(settings, "_foragePreviousCells", previousCells);
            SetObjectArray(settings, "_fish", fish);
            SetFloat(settings, "_minWaitSeconds", MinWaitSeconds);
            SetFloat(settings, "_maxWaitSeconds", MaxWaitSeconds);
            SetFloat(settings, "_biteSeconds", BiteSeconds);
            SetInt(settings, "_rainWaitPercent", RainWaitPercent);
        }

        // 그 채집물이 땅에 난 모습 (Painted/Village/SPR_Produce_<id>). 물고기는 땅에 놓이지 않아 비운다.
        private static void SetGroundSprite(WildItemDefinition wild, WildSpec spec)
        {
            if (!spec.IsFish)
            {
                SetObject(wild, "_groundSprite", LoadRequiredAsset<Sprite>(PlaceholderRanch.GetProductSpritePath(spec.Id)));
            }
            else
            {
                ClearObject(wild, "_groundSprite");
            }
        }

        // ------------------------------------------------------------------ 검증

        // 규칙 1: id, 계절, 무게, 파는 값.
        private static void ValidateSpecs(WildSpec[] specs)
        {
            var ids = new HashSet<string>();
            for (int i = 0; i < specs.Length; i++)
            {
                WildSpec spec = specs[i];
                RequireAsciiId(spec.Id, i);
                if (!ids.Add(spec.Id))
                {
                    throw Invalid("id 가 겹친다: " + spec.Id);
                }

                // 계절의 번호가 자리다. 네 자리가 다 있어야 하고, 어느 계절에도 나지 않는 것은 얻을 길이 없다.
                if (spec.InSeason == null || spec.InSeason.Length != GameCalendar.SeasonCount)
                {
                    throw Invalid("계절이 네 자리가 아니다: " + spec.Id);
                }

                if (Array.IndexOf(spec.InSeason, true) < 0)
                {
                    throw Invalid("어느 계절에도 나지 않는다: " + spec.Id);
                }

                if (spec.Weight < 1)
                {
                    throw Invalid("무게가 1 보다 작다: " + spec.Id + " = " + spec.Weight);
                }

                if (spec.SellPrice < 1)
                {
                    throw Invalid("파는 값이 1 보다 작다: " + spec.Id + " = " + spec.SellPrice);
                }
            }
        }

        // 규칙 2: 물고기는 어디서나 나거나 물 칸이 있는 지역에서 난다. 채집물은 어디서나 난다 (자리가 지역을 정한다).
        private static void ValidateRegionIds(WildSpec[] specs, PlaceholderRegions.RegionSpec[] regions)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                WildSpec spec = specs[i];
                bool isAnywhere = string.IsNullOrEmpty(spec.RegionId);
                if (!spec.IsFish && !isAnywhere)
                {
                    throw Invalid("채집물에 지역이 있다: " + spec.Id + " → " + spec.RegionId);
                }

                if (spec.IsFish && !isAnywhere)
                {
                    PlaceholderRegions.RegionSpec region = FindRegion(regions, spec.RegionId);
                    if (region == null || PlaceholderRegions.FindWaterCells(region).Count == 0)
                    {
                        throw Invalid("물고기의 지역에 물 칸이 없다: " + spec.Id + " → " + spec.RegionId);
                    }
                }
            }
        }

        // 규칙 3: 한 계절에 물고기도 채집물도 적어도 두 가지씩이다.
        private static void ValidateSeasonVariety(WildSpec[] specs)
        {
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                int fishCount = 0;
                int forageCount = 0;
                for (int i = 0; i < specs.Length; i++)
                {
                    if (!specs[i].InSeason[season])
                    {
                        continue;
                    }

                    if (specs[i].IsFish)
                    {
                        fishCount++;
                    }
                    else
                    {
                        forageCount++;
                    }
                }

                if (fishCount < MinKindsPerSeason)
                {
                    throw Invalid("물고기가 둘보다 적은 계절이 있다: " + (Season)season + " = " + fishCount);
                }

                if (forageCount < MinKindsPerSeason)
                {
                    throw Invalid("채집물이 둘보다 적은 계절이 있다: " + (Season)season + " = " + forageCount);
                }
            }
        }

        // 규칙 4: 아무것도 안 잡히는 낚시는 없다. 물 칸이 있는 지역마다, 계절마다 잡히는 물고기가 하나 이상이다.
        private static void ValidatePonds(WildSpec[] specs, PlaceholderRegions.RegionSpec[] regions)
        {
            for (int r = 0; r < regions.Length; r++)
            {
                if (PlaceholderRegions.FindWaterCells(regions[r]).Count == 0)
                {
                    continue;
                }

                for (int season = 0; season < GameCalendar.SeasonCount; season++)
                {
                    bool hasFish = false;
                    for (int i = 0; i < specs.Length; i++)
                    {
                        WildSpec spec = specs[i];
                        bool isHere = string.IsNullOrEmpty(spec.RegionId) || spec.RegionId == regions[r].Id;
                        if (spec.IsFish && spec.InSeason[season] && isHere)
                        {
                            hasFish = true;
                            break;
                        }
                    }

                    if (!hasFish)
                    {
                        throw Invalid("잡히는 물고기가 없는 연못과 계절이 있다: " + regions[r].Id + ", " + (Season)season);
                    }
                }
            }
        }

        // 규칙 5: 자리는 바깥 지역의 지도에 직접 적힌 풀이고, 핫바의 판에 가리지 않는 줄이고, 겹치지 않고, 스프라이트의 수를 넘지 않는다.
        private static void ValidateSpots(SpotSpec[] spots, PlaceholderRegions.RegionSpec[] regions)
        {
            for (int i = 0; i < spots.Length; i++)
            {
                SpotSpec spot = spots[i];
                PlaceholderRegions.RegionSpec region = FindRegion(regions, spot.RegionId);
                if (region == null)
                {
                    throw Invalid("채집 자리의 지역이 없다: 자리 " + i + " → " + spot.RegionId);
                }

                if (region.IsIndoor)
                {
                    throw Invalid("채집 자리의 지역이 실내다: 자리 " + i + " → " + spot.RegionId);
                }

                // 마커(스폰, 포털, 상자)와 흙, 길은 풀 글자가 아니다.
                if (!IsGrass(region, spot.Cell))
                {
                    throw Invalid("채집 자리가 지도의 풀이 아니다: 자리 " + i + " = " + spot.RegionId + " " + spot.Cell);
                }

                if (spot.Cell.y < MinForageCellY)
                {
                    throw Invalid("채집 자리가 핫바에 가리는 줄에 있다: 자리 " + i + " = " + spot.RegionId + " " + spot.Cell);
                }

                // 옛 칸이 지금의 어느 자리이거나 두 자리가 같은 옛 칸을 가리키면 옛 저장을 옮기는 것이 모호하다.
                for (int other = 0; other < spots.Length; other++)
                {
                    if (spots[other].RegionId == spot.RegionId
                        && (spots[other].Cell == spot.PreviousCell || (other != i && spots[other].PreviousCell == spot.PreviousCell)))
                    {
                        throw Invalid("채집 자리의 옛 칸이 모호하다: 자리 " + i + " = " + spot.RegionId + " " + spot.PreviousCell);
                    }
                }

                int inRegion = 0;
                for (int other = 0; other <= i; other++)
                {
                    if (spots[other].RegionId != spot.RegionId)
                    {
                        continue;
                    }

                    inRegion++;
                    if (other < i && spots[other].Cell == spot.Cell)
                    {
                        throw Invalid("같은 채집 자리가 둘이다: 자리 " + other + " 과 " + i + " = " + spot.RegionId + " " + spot.Cell);
                    }
                }

                if (inRegion > SpotPoolSize)
                {
                    throw Invalid(
                        "한 지역의 채집 자리가 스프라이트의 수보다 많다: " + spot.RegionId + " > " + SpotPoolSize);
                }
            }

            if (spots.Length >= MaxForageSpots)
            {
                throw Invalid("채집 자리가 너무 많다 (주사위의 자리가 낚시와 겹친다): " + spots.Length + " >= " + MaxForageSpots);
            }
        }

        // 규칙 6: 주민이 서는 칸에는 자리를 두지 않는다. 그 칸의 동작은 대화여야 한다.
        private static void ValidateSpotsAwayFromResidents(SpotSpec[] spots)
        {
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            for (int i = 0; i < spots.Length; i++)
            {
                for (int r = 0; r < residents.Length; r++)
                {
                    if (residents[r].RegionId == spots[i].RegionId && residents[r].SlotCells.Contains(spots[i].Cell))
                    {
                        throw Invalid(
                            "채집 자리가 주민이 서는 칸이다: 자리 " + i + " = " + spots[i].RegionId + " " + spots[i].Cell
                            + " (" + residents[r].Id + ")");
                    }
                }
            }
        }

        // 규칙 7: 고양이가 자리까지 걸어갈 수 있어야 한다.
        private static void ValidateSpotsReachable(SpotSpec[] spots, PlaceholderRegions.RegionSpec[] regions)
        {
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            for (int i = 0; i < spots.Length; i++)
            {
                PlaceholderRegions.RegionSpec region = FindRegion(regions, spots[i].RegionId);
                WalkGrid grid = PlaceholderRegions.CreateWalkGrid(region);
                if (!IsReachable(pathfinder, grid, FindDefaultSpawnCell(region), spots[i].Cell, path))
                {
                    throw Invalid(
                        "채집 자리까지 기본 스폰에서 길이 없다: 자리 " + i + " = " + spots[i].RegionId + " " + spots[i].Cell);
                }
            }
        }

        // 규칙 8: 모든 물 칸에서 상하좌우 직선으로 CastRange 칸 안에, 기본 스폰에서 걸어서 닿는 칸이 있다.
        // 직선으로 그 안이면 가장 가까운 걸을 수 있는 칸을 어떻게 고르든 고른 칸이 대각선을 포함해 그 안이다.
        private static void ValidateWaterReachable(PlaceholderRegions.RegionSpec[] regions)
        {
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int r = 0; r < regions.Length; r++)
            {
                List<Vector2Int> water = PlaceholderRegions.FindWaterCells(regions[r]);
                if (water.Count == 0)
                {
                    continue;
                }

                WalkGrid grid = PlaceholderRegions.CreateWalkGrid(regions[r]);
                Vector2Int spawn = FindDefaultSpawnCell(regions[r]);
                for (int i = 0; i < water.Count; i++)
                {
                    bool hasShore = false;
                    for (int d = 0; d < directions.Length && !hasShore; d++)
                    {
                        for (int distance = 1; distance <= CastRange && !hasShore; distance++)
                        {
                            Vector2Int shore = water[i] + directions[d] * distance;
                            hasShore = grid.IsWalkable(shore) && IsReachable(pathfinder, grid, spawn, shore, path);
                        }
                    }

                    if (!hasShore)
                    {
                        throw Invalid(
                            "물 칸에서 직선으로 " + CastRange + "칸 안에 걸어서 닿는 칸이 없다: " + regions[r].Id + " " + water[i]);
                    }
                }
            }
        }

        // 규칙 9: 열한 아이콘, 찌, 느낌표가 16 × 16 이고 서로 다르다. 다른 임시 그림과도 다른지는 PlaceholderFarming.ValidateArt 가 함께 본다.
        private static void ValidateArt(WildSpec[] specs)
        {
            var names = new List<string>();
            var paintings = new List<Color32[]>();
            for (int i = 0; i < specs.Length; i++)
            {
                names.Add("Icon_" + specs[i].Id);
                paintings.Add(PaintIcon(specs[i].Id));
            }

            names.Add("FishingBobber");
            paintings.Add(PaintBobber());
            names.Add("FishingAlert");
            paintings.Add(PaintAlert());

            for (int i = 0; i < paintings.Count; i++)
            {
                if (paintings[i].Length != PlaceholderArt.TileSize * PlaceholderArt.TileSize)
                {
                    throw Invalid("그림이 16 × 16 이 아니다: " + names[i]);
                }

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

        private static bool IsGrass(PlaceholderRegions.RegionSpec region, Vector2Int cell)
        {
            int row = region.Rows.Length - 1 - cell.y;
            if (row < 0 || row >= region.Rows.Length || cell.x < 0 || cell.x >= region.Rows[row].Length)
            {
                return false;
            }

            return region.Rows[row][cell.x] == GrassSymbol;
        }

        private static bool IsReachable(
            GridPathfinder pathfinder, WalkGrid grid, Vector2Int from, Vector2Int to, List<Vector2Int> path)
        {
            return from == to || pathfinder.TryFindPath(grid, from, to, path);
        }

        private static Vector2Int FindDefaultSpawnCell(PlaceholderRegions.RegionSpec region)
        {
            for (int i = 0; i < region.Markers.Length; i++)
            {
                PlaceholderRegions.MarkerSpec marker = region.Markers[i];
                if (marker.Kind != PlaceholderRegions.MarkerKind.Spawn || marker.SpawnId != region.DefaultSpawnId)
                {
                    continue;
                }

                for (int row = 0; row < region.Rows.Length; row++)
                {
                    int x = region.Rows[row].IndexOf(marker.Symbol);
                    if (x >= 0)
                    {
                        return new Vector2Int(x, region.Rows.Length - 1 - row);
                    }
                }
            }

            throw Invalid(region.Id + " 지역의 기본 스폰을 지도에서 찾지 못했다: " + region.DefaultSpawnId);
        }

        private static PlaceholderRegions.RegionSpec FindRegion(PlaceholderRegions.RegionSpec[] regions, string regionId)
        {
            for (int i = 0; i < regions.Length; i++)
            {
                if (regions[i].Id == regionId)
                {
                    return regions[i];
                }
            }

            return null;
        }

        private static WildSpec FindSpec(WildSpec[] specs, string itemId)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id == itemId)
                {
                    return specs[i];
                }
            }

            return null;
        }

        // 표의 "나는 계절" 칸. 계절의 번호가 배열의 자리다.
        private static bool[] Seasons(params Season[] seasons)
        {
            var inSeason = new bool[GameCalendar.SeasonCount];
            for (int i = 0; i < seasons.Length; i++)
            {
                inSeason[(int)seasons[i]] = true;
            }

            return inSeason;
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[PlaceholderWilds] " + problem);
        }

        // ------------------------------------------------------------------ 그림

        // 모든 물고기가 같은 윤곽이다: 몸통 타원, 오른쪽의 꼬리 세모, 눈 한 픽셀. 몸 색과 지느러미 색으로 구분한다.
        private static Color32[] PaintFish(WildSpec spec)
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                ".....oooooo.....",
                "...oobbffbboo..o",
                "..obbbbffbbbbooo",
                ".obebbbbbbbbbbfo",
                ".obbbbbbbbbbbffo",
                ".obbbbbbbbbbbffo",
                ".obbbbbbbbbbbbfo",
                "..obbbbffbbbbooo",
                "...oobbffbboo..o",
                ".....oooooo.....",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                spec.Id, rows, "obfe",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), spec.FirstColor, spec.SecondColor,
                    new Color32(40, 40, 50, 255),
                });
        }

        // 채집물의 작은 그림. a 가 표의 첫 색(몸), b 가 둘째 색(곁들임), o 가 윤곽이다.
        private static Color32[] PaintForage(WildSpec spec)
        {
            return PlaceholderFarming.PaintRows(
                spec.Id, GetForageRows(spec.Id), "oab",
                new[] { PlaceholderFarming.CreateOutlineColor(), spec.FirstColor, spec.SecondColor });
        }

        private static string[] GetForageRows(string id)
        {
            switch (id)
            {
                // 둥근 노란 꽃과 초록 줄기.
                case "Dandelion":
                    return new[]
                    {
                        "................",
                        "................",
                        ".....oooooo.....",
                        "....oaaaaaao....",
                        "...oaaaaaaaao...",
                        "...oaaaaaaaao...",
                        "...oaaaaaaaao...",
                        "...oaaaaaaaao...",
                        "....oaaaaaao....",
                        ".....oooooo.....",
                        ".......bb.......",
                        ".......bb.......",
                        "......bbb.......",
                        ".......bb.......",
                        ".......bb.......",
                        "................",
                    };

                // 세 잎과 짙은 잎맥.
                case "Clover":
                    return new[]
                    {
                        "................",
                        "......oooo......",
                        ".....oaaaao.....",
                        ".....oabaao.....",
                        ".....oaaaao.....",
                        "..oooooaaooooo..",
                        ".oaaaaoaaoaaaao.",
                        ".oabaaaaaaaabao.",
                        ".oaaaaoaaoaaaao.",
                        "..oooo.bb.oooo..",
                        ".......bb.......",
                        ".......bb.......",
                        "......bb........",
                        "................",
                        "................",
                        "................",
                    };

                // 붉은 열매 셋과 초록 잎.
                case "Berry":
                    return new[]
                    {
                        "................",
                        "................",
                        "......bbbb......",
                        ".....bbbbbb.....",
                        "......obbo......",
                        ".....oaaaao.....",
                        ".....oaaaao.....",
                        "..ooooaaaaoooo..",
                        ".oaaaaooooaaaao.",
                        ".oaaaao..oaaaao.",
                        ".oaaaao..oaaaao.",
                        "..oooo....oooo..",
                        "................",
                        "................",
                        "................",
                        "................",
                    };

                // 갈색 열매와 짙은 모자.
                case "Acorn":
                    return new[]
                    {
                        "................",
                        "................",
                        ".......bb.......",
                        ".......bb.......",
                        "....oooooooo....",
                        "...obbbbbbbbo...",
                        "...obbbbbbbbo...",
                        "...oooooooooo...",
                        "....oaaaaaao....",
                        "....oaaaaaao....",
                        "....oaaaaaao....",
                        ".....oaaaao.....",
                        "......oaao......",
                        ".......oo.......",
                        "................",
                        "................",
                    };

                // 붉은 갓과 흰 대.
                case "Mushroom":
                    return new[]
                    {
                        "................",
                        "................",
                        ".....oooooo.....",
                        "...ooaaaaaaoo...",
                        "..oaaaabbaaaao..",
                        "..oaabaaaabaao..",
                        "..oaaaaaaaaaao..",
                        "..oooooooooooo..",
                        ".....obbbbo.....",
                        ".....obbbbo.....",
                        ".....obbbbo.....",
                        ".....obbbbo.....",
                        ".....oooooo.....",
                        "................",
                        "................",
                        "................",
                    };

                // 갈색 타원과 짙은 비늘 줄.
                case "Pinecone":
                    return new[]
                    {
                        "................",
                        "......oooo......",
                        ".....oaaaao.....",
                        "....obbbbbbo....",
                        "....oaaaaaao....",
                        "...obbbbbbbbo...",
                        "...oaaaaaaaao...",
                        "...obbbbbbbbo...",
                        "...oaaaaaaaao...",
                        "....obbbbbbo....",
                        "....oaaaaaao....",
                        ".....obbbbo.....",
                        "......oooo......",
                        "................",
                        "................",
                        "................",
                    };

                default:
                    throw Invalid("그림이 없는 채집물이다: " + id);
            }
        }

        /// <summary>물고기나 채집물의 표의 한 줄.</summary>
        internal sealed class WildSpec
        {
            private WildSpec(
                string id, bool isFish, bool[] inSeason, string regionId, int weight, int sellPrice, Color32 firstColor,
                Color32 secondColor)
            {
                Id = id;
                IsFish = isFish;
                InSeason = inSeason;
                RegionId = regionId;
                Weight = weight;
                SellPrice = sellPrice;
                FirstColor = firstColor;
                SecondColor = secondColor;
            }

            public string Id { get; }

            /// <summary>물고기면 true, 채집물이면 false.</summary>
            public bool IsFish { get; }

            /// <summary>나는 계절. 계절의 번호(Spring 0 ~ Winter 3)가 자리다.</summary>
            public bool[] InSeason { get; }

            /// <summary>나는 지역의 id. 빈 글자면 어디서나 난다.</summary>
            public string RegionId { get; }

            public int Weight { get; }
            public int SellPrice { get; }

            /// <summary>물고기의 몸 색, 채집물의 몸 색.</summary>
            public Color32 FirstColor { get; }

            /// <summary>물고기의 지느러미 색, 채집물의 곁들임 색.</summary>
            public Color32 SecondColor { get; }

            public static WildSpec Fish(
                string id, bool[] inSeason, string regionId, int weight, int sellPrice, Color32 body, Color32 fin)
            {
                return new WildSpec(id, true, inSeason, regionId, weight, sellPrice, body, fin);
            }

            // 채집물은 어디서나 나고 (자리가 지역을 정한다) 무게가 전부 같다.
            public static WildSpec Forage(string id, bool[] inSeason, int sellPrice, Color32 body, Color32 accent)
            {
                return new WildSpec(id, false, inSeason, AnyRegion, ForageWeight, sellPrice, body, accent);
            }
        }

        /// <summary>채집 자리의 표의 한 줄.</summary>
        internal sealed class SpotSpec
        {
            public SpotSpec(string regionId, Vector2Int cell, Vector2Int previousCell)
            {
                RegionId = regionId;
                Cell = cell;
                PreviousCell = previousCell;
            }

            public string RegionId { get; }
            public Vector2Int Cell { get; }

            /// <summary>지도를 넓히기 전(M10b S4g)의 같은 자리.</summary>
            public Vector2Int PreviousCell { get; }
        }
    }
}
