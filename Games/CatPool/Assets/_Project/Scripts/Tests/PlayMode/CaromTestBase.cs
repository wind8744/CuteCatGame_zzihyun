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
            const int Looks = 4;
            const int Glances = 6;
            float travel = Carom.CaromFeel.TipTravel * Layout.PixelsPerPoint;
            for (int i = 0; i < Steps; i++)
            {
                finger += (wanted - Carom.Tip) * (travel * 0.4f);
                finger.y = Mathf.Max(finger.y, 1f);
                yield return Touch(TouchPhase.Moved, finger);
            }

            // 사람은 점을 보며 모자란 만큼의 반씩 더 간다. 몇 pt 를 가야 점이 얼마나 가는지는 모른다 (TipGrip 이 아래쪽을 줄일 때가 있다).
            for (int look = 0; look < Looks; look++)
            {
                Vector2 mean = Vector2.zero;
                for (int i = 0; i < Glances; i++)
                {
                    yield return Touch(TouchPhase.Moved, finger);
                    mean += (wanted - Carom.Tip) / Glances;
                }

                finger += mean * (travel * 0.5f);
                finger.y = Mathf.Max(finger.y, 1f);
            }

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

        /// <summary>그 연습이 되는 대로 손가락으로 친다: 가르친 것만 하고 당긴다.</summary>
        protected IEnumerator SolveLesson()
        {
            CaromLesson lesson = Round.Lesson;
            if (Round.CanUse(CaromControl.Seat)) yield return SitAt(lesson.AnswerSeat);
            if (Round.CanUse(CaromControl.Aim)) yield return AimTo(lesson.Answer.DirectionX, lesson.Answer.DirectionY);
            if (Round.CanUse(CaromControl.Tip)) yield return TipTo(new Vector2((float)lesson.Answer.TipX, (float)lesson.Answer.TipY) * 0.9f);
            double power = (lesson.Answer.Power + lesson.MostPower) * 0.5;
            yield return Pull(power);
            yield return LetGo(power);
        }

        /// <summary>그 연습을 처음 놓인 그대로 친다. 가르치는 것을 안 했으니 못 맞힌다.</summary>
        protected IEnumerator MissLesson()
        {
            double power = Round.CanUse(CaromControl.Power) && !Round.CanUse(CaromControl.Aim) ? 0.15 : 0.5;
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

        /// <summary>
        /// 지금 판에서 그런 결과가 나는 샷을 찾는다: 정말로 굴려 본다. 국면을 운에 맡기지 않으려는 시험이 쓴다.
        /// 손가락의 떨림이 결과를 바꾸지 않게 PlayExactly 로 친다.
        /// </summary>
        protected CaromShot FindShot(Func<CaromShot, CaromOutcome, bool> isWanted, string what)
        {
            const int Ways = 360;
            var trial = new CaromMatch(Round.Setup);
            foreach (double power in new[] { 0.5, 0.35, 0.65, 0.8, 0.2, 0.95, 0.12 })
            {
                for (int i = 0; i < Ways; i++)
                {
                    double angle = i * 2.0 * Math.PI / Ways;
                    CaromShot shot = CaromShot.Toward(Math.Sin(angle), Math.Cos(angle), power);
                    trial.CopyFrom(Round.Match);
                    trial.Shoot(shot);
                    if (isWanted(shot, trial.LastShot)) return shot;
                }
            }

            Assert.Fail("이 배치에는 그런 샷이 없다: " + what);
            return default;
        }

        /// <summary>칠판이 "조금 약했다" 고 말할 샷인가: 놓쳤고, 세기만 Feel 의 SoftMore 안에서 올리면 점수다.</summary>
        internal bool IsSoft(CaromShot shot, CaromOutcome outcome)
        {
            if (outcome.Miss != CaromMiss.NoBall && outcome.Miss != CaromMiss.OneBall && outcome.Miss != CaromMiss.FewCushions) return false;
            const int Steps = 3;
            var trial = new CaromTrial(Round.Setup);
            for (int i = 1; i <= Steps; i++)
            {
                if (trial.Scores(Round.Match, CaromShot.Toward(shot.DirectionX, shot.DirectionY, shot.Power * (1.0 + (double)Carom.CaromFeel.SoftMore * i / Steps), shot.TipX, shot.TipY))) return true;
            }

            return false;
        }

        /// <summary>손가락으로 겨누고 당점을 옮긴 뒤, 마지막에 그 샷 그대로 맞춰 친다: 같은 씨앗이면 늘 같은 판이다.</summary>
        protected IEnumerator PlayExactly(CaromShot shot)
        {
            yield return AimTo(shot.DirectionX, shot.DirectionY);
            if (!shot.IsCentre) yield return TipTo(new Vector2((float)shot.TipX, (float)shot.TipY));
            Snap(shot);
            yield return Wait(0.5f);
        }

        /// <summary>겨눔과 당점을 그 샷 그대로 맞춘다.</summary>
        protected void Snap(CaromShot shot)
        {
            Round.Aim(shot.DirectionX, shot.DirectionY);
            Carom.Hand.PutTip(new Vector2((float)shot.TipX, (float)shot.TipY));
        }

        /// <summary>눌러 보면 내가 잡을 공이 생기는 자리. 없으면 옮길 수 있는 아무 자리다.</summary>
        protected int SeatThatHolds()
        {
            int any = Round.Match.SeatOf(CaromPlay.Me);
            var trial = new CaromMatch(Round.Setup);
            for (int seat = 0; seat < Round.Setup.Table.SeatCount; seat++)
            {
                if (seat == Round.Match.SeatOf(CaromPlay.Me) || !Round.Match.CanSit(seat)) continue;
                any = seat;
                trial.CopyFrom(Round.Match);
                trial.Sit(seat);
                if (trial.HeldBy(CaromPlay.Me) != CaromBalls.None) return seat;
            }

            return any;
        }

        /// <summary>내 대신 정하는 눈. 가장 센 상대의 것이다.</summary>
        internal CaromBot MyMind() => CaromBot.Of(Carom.Hall.Rivals[Carom.Hall.Rivals.Count - 1].ToRival(), Round.Setup, Carom.Hall.NormalHand.ToHand());
    }
}
#endif
