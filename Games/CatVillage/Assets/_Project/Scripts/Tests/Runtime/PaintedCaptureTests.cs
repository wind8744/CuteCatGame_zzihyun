#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 마을의 새 그림(M10b S4)과 플레이어 고양이(M10b S3)를 아틀라스로 그린 장면을 PNG 로 남긴다: 타일 이음매, 고양이와 나무·집의 앞뒤 (M10b S2).
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class PaintedCaptureTests : SceneTestBase
    {
        private const string VillageFolder = "Assets/_Project/Art/Painted/Village/";
        private const string HeroPath = "Packages/com.catgames.cats/Runtime/Art/Hero/SPR_CatHero_CheeseTabby_Stand.png";
        private const string FileName = "painted_scene_{0}.png";
        private const string FormatsFileName = "painted_formats.txt";
        private const int Width = 1334;
        private const int Height = 750;
        private const int AreaWidth = 16;
        private const int AreaHeight = 10;
        private const int SandRow = 3;
        private const int PondColumn = 12;
        private const int ActorOrder = 9;

        // 가로로 든 iPhone 의 세로 750 px 과 1290 px 에 11칸이 보일 때의 한 칸 픽셀.
        private static readonly int[] PixelsPerUnit = { 68, 117 };

        // 카메라를 픽셀 격자에서 어긋나게 둔다 (이음매가 가장 잘 보이는 경우).
        private static readonly Vector2 CameraCenter = new Vector2(7.37f, 5.63f);

        [UnityTest]
        public IEnumerator Capture_SavesVillageArtSceneWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            RenderRig.Require();
            Directory.CreateDirectory(directory);
            using (var rig = new RenderRig(Width, Height, 1f, CameraCenter, Color.magenta))
            {
                BuildGround(rig);

                // 나무 (5,5) 의 발 바로 위(뒤)에 고양이 하나, 바로 아래(앞)에 하나. 집 (9,6) 의 앞에 하나.
                Place(rig, VillageFolder + "SPR_Tree_Spring.png", new Vector2(5.5f, 5.5f));
                Place(rig, VillageFolder + "SPR_House_Pink.png", new Vector2(9.5f, 6.5f));
                Place(rig, HeroPath, new Vector2(5.2f, 5.8f));
                Place(rig, HeroPath, new Vector2(5.9f, 4.5f));
                Place(rig, HeroPath, new Vector2(8.7f, 5.5f));
                yield return null;

                // 그린 텍스처의 형식을 적는다 (활성 플랫폼이 iOS 면 아틀라스가 ASTC 다).
                var formats = new System.Text.StringBuilder();
                foreach (SpriteRenderer renderer in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())
                {
                    formats.AppendLine(renderer.name + ": " + renderer.sprite.texture.name + " " + renderer.sprite.texture.format);
                }

                Sprite tileSprite = AssetDatabase.LoadAssetAtPath<Tile>(VillageFolder + "TILE_GrassSpring.asset").sprite;
                formats.AppendLine("TILE_GrassSpring: " + tileSprite.texture.name + " " + tileSprite.texture.format);
                File.WriteAllText(Path.Combine(directory, FormatsFileName), formats.ToString());

                foreach (int pixelsPerUnit in PixelsPerUnit)
                {
                    rig.Zoom(Height / (2f * pixelsPerUnit));
                    string path = Path.Combine(directory, string.Format(FileName, pixelsPerUnit));
                    rig.Save(path);
                    Assert.IsTrue(File.Exists(path), path);
                }
            }
        }

        private static void BuildGround(RenderRig rig)
        {
            var meadow = AssetDatabase.LoadAssetAtPath<Tile>(VillageFolder + "TILE_GrassSpring.asset");
            var sand = AssetDatabase.LoadAssetAtPath<Tile>(VillageFolder + "TILE_Path.asset");
            var pond = AssetDatabase.LoadAssetAtPath<Tile>(VillageFolder + "TILE_Water.asset");
            var gridObject = rig.Own(new GameObject("Grid"));
            gridObject.AddComponent<Grid>();
            var tilemapObject = new GameObject("Ground");
            tilemapObject.transform.SetParent(gridObject.transform, false);
            var tilemap = tilemapObject.AddComponent<Tilemap>();
            tilemapObject.AddComponent<TilemapRenderer>();
            for (int y = 0; y < AreaHeight; y++)
            {
                for (int x = 0; x < AreaWidth; x++)
                {
                    Tile tile = y == SandRow ? sand : x >= PondColumn ? pond : meadow;
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }
        }

        private static void Place(RenderRig rig, string spritePath, Vector2 feet)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            Assert.IsNotNull(sprite, spritePath);
            var actor = rig.Own(new GameObject(sprite.name));
            actor.transform.position = feet;
            var renderer = actor.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = ActorOrder;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
        }
    }
}
#endif
