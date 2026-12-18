using System.Collections.Generic;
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
    }
}
