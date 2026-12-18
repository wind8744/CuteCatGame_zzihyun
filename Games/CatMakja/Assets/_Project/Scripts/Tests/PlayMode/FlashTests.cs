using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 광과민 안전 (M1 §4): 경기 하나를 처음부터 결과까지 그려, 화면의 큰 조각이 1초에 세 번 넘게 번쩍이지 않는가.
    /// 잣대는 WCAG 2.3.1 의 일반 번쩍임이다: 상대 밝기가 0.1 넘게 오르내리고 어두운 쪽이 0.8 아래면 한 번의 오르내림으로 친다.
    /// </summary>
    public sealed class FlashTests : GameSceneTestBase
    {
        private const int Width = 90;
        private const int Height = 192;
        private const int Columns = 3;
        private const int Rows = 4;
        private const int SamplesPerSecond = 30;
        private const int MaxSamples = SamplesPerSecond * 240;
        private const int MaxFlashesPerSecond = 3;
        private const float FlashStep = 0.1f;
        private const float DarkLimit = 0.8f;
        private const int DepthBits = 24;

        [UnityTest]
        public IEnumerator Match_FromCardToResult_NeverFlashesALargeArea()
        {
            yield return BootToTitle();
            yield return TouchStart();
            MatchRunner match = Match;
            match.enabled = false;
            Camera camera = Camera.main;
            var texture = new RenderTexture(Width, Height, DepthBits);
            camera.targetTexture = texture;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                canvas.sortingOrder += 20000;
            }

            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var watchers = new FlashCounter[Columns * Rows];
            for (int i = 0; i < watchers.Length; i++) watchers[i] = new FlashCounter();
            int samples = 0;
            int afterResult = SamplesPerSecond * 4;
            while (samples < MaxSamples && afterResult > 0)
            {
                for (int i = 0; i < 60 / SamplesPerSecond; i++) match.Advance(Frame, ScriptedPlayer.Think(match.Director));
                if (match.Director.Stage == MatchStage.Result) afterResult--;
                yield return null;
                camera.Render();
                RenderTexture.active = texture;
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                RenderTexture.active = null;
                Color32[] pixels = picture.GetPixels32();
                for (int i = 0; i < watchers.Length; i++) watchers[i].Add(samples, Luminance(pixels, i % Columns, i / Columns));
                samples++;
            }

            camera.targetTexture = null;
            texture.Release();
            Object.Destroy(texture);
            Object.Destroy(picture);
            Assert.AreEqual(MatchStage.Result, match.Director.Stage, "전제: 결과까지 그렸다");
            int most = 0;
            float widest = 0f;
            foreach (FlashCounter watcher in watchers)
            {
                most = Mathf.Max(most, watcher.MostPerSecond);
                widest = Mathf.Max(widest, watcher.Highest - watcher.Lowest);
            }

            TestContext.WriteLine("그린 장면 " + samples + ", 한 조각이 1초에 가장 많이 번쩍인 수 " + most + ", 가장 큰 밝기 차 " + widest.ToString("0.00"));
            Assert.Greater(widest, 0f, "전제: 화면이 그려졌다");
            Assert.LessOrEqual(most, MaxFlashesPerSecond);
        }

        [Test]
        public void FlashCounter_OnAStrobe_CountsIt()
        {
            // 재는 것이 늘 0 을 내지 않는지 본다: 1초에 다섯 번 번쩍이는 화면
            var counter = new FlashCounter();
            for (int i = 0; i < SamplesPerSecond * 2; i++) counter.Add(i, i / 3 % 2 == 0 ? 0.2f : 0.7f);
            Assert.Greater(counter.MostPerSecond, MaxFlashesPerSecond);
        }

        private static float Luminance(Color32[] pixels, int column, int row)
        {
            const int BlockWidth = Width / Columns;
            const int BlockHeight = Height / Rows;
            float sum = 0f;
            for (int y = row * BlockHeight; y < (row + 1) * BlockHeight; y++)
            {
                for (int x = column * BlockWidth; x < (column + 1) * BlockWidth; x++)
                {
                    Color linear = ((Color)pixels[y * Width + x]).linear;
                    sum += 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
                }
            }

            return sum / (BlockWidth * BlockHeight);
        }

        /// <summary>한 조각의 밝기가 크게 꺾인 때를 적어, 1초 안에 든 오르내림의 쌍을 센다.</summary>
        private sealed class FlashCounter
        {
            private readonly Queue<int> _turns = new Queue<int>();
            private float _extreme = -1f;
            private int _direction;

            public int MostPerSecond { get; private set; }
            public float Lowest { get; private set; } = 1f;
            public float Highest { get; private set; }

            public void Add(int sample, float luminance)
            {
                Lowest = Mathf.Min(Lowest, luminance);
                Highest = Mathf.Max(Highest, luminance);
                if (_extreme < 0f) _extreme = luminance;
                float change = luminance - _extreme;
                int direction = change > 0f ? 1 : -1;
                if (direction == _direction)
                {
                    // 가던 쪽으로 더 갔다
                    _extreme = luminance;
                }
                else if (Mathf.Abs(change) >= FlashStep && Mathf.Min(luminance, _extreme) < DarkLimit)
                {
                    _direction = direction;
                    _extreme = luminance;
                    _turns.Enqueue(sample);
                }

                while (_turns.Count > 0 && _turns.Peek() <= sample - SamplesPerSecond) _turns.Dequeue();
                MostPerSecond = Mathf.Max(MostPerSecond, _turns.Count / 2);
            }
        }
    }
}
