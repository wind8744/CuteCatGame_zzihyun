#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.UI;
using CatGames.Core.Scenes;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// App Store 스크린샷의 바탕이 되는 실제 게임 화면 다섯을 두 언어와 애플이 받는 크기로 남긴다. 화면에는 아무것도 더하거나 빼지 않는다.
    /// 환경 변수 CATGOLF_STORE_DIR 이 없으면 건너뛴다. 띠 문구는 Art/Pipeline/golf/store_shots.py 가 얹는다. 쓰는 법은 Docs/CatGolf/store/README.md 에 있다.
    /// </summary>
    public sealed class StoreCaptureTests : ScreenTourBase
    {
        private const string DirVariable = "CATGOLF_STORE_DIR";

        // 프레임의 길이를 못 박아 언어와 크기가 달라도 같은 순간을 찍는다
        private const int FramesPerSecond = 60;
        private const float Settled = 0.6f;

        // 홀이 열리며 뜨는 조문 카드가 걷힐 때까지
        private const float UntilCardGone = 3.4f;
        private const float PounceLength = 12f;

        // 놓으면 들어가는 방향의 폭 (도). 네 마리가 있는 홀은 좋은 때가 좁다.
        private const float WideEnough = 12f;
        private const float NarrowEnough = 4f;

        private const int PounceHole = 7;
        private const int WaterHole = 10;
        private const int SunHole = 24;
        private const int LawnHole = 35;

        private string _folder;
        private SystemLanguage _language;
        private Vector2 _aim;

        [TearDown]
        public void RestoreFrameRate()
        {
            Time.captureFramerate = 0;
        }

        [UnityTest]
        public IEnumerator Capture_StoreScenes(
            [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.StoreSizes))] Vector2Int size)
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
            _language = language;
            Time.captureFramerate = FramesPerSecond;
            yield return ShowPounce(size);
            yield return ShowWater(size);
            yield return ShowSun(size);
            yield return ShowRulebook(size);
            yield return ShowLawn(size);
        }

        // 옆으로 달리는 복도라 고양이의 얼굴이 보인다. 위로 달리는 홀에서는 뒤통수만 보인다
        private IEnumerator ShowPounce(Vector2Int size)
        {
            yield return OpenHole(PounceHole, size);
            yield return Tap(HoleBot.RouteOf(PounceHole));
            yield return HoldPounce(WideEnough);
            yield return Save("1_pounce");
            yield return LetGo();
        }

        private IEnumerator ShowWater(Vector2Int size)
        {
            yield return OpenHole(WaterHole, size);
            yield return Tap(HoleBot.RouteOf(WaterHole));
            yield return HoldPounce(WideEnough);
            yield return LetGo();
            yield return WaitUntil(() => Stroke.Ball.AirTicks > 0 && Play.Field.IsOn(ZoneKind.Water, Stroke.Ball.X, Stroke.Ball.Y), "물 위의 공");
            yield return Save("2_water");
        }

        // 볕으로 굴린 공을 쫓다가 눕는다. 공은 저 혼자 굴러간다.
        private IEnumerator ShowSun(Vector2Int size)
        {
            yield return OpenHole(SunHole, size);
            yield return Tap((125.0, 8.2));
            yield return WaitUntil(() => Stroke.Cat.Mode == CatMode.Napping, "볕에 누운 고양이");
            yield return new WaitForSeconds(0.35f);
            Assert.IsTrue(Play.Session.IsRolling, "공은 아직 구른다");
            yield return Save("3_sun");
        }

        private IEnumerator ShowRulebook(Vector2Int size)
        {
            const int FirstRules = 4;

            // 창은 실제 시간으로 열리고 넘어간다
            Time.captureFramerate = 0;
            FillProgress(_language);
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            yield return UsePhone(size);
            yield return new WaitForSeconds(Settled);
            yield return TapButton("BookButton");
            var book = FindScreen<RulebookPanel>();
            yield return WaitUntil(() => book.Window.IsReady, "규칙서");
            book.Turn(FirstRules);
            yield return new WaitForSeconds(Settled);
            yield return Save("4_rulebook");
            Time.captureFramerate = FramesPerSecond;
        }

        private IEnumerator ShowLawn(Vector2Int size)
        {
            yield return OpenHole(LawnHole, size);

            // 왼쪽 아래의 까미와 모찌를 손가락의 표시가 덮지 않게 오른쪽에서 당긴다
            Middle = new Vector2(Phone.Width * 0.8f, Phone.Height * 0.28f);
            yield return Tap(HoleBot.RouteOf(LawnHole));
            yield return HoldPounce(NarrowEnough);
            yield return Save("5_lawn");
            yield return LetGo();
        }

        private IEnumerator OpenHole(int number, Vector2Int size)
        {
            ColdStart(_language);
            yield return LoadHole(number);
            yield return UsePhone(size);
            yield return new WaitForSeconds(UntilCardGone);
        }

        private IEnumerator Tap((double Degrees, double Range) route)
        {
            Vector2 pull = PullFor(route.Degrees, route.Range);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            yield return Touch(First, TouchPhase.Ended, pull);
        }

        // 덮칠 수 있을 때 누르고, 놓으면 들어가는 방향이 넉넉해지면 그쪽으로 당긴 채 둔다
        private IEnumerator HoldPounce(float width)
        {
            var bot = new HoleBot();
            yield return WaitUntil(() => Stroke.CanPounce, "닿는 거리");
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play) && bot.Width >= width, "좋은 때");
            _aim = -Toward(bot.Degrees) * PounceLength;
            yield return Touch(First, TouchPhase.Moved, _aim);
            yield return null;
            Assert.IsTrue(Play.IsPouncing, "좋은 때가 오지 않았다: 홀 " + Game.HoleNumber);
        }

        private IEnumerator LetGo()
        {
            yield return Touch(First, TouchPhase.Ended, _aim);
        }

        // 멈춘 채 두 프레임을 보내야 지금의 상태가 그려져 있다
        private IEnumerator Save(string name)
        {
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Phone.Fit();
            string code = _language == SystemLanguage.Korean ? "ko" : "en";
            Phone.SavePng(Path.Combine(_folder, code + "_" + Phone.Width + "x" + Phone.Height + "_" + name + ".png"));
            Time.timeScale = speed;
        }
    }
}
#endif
