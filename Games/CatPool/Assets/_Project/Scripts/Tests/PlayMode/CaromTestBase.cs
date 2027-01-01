#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>진짜 Carom 씬의 판을 손가락으로 치는 테스트의 바탕. 손가락은 포켓볼의 시험과 같은 것이고 당점이 더 있다.</summary>
    public abstract class CaromTestBase : LayoutTestBase
    {
        internal CaromScene Carom { get; private set; }
        internal CaromScreen Opener { get; private set; }
        internal CaromPlay Round => Carom.Play;
        internal override TableLayout Layout => Carom.Layout;
        protected override (double X, double Y) Line => (Round.AimX, Round.AimY);

        protected override double ShareAt(float arm) => Carom.Hand.ShareAt(arm);

        protected override Vector2 CuePixel() => PixelOf(CaromBalls.OwnOf(Round.Match.Shooter));

        internal Vector2 PixelOf(int ball) => Layout.ToPixel(Round.Match.Balls.X(ball), Round.Match.Balls.Y(ball));

        /// <summary>그 화면에서 Carom 씬을 열고 모찌와의 판을 정한 씨앗으로 시작한다.</summary>
        protected IEnumerator OpenCarom(ulong seed = 7, int width = 1170, int height = 2532, bool isLeftHanded = false, int first = CaromPlay.Me)
        {
            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            yield return OpenOnPhone(SceneNames.Carom, width, height);
            Carom = Object.FindAnyObjectByType<CaromScene>();
            Opener = Object.FindAnyObjectByType<CaromScreen>();
            Opener.Open(seed, first);
            yield return null;
        }

        protected IEnumerator WaitForStage(CaromStage stage)
        {
            yield return WaitUntil(() => Round.Stage == stage, stage.ToString());
            yield return null;
        }

        /// <summary>내가 정할 것이 생기거나 판이 끝날 때까지.</summary>
        protected IEnumerator WaitForMyTurn()
        {
            yield return WaitUntil(() => Round.Stage == CaromStage.Aim || Round.Stage == CaromStage.Seat || Round.Stage == CaromStage.Over, "내 차례");
        }

        /// <summary>보기만 하는 때를 건너뛴다. 손가락을 많이 대 보는 시험이 쓴다.</summary>
        protected IEnumerator SkipToAim(ulong seed)
        {
            Opener.Open(seed, CaromPlay.Me);
            for (int i = 0; i < 10 && Round.Stage != CaromStage.Aim; i++) Round.Tick(1.0);
            Assert.AreEqual(CaromStage.Aim, Round.Stage);
            yield return null;
        }

        /// <summary>당점 단추에서 끌어 당점을 그리로 옮긴다. 큰 공의 점을 보며 모자란 만큼 더 가고, 멈춘 뒤 뗀다.</summary>
        protected IEnumerator TipTo(Vector2 wanted, float shake = 0f)
        {
            Vector2 finger = Carom.TipPlace.Button;
            yield return Touch(TouchPhase.Began, finger);
            Shake = shake;
            yield return Follow(finger, wanted);
            Shake = 0f;
        }

        /// <summary>당점 단추를 톡 해서 큰 공을 연다.</summary>
        protected IEnumerator OpenBigBall()
        {
            yield return Touch(TouchPhase.Began, Carom.TipPlace.Button);
            yield return Touch(TouchPhase.Ended, Carom.TipPlace.Button);
            Assert.IsTrue(Carom.IsTipOpen, "톡 해도 큰 공이 안 열린다");
        }

        /// <summary>열린 큰 공의 그 자리를 눌러 당점을 고른다.</summary>
        protected IEnumerator PickTip(Vector2 wanted, float shake = 0f)
        {
            TipLayout place = Carom.TipPlace;
            Vector2 finger = place.BigBall + wanted * place.EdgeOf(place.BigRadius);
            Shake = shake;
            yield return Touch(TouchPhase.Began, finger);
            yield return Follow(finger, wanted);
            Shake = 0f;
        }

        // 보이는 점이 맞을 때까지 손가락을 옮긴다
        private IEnumerator Follow(Vector2 finger, Vector2 wanted)
        {
            const int Steps = 24;
            const int Glances = 12;
            float travel = Carom.CaromFeel.TipTravel * Layout.PixelsPerPoint;
            for (int i = 0; i < Steps; i++)
            {
                finger += (wanted - Carom.Tip) * (travel * 0.4f);
                finger.y = Mathf.Max(finger.y, 1f);
                yield return Touch(TouchPhase.Moved, finger);
            }

            Vector2 mean = Vector2.zero;
            for (int i = 0; i < Glances; i++)
            {
                yield return Touch(TouchPhase.Moved, finger);
                mean += (wanted - Carom.Tip) / Glances;
            }

            finger += mean * travel;
            finger.y = Mathf.Max(finger.y, 1f);
            yield return Hold(finger);
            yield return Touch(TouchPhase.Ended, finger);
        }

        /// <summary>그 샷을 손가락으로 친다: 겨누고, 당점을 끌고, 당겼다 놓는다.</summary>
        protected IEnumerator PlayShot(CaromShot shot)
        {
            yield return AimTo(shot.DirectionX, shot.DirectionY);
            Assert.Less(Math.Abs(DegreesTo(shot.DirectionX, shot.DirectionY)), 0.05, "겨눔이 맞지 않는다");
            if (!shot.IsCentre) yield return TipTo(new Vector2((float)shot.TipX, (float)shot.TipY));
            double power = Math.Max(0.06, shot.Power);
            yield return Pull(power);
            yield return LetGo(power);
        }

        /// <summary>그 자리를 톡 한다.</summary>
        protected IEnumerator SitAt(int seat)
        {
            Vector2 pixel = Carom.Hand.SeatPixel(seat);
            yield return Touch(TouchPhase.Began, pixel);
            yield return Touch(TouchPhase.Ended, pixel);
        }

        /// <summary>내 대신 정하는 눈. 가장 센 상대의 것이다.</summary>
        internal CaromBot MyMind() => CaromBot.Of(Carom.Hall.Rivals[Carom.Hall.Rivals.Count - 1].ToRival(), Round.Setup, Carom.Hall.NormalHand.ToHand());
    }
}
#endif
