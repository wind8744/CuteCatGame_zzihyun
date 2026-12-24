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
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>
    /// 눈으로 볼 그림을 남긴다: 홀마다의 순간, 덮치는 순간의 연속, 여섯 화면비, 결과 띠와 일시정지, 두 언어의 모든 홀.
    /// 환경 변수 CATGOLF_CAPTURE_DIR 이 없으면 건너뛴다. 화면을 그리므로 -nographics 없이 돌린다.
    /// </summary>
    public sealed class HoleCaptureTests : HoleSceneTestBase
    {
        private const string DirVariable = "CATGOLF_CAPTURE_DIR";
        private const int Tries = 12;
        private const float PounceLength = 12f;
        private const float WideEnough = 15f;

        // 엄지가 처음 닿는 자리: 화면의 가운데 아래
        private const float ThumbHeight = 0.24f;
        private const int MotionFrames = 24;
        private const int LeapFrames = 8;

        private PhoneScreen _screen;
        private string _folder;
        private string _prefix;

        /// <summary>1 당기기 전, 2 당기는 중, 3 덮칠 수 있을 때, 4 덮치는 중, 5 홀인, 6 결과 띠, 7 다시 하기 뒤. 안내 손이 보이는 그대로다.</summary>
        [UnityTest]
        public IEnumerator Capture_Hole_KeyMoments([ValueSource(typeof(HoleBot), nameof(HoleBot.ShortHoles))] int number)
        {
            OpenFolder();
            _prefix = "h" + number + "_";
            yield return OpenPhoneHole(number, PhoneScreen.Of(1170, 2532));
            yield return new WaitForSeconds(0.9f);
            yield return Save("0_card");
            yield return new WaitForSeconds(1.8f);
            yield return Save("1");
            yield return PlayToHole(number, SavePounce);
            yield return new WaitForSeconds(0.25f);
            yield return Save("5");
            yield return new WaitForSeconds(1.5f);
            yield return Save("6");
            Runner.Restart();
            yield return new WaitForSeconds(0.8f);
            yield return Save("7");
        }

        /// <summary>놓은 때부터 친 공이 나갈 때까지 여덟 장.</summary>
        [UnityTest]
        public IEnumerator Capture_Leap_EightFrames([Values(2, 4)] int number)
        {
            OpenFolder();
            _prefix = "leap" + number + "_";
            yield return OpenPhoneHole(number, PhoneScreen.Of(1170, 2532));
            yield return new WaitForSeconds(1f);
            yield return PlayToHole(number, null, SaveLeap);
        }

        /// <summary>장치마다 덮치지 않은 톡 하나를 이어지는 그림으로 남긴다. 움직임과 효과가 읽히는지 눈으로 본다.</summary>
        [UnityTest]
        public IEnumerator Capture_Gimmick_InMotion([Values(7, 10, 11, 12, 19, 21, 22, 24, 28)] int number)
        {
            const float Step = 0.2f;
            OpenFolder();
            _prefix = "motion" + number.ToString("00") + "_";
            yield return OpenPhoneHole(number, PhoneScreen.Of(585, 1266));
            yield return new WaitForSeconds(1f);

            (double degrees, double range) = GimmickTapOf(number);
            Vector2 pull = PullFor(degrees, range);
            yield return Touch(First, TouchPhase.Began, Vector2.zero);
            yield return Touch(First, TouchPhase.Moved, pull);
            yield return Touch(First, TouchPhase.Ended, pull);
            for (int frame = 1; frame <= MotionFrames; frame++)
            {
                yield return Save(frame.ToString("00"));
                yield return new WaitForSeconds(Step);
            }
        }

        [UnityTest]
        public IEnumerator Capture_SixScreens([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
        {
            OpenFolder();
            _prefix = "screen_" + size.x + "x" + size.y + "_";
            yield return OpenPhoneHole(9, PhoneScreen.Of(size.x, size.y));
            yield return new WaitForSeconds(0.8f);
            yield return Save("h9_card");
            yield return new WaitForSeconds(1.8f);
            yield return Save("h9");
            foreach (int number in new[] { 18, 23, 27, 34, 35, 36 })
            {
                Game.Open(number);
                yield return new WaitForSeconds(3.2f);
                yield return Save("h" + number);
            }

            Game.Open(4);
            yield return new WaitForSeconds(2.5f);
            yield return PlayToHole(4, SavePounce);
            yield return new WaitForSeconds(1.8f);
            yield return Save("result");
            yield return TapButton("PauseButton");
            yield return Save("pause");
        }

        /// <summary>타이틀, 카드, 결과, 일시정지, 서른여섯 홀의 치기 전 모습. 빠진 그림과 넘치는 글을 눈으로 찾는다.</summary>
        [UnityTest]
        public IEnumerator Capture_TitleAndEveryHole_AtRest([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            OpenFolder();
            _prefix = language + "_";
            ColdStart(language);
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            _screen = PhoneScreen.Of(1170, 2532);
            _screen.Attach();
            yield return Save("title");
            _screen.Release();
            yield return OpenPhoneHole(HoleNumbers.First, PhoneScreen.Of(1170, 2532));
            yield return TapButton("PauseButton");
            yield return Save("pause");
            yield return TapButton("ResumeButton");
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                Game.Open(number);
                yield return new WaitForSeconds(0.7f);
                yield return Save("rest_" + number.ToString("00"));
            }
        }

        [TearDown]
        public void ReleaseTexture()
        {
            _screen?.Release();
            _screen = null;
        }

        private IEnumerator OpenPhoneHole(int number, PhoneScreen screen)
        {
            yield return LoadHole(number);
            _screen = screen;
            _screen.Attach();
            yield return null;
            _screen.Fit();
            Runner.PixelsPerMillimeter = screen.Height / PhoneHeight;
            Middle = new Vector2(screen.Width * 0.5f, screen.Height * ThumbHeight);
        }

        // 넣을 때까지 되풀이한다. 앞 판의 길이 그림에 섞이지 않게 홀을 새로 연다.
        private IEnumerator PlayToHole(int number, Func<IEnumerator> onAimed, Func<IEnumerator> onReleased = null)
        {
            (double degrees, double range) = HoleBot.RouteOf(number);
            Vector2 pull = PullFor(degrees, range);
            var bot = new HoleBot();
            for (int i = 0; i < Tries && !Play.Session.IsHoled; i++)
            {
                if (i > 0) Game.Open(Game.HoleNumber);
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                yield return Touch(First, TouchPhase.Moved, pull);
                if (i == 0)
                {
                    yield return new WaitForSeconds(0.5f);
                    yield return Save("2");
                }

                yield return Touch(First, TouchPhase.Ended, pull);
                yield return WaitUntil(() => !Play.Session.IsRolling || Stroke.CanPounce, "닿는 거리");
                yield return new WaitForSeconds(0.15f);
                if (Play.Session.IsRolling) yield return Save("3");
                yield return Touch(First, TouchPhase.Began, Vector2.zero);
                float width = i < Tries / 2 ? WideEnough : 1f;
                yield return WaitUntil(() => !Play.Session.IsRolling || bot.TryFind(Play) && bot.Width >= width, "좋은 때");
                Vector2 aim = -Toward(bot.Degrees) * PounceLength;
                yield return Touch(First, TouchPhase.Moved, aim);
                if (Play.IsPouncing && onAimed != null) yield return onAimed();
                bool isPouncing = Play.IsPouncing;
                yield return Touch(First, TouchPhase.Ended, aim);
                if (isPouncing && onReleased != null) yield return onReleased();
                yield return WaitUntil(() => !Play.Session.IsRolling, "공이 서기");
            }

            Assert.IsTrue(Play.Session.IsHoled);
        }

        // 물에 빠지고, 모래에 서고, 볕 쪽으로 가는 톡은 가장 나은 길이 아니라 따로 정한다
        private static (double Degrees, double Range) GimmickTapOf(int number)
        {
            switch (number)
            {
                case 10: return (90.0, 4.5);
                case 12: return (90.0, 5.0);
                case 24: return (125.0, 8.2);
                default: return HoleBot.RouteOf(number);
            }
        }

        private IEnumerator SavePounce()
        {
            yield return Save("4");
        }

        private IEnumerator SaveLeap()
        {
            // 0.2 s 의 도약, 닿은 멈춤, 튀어 나감
            const float Step = 0.05f;
            for (int frame = 1; frame <= LeapFrames; frame++)
            {
                yield return Save(frame.ToString());
                yield return new WaitForSeconds(Step);
            }
        }

        private void OpenFolder()
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
        }

        // 멈춘 채 두 프레임을 보내야 지금의 상태가 그려져 있다
        private IEnumerator Save(string name)
        {
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            _screen.Fit();
            _screen.SavePng(Path.Combine(_folder, _prefix + name + ".png"));
            Time.timeScale = speed;
        }
    }
}
#endif
