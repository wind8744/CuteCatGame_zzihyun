using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 타이틀과 결과 단추의 배치를 좁고 긴 폰, 작은 폰, iPad 의 크기에서 두 언어로 본다: 세이프에어리어 안, 44 pt 이상의 누르는 자리, 넘치지 않는 글자.
    /// CATMAKJA_CAPTURE_DIR 을 주면 같은 화면을 그림으로 남긴다.
    /// </summary>
    public sealed class LayoutTests : GameSceneTestBase
    {
        private const string DirVariable = "CATMAKJA_CAPTURE_DIR";
        private const float MinTouchPoints = 44f;
        private const float CanvasDistance = 1f;
        private const float EdgeTolerance = 0.5f;
        private const int DepthBits = 24;
        private const string HudCanvas = "UI_ProtoHud";

        private static readonly Device[] Devices =
        {
            new Device("iPhone", 1206, 2622, 3f, 62f, 34f),
            new Device("iPhoneSE", 750, 1334, 2f, 20f, 0f),
            new Device("iPad", 2064, 2752, 2f, 32f, 20f),
        };

        [UnityTest]
        public IEnumerator Title_OnEveryDevice_FitsSafeAreaInBothLanguages()
        {
            yield return BootToTitle();
            foreach (string locale in new[] { Korean, English })
            {
                yield return Tap(LanguageButtonPrefix + locale);
                Assert.AreEqual(locale, LocaleCode);
                foreach (Device device in Devices)
                {
                    yield return Check(device, "title", locale, TitleCanvas);
                }
            }
        }

        [UnityTest]
        public IEnumerator Result_OnEveryDevice_ButtonsStayClearOfCardAndThumbs()
        {
            foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
            {
                yield return Relaunch(language);
                yield return BootToTitle();
                yield return TouchStart();
                yield return PlayToResult();
                foreach (Device device in Devices)
                {
                    yield return Check(device, "result", LocaleCode, ResultCanvas, HudCanvas);
                }
            }
        }

        // 첫 캔버스의 배치를 본다. 나머지는 함께 그리고, 첫 캔버스의 단추가 그 위의 것과 겹치지 않는지만 본다.
        private static IEnumerator Check(Device device, string screen, string locale, params string[] canvasNames)
        {
            Camera camera = Camera.main;
            Canvas[] canvases = Array.ConvertAll(canvasNames, name => Find(name).GetComponent<Canvas>());
            Canvas canvas = canvases[0];
            var texture = new RenderTexture(device.Width, device.Height, DepthBits);
            camera.targetTexture = texture;

            // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다. 카메라 공간으로 바꾸면 배율도 그 크기로 다시 잰다.
            foreach (Canvas each in canvases)
            {
                each.renderMode = RenderMode.ScreenSpaceCamera;
                each.worldCamera = camera;
                each.planeDistance = CanvasDistance;
            }

            yield return null;

            // SafeAreaFitter 는 Screen 의 크기로 여백을 잰다. 그 기준으로 같은 여백(픽셀)이 나오게 넘긴다.
            float top = device.TopPoints * device.Scale;
            float bottom = device.BottomPoints * device.Scale;
            foreach (Canvas each in canvases)
            {
                each.GetComponent<SafeAreaFitter>().Apply(new Rect(0f, bottom, Screen.width, Screen.height - top - bottom));
            }

            Canvas.ForceUpdateCanvases();

            string where = device.Name + " " + locale + " ";
            var safe = new Rect(0f, bottom, device.Width, device.Height - top - bottom);
            foreach (Graphic graphic in canvas.GetComponentsInChildren<Graphic>())
            {
                Rect rect = PixelRect(graphic.rectTransform, camera);
                Assert.GreaterOrEqual(rect.xMin, safe.xMin - EdgeTolerance, where + graphic.name + " 이 왼쪽으로 넘쳤다");
                Assert.LessOrEqual(rect.xMax, safe.xMax + EdgeTolerance, where + graphic.name + " 이 오른쪽으로 넘쳤다");
                Assert.GreaterOrEqual(rect.yMin, safe.yMin - EdgeTolerance, where + graphic.name + " 이 아래로 넘쳤다");
                Assert.LessOrEqual(rect.yMax, safe.yMax + EdgeTolerance, where + graphic.name + " 이 위로 넘쳤다");
            }

            foreach (Button button in canvas.GetComponentsInChildren<Button>())
            {
                Rect rect = PixelRect((RectTransform)button.transform, camera);
                Assert.GreaterOrEqual(Mathf.Min(rect.width, rect.height) / device.Scale, MinTouchPoints, where + button.name + " 이 누르기에 작다");
                if (canvases.Length == 1) continue;
                foreach (string other in new[] { HudCanvas + "/ResultCard", HudCanvas + "/StickBase", ShoveButton })
                {
                    Assert.IsFalse(rect.Overlaps(PixelRect((RectTransform)Find(other).transform, camera)), where + button.name + " 이 겹쳤다: " + other);
                }
            }

            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();
                Vector2 size = text.GetRenderedValues(true);
                Assert.LessOrEqual(size.x, text.rectTransform.rect.width + EdgeTolerance, where + text.text + " 이 상자보다 넓다");
                Assert.LessOrEqual(size.y, text.rectTransform.rect.height + EdgeTolerance, where + text.text + " 이 상자보다 높다");
            }

            string dir = Environment.GetEnvironmentVariable(DirVariable);
            if (!string.IsNullOrEmpty(dir)) Save(camera, texture, dir, screen + "_" + device.Name + "_" + locale + ".png");

            foreach (Canvas each in canvases) each.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = null;
            texture.Release();
            Object.Destroy(texture);
            yield return null;
            foreach (Canvas each in canvases) each.GetComponent<SafeAreaFitter>().Apply(new Rect(0f, 0f, Screen.width, Screen.height));
            Canvas.ForceUpdateCanvases();
        }

        private static Rect PixelRect(RectTransform rect, Camera camera)
        {
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min));
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void Save(Camera camera, RenderTexture texture, string dir, string file)
        {
            Directory.CreateDirectory(dir);
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(Path.Combine(dir, file), picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
        }

        /// <summary>흉내 내는 기기: 픽셀 크기, pt 당 픽셀, 위아래의 세이프에어리어 여백 (pt).</summary>
        private readonly struct Device
        {
            public Device(string name, int width, int height, float scale, float topPoints, float bottomPoints)
            {
                Name = name;
                Width = width;
                Height = height;
                Scale = scale;
                TopPoints = topPoints;
                BottomPoints = bottomPoints;
            }

            public string Name { get; }
            public int Width { get; }
            public int Height { get; }
            public float Scale { get; }
            public float TopPoints { get; }
            public float BottomPoints { get; }
        }
    }
}
