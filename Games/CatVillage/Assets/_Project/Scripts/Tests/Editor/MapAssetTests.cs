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
    /// 지도(M10c S6)의 데이터가 빌더대로 채워졌는지 본다: 지역마다 이름 키(두 언어 표), 카드 그림, 그 지역에 있는 도착 스폰, 겹치지 않는 지도 칸.
    /// 고양이마다 얼굴의 자리(CatPoseSet.Face)가 그림 안의 작은 정사각형인지도 본다. 틀리면 빌더(PlaceholderMap, PaintedCats)의 표를 고친다.
    /// 카드의 집이 그 지역에 선 집인지도 본다 (M10g): 집의 카드는 농장에 선 내 집, 마을의 카드는 이웃집.
    /// </summary>
    public sealed class MapAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string PoseSetSearch = "t:CatPoseSet";
        private const string PoseSetFolder = "Packages/com.catgames.cats/Runtime/PoseSets";

        // 고양이 자세 모음: 플레이어의 털 셋과 주민 셋.
        private const int PoseSetCount = 6;

        // 머리의 정사각형은 그림의 반쯤이다 (재어 본 값은 0.51–0.56). 이보다 크면 몸까지, 작으면 귀가 잘린다.
        private const float MinFaceSize = 0.4f;
        private const float MaxFaceSize = 0.7f;
        private const float SquareTolerance = 0.0001f;

        // 카드 그림과 그 위에 줄여 얹는 집 그림 (원본 파일).
        private const string MapPicturesFolder = "Assets/_Project/Art/UI/Map/SPR_Map_";
        private const string VillageArtFolder = "Assets/_Project/Art/Painted/Village/";
        private const string HomeHouseSprite = "SPR_House_Home";
        private const string NeighborHouseSprite = "SPR_House_Pink";
        private const string HomeId = "Home";
        private const string VillageId = "Village";
        private const string PngExtension = ".png";

        // 지붕의 색으로 보는 범위 (색 성분마다, 0–255. 줄이면서 섞인 가장자리는 세지 않는다) 와, 그 색이 "있다"·"없다" 고 보는 픽셀 수.
        // 실측: 제 집의 지붕색은 7,000–9,500 px, 다른 집의 지붕색은 3 px 이하다 (630 × 219 의 카드).
        private const int RoofColorTolerance = 8;
        private const int MinRoofPixels = 2000;
        private const int MaxOtherRoofPixels = 200;
        private const byte Opaque = 255;

        [Test]
        public void Regions_MapData_IsComplete()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldDefinition>(WorldAssetPath);
            Assert.IsNotNull(world, "월드 정의가 없다: " + WorldAssetPath);
            Assert.Greater(world.RegionCount, 0, "지역이 없다");
            var cells = new HashSet<Vector2Int>();

            for (int i = 0; i < world.RegionCount; i++)
            {
                RegionDefinition region = world.GetRegion(i);
                Assert.IsNotNull(region, "월드의 지역 칸이 비었다: " + i);
                Assert.IsFalse(string.IsNullOrEmpty(region.NameKey), region.Id + " 의 이름 키가 없다");
                foreach (string code in TestStrings.LocaleCodes())
                {
                    Dictionary<string, string> texts = TestStrings.Texts(code);
                    Assert.IsTrue(texts.TryGetValue(region.NameKey, out string text) && !string.IsNullOrEmpty(text),
                        code + ": " + region.Id + " 의 이름이 표에 없다: " + region.NameKey);
                }

                Assert.IsNotNull(region.MapPicture, region.Id + " 의 지도 그림이 없다");
                Assert.IsTrue(cells.Add(region.MapCell), region.Id + " 의 지도 칸이 다른 지역과 겹친다: " + region.MapCell);

                Region instance = Object.Instantiate(region.Prefab);
                try
                {
                    Assert.IsTrue(instance.TryGetSpawnPosition(region.MapSpawnId, out _),
                        region.Id + " 에 지도의 도착 스폰이 없다: " + region.MapSpawnId);
                }
                finally
                {
                    Object.DestroyImmediate(instance.gameObject);
                }
            }
        }

        [Test]
        public void MapPictures_HomeShowsMyHouse_VillageKeepsTheNeighborHouse()
        {
            // 지붕은 두 집 그림에서 가장 넓은 한 색이다 (내 집은 고른 지붕색, 이웃집은 분홍).
            Color32 homeRoof = MostCommonOpaqueColor(ReadPng(VillageArtFolder + HomeHouseSprite + PngExtension));
            Color32 neighborRoof = MostCommonOpaqueColor(ReadPng(VillageArtFolder + NeighborHouseSprite + PngExtension));
            Assert.Greater(ColorDistance(homeRoof, neighborRoof), RoofColorTolerance * 2, "전제: 두 집의 지붕색이 갈린다");

            Color32[] home = ReadPng(MapPicturesFolder + HomeId + PngExtension);
            Assert.Greater(CountNear(home, homeRoof), MinRoofPixels, "집의 카드에 내 집의 지붕이 없다");
            Assert.Less(CountNear(home, neighborRoof), MaxOtherRoofPixels, "집의 카드에 이웃집의 지붕이 있다");

            Color32[] village = ReadPng(MapPicturesFolder + VillageId + PngExtension);
            Assert.Greater(CountNear(village, neighborRoof), MinRoofPixels, "마을의 카드에 이웃집의 지붕이 없다");
            Assert.Less(CountNear(village, homeRoof), MaxOtherRoofPixels, "마을의 카드에 내 집의 지붕이 있다");
        }

        [Test]
        public void PoseSets_Face_IsSquareInsideSprite()
        {
            string[] guids = AssetDatabase.FindAssets(PoseSetSearch, new[] { PoseSetFolder });
            Assert.AreEqual(PoseSetCount, guids.Length, "자세 모음의 수");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(path);
                Rect face = poses.Face;
                Assert.AreEqual(face.width, face.height, SquareTolerance, path + " 의 얼굴이 정사각형이 아니다");
                Assert.That(face.width, Is.InRange(MinFaceSize, MaxFaceSize), path + " 의 얼굴 크기");
                Assert.GreaterOrEqual(face.xMin, 0f, path + " 의 얼굴이 왼쪽으로 나간다");
                Assert.GreaterOrEqual(face.yMin, 0f, path + " 의 얼굴이 아래로 나간다");
                Assert.LessOrEqual(face.xMax, 1f, path + " 의 얼굴이 오른쪽으로 나간다");
                Assert.LessOrEqual(face.yMax, 1f, path + " 의 얼굴이 위로 나간다");
            }
        }

        private static int CountNear(Color32[] pixels, Color32 color)
        {
            int count = 0;
            foreach (Color32 pixel in pixels)
            {
                count += pixel.a == Opaque && ColorDistance(pixel, color) <= RoofColorTolerance ? 1 : 0;
            }

            return count;
        }

        // 색 성분마다의 차 가운데 가장 큰 것.
        private static int ColorDistance(Color32 a, Color32 b)
        {
            return Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        }

        private static Color32 MostCommonOpaqueColor(Color32[] pixels)
        {
            var counts = new Dictionary<int, int>();
            Color32 best = default;
            int bestCount = 0;
            foreach (Color32 pixel in pixels)
            {
                if (pixel.a != Opaque)
                {
                    continue;
                }

                int key = (pixel.r << 16) | (pixel.g << 8) | pixel.b;
                counts.TryGetValue(key, out int count);
                counts[key] = count + 1;
                if (count + 1 > bestCount)
                {
                    bestCount = count + 1;
                    best = pixel;
                }
            }

            return best;
        }

        // 압축되기 전의 원본 (에셋이 아니라 파일) 을 읽는다.
        private static Color32[] ReadPng(string assetPath)
        {
            Assert.IsTrue(File.Exists(assetPath), "그림이 없다: " + assetPath);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(assetPath)), "그림을 풀 수 없다: " + assetPath);
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
