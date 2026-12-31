#if UNITY_EDITOR || UNITY_STANDALONE
using System.IO;
using UnityEngine;
using CatGames.CatPool.View;
using CatGames.UI;

namespace CatGames.CatPool.Proto
{
    /// <summary>창이 없는 앱에서 폰의 화면(1170×2532)인 척한다: 카메라와 캔버스를 그림 한 장에 그리고, 그것을 파일로 남긴다.</summary>
    internal sealed class TalkPhone
    {
        private const int Width = 1170;
        private const int Height = 2532;
        private const float PixelsPerPoint = 3f;
        private const int SafeTop = 141;
        private const int SafeBottom = 102;

        // 필름 한 칸은 화면의 3분의 1, 한 장에 가로 4 세로 3
        private const int FrameWidth = Width / 3;
        private const int FrameHeight = Height / 3;
        private const int Columns = 4;
        private const int Rows = 3;

        private readonly RenderTexture _screen = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
        private readonly RenderTexture _half = new RenderTexture(FrameWidth * 2, FrameHeight * 2, 0);
        private readonly RenderTexture _small = new RenderTexture(FrameWidth, FrameHeight, 0);
        private Texture2D _sheet;
        private Camera _camera;
        private int _frames;
        private int _sheets;

        /// <summary>지금 씬의 카메라와 캔버스를 건다. 당구대가 없는 씬(타이틀)이면 table 은 null 이다. 캔버스의 크기는 다음 프레임에 정해지니 그때 Fit 을 부른다.</summary>
        public void Attach(GameTable table)
        {
            const float Near = 1f;
            const int InFront = 1000;
            _camera = Camera.main;
            _camera.targetTexture = _screen;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = Near;
                canvas.sortingOrder += InFront;
            }

            if (table != null) table.PointOverride = PixelsPerPoint;
        }

        public void Fit()
        {
            // SafeAreaFitter 는 여백을 진짜 화면의 크기에서 뺀 것으로 센다
            var safe = Rect.MinMaxRect(0f, SafeBottom, Screen.width, Screen.height - SafeTop);
            foreach (SafeAreaFitter fitter in Object.FindObjectsByType<SafeAreaFitter>()) fitter.Apply(safe);
        }

        /// <summary>지금 화면을 그대로 남긴다.</summary>
        public void Save(string path)
        {
            Draw();
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Read(_screen, picture, 0, 0);
            Write(picture, path);
        }

        public void StartFilm()
        {
            _frames = 0;
            _sheets = 0;
        }

        /// <summary>지금 화면을 필름의 다음 칸에 넣는다. 왼쪽 위에서 오른쪽으로, 그다음 줄로 간다. 한 장이 차면 파일로 쓴다.</summary>
        public void Shoot(string pathStart)
        {
            if (_sheet == null) _sheet = Blank();
            Draw();
            Graphics.Blit(_screen, _half);
            Graphics.Blit(_half, _small);
            int cell = _frames % (Columns * Rows);
            Read(_small, _sheet, cell % Columns * FrameWidth, (Rows - 1 - cell / Columns) * FrameHeight);
            _frames++;
            if (_frames % (Columns * Rows) == 0) Flush(pathStart);
        }

        /// <summary>남은 칸을 파일로 쓰고, 쓴 필름이 몇 장인지 준다.</summary>
        public int EndFilm(string pathStart)
        {
            if (_sheet != null) Flush(pathStart);
            return _sheets;
        }

        public static string SheetPath(string pathStart, int sheet) => pathStart + (sheet + 1) + ".png";

        private void Flush(string pathStart)
        {
            Write(_sheet, SheetPath(pathStart, _sheets++));
            _sheet = null;
        }

        private void Draw()
        {
            Canvas.ForceUpdateCanvases();
            _camera.Render();
        }

        private static Texture2D Blank()
        {
            var sheet = new Texture2D(FrameWidth * Columns, FrameHeight * Rows, TextureFormat.RGB24, false);
            sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            return sheet;
        }

        private static void Read(RenderTexture from, Texture2D to, int x, int y)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = from;
            to.ReadPixels(new Rect(0, 0, from.width, from.height), x, y);
            RenderTexture.active = previous;
        }

        private static void Write(Texture2D picture, string path)
        {
            picture.Apply();
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.Destroy(picture);
        }
    }
}
#endif
