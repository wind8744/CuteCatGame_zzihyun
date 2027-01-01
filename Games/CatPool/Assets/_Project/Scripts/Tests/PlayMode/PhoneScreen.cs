#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using CatGames.CatPool.View;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 정한 크기의 기기 화면인 척한다: 카메라와 캔버스를 그 크기의 그림에 그리고, 안전 영역의 여백을 준다. 손가락의 자리도 그 그림의 픽셀이 된다.
    /// 여백은 상태 표시줄을 숨긴 기기의 것이다 (앱이 숨긴다).
    /// </summary>
    internal sealed class PhoneScreen
    {
        private const int DepthBits = 24;
        private const float CanvasDistance = 1f;

        // 월드의 그림들보다 앞
        private const int CanvasOrder = 1000;

        private readonly RenderTexture _texture;
        private readonly int _top;
        private readonly int _bottom;

        /// <param name="top">위의 여백 (픽셀).</param>
        /// <param name="bottom">아래의 여백 (픽셀).</param>
        public PhoneScreen(int width, int height, int top, int bottom)
        {
            Width = width;
            Height = height;
            _top = top;
            _bottom = bottom;
            _texture = new RenderTexture(width, height, DepthBits) { antiAliasing = 4 };
        }

        public int Width { get; }
        public int Height { get; }
        public Camera Camera { get; private set; }

        /// <summary>1 pt 의 픽셀 수. 안전 영역이 있는 폰만 3배 화면이다.</summary>
        public float PixelsPerPoint => Width == 1170 || Width == 1290 || Width == 1206 || Width == 1320 ? 3f : 2f;

        /// <summary>안전 영역 (픽셀, 왼쪽 아래에서).</summary>
        public Rect SafeArea => new Rect(0f, _bottom, Width, Height - _bottom - _top);

        /// <summary>보는 여섯 화면비: 홈 단추가 있는 폰, 보통 폰, 큰 폰, 태블릿, 나눈 화면, 가장 작은 화면.</summary>
        public static Vector2Int[] Sizes => new[]
        {
            new Vector2Int(750, 1334),
            new Vector2Int(1170, 2532),
            new Vector2Int(1290, 2796),
            new Vector2Int(2048, 2732),
            new Vector2Int(1640, 1760),
            new Vector2Int(640, 1136),
        };

        /// <summary>App Store 가 받는 크기 (2027-01-01 확인): iPhone 6.9형, 6.3형, iPad 13형.</summary>
        public static Vector2Int[] StoreSizes => new[]
        {
            new Vector2Int(1320, 2868),
            new Vector2Int(1206, 2622),
            new Vector2Int(2064, 2752),
        };

        public static PhoneScreen Of(int width, int height)
        {
            switch (width)
            {
                case 1170: return new PhoneScreen(width, height, 141, 102);
                case 1290: return new PhoneScreen(width, height, 177, 102);
                case 1206:
                case 1320: return new PhoneScreen(width, height, 186, 102);
                case 2064:
                case 2048:
                case 1640: return new PhoneScreen(width, height, 0, 40);
                default: return new PhoneScreen(width, height, 0, 0);
            }
        }

        /// <summary>지금 씬의 카메라와 캔버스를 이 화면에 건다. 씬을 새로 열 때마다 부른다.</summary>
        public void Attach()
        {
            Camera = Camera.main;
            Camera.targetTexture = _texture;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Camera;
                canvas.planeDistance = CanvasDistance;

                // 캔버스끼리의 앞뒤는 그대로 둔다
                if (canvas.sortingOrder < CanvasOrder) canvas.sortingOrder += CanvasOrder;
            }

            foreach (GameTable table in Object.FindObjectsByType<GameTable>()) table.PointOverride = PixelsPerPoint;
            foreach (CaromScene table in Object.FindObjectsByType<CaromScene>()) table.PointOverride = PixelsPerPoint;

            // 글자는 바뀐 배율로 다시 그려야 또렷하다
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)) text.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            Fit();
        }

        /// <summary>안전 영역을 다시 맞춘다. 캔버스의 크기가 정해진 뒤에 부른다.</summary>
        public void Fit()
        {
            // SafeAreaFitter 는 여백을 진짜 화면의 크기에서 뺀 것으로 센다
            var safe = Rect.MinMaxRect(0f, _bottom, Screen.width, Screen.height - _top);
            foreach (SafeAreaFitter fitter in Object.FindObjectsByType<SafeAreaFitter>()) fitter.Apply(safe);
        }

        public void SavePng(string path) => File.WriteAllBytes(path, Picture());

        /// <summary>지금 화면의 PNG.</summary>
        public byte[] Picture()
        {
            Canvas.ForceUpdateCanvases();
            Camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply();
            byte[] png = picture.EncodeToPNG();
            RenderTexture.active = previous;
            Object.Destroy(picture);
            return png;
        }

        public void Release()
        {
            if (Camera != null) Camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }
    }
}
#endif
