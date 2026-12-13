using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 마을 전체를 계절 넷 × 낮·밤으로, 같은 그림을 쓰는 농장·목장을, 그리고 나무 뒤에 선 고양이를 가까이서 PNG 로 남긴다 (M10b S4 그림 교체 전후 비교).
    /// 카메라를 잠시 지역 전체(또는 한 칸 둘레)에 맞춰 직접 그린다. 사람이 볼 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class VillageArtCaptureTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const int Noon = 720;
        private const int LateEvening = 1320;

        // 마을 전체를 찍을 때 한 유닛(한 칸)이 차지하는 픽셀.
        private const int WholePixelsPerUnit = 60;

        // 가까이 찍을 때의 화면 반 높이(유닛)와 크기.
        private const float CloseHalfHeight = 1.8f;
        private const int CloseSize = 720;

        // 오른쪽 아래 나무 바로 위 풀 칸. 그 아래 (35, 3) 은 바로 위가 걷는 칸이라 덤불이다 (M10b S4c, 지도는 S4h).
        // 왼쪽 아래 구석은 S4h 에 숲이 되었다.
        private readonly Vector2Int _behindTree = new Vector2Int(35, 4);

        [UnityTest]
        public IEnumerator Capture_VillageSeasonsDayAndNight_SavesWhenRequested()
        {
            string directory = RequireDirectory();
            yield return LoadGameFrozen();

            int[] days = { 1, PlayModeTestHelpers.FirstSummerDay, PlayModeTestHelpers.FirstAutumnDay, PlayModeTestHelpers.FirstWinterDay };
            string[] names = { "spring", "summer", "autumn", "winter" };
            for (int i = 0; i < days.Length; i++)
            {
                Cycle.SetTime(days[i], Noon);
                yield return null;
                RenderWholeRegion(Path.Combine(directory, "village_" + names[i] + "_day.png"));

                Cycle.SetTime(days[i], LateEvening);
                yield return null;
                RenderWholeRegion(Path.Combine(directory, "village_" + names[i] + "_night.png"));
            }
        }

        [UnityTest]
        public IEnumerator Capture_FarmAndRanch_SavesWhenRequested()
        {
            string directory = RequireDirectory();
            yield return LoadGameFrozen();
            Cycle.SetTime(1, Noon);

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo("Farm", "FromVillage"), "Farm 으로 옮기지 못했다");
            yield return null;
            RenderWholeRegion(Path.Combine(directory, "farm_spring_day.png"));

            Assert.IsTrue(World.WarpTo("Ranch", "FromFarm"), "Ranch 로 옮기지 못했다");
            yield return null;
            RenderWholeRegion(Path.Combine(directory, "ranch_spring_day.png"));
        }

        [UnityTest]
        public IEnumerator Capture_CatBehindTree_SavesWhenRequested()
        {
            string directory = RequireDirectory();
            yield return LoadGameOnDay(true, 1, Noon, VillageRegionId, _behindTree, null, null, null);
            yield return null;

            Region region = World.CurrentRegion;
            Vector3 center = region.CellToWorld(_behindTree);
            Render(Path.Combine(directory, "village_cat_behind_tree.png"), center, CloseHalfHeight, CloseSize, CloseSize);

            // 아래 가장자리 숲 전체를 같은 배율로 띠 모양으로 찍는다.
            Bounds bounds = region.WorldBounds;
            float stripHalfHeight = CloseHalfHeight;
            int stripWidth = Mathf.RoundToInt(bounds.size.x / (stripHalfHeight * 2f) * CloseSize);
            var stripCenter = new Vector3(bounds.center.x, center.y, center.z);
            Render(Path.Combine(directory, "village_bottom_edge.png"), stripCenter, stripHalfHeight, stripWidth, CloseSize);
        }

        private static string RequireDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private void RenderWholeRegion(string path)
        {
            Bounds bounds = World.CurrentRegion.WorldBounds;

            // 위 가장자리의 나무가 솟는 곳까지 한 칸을 더 찍는다.
            bounds.Expand(new Vector3(0f, 2f, 0f));
            int width = Mathf.RoundToInt(bounds.size.x * WholePixelsPerUnit);
            int height = Mathf.RoundToInt(bounds.size.y * WholePixelsPerUnit);
            Render(path, bounds.center, bounds.size.y * 0.5f, width, height);
        }

        // 카메라를 잠시 그 자리·크기로 옮겨 그리고 되돌린다. 따라가기는 그동안 끈다.
        private static void Render(string path, Vector3 center, float halfHeight, int width, int height)
        {
            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            Vector3 position = camera.transform.position;
            float size = camera.orthographicSize;
            follow.enabled = false;

            var renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previousActive = RenderTexture.active;
            camera.transform.position = new Vector3(center.x, center.y, position.z);
            camera.orthographicSize = halfHeight;
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            camera.transform.position = position;
            camera.orthographicSize = size;
            follow.enabled = true;
            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
