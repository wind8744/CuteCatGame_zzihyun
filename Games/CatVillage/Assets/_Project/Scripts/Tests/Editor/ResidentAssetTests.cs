using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 주민의 에셋(주민 정의, 호감도 수치, 임시 그림)이 기획의 표와 맞는지 확인한다.
    /// 일과의 칸과 길이 포털, 흙, 스폰, 그리고 다른 테스트가 탭하는 칸에서 떨어져 있다는 것도 실제 지역 프리팹으로 고정한다.
    /// </summary>
    public sealed class ResidentAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string CatSpritesFolder = "Assets/_Project/Art/Sprites/Cats";
        private const string CatAssetFolder = "Packages/com.catgames.cats/Runtime/Roster";
        private const string FriendshipSettingsAssetPath = DataFolder + "/SO_FriendshipSettings_Main.asset";
        private const string VillageAssetPath = DataFolder + "/SO_Region_Village.asset";
        private const string PlayerSpritePath = CatSpritesFolder + "/SPR_Cat_Player.png";

        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";
        private const string VillageId = "Village";
        private const string CatnipId = "Catnip";
        private const string CarrotId = "Carrot";
        private const string PumpkinId = "Pumpkin";
        private const string StartSpawnId = "Start";
        private const string FromFarmSpawnId = "FromFarm";

        private const int SlotCount = 4;
        private const int WakeMinute = 360;
        private const int LastMinute = 1439;
        private const int MaxLevel = 5;
        private const int MaxLineLength = 48;

        // 포털과 포털 앞 스폰에서 떨어져 있어야 하는 거리 (칸, 대각선 포함).
        private const int MinDistance = 2;

        // 기존 테스트가 Village 에서 탭하는 칸은 x 가 이 값 이하이고 y 가 이 값 이하인 칸이다.
        private const int TappedMaxX = 10;
        private const int TappedMaxY = 8;

        // 새 그림(M10b S3)과 로스터 색의 거리. 그림을 다시 그려도 지켜야 하는 것만 본다: 털의 밝기와 채도 있는 무늬의 색상.
        // 불투명 픽셀의 밝기 중앙값이 털 색의 밝기에서 이만큼 안이다 (흰 털 0.98, 검은 털 0.19 — 실측 0.95–0.99, 0.03–0.23).
        private const float MaxCoatLuminanceDistance = 0.3f;

        // 채도가 이 값 이상인 무늬 색은, 색상이 그 무늬와 이 각(도) 안인 픽셀이 이 비율 이상 있다 (나비의 주황 실측 9–19 %).
        private const float SaturatedPatch = 0.3f;
        private const float PatchHueDegrees = 15f;
        private const float MinPatchShare = 0.02f;

        // 무늬로 세는 픽셀의 최소 밝기 (HSV 의 V). 어두운 선은 색상이 흔들린다.
        private const float MinPatchValue = 0.5f;
        private const byte Opaque = 255;

        [TestCase(MochiId)]
        [TestCase(NabiId)]
        [TestCase(KkamiId)]
        public void Resident_Definition_ReferencesItsRosterCatAndVillage(string id)
        {
            ResidentDefinition resident = LoadResident(id);

            string catPath = CatAssetFolder + "/SO_Cat_" + id + ".asset";
            CatDefinition cat = AssetDatabase.LoadAssetAtPath<CatDefinition>(catPath);
            Assert.IsNotNull(cat, "공통 패키지에 고양이 정의가 없다: " + catPath);
            Assert.AreSame(cat, resident.Cat, id + " 가 공통 패키지의 고양이 정의를 가리키지 않는다");
            Assert.AreEqual(id, resident.Id);
            Assert.AreEqual(VillageId, resident.RegionId);
        }

        [Test]
        public void FriendshipSettings_Values_MatchProductDecisions()
        {
            FriendshipSettings settings = AssetDatabase.LoadAssetAtPath<FriendshipSettings>(FriendshipSettingsAssetPath);
            Assert.IsNotNull(settings, "에셋이 없다: " + FriendshipSettingsAssetPath);

            Assert.AreEqual(10, settings.TalkPoints);
            Assert.AreEqual(20, settings.GetGiftPoints(GiftTaste.Neutral));
            Assert.AreEqual(40, settings.GetGiftPoints(GiftTaste.Liked));
            Assert.AreEqual(80, settings.GetGiftPoints(GiftTaste.Loved));
            Assert.AreEqual(100, settings.PointsPerLevel);
            Assert.AreEqual(MaxLevel, settings.MaxLevel);
        }

        [TestCase(MochiId, PumpkinId, CarrotId, CatnipId)]
        [TestCase(NabiId, CatnipId, PumpkinId, CarrotId)]
        [TestCase(KkamiId, CarrotId, CatnipId, PumpkinId)]
        public void Resident_Tastes_MatchDesignTable(string id, string lovedId, string likedId, string neutralId)
        {
            ResidentDefinition resident = LoadResident(id);

            // 세 수확물이 세 취향에 하나씩이다.
            Assert.AreEqual(GiftTaste.Loved, resident.GetTaste(lovedId), lovedId);
            Assert.AreEqual(GiftTaste.Liked, resident.GetTaste(likedId), likedId);
            Assert.AreEqual(GiftTaste.Neutral, resident.GetTaste(neutralId), neutralId);

            // 수확물이 아닌 것과 모르는 것은 보통이다.
            Assert.AreEqual(GiftTaste.Neutral, resident.GetTaste("CatnipSeeds"));
            Assert.AreEqual(GiftTaste.Neutral, resident.GetTaste("Ghost"));
            Assert.AreEqual(GiftTaste.Neutral, resident.GetTaste(string.Empty));
            Assert.AreEqual(GiftTaste.Neutral, resident.GetTaste(null));
        }

        [TestCase(MochiId)]
        [TestCase(NabiId)]
        [TestCase(KkamiId)]
        public void Resident_Schedule_MatchesDesignTable(string id)
        {
            ResidentDefinition resident = LoadResident(id);
            int[] startMinutes = ExpectedStartMinutes(id);
            Vector2Int[] cells = ExpectedCells(id);

            Assert.AreEqual(SlotCount, resident.SlotCount);
            for (int slot = 0; slot < SlotCount; slot++)
            {
                string label = id + " 의 시간대 " + slot;
                Assert.AreEqual(startMinutes[slot], resident.GetSlotStartMinute(slot), label + " 의 시작 분");
                Assert.AreEqual(cells[slot], resident.GetSlotCell(slot), label + " 의 칸");

                // 마지막 시간대(밤)만 집 안이다.
                Assert.AreEqual(slot == SlotCount - 1, resident.IsSlotIndoors(slot), label + " 가 집 안인가");
            }

            Assert.AreEqual(0, resident.FindSlot(WakeMinute));
            Assert.AreEqual(SlotCount - 1, resident.FindSlot(LastMinute));
        }

        [Test]
        public void Residents_ScheduleCells_AreWalkableAwayFromPortalsSoilAndSpawns()
        {
            RunWithVillage((definition, region) =>
            {
                Vector2Int startCell = SpawnCell(region, StartSpawnId);
                Vector2Int fromFarmCell = SpawnCell(region, FromFarmSpawnId);
                Assert.IsTrue(region.TryGetPortalAt(PortalCell(), out _), "준비: 포털이 그 칸에 있어야 한다: " + PortalCell());

                foreach (string id in ResidentIds())
                {
                    ResidentDefinition resident = LoadResident(id);
                    Assert.Greater(resident.SlotCount, 0, id + " 의 일과가 비었다");
                    for (int slot = 0; slot < resident.SlotCount; slot++)
                    {
                        Vector2Int cell = resident.GetSlotCell(slot);
                        string label = id + " 의 일과의 칸 " + cell;

                        Assert.IsTrue(region.WalkGrid.IsWalkable(cell), label + " 을 걸을 수 없다");
                        Assert.IsFalse(definition.IsSoil(cell), label + " 이 흙이다");
                        Assert.IsFalse(region.TryGetPortalAt(cell, out _), label + " 에 포털이 있다");
                        Assert.GreaterOrEqual(Distance(cell, PortalCell()), MinDistance, label + " 이 포털에 너무 가깝다");
                        Assert.AreNotEqual(startCell, cell, label + " 이 스폰 칸이다");
                        Assert.AreNotEqual(fromFarmCell, cell, label + " 이 스폰 칸이다");
                        Assert.IsFalse(region.TryGetInteractableAt(cell, out _), label + " 에 프리팹의 상호작용 대상이 있다");
                    }
                }
            });
        }

        [Test]
        public void Residents_PathsBetweenSlots_StayAwayFromCellsOtherTestsTap()
        {
            RunWithVillage((definition, region) =>
            {
                Vector2Int fromFarmCell = SpawnCell(region, FromFarmSpawnId);
                var pathfinder = new GridPathfinder();
                var path = new List<Vector2Int>();
                int pathCount = 0;

                foreach (string id in ResidentIds())
                {
                    ResidentDefinition resident = LoadResident(id);

                    // 같은 날의 시각을 건너뛰면 어느 칸에서 어느 칸으로도 걷는다. 모든 순서쌍을 본다.
                    for (int from = 0; from < resident.SlotCount; from++)
                    {
                        for (int to = 0; to < resident.SlotCount; to++)
                        {
                            Vector2Int start = resident.GetSlotCell(from);
                            Vector2Int goal = resident.GetSlotCell(to);
                            if (start == goal)
                            {
                                continue;
                            }

                            string label = id + " 의 길 " + start + " -> " + goal;
                            Assert.IsTrue(
                                pathfinder.TryFindPath(region.WalkGrid, start, goal, path), label + " 이 없다");
                            pathCount++;

                            AssertAwayFromTappedCells(definition, start, fromFarmCell, label);
                            for (int i = 0; i < path.Count; i++)
                            {
                                AssertAwayFromTappedCells(definition, path[i], fromFarmCell, label);
                            }
                        }
                    }
                }

                Assert.Greater(pathCount, 0, "길을 하나도 보지 못했다");
            });
        }

        [TestCase(MochiId)]
        [TestCase(NabiId)]
        [TestCase(KkamiId)]
        public void Resident_DialogueLines_AreAsciiShortAndCompletePerLevel(string id)
        {
            ResidentDefinition resident = LoadResident(id);

            var lines = new List<string>();
            for (int level = 0; level <= MaxLevel; level++)
            {
                lines.Add(resident.GetLine(level, 1));
                lines.Add(resident.GetLine(level, 2));
            }

            lines.Add(resident.GetGiftLine(GiftTaste.Neutral));
            lines.Add(resident.GetGiftLine(GiftTaste.Liked));
            lines.Add(resident.GetGiftLine(GiftTaste.Loved));

            var seen = new HashSet<string>();
            foreach (string line in lines)
            {
                Assert.IsFalse(string.IsNullOrEmpty(line), id + " 의 대사 가운데 빈 줄이 있다");
                Assert.LessOrEqual(line.Length, MaxLineLength, id + " 의 대사가 너무 길다: " + line);
                foreach (char c in line)
                {
                    Assert.IsTrue(c >= ' ' && c <= '~', id + " 의 대사에 인쇄 가능한 ASCII 가 아닌 글자가 있다: " + line);
                }

                Assert.IsTrue(seen.Add(line), id + " 의 대사 가운데 같은 줄이 둘 있다: " + line);
            }
        }

        [Test]
        public void Resident_GetLine_AlternatesByDayAndClampsLevel()
        {
            ResidentDefinition mochi = LoadResident(MochiId);

            // 홀수 날은 그 단계의 첫째 줄, 짝수 날은 둘째 줄이다.
            Assert.AreEqual("Mmm... is it snack time yet?", mochi.GetLine(0, 1));
            Assert.AreEqual("Yawn. Nice day for a nap.", mochi.GetLine(0, 2));
            Assert.AreEqual(mochi.GetLine(0, 1), mochi.GetLine(0, 3));
            Assert.AreEqual(mochi.GetLine(MaxLevel, 1), mochi.GetLine(99, 1));
            Assert.AreEqual("My favorite! My tummy loves you!", mochi.GetGiftLine(GiftTaste.Loved));
        }

        [Test]
        public void Art_ResidentSprites_ExistAndDifferFromEachOtherAndPlayer()
        {
            string[] paths =
            {
                SpritePath(MochiId),
                SpritePath(NabiId),
                SpritePath(KkamiId),
                PlayerSpritePath,
            };

            var files = new List<byte[]>();
            foreach (string path in paths)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(path), "스프라이트가 없다: " + path);
                files.Add(File.ReadAllBytes(ToFullPath(path)));
            }

            for (int i = 0; i < files.Count; i++)
            {
                for (int other = i + 1; other < files.Count; other++)
                {
                    Assert.IsFalse(AreSameBytes(files[i], files[other]), "그림 둘이 같다: " + paths[i] + ", " + paths[other]);
                }
            }
        }

        [TestCase(MochiId)]
        [TestCase(NabiId)]
        [TestCase(KkamiId)]
        public void PaintedArt_ResidentPoses_MatchRosterCoatAndPatches(string id)
        {
            CatDefinition cat = LoadResident(id).Cat;
            var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(PaintedCats.ResidentPoseSetPath(id));
            Assert.IsNotNull(poses, "자세 모음이 없다: " + id);
            Assert.IsTrue(poses.IsComplete, id + " 의 자세 모음에 빈 자세가 있다");

            foreach (CatPose pose in PaintedCats.Poses())
            {
                string path = AssetDatabase.GetAssetPath(poses.GetSprite(pose));
                Assert.AreEqual(PaintedCats.ResidentSpritePath(id, pose), path, id + " 의 " + pose + " 그림의 자리");
                List<Color32> pixels = OpaquePixels(path);
                Assert.IsNotEmpty(pixels, path + " 에 불투명한 픽셀이 없다");

                float median = MedianLuminance(pixels);
                Assert.AreEqual(
                    Luminance(cat.CoatColor), median, MaxCoatLuminanceDistance, path + " 의 털 밝기가 로스터의 털 색과 멀다");

                for (int i = 0; i < cat.PatchColorCount; i++)
                {
                    Color patch = cat.GetPatchColor(i);
                    Color.RGBToHSV(patch, out float hue, out float saturation, out _);
                    if (saturation < SaturatedPatch)
                    {
                        continue;
                    }

                    Assert.GreaterOrEqual(
                        HueShare(pixels, hue), MinPatchShare, path + " 에 로스터의 무늬 색(" + patch + ")이 거의 없다");
                }
            }
        }

        [Test]
        public void PaintedArt_PoseSets_UseDistinctSpritesPerCatAndFur()
        {
            var paths = new List<string>();
            foreach (string furId in PaintedCats.FurIds())
            {
                paths.Add(PaintedCats.HeroPoseSetPath(furId));
            }

            foreach (string id in ResidentIds())
            {
                paths.Add(PaintedCats.ResidentPoseSetPath(id));
            }

            var seen = new HashSet<Sprite>();
            foreach (string path in paths)
            {
                var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(path);
                Assert.IsNotNull(poses, "자세 모음이 없다: " + path);
                foreach (CatPose pose in PaintedCats.Poses())
                {
                    Sprite sprite = poses.GetSprite(pose);
                    Assert.IsNotNull(sprite, path + " 의 " + pose);
                    Assert.IsTrue(seen.Add(sprite), "두 자세(또는 두 고양이)가 같은 그림을 쓴다: " + sprite.name);
                }
            }
        }

        private static string[] ResidentIds()
        {
            return new[] { MochiId, NabiId, KkamiId };
        }

        // Village 의 포털 칸.
        private static Vector2Int PortalCell()
        {
            return new Vector2Int(23, 7);
        }

        // 일과의 시작 분: 아침, 낮, 저녁, 밤.
        private static int[] ExpectedStartMinutes(string id)
        {
            switch (id)
            {
                case MochiId:
                    return new[] { 360, 600, 1020, 1200 };
                case NabiId:
                    return new[] { 360, 540, 1020, 1260 };
                case KkamiId:
                    return new[] { 360, 480, 1080, 1320 };
                default:
                    throw new ArgumentOutOfRangeException(nameof(id), id, "모르는 주민");
            }
        }

        // 일과의 칸: 집 앞, 낮의 자리, 저녁의 자리, 집 앞 (밤에는 집 안이라 보이지 않는다).
        private static Vector2Int[] ExpectedCells(string id)
        {
            switch (id)
            {
                case MochiId:
                    return new[]
                    {
                        new Vector2Int(6, 9), new Vector2Int(8, 11), new Vector2Int(12, 10), new Vector2Int(6, 9),
                    };
                case NabiId:
                    return new[]
                    {
                        new Vector2Int(18, 9), new Vector2Int(16, 4), new Vector2Int(21, 11), new Vector2Int(18, 9),
                    };
                case KkamiId:
                    return new[]
                    {
                        new Vector2Int(20, 9), new Vector2Int(22, 12), new Vector2Int(14, 9), new Vector2Int(20, 9),
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(id), id, "모르는 주민");
            }
        }

        private static ResidentDefinition LoadResident(string id)
        {
            string path = DataFolder + "/SO_Resident_" + id + ".asset";
            ResidentDefinition resident = AssetDatabase.LoadAssetAtPath<ResidentDefinition>(path);
            Assert.IsNotNull(resident, "주민 정의가 없다: " + path);
            return resident;
        }

        private static string SpritePath(string id)
        {
            return CatSpritesFolder + "/SPR_" + id + "_Idle.png";
        }

        // 에셋 경로("Assets/...")를 디스크의 경로로 바꾼다.
        private static string ToFullPath(string assetPath)
        {
            return Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
        }

        // Village 프리팹을 띄워 본문을 돌리고 지운다.
        private static void RunWithVillage(Action<RegionDefinition, Region> body)
        {
            RegionDefinition definition = AssetDatabase.LoadAssetAtPath<RegionDefinition>(VillageAssetPath);
            Assert.IsNotNull(definition, "지역 정의가 없다: " + VillageAssetPath);
            Assert.IsNotNull(definition.Prefab, "Village 의 프리팹이 비어 있다");

            Region region = Object.Instantiate(definition.Prefab);
            try
            {
                body(definition, region);
            }
            finally
            {
                Object.DestroyImmediate(region.gameObject);
            }
        }

        private static Vector2Int SpawnCell(Region region, string spawnId)
        {
            Assert.IsTrue(region.TryGetSpawnPosition(spawnId, out Vector3 position), "스폰 지점이 없다: " + spawnId);
            return region.WorldToCell(position);
        }

        // 체비쇼프 거리 (대각선 포함).
        private static int Distance(Vector2Int from, Vector2Int to)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y));
        }

        // 주민이 서거나 지나는 칸이 기존 테스트가 탭하는 칸, 흙, 포털과 그 앞 스폰에 닿지 않는다.
        private static void AssertAwayFromTappedCells(
            RegionDefinition definition, Vector2Int cell, Vector2Int fromFarmCell, string label)
        {
            string cellLabel = label + " 의 칸 " + cell;
            Assert.IsFalse(cell.x <= TappedMaxX && cell.y <= TappedMaxY, cellLabel + " 이 다른 테스트가 탭하는 영역 안이다");
            Assert.IsFalse(definition.IsSoil(cell), cellLabel + " 이 흙이다");
            Assert.GreaterOrEqual(Distance(cell, PortalCell()), MinDistance, cellLabel + " 이 포털에 너무 가깝다");
            Assert.GreaterOrEqual(Distance(cell, fromFarmCell), MinDistance, cellLabel + " 이 포털 앞 스폰에 너무 가깝다");
        }

        private static bool AreSameBytes(byte[] first, byte[] second)
        {
            if (first.Length != second.Length)
            {
                return false;
            }

            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] != second[i])
                {
                    return false;
                }
            }

            return true;
        }

        // PNG 파일을 풀어 완전히 불투명한 픽셀만 모은다. 임포트 설정과 무관하게 파일의 픽셀을 본다.
        private static List<Color32> OpaquePixels(string assetPath)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(ToFullPath(assetPath))), "PNG 를 풀 수 없다: " + assetPath);
                var pixels = new List<Color32>();
                foreach (Color32 pixel in texture.GetPixels32())
                {
                    if (pixel.a == Opaque)
                    {
                        pixels.Add(pixel);
                    }
                }

                return pixels;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static float MedianLuminance(List<Color32> pixels)
        {
            var values = new List<float>(pixels.Count);
            foreach (Color32 pixel in pixels)
            {
                values.Add(Luminance(pixel));
            }

            values.Sort();
            return values[values.Count / 2];
        }

        // sRGB 값 그대로의 밝기 (0..1). 그림과 로스터 색을 같은 식으로 견주므로 선형으로 바꾸지 않는다.
        private static float Luminance(Color color)
        {
            return 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
        }

        // 채도와 밝기가 있고 색상이 hue(0..1) 에서 PatchHueDegrees 안인 픽셀의 비율.
        private static float HueShare(List<Color32> pixels, float hue)
        {
            int count = 0;
            foreach (Color32 pixel in pixels)
            {
                Color.RGBToHSV(pixel, out float h, out float s, out float v);
                float degrees = Mathf.Abs(Mathf.DeltaAngle(h * 360f, hue * 360f));
                if (s >= SaturatedPatch && v >= MinPatchValue && degrees <= PatchHueDegrees)
                {
                    count++;
                }
            }

            return (float)count / pixels.Count;
        }
    }
}
