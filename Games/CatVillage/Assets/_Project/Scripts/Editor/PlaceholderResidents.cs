using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 주민의 표(일과, 선물 취향, 대사, 임시 그림의 눈 색)와 그 검증, 주민의 임시 그림과 데이터 에셋.
    /// 고양이의 정의(SO_Cat_&lt;Id&gt;)는 공통 패키지의 것을 불러오기만 한다. 패키지의 에셋은 패키지의 빌더가 만든다.
    /// 일과의 칸과 길은 포털·흙·스폰에서 떨어져 있어야 한다. 코드가 아니라 여기의 검증이 지킨다.
    /// </summary>
    internal static class PlaceholderResidents
    {
        // CatRosterBuilder.RosterFolder 와 같은 글자다.
        internal const string CatAssetFolder = "Packages/com.catgames.cats/Runtime/Roster";
        internal const string FriendshipSettingsAssetPath =
            PlaceholderWorldBuilder.DataFolder + "/SO_FriendshipSettings_Main.asset";
        internal const int MaxFriendshipLevel = 5;
        internal const int LinesPerLevel = 2;
        internal const int MaxLineLength = 48;
        internal const int ResidentSortingOrder = PaintedArtRules.CharacterSortingOrder;
        internal const float ResidentWalkSpeed = 2f;

        // 호감도의 수치 (Docs/CatVillage.md 의 결정). 빌더를 쓰는 동안은 에셋이 아니라 이 상수가 원본이다.
        private const int TalkPoints = 10;
        private const int NeutralGiftPoints = 20;
        private const int LikedGiftPoints = 40;
        private const int LovedGiftPoints = 80;
        private const int PointsPerLevel = 100;

        // 일과의 칸과 길이 포털에서 떨어져 있어야 하는 거리 (칸, 대각선 포함).
        // 닿는 칸에 포털이 있으면 대화와 지역 전환이 한 도착에서 함께 시작될 수 있다.
        private const int MinPortalDistance = 2;

        // 선물의 대사는 취향마다 한 줄이다 (보통, 좋아함, 아주 좋아함).
        private const int GiftLineCount = 3;

        // 화면에 쓸 수 있는 글자의 범위 (인쇄 가능한 ASCII).
        private const char FirstPrintable = ' ';
        private const char LastPrintable = '~';

        private const string CatAssetPrefix = "/SO_Cat_";
        private const string ResidentAssetPrefix = "/SO_Resident_";
        private const string ItemAssetPrefix = "/SO_Item_";
        private const string RegionAssetPrefix = "/SO_Region_";
        private const string SpritePrefix = "/SPR_";
        private const string SpriteSuffix = "_Idle.png";
        private const string AssetExtension = ".asset";
        private const string PlayerArtName = "Player";

        // 일과의 시각 (자정부터 센 분).
        private const int Minute0600 = 360;
        private const int Minute0800 = 480;
        private const int Minute0900 = 540;
        private const int Minute1000 = 600;
        private const int Minute1700 = 1020;
        private const int Minute1800 = 1080;
        private const int Minute2000 = 1200;
        private const int Minute2100 = 1260;
        private const int Minute2200 = 1320;

        /// <summary>
        /// 주민의 표. 이 순서(Mochi, Nabi, Kkami)가 씬의 순서이고 저장 순서다. id 는 고양이의 코드 이름이고 저장 파일에 들어가므로 바꾸지 않는다.
        /// 일과는 아침(집 앞), 낮, 저녁, 밤(집 안)이다. 대사는 단계 0 의 두 줄부터 단계 5 의 두 줄까지, 선물의 대사는 보통·좋아함·아주 좋아함 순서다.
        /// 눈 색은 임시 그림에만 쓴다 (로스터가 눈 색을 적은 고양이는 Kkami 뿐이라 공통 패키지에 없다).
        /// </summary>
        internal static ResidentSpec[] CreateSpecs()
        {
            var darkEye = new Color32(60, 45, 40, 255);
            var yellowEye = new Color32(250, 214, 70, 255);

            return new[]
            {
                new ResidentSpec
                {
                    Id = "Mochi",
                    RegionId = PlaceholderRegions.VillageId,
                    SlotStartMinutes = new[] { Minute0600, Minute1000, Minute1700, Minute2000 },
                    SlotCells = new List<Vector2Int>
                    {
                        new Vector2Int(6, 9),
                        new Vector2Int(8, 11),
                        new Vector2Int(12, 10),
                        new Vector2Int(6, 9),
                    },
                    SlotIndoors = new[] { false, false, false, true },
                    LovedGiftIds = new[] { "Pumpkin", "Pudding" },
                    LikedGiftIds = new[] { "Carrot", "Tomato", "Berry", "Carp", "Egg", "Milk", "FishSkewer", "CarrotCake" },
                    Lines = new[]
                    {
                        "Mmm... is it snack time yet?",
                        "Yawn. Nice day for a nap.",
                        "Oh, it's you. Got any snacks?",
                        "The sun is warm right here.",
                        "I saved you a spot in the sun.",
                        "Your farm smells delicious.",
                        "Let's share a snack sometime.",
                        "I nap better when you visit.",
                        "I baked extra, just for you.",
                        "Stay a while. No rush at all.",
                        "You're my favorite snack buddy.",
                        "Best friends share the last bite.",
                    },
                    GiftLines = new[]
                    {
                        "Oh, thanks. I'll nibble on it.",
                        "Yum! That hits the spot.",
                        "My favorite! My tummy loves you!",
                    },
                    EyeColor = darkEye,
                },
                new ResidentSpec
                {
                    Id = "Nabi",
                    RegionId = PlaceholderRegions.VillageId,
                    SlotStartMinutes = new[] { Minute0600, Minute0900, Minute1700, Minute2100 },
                    SlotCells = new List<Vector2Int>
                    {
                        new Vector2Int(18, 9),
                        new Vector2Int(16, 4),
                        new Vector2Int(21, 11),
                        new Vector2Int(18, 9),
                    },
                    SlotIndoors = new[] { false, false, false, true },
                    LovedGiftIds = new[] { "Catnip", "CatnipCookie" },
                    LikedGiftIds = new[] { "Pumpkin", "Radish", "Dandelion", "Pinecone", "Egg", "Salad" },
                    Lines = new[]
                    {
                        "Ooh, who are you? What's that?",
                        "Did you see something move?",
                        "Hi again! Found any boxes?",
                        "I chased a leaf all morning.",
                        "Want to see my best box?",
                        "Tell me what's in your bag!",
                        "I hid a toy. Bet you can't find it!",
                        "Let's explore after work.",
                        "You always bring the fun!",
                        "I saved the red dot for you.",
                        "Best pals forever! Tag, you're it!",
                        "Every day's an adventure with you.",
                    },
                    GiftLines = new[]
                    {
                        "Huh, neat. What does it do?",
                        "Ooh, I like this one!",
                        "Wheee! You're the best!",
                    },
                    EyeColor = darkEye,
                },
                new ResidentSpec
                {
                    Id = "Kkami",
                    RegionId = PlaceholderRegions.VillageId,
                    SlotStartMinutes = new[] { Minute0600, Minute0800, Minute1800, Minute2200 },
                    SlotCells = new List<Vector2Int>
                    {
                        new Vector2Int(20, 9),
                        new Vector2Int(22, 12),
                        new Vector2Int(14, 9),
                        new Vector2Int(20, 9),
                    },
                    SlotIndoors = new[] { false, false, false, true },
                    LovedGiftIds = new[] { "Carrot", "HotPot" },
                    LikedGiftIds = new[] { "Catnip", "Cabbage", "Mushroom", "Smelt", "Milk", "CarrotCake" },
                    Lines = new[]
                    {
                        "...Do I know you?",
                        "Hmph. Don't stand so close.",
                        "You again. Fine.",
                        "I'm busy. Sort of.",
                        "The view is good up high. I guess.",
                        "You're not so bad. For a stranger.",
                        "I wasn't waiting for you. Really.",
                        "Sit if you want. I don't mind.",
                        "Come see the view with me.",
                        "I... kept this spot for you.",
                        "Don't tell anyone, but I like you.",
                        "You're my friend. Hmph. There.",
                    },
                    GiftLines = new[]
                    {
                        "...Thanks. I suppose.",
                        "Hm. Not bad at all.",
                        "This... H-how did you know?",
                    },
                    EyeColor = yellowEye,
                },
            };
        }

        /// <summary>주민의 표가 지도, 아이템 표, 고양이 정의와 맞는지 확인한다. 어긋나면 예외로 멈춘다. 에셋을 고치지 않는다 (고양이 정의는 읽는다).</summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] regions)
        {
            ResidentSpec[] specs = CreateSpecs();
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();

            var ids = new HashSet<string>();
            var paintings = new List<Color32[]>();
            var paintingNames = new List<string>();
            for (int i = 0; i < specs.Length; i++)
            {
                ResidentSpec spec = specs[i];
                if (string.IsNullOrEmpty(spec.Id) || !ids.Add(spec.Id))
                {
                    throw Invalid(i + "번째 주민의 id 가 없거나 겹친다: " + spec.Id);
                }

                CatDefinition cat = LoadCat(spec.Id);
                PlaceholderRegions.RegionSpec region = FindRegion(regions, spec);
                ValidateSchedule(spec, region);
                ValidatePaths(spec, region);
                ValidateTastes(spec, items);
                ValidateLines(spec);

                paintings.Add(PaintResident(spec, cat));
                paintingNames.Add(spec.Id);
            }

            paintings.Add(PlaceholderArt.PaintPlayerCat());
            paintingNames.Add(PlayerArtName);
            ValidateArt(paintings, paintingNames);
        }

        /// <summary>주민의 임시 그림(SPR_&lt;Id&gt;_Idle) 을 만든다. 털과 무늬의 색은 고양이 정의에서, 눈 색은 표에서 온다. Validate 를 통과한 표로만 부른다.</summary>
        internal static void BuildArt()
        {
            ResidentSpec[] specs = CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                CatDefinition cat = LoadRequiredAsset<CatDefinition>(GetCatAssetPath(specs[i].Id));
                PlaceholderArt.CreateSprite(GetSpritePath(specs[i].Id), PaintResident(specs[i], cat));
            }
        }

        /// <summary>SO_FriendshipSettings_Main 과 주민 정의(SO_Resident_&lt;Id&gt;)를 만든다. 아이템과 지역 정의가 먼저 있어야 한다. 모든 필드를 다시 쓴다.</summary>
        internal static void BuildDataAssets()
        {
            var settings = LoadOrCreateAsset<FriendshipSettings>(FriendshipSettingsAssetPath);
            SetInt(settings, "_talkPoints", TalkPoints);
            SetInt(settings, "_neutralGiftPoints", NeutralGiftPoints);
            SetInt(settings, "_likedGiftPoints", LikedGiftPoints);
            SetInt(settings, "_lovedGiftPoints", LovedGiftPoints);
            SetInt(settings, "_pointsPerLevel", PointsPerLevel);
            SetInt(settings, "_maxLevel", MaxFriendshipLevel);

            ResidentSpec[] specs = CreateSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                ResidentSpec spec = specs[i];
                var resident = LoadOrCreateAsset<ResidentDefinition>(GetResidentAssetPath(spec.Id));
                SetObject(resident, "_cat", LoadRequiredAsset<CatDefinition>(GetCatAssetPath(spec.Id)));
                SetObject(resident, "_region", LoadRequiredAsset<RegionDefinition>(
                    PlaceholderWorldBuilder.DataFolder + RegionAssetPrefix + spec.RegionId + AssetExtension));
                SetIntArray(resident, "_slotStartMinutes", spec.SlotStartMinutes);
                SetVector2IntArray(resident, "_slotCells", spec.SlotCells);
                SetBoolArray(resident, "_slotIndoors", spec.SlotIndoors);
                SetObjectArray(resident, "_lovedGifts", LoadItems(spec.LovedGiftIds));
                SetObjectArray(resident, "_likedGifts", LoadItems(spec.LikedGiftIds));
                SetInt(resident, "_linesPerLevel", LinesPerLevel);
                SetStringArray(resident, "_lines", spec.Lines);
                SetStringArray(resident, "_giftLines", spec.GiftLines);
            }
        }

        /// <summary>그 고양이의 정의 에셋의 경로 (공통 패키지 안).</summary>
        internal static string GetCatAssetPath(string id)
        {
            return CatAssetFolder + CatAssetPrefix + id + AssetExtension;
        }

        internal static string GetResidentAssetPath(string id)
        {
            return PlaceholderWorldBuilder.DataFolder + ResidentAssetPrefix + id + AssetExtension;
        }

        internal static string GetSpritePath(string id)
        {
            return PlaceholderArt.CatSpritesFolder + SpritePrefix + id + SpriteSuffix;
        }

        // ------------------------------------------------------------------ 검증

        // 고양이 정의는 공통 패키지의 빌더가 먼저 만들어 두어야 한다.
        private static CatDefinition LoadCat(string id)
        {
            string path = GetCatAssetPath(id);
            var cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(path);
            if (cat == null)
            {
                throw Invalid(
                    id + " 의 고양이 정의가 없다: " + path + ". 먼저 CatGames/Cats/Rebuild Roster Definitions 를 실행한다");
            }

            if (cat.Id != id)
            {
                throw Invalid(id + " 의 고양이 정의의 id 가 다르다: " + cat.Id);
            }

            return cat;
        }

        private static PlaceholderRegions.RegionSpec FindRegion(PlaceholderRegions.RegionSpec[] regions, ResidentSpec spec)
        {
            for (int i = 0; i < regions.Length; i++)
            {
                if (regions[i].Id != spec.RegionId)
                {
                    continue;
                }

                if (regions[i].IsIndoor)
                {
                    throw Invalid(spec.Id + " 의 지역이 실내다: " + spec.RegionId);
                }

                return regions[i];
            }

            throw Invalid(spec.Id + " 의 지역이 없다: " + spec.RegionId);
        }

        private static void ValidateSchedule(ResidentSpec spec, PlaceholderRegions.RegionSpec region)
        {
            int slotCount = spec.SlotStartMinutes.Length;
            if (slotCount < 1 || spec.SlotCells.Count != slotCount || spec.SlotIndoors.Length != slotCount)
            {
                throw Invalid(
                    spec.Id + " 의 일과의 세 배열의 길이가 다르거나 비었다: " + slotCount + ", " + spec.SlotCells.Count
                    + ", " + spec.SlotIndoors.Length);
            }

            for (int i = 1; i < slotCount; i++)
            {
                if (spec.SlotStartMinutes[i] <= spec.SlotStartMinutes[i - 1])
                {
                    throw Invalid(spec.Id + " 의 일과의 시작 분이 오름차순이 아니다: " + spec.SlotStartMinutes[i]);
                }
            }

            // 일어나는 시각부터 일과가 있어야 하루의 어느 분에도 자리가 있다.
            if (spec.SlotStartMinutes[0] != PlaceholderWorldBuilder.WakeMinute)
            {
                throw Invalid(spec.Id + " 의 첫 시간대가 일어나는 시각에 시작하지 않는다: " + spec.SlotStartMinutes[0]);
            }

            if (spec.SlotStartMinutes[slotCount - 1] >= PlaceholderWorldBuilder.BedtimeMinute)
            {
                throw Invalid(spec.Id + " 의 마지막 시간대가 잠드는 시각보다 이르지 않다: " + spec.SlotStartMinutes[slotCount - 1]);
            }

            WalkGrid grid = PlaceholderRegions.CreateWalkGrid(region);
            List<Vector2Int> soil = PlaceholderRegions.FindSoilCells(region);
            List<Vector2Int> spawns = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Spawn);
            List<Vector2Int> portals = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Portal);
            for (int i = 0; i < slotCount; i++)
            {
                Vector2Int cell = spec.SlotCells[i];
                if (!grid.IsWalkable(cell))
                {
                    throw Invalid(spec.Id + " 의 일과의 칸을 걸을 수 없다: " + cell);
                }

                if (soil.Contains(cell))
                {
                    throw Invalid(spec.Id + " 의 일과의 칸이 흙이다: " + cell);
                }

                if (spawns.Contains(cell))
                {
                    throw Invalid(spec.Id + " 의 일과의 칸이 스폰 칸이다: " + cell);
                }

                RequireAwayFromPortals(spec, cell, portals, "일과의 칸");
            }
        }

        // 같은 날의 시각을 건너뛰면 어느 칸에서 어느 칸으로도 걷는다. 그래서 서로 다른 일과 칸의 모든 순서쌍을 본다.
        private static void ValidatePaths(ResidentSpec spec, PlaceholderRegions.RegionSpec region)
        {
            WalkGrid grid = PlaceholderRegions.CreateWalkGrid(region);
            List<Vector2Int> soil = PlaceholderRegions.FindSoilCells(region);
            List<Vector2Int> portals = PlaceholderRegions.FindMarkerCells(region, PlaceholderRegions.MarkerKind.Portal);
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();

            var cells = new List<Vector2Int>();
            for (int i = 0; i < spec.SlotCells.Count; i++)
            {
                if (!cells.Contains(spec.SlotCells[i]))
                {
                    cells.Add(spec.SlotCells[i]);
                }
            }

            for (int from = 0; from < cells.Count; from++)
            {
                for (int to = 0; to < cells.Count; to++)
                {
                    if (from == to)
                    {
                        continue;
                    }

                    if (!pathfinder.TryFindPath(grid, cells[from], cells[to], path))
                    {
                        throw Invalid(spec.Id + " 의 일과의 칸 사이에 길이 없다: " + cells[from] + " -> " + cells[to]);
                    }

                    for (int i = 0; i < path.Count; i++)
                    {
                        if (soil.Contains(path[i]))
                        {
                            throw Invalid(
                                spec.Id + " 의 길이 흙을 지난다: " + cells[from] + " -> " + cells[to] + " 의 " + path[i]);
                        }

                        RequireAwayFromPortals(spec, path[i], portals, "길 " + cells[from] + " -> " + cells[to] + " 의 칸");
                    }
                }
            }

            // 고양이가 주민에게 걸어갈 수 있어야 한다.
            Vector2Int spawn = FindDefaultSpawnCell(region);
            if (spawn != cells[0] && !pathfinder.TryFindPath(grid, spawn, cells[0], path))
            {
                throw Invalid(spec.Id + " 의 첫 칸까지 기본 스폰에서 길이 없다: " + spawn + " -> " + cells[0]);
            }
        }

        private static void RequireAwayFromPortals(ResidentSpec spec, Vector2Int cell, List<Vector2Int> portals, string label)
        {
            for (int i = 0; i < portals.Count; i++)
            {
                int distance = Mathf.Max(Mathf.Abs(cell.x - portals[i].x), Mathf.Abs(cell.y - portals[i].y));
                if (distance < MinPortalDistance)
                {
                    throw Invalid(spec.Id + " 의 " + label + "이 포털 " + portals[i] + " 에 너무 가깝다: " + cell);
                }
            }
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

        private static void ValidateTastes(ResidentSpec spec, PlaceholderFarming.ItemSpec[] items)
        {
            RequireProduce(spec, spec.LovedGiftIds, items);
            RequireProduce(spec, spec.LikedGiftIds, items);
            for (int i = 0; i < spec.LovedGiftIds.Length; i++)
            {
                if (Array.IndexOf(spec.LikedGiftIds, spec.LovedGiftIds[i]) >= 0)
                {
                    throw Invalid(spec.Id + " 의 선물 취향 두 목록에 같은 아이템이 있다: " + spec.LovedGiftIds[i]);
                }
            }
        }

        private static void RequireProduce(ResidentSpec spec, string[] itemIds, PlaceholderFarming.ItemSpec[] items)
        {
            for (int i = 0; i < itemIds.Length; i++)
            {
                bool isProduce = false;
                for (int item = 0; item < items.Length; item++)
                {
                    if (items[item].Id == itemIds[i] && items[item].Kind == ItemKind.Produce)
                    {
                        isProduce = true;
                        break;
                    }
                }

                if (!isProduce)
                {
                    throw Invalid(spec.Id + " 의 선물 취향이 아이템 표의 수확물이 아니다: " + itemIds[i]);
                }
            }
        }

        private static void ValidateLines(ResidentSpec spec)
        {
            int expectedLines = (MaxFriendshipLevel + 1) * LinesPerLevel;
            if (spec.Lines.Length != expectedLines)
            {
                throw Invalid(spec.Id + " 의 대사가 " + expectedLines + "줄이 아니다: " + spec.Lines.Length);
            }

            if (spec.GiftLines.Length != GiftLineCount)
            {
                throw Invalid(spec.Id + " 의 선물 대사가 " + GiftLineCount + "줄이 아니다: " + spec.GiftLines.Length);
            }

            var seen = new HashSet<string>();
            RequireShownLines(spec, spec.Lines, seen);
            RequireShownLines(spec, spec.GiftLines, seen);
        }

        // 화면에 나오는 글자다. 폰트에 글리프가 있는 인쇄 가능한 ASCII 만 쓰고, 창에 들어가는 길이여야 한다.
        private static void RequireShownLines(ResidentSpec spec, string[] lines, HashSet<string> seen)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line))
                {
                    throw Invalid(spec.Id + " 의 대사 가운데 빈 줄이 있다: " + i + "번째");
                }

                if (line.Length > MaxLineLength)
                {
                    throw Invalid(spec.Id + " 의 대사가 " + MaxLineLength + "자를 넘는다: " + line);
                }

                for (int c = 0; c < line.Length; c++)
                {
                    if (line[c] < FirstPrintable || line[c] > LastPrintable)
                    {
                        throw Invalid(spec.Id + " 의 대사에 인쇄 가능한 ASCII 가 아닌 글자가 있다: " + line);
                    }
                }

                if (!seen.Add(line))
                {
                    throw Invalid(spec.Id + " 의 대사 가운데 같은 줄이 둘 있다: " + line);
                }
            }
        }

        // 주민끼리, 그리고 플레이어와 그림이 같으면 화면에서 구분되지 않는다.
        private static void ValidateArt(List<Color32[]> paintings, List<string> names)
        {
            for (int i = 0; i < paintings.Count; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("고양이의 임시 그림 둘이 같다: " + names[i] + ", " + names[other]);
                    }
                }
            }
        }

        private static bool AreSamePixels(Color32[] first, Color32[] second)
        {
            if (first.Length != second.Length)
            {
                return false;
            }

            for (int i = 0; i < first.Length; i++)
            {
                if (first[i].r != second[i].r || first[i].g != second[i].g
                    || first[i].b != second[i].b || first[i].a != second[i].a)
                {
                    return false;
                }
            }

            return true;
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("주민의 표가 틀렸다. " + problem);
        }

        // ------------------------------------------------------------------ 그림과 데이터

        // 무늬가 없으면 털 색을, 둘째 무늬가 없으면 첫째 무늬 색을 쓴다. 주민은 볼을 칠하지 않는다 (플레이어와 구분된다).
        private static Color32[] PaintResident(ResidentSpec spec, CatDefinition cat)
        {
            // Color32 에서 온 값이라 왕복이 정확하다.
            Color32 coat = cat.CoatColor;
            Color32 firstPatch = cat.PatchColorCount > 0 ? (Color32)cat.GetPatchColor(0) : coat;
            Color32 secondPatch = cat.PatchColorCount > 1 ? (Color32)cat.GetPatchColor(1) : firstPatch;
            return PlaceholderArt.PaintCat(coat, firstPatch, secondPatch, spec.EyeColor, false);
        }

        private static List<Object> LoadItems(string[] itemIds)
        {
            var items = new List<Object>();
            for (int i = 0; i < itemIds.Length; i++)
            {
                items.Add(LoadRequiredAsset<ItemDefinition>(
                    PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemIds[i] + AssetExtension));
            }

            return items;
        }

        /// <summary>주민의 표의 한 줄.</summary>
        internal sealed class ResidentSpec
        {
            public string Id { get; set; }
            public string RegionId { get; set; }
            public int[] SlotStartMinutes { get; set; }
            public List<Vector2Int> SlotCells { get; set; }
            public bool[] SlotIndoors { get; set; }
            public string[] LovedGiftIds { get; set; }
            public string[] LikedGiftIds { get; set; }
            public string[] Lines { get; set; }
            public string[] GiftLines { get; set; }
            public Color32 EyeColor { get; set; }
        }
    }
}
