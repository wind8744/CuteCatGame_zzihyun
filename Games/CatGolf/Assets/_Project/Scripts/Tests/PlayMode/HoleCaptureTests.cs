#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 한 홀의 다섯 순간을 폰 세로 크기로 남긴다: 1 당기기 전, 2 당기는 중, 3 덮칠 수 있을 때, 4 덮치는 중, 5 홀인. 그리고 6 다시 하기 뒤.
    /// 환경 변수 CATGOLF_CAPTURE_DIR 이 없으면 건너뛴다. 화면을 그리므로 -nographics 없이 돌린다.
    /// </summary>
    public sealed class HoleCaptureTests : HoleSceneTestBase
    {
        private const string DirVariable = "CATGOLF_CAPTURE_DIR";
        private const int Width = 1170;
        private const int Height = 2532;
        private const int DepthBits = 24;
        private const float CanvasDistance = 1f;
        private const int Tries = 12;
        private const float PounceLength = 12f;
        private const float WideEnough = 15f;

        // 엄지가 처음 닿는 자리: 화면의 가운데 아래
        private const float ThumbHeight = 0.26f;

        private RenderTexture _texture;
        private Camera _camera;
        private string _folder;
        private int _number;

        [UnityTest]
        public IEnumerator Capture_Hole_KeyMoments([Values(1, 2, 3, 4, 6, 11, 20, 22, 36)] int number)
        {
            OpenFolder();
            _number = number;
            yield return LoadHole(number);
            UsePhoneScreen();
            yield return new WaitForSeconds(0.5f);
            yield return Save(1);

            (double degrees, double range) = HoleBot.RouteOf(number);
            Vector2 pull = PullFor(degrees, range);
            var bot = new HoleBot();
            for (int i = 0; i < Tries && !Play.Session.IsHoled; i++)
            {
                // 앞 판의 길이 그림에 섞이지 않게 홀을 새로 연다
                if (i > 0) Game.Open(Game.HoleNumber);
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                yield return Touch(First, TouchPhase.Moved, pull);
                if (i == 0)
                {
                    yield return new WaitForSeconds(0.5f);
                    yield return Save(2);
                }

                yield return Touch(First, TouchPhase.Ended, pull);
                yield return WaitUntil(() => !Play.Session.IsRolling || Stroke.CanPounce, "닿는 거리");
                yield return new WaitForSeconds(0.15f);
                yield return Save(3);
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                float width = i < Tries / 2 ? WideEnough : 1f;
                yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play) && bot.Width >= width, "좋은 때");
                Vector2 aim = -Toward(bot.Degrees) * PounceLength;
                yield return Touch(First, TouchPhase.Moved, aim);
                if (Play.IsPouncing) yield return Save(4);
                yield return Touch(First, TouchPhase.Ended, aim);
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(Play.Session.IsHoled);
            yield return new WaitForSeconds(0.2f);
            yield return Save(5);
            Runner.Restart();
            yield return new WaitForSeconds(0.8f);
            yield return Save(6);
        }

        /// <summary>타이틀 (두 언어)과 서른여섯 홀의 치기 전 모습. 도형이 빠진 장치와 넘치는 이름을 눈으로 찾는다.</summary>
        [UnityTest]
        public IEnumerator Capture_TitleAndEveryHole_AtRest([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            OpenFolder();
            ColdStart(language);
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            UsePhoneScreen();
            yield return SavePicture("title_" + language);
            _camera.targetTexture = null;
            yield return LoadHole(HoleNumbers.First);
            UsePhoneScreen();
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Game.Open(number);
                yield return null;
                yield return SavePicture("rest_" + language + "_" + number.ToString("00"));
            }
        }

        [TearDown]
        public void ReleaseTexture()
        {
            if (_texture == null) return;
            if (_camera != null) _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        private void OpenFolder()
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
        }

        // 카메라와 캔버스를 폰 크기의 그림에 그린다. 손가락의 자리도 그 그림의 픽셀로 준다.
        private void UsePhoneScreen()
        {
            _camera = Camera.main;
            if (_texture == null) _texture = new RenderTexture(Width, Height, DepthBits) { antiAliasing = 4 };
            _camera.targetTexture = _texture;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = CanvasDistance;
                canvas.sortingOrder = 100;
            }

            // 글자는 바뀐 배율로 다시 그려야 또렷하다
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>()) text.SetAllDirty();

            if (Runner != null) Runner.PixelsPerMillimeter = Height / PhoneHeight;
            Middle = new Vector2(Width * 0.5f, Height * ThumbHeight);
        }

        private IEnumerator Save(int moment)
        {
            yield return SavePicture("h" + _number + "_" + moment);
        }

        private IEnumerator SavePicture(string name)
        {
            // 멈춘 채 두 프레임을 보내야 지금의 상태가 그려져 있다
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
            Time.timeScale = speed;
        }
    }
}
#endif
