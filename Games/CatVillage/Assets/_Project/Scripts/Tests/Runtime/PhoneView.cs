using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 배치 화면(4:3)에서 폰 화면을 흉내 낸다 (M10d S6a). 메인 카메라를 폰 크기의 RenderTexture 에 그리고, 루트 오버레이 캔버스를 그 카메라 공간으로 바꿔
    /// CanvasScaler 가 폰 크기로 다시 잰다 (한 프레임 뒤). 노치 폰이면 Safe Area 의 여백을 SafeAreaFitter 에 넣는다.
    /// 화면 좌표는 RenderTexture 의 픽셀이다: 카메라의 WorldToScreenPoint 가 월드와 UI 를 같은 좌표로 준다. 끝나면 End 로 되돌린다.
    /// </summary>
    public sealed class PhoneView
    {
        /// <summary>가장 작은 폰 (iPhone SE 가로, 667 × 375 pt 의 2배).</summary>
        public const int SmallWidth = 1334;
        public const int SmallHeight = 750;

        /// <summary>가장 길쭉한 폰 (19.5:9, 844 × 390 pt 의 3배).</summary>
        public const int WideWidth = 2532;
        public const int WideHeight = 1170;

        /// <summary>노치 폰 가로의 Safe Area 여백 (pt 의 비율): 좌우 47, 아래 21 (홈 막대). HotbarLayoutTests 와 같은 값이다.</summary>
        public const float NotchSideRatio = 47f / 844f;
        public const float HomeBarRatio = 21f / 390f;

        private const float CanvasDistance = 1f;
        private const string HudCanvasName = "UI_Hud";

        // 캔버스의 가로세로 비가 폰과 같은지 볼 때의 오차.
        private const float AspectTolerance = 0.01f;

        private readonly Camera _camera;
        private readonly CameraFollow _follow;
        private readonly RenderTexture _texture;
        private readonly List<Canvas> _canvases = new List<Canvas>();

        private PhoneView(int width, int height)
        {
            Width = width;
            Height = height;
            _camera = Camera.main;
            Assert.IsNotNull(_camera, "메인 카메라가 없다");
            _follow = _camera.GetComponent<CameraFollow>();
            _texture = new RenderTexture(width, height, 24);
            _camera.targetTexture = _texture;

            Canvas[] all = Object.FindObjectsByType<Canvas>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].isRootCanvas && all[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    all[i].renderMode = RenderMode.ScreenSpaceCamera;
                    all[i].worldCamera = _camera;
                    all[i].planeDistance = CanvasDistance;
                    _canvases.Add(all[i]);
                }
            }
        }

        /// <summary>흉내 내는 화면의 픽셀 폭.</summary>
        public int Width { get; }

        /// <summary>흉내 내는 화면의 픽셀 높이.</summary>
        public int Height { get; }

        /// <summary>노치 여백을 넣었으면 그 Safe Area (화면 픽셀). 아니면 화면 전체.</summary>
        public Rect SafeArea { get; private set; }

        /// <summary>폰 화면으로 바꾼다. 돌려받은 뒤 Settle 을 기다린다.</summary>
        public static PhoneView Begin(int width, int height)
        {
            return new PhoneView(width, height);
        }

        /// <summary>한 프레임을 넘겨 캔버스가 폰 크기로 다시 재게 하고, 노치 폰이면 Safe Area 여백을 넣는다. 카메라를 대상에 바로 맞춘다.</summary>
        public IEnumerator Settle(bool hasNotch)
        {
            yield return null;
            float side = hasNotch ? Width * NotchSideRatio : 0f;
            float bottom = hasNotch ? Height * HomeBarRatio : 0f;
            SafeArea = new Rect(side, bottom, Width - side * 2f, Height - bottom);
            for (int i = 0; i < _canvases.Count; i++)
            {
                if (_canvases[i].TryGetComponent(out SafeAreaFitter fitter))
                {
                    // SafeAreaFitter 는 Screen 의 크기로 여백을 잰다. Screen 기준으로 같은 여백(픽셀)이 나오게 넘긴다.
                    fitter.Apply(new Rect(side, bottom, Screen.width - side * 2f, Screen.height - bottom));
                }
            }

            Canvas.ForceUpdateCanvases();
            ReportHudCorner();
            _follow.SnapToTarget();

            Rect canvas = ((RectTransform)HudScaler().transform).rect;
            Assert.AreEqual((float)Width / Height, canvas.width / canvas.height, AspectTolerance, "캔버스가 폰 화면비로 다시 재지 않았다");
        }

        /// <summary>월드의 점이 이 화면에서 찍히는 픽셀.</summary>
        public Vector2 ScreenPointOf(Vector3 world)
        {
            Vector3 point = _camera.WorldToScreenPoint(world);
            return new Vector2(point.x, point.y);
        }

        /// <summary>UI 의 누르는 영역(rect 를 raycastPadding 만큼 넓힌 것)이 이 화면에서 차지하는 픽셀 사각형.</summary>
        public Rect HitRectOf(Graphic graphic)
        {
            RectTransform rect = graphic.rectTransform;
            Vector4 padding = graphic.raycastPadding;
            Rect local = rect.rect;
            Vector2 min = CanvasPixel(rect, new Vector3(local.xMin + padding.x, local.yMin + padding.y, 0f));
            Vector2 max = CanvasPixel(rect, new Vector3(local.xMax - padding.z, local.yMax - padding.w, 0f));
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        /// <summary>그림(rect)이 이 화면에서 차지하는 픽셀 사각형.</summary>
        public Rect RectOf(RectTransform rect)
        {
            Rect local = rect.rect;
            Vector2 min = CanvasPixel(rect, new Vector3(local.xMin, local.yMin, 0f));
            Vector2 max = CanvasPixel(rect, new Vector3(local.xMax, local.yMax, 0f));
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        // UI 의 한 점(그 rect 의 로컬)이 화면의 몇 픽셀인가. 루트 캔버스 안의 비율로 잰다 (카메라 캔버스의 월드 자리는 카메라가 움직이면 한 박자 늦는다).
        private Vector2 CanvasPixel(RectTransform rect, Vector3 local)
        {
            var root = (RectTransform)rect.GetComponentInParent<Canvas>().rootCanvas.transform;
            Vector3 point = root.InverseTransformPoint(rect.TransformPoint(local));
            Rect area = root.rect;
            return new Vector2((point.x - area.xMin) / area.width * Width, (point.y - area.yMin) / area.height * Height);
        }

        /// <summary>HUD 캔버스의 단위 하나가 이 화면의 몇 픽셀인가.</summary>
        public float PixelsPerCanvasUnit()
        {
            CanvasScaler scaler = HudScaler();
            return scaler.GetComponent<Canvas>().scaleFactor;
        }

        /// <summary>카메라를 대상에 맞추고 이 화면을 PNG 로 남긴다.</summary>
        public void Save(string path)
        {
            _follow.SnapToTarget();
            SaveAsIs(path);
        }

        /// <summary>카메라를 옮기지 않고 지금 그대로의 화면을 PNG 로 남긴다 (카메라가 미끄러지는 중간을 찍을 때).</summary>
        public void SaveAsIs(string path)
        {
            Texture2D picture = Capture();
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.Destroy(picture);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        /// <summary>지금 그대로의 화면을 그려 돌려준다 (픽셀을 볼 때). 부른 쪽이 파괴한다.</summary>
        public Texture2D Capture()
        {
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            return picture;
        }

        /// <summary>조작 뭉치의 자리를 카메라에 바로 알린다 (프레임을 기다리지 않는다).</summary>
        public static void ReportHudCorner()
        {
            HudCornerReporter reporter = Object.FindAnyObjectByType<HudCornerReporter>();
            Assert.IsNotNull(reporter, "HUD 에 HudCornerReporter 가 없다. 월드 빌더를 다시 돌린다");
            reporter.ReportNow();
        }

        /// <summary>카메라와 캔버스를 되돌린다.</summary>
        public void End()
        {
            _camera.targetTexture = null;
            for (int i = 0; i < _canvases.Count; i++)
            {
                if (_canvases[i] != null)
                {
                    _canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                    _canvases[i].worldCamera = null;
                }
            }

            Canvas.ForceUpdateCanvases();
            ReportHudCorner();
            _follow.SnapToTarget();
            _texture.Release();
            Object.Destroy(_texture);
        }

        private CanvasScaler HudScaler()
        {
            for (int i = 0; i < _canvases.Count; i++)
            {
                if (_canvases[i].name == HudCanvasName && _canvases[i].TryGetComponent(out CanvasScaler scaler))
                {
                    return scaler;
                }
            }

            Assert.Fail("HUD 캔버스가 없다");
            return null;
        }
    }
}
