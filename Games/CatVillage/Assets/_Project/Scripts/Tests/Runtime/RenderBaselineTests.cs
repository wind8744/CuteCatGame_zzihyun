using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 마을 한 장면(낮, HUD 포함)의 드로우콜과 텍스처 메모리를 재어 파일로 남긴다 (M10b 그림 교체 전후의 기준선).
    /// 사람이 수치를 비교할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class RenderBaselineTests : SceneTestBase
    {
        private const string FileName = "render_baseline.txt";
        private const int NoonDay = 1;
        private const int NoonMinute = 720;

        // 재기 전에 그리는 프레임 수. 첫 프레임의 셰이더 준비와 지역 생성이 섞이지 않게 몇 번 그린다.
        private const int WarmupRenders = 3;
        private const int BytesPerKilobyte = 1024;
        private const string ProbeFileName = "catvillage_render_baseline_probe.png";

        [UnityTest]
        public IEnumerator Baseline_WritesVillageDrawCallsAndTextureMemoryWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 기준선 측정을 건너뛴다");
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }

            Directory.CreateDirectory(directory);
            yield return LoadGameFrozen();
            Cycle.SetTime(NoonDay, NoonMinute);
            yield return null;

            var report = new StringBuilder();
            report.AppendLine("region " + World.CurrentRegion.name + ", " + PlayModeTestHelpers.CaptureWidth + "x" + PlayModeTestHelpers.CaptureHeight + ", 1일째 12:00");

#if UNITY_EDITOR
            // 배치 모드에서는 Render 범주의 ProfilerRecorder("Draw Calls Count")가 0 을 돌려준다 (실측). 에디터의 렌더 통계를 읽는다.
            yield return Measure(report, "world", false);
            yield return Measure(report, "world + HUD", true);
#else
            Assert.Ignore("렌더 통계는 에디터에서만 읽는다");
#endif

            AppendTextures(report);
            File.WriteAllText(Path.Combine(directory, FileName), report.ToString());
            TestContext.WriteLine(report.ToString());
        }

        /// <summary>다 넓힌 밭이 다 자란 작물로 찬 화면의 드로우콜: 지금의 정렬 (타일마다) 과 전의 정렬 (고양이 아래의 한 덩이) 을 견준다 (M10f 고침 6).</summary>
        [UnityTest]
        public IEnumerator FullField_WritesDrawCallsWithAndWithoutTheCropDepthWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 기준선 측정을 건너뛴다");
            }

            var plots = new List<string>();
            string[] crops = { "Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage" };
            for (int i = 0; i < 40; i++)
            {
                plots.Add(PlayModeTestHelpers.PlotJson(PlayModeTestHelpers.FarmRegionId, 5 + i % 10, 9 + i / 10, crops[i % crops.Length], 5, 0));
            }

            yield return LoadGameWithFarm(
                true, PlayModeTestHelpers.FarmRegionId, new Vector2Int(9, 10), PlayModeTestHelpers.FarmLevelJson(2, 0, plots.ToArray()), null);
            Cycle.SetTime(NoonDay, NoonMinute);
            yield return null;
            var report = new StringBuilder();
#if UNITY_EDITOR
            yield return Measure(report, "full field, crops sorted per tile", false);
            yield return Measure(report, "full field, crops sorted per tile + HUD", true);
            foreach (TilemapRenderer layer in World.CurrentRegion.GetComponentsInChildren<TilemapRenderer>())
            {
                if (layer.name == "FarmCrops")
                {
                    layer.mode = TilemapRenderer.Mode.Chunk;
                    layer.sortingOrder = 3;
                }
            }

            yield return Measure(report, "full field, crops in one sheet below the cats", false);
#endif
            File.WriteAllText(Path.Combine(directory, "render_field.txt"), report.ToString());
            TestContext.WriteLine(report.ToString());
        }

        /// <summary>첫날의 세 화면 (농장의 밭 앞, 농장 집 앞, 집 안) 의 드로우콜과 텍스처를 남긴다 (M10g 그림 교체의 전후).</summary>
        [UnityTest]
        public IEnumerator FirstDay_WritesFarmHouseAndHomeWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 기준선 측정을 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            var report = new StringBuilder();
#if UNITY_EDITOR
            string plots = PlayModeTestHelpers.FarmLevelJson(
                0,
                0,
                PlayModeTestHelpers.PlotJson(PlayModeTestHelpers.FarmRegionId, 5, 11, "Catnip", 5, 0),
                PlayModeTestHelpers.PlotJson(PlayModeTestHelpers.FarmRegionId, 6, 11, "Catnip", 5, 0));
            foreach (KeyValuePair<string, Vector2Int> place in new[]
            {
                new KeyValuePair<string, Vector2Int>("farm field", new Vector2Int(4, 11)),
                new KeyValuePair<string, Vector2Int>("farm house", new Vector2Int(22, 2)),
            })
            {
                yield return LoadGameWithFarm(true, PlayModeTestHelpers.FarmRegionId, place.Value, plots, null);
                Cycle.SetTime(NoonDay, NoonMinute);
                yield return null;
                yield return Measure(report, place.Key, false);
                yield return Measure(report, place.Key + " + HUD", true);
            }

            AppendTextures(report);
            yield return LoadHome(true, new Vector2Int(4, 1), null);
            yield return Measure(report, "home", false);
            yield return Measure(report, "home + HUD", true);
            AppendTextures(report);
#endif
            File.WriteAllText(Path.Combine(directory, "render_firstday.txt"), report.ToString());
            TestContext.WriteLine(report.ToString());
        }

        /// <summary>기본 가구 여덟을 놓은 집과, 거기서 핫바를 펼친 화면의 드로우콜과 텍스처를 남긴다 (M10h 그림 교체의 전후).</summary>
        [UnityTest]
        public IEnumerator FurnishedHome_WritesDrawCallsAndTexturesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 기준선 측정을 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string[] items = PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.FurnitureTab);
            var pieces = new string[items.Length];
            var slots = new string[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                // 두 줄로 놓는다 (문과 시설의 앞은 비워 두는 칸이다).
                pieces[i] = PlayModeTestHelpers.PieceJson(items[i], 2 + i % 4, 3 - i / 4);
                slots[i] = PlayModeTestHelpers.SlotJson(items[i], 1);
            }

            var report = new StringBuilder();
#if UNITY_EDITOR
            yield return LoadHome(
                true, new Vector2Int(6, 4), PlayModeTestHelpers.InventoryJson(0, slots),
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0, pieces));
            Assert.AreEqual(items.Length, Decor.PieceCount, "잴 방에 가구가 다 놓이지 않았다");
            yield return Measure(report, "home, eight pieces", false);
            yield return Measure(report, "home, eight pieces + HUD", true);
            ExpandHotbar();
            yield return Measure(report, "home, eight pieces + HUD, bag open", true);
            AppendTextures(report);
            Hotbar.Collapse();
#endif
            File.WriteAllText(Path.Combine(directory, "render_furniture.txt"), report.ToString());
            TestContext.WriteLine(report.ToString());
        }

        /// <summary>넓힌 집에 가구 스물다섯을 전부 놓은 방과, 거기서 기념 가구와 축제 가구가 든 핫바를 펼친 화면의 드로우콜과 텍스처를 남긴다 (M10i 그림 교체의 전후).</summary>
        [UnityTest]
        public IEnumerator FullyFurnishedHome_WritesDrawCallsAndTexturesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 기준선 측정을 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string[] pieces = RewardFurnitureCaptureTests.EveryPieceJson();
            string[] carried = RewardFurnitureCaptureTests.RewardIds();
            Array.Resize(ref carried, PlayModeTestHelpers.BagSlotCount);
            var report = new StringBuilder();
#if UNITY_EDITOR
            yield return LoadHome(
                true, new Vector2Int(6, 3), PlayModeTestHelpers.InventoryJson(0, RewardFurnitureCaptureTests.Slots(carried)),
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(1, pieces));
            Assert.AreEqual(pieces.Length, Decor.PieceCount, "잴 방에 가구가 다 놓이지 않았다");
            yield return Measure(report, "large home, every piece", false);
            yield return Measure(report, "large home, every piece + HUD", true);
            ExpandHotbar();
            yield return Measure(report, "large home, every piece + HUD, bag open", true);
            AppendTextures(report);
            Hotbar.Collapse();
#endif
            File.WriteAllText(Path.Combine(directory, "render_rewards.txt"), report.ToString());
            TestContext.WriteLine(report.ToString());
        }

#if UNITY_EDITOR
        // Capture 와 같은 길로 몇 번 그린 뒤 마지막 한 번의 통계를 적는다. 배치 모드에는 게임 뷰가 없어 카메라를 직접 그린다.
        private static IEnumerator Measure(StringBuilder report, string label, bool includeUi)
        {
            string path = Path.Combine(Path.GetTempPath(), ProbeFileName);
            for (int i = 0; i < WarmupRenders; i++)
            {
                PlayModeTestHelpers.Capture(path, includeUi);
                yield return null;
            }

            report.AppendLine(label + ": draw calls " + UnityEditor.UnityStats.drawCalls + ", setpass " + UnityEditor.UnityStats.setPassCalls
                + ", triangles " + UnityEditor.UnityStats.triangles);
            File.Delete(path);
        }
#endif

        // 장면이 쓰는 텍스처를 모아 메모리를 더한다. 같은 텍스처(아틀라스)는 한 번만 센다.
        private static void AppendTextures(StringBuilder report)
        {
            var world = new HashSet<Texture>();
            foreach (SpriteRenderer renderer in Object.FindObjectsByType<SpriteRenderer>())
            {
                if (renderer.sprite != null)
                {
                    world.Add(renderer.sprite.texture);
                }
            }

            foreach (Tilemap tilemap in Object.FindObjectsByType<Tilemap>())
            {
                // 바깥 지역의 지형 층은 칸의 뜻만 갖고 그려지지 않는다 (M10b S4). 그리는 층의 텍스처만 센다.
                if (!tilemap.TryGetComponent(out TilemapRenderer tilemapRenderer) || !tilemapRenderer.enabled)
                {
                    continue;
                }

                int count = tilemap.GetUsedSpritesCount();
                var used = new Sprite[count];
                tilemap.GetUsedSpritesNonAlloc(used);
                for (int i = 0; i < used.Length; i++)
                {
                    if (used[i] != null)
                    {
                        world.Add(used[i].texture);
                    }
                }
            }

            var ui = new HashSet<Texture>();
            foreach (Graphic graphic in Object.FindObjectsByType<Graphic>())
            {
                if (graphic is TMP_Text)
                {
                    continue;
                }

                if (graphic.mainTexture != null)
                {
                    ui.Add(graphic.mainTexture);
                }
            }

            var fonts = new HashSet<Texture>();
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (text.font == null)
                {
                    continue;
                }

                foreach (Texture2D atlas in text.font.atlasTextures)
                {
                    if (atlas != null)
                    {
                        fonts.Add(atlas);
                    }
                }
            }

            AppendGroup(report, "world (sprite·tilemap)", world);
            AppendGroup(report, "ui (image)", ui);
            AppendGroup(report, "fonts (TMP atlas)", fonts);
        }

        private static void AppendGroup(StringBuilder report, string label, HashSet<Texture> textures)
        {
            long total = 0L;
            var sizes = new List<string>();
            foreach (Texture texture in textures)
            {
                long bytes = Profiler.GetRuntimeMemorySizeLong(texture);
                total += bytes;
                string format = texture is Texture2D texture2D ? texture2D.format.ToString() : texture.GetType().Name;
                sizes.Add(texture.name + " " + texture.width + "x" + texture.height + " " + format);
            }

            sizes.Sort(StringComparer.Ordinal);
            report.AppendLine(label + ": " + textures.Count + " textures, " + (total / BytesPerKilobyte).ToString(CultureInfo.InvariantCulture) + " KB (editor runtime size)");
            foreach (string line in sizes)
            {
                report.AppendLine("  " + line);
            }
        }
    }
}
