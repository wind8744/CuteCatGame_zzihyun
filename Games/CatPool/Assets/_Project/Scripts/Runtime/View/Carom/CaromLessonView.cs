using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 옆 당구대의 연습의 귀띔 (M2 §5.8, 포켓볼의 LessonView 와 같은 짜임). 가만히 있으면 앞발 하나가 그 연습이 가르치는 손짓을 해 보인다: 선 돌리기, 당점 끌기, 방석 톡 하기, 그리고 당기기.
    /// 이미 한 것은 건너뛴다. 잠긴 것을 만지면 바로 나온다. 겨눔을 배우는 연습에서는 몇 번 못 맞히면 칠 방향이 점으로 보인다.
    /// </summary>
    internal sealed class CaromLessonView
    {
        /// <summary>이만큼 못 맞히면 칠 방향이 보인다.</summary>
        public const int TriesToAim = 3;

        private const int Dots = 7;
        private const float DotStep = 0.055f;
        private const float DotSize = 0.02f;
        private const float DotAlpha = 0.75f;
        private const float RingSize = 0.2f;

        // 손짓 한 바퀴 (초)
        private const float IdleSeconds = 1.6f;
        private const float TeachSeconds = 1.3f;
        private const float MoveSeconds = 0.5f;
        private const float PullSeconds = 1f;
        private const float RestSeconds = 0.9f;
        private const float CoachRadius = 0.27f;
        private const float CoachSize = 0.15f;
        private const float CoachAlpha = 0.9f;
        private const float Pressed = 0.85f;

        // 당점은 그쪽으로 반을 넘으면 된다 (CaromLesson.Answer)
        private const float EnoughTip = 0.5f;

        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _paw;
        private readonly CaromLesson _lesson;
        private float _idle;

        public CaromLessonView(SpritePen pen, PoolShapesAsset shapes, CatLooksAsset.Look mine, CaromLesson lesson)
        {
            _lesson = lesson;
            _dots = pen.AddMany("HintDot", shapes.Disc, ViewOrder.Ghost, PoolPalette.Lamp, Dots);
            _ring = pen.Add("HintSeat", shapes.RingInk, ViewOrder.SeatFace, PoolPalette.Lamp);
            _paw = pen.Add("CoachPaw", mine.Palm, ViewOrder.Coach, mine.Tint);
            SpritePen.Show(_ring, false);
            SpritePen.Show(_paw, false);
        }

        /// <summary>지금 앞발이 손짓을 하고 있나.</summary>
        public bool IsCoaching { get; private set; }

        /// <summary>칠 방향의 점이 보이나.</summary>
        public bool IsAimShown { get; private set; }

        /// <summary>기다리지 않고 손짓을 보인다.</summary>
        public void Hurry()
        {
            _idle = IdleSeconds;
        }

        public void Draw(CaromPlay play, CaromTableHand hand, TipLayout place, TableLayout layout, RailSpot spot, float pulse, float seconds)
        {
            bool isAiming = play.Stage == CaromStage.Aim;
            CaromBalls balls = play.Match.Balls;
            int own = CaromBalls.OwnOf(CaromPlay.Me);
            var cue = new Vector2((float)balls.X(own), (float)balls.Y(own));
            var answer = new Vector2((float)_lesson.Answer.DirectionX, (float)_lesson.Answer.DirectionY);
            IsAimShown = isAiming && play.Tries >= TriesToAim && Teaches(CaromControl.Aim);
            for (int i = 0; i < Dots; i++)
            {
                SpritePen.Show(_dots[i], IsAimShown);
                if (!IsAimShown) continue;
                SpritePen.Put(_dots[i], cue + answer * (DotStep * (i + 1.5f)), DotSize);
                SpritePen.Fade(_dots[i], DotAlpha);
            }

            bool isSeatShown = isAiming && play.Tries > 0 && play.CanMoveTo(_lesson.AnswerSeat);
            SpritePen.Show(_ring, isSeatShown);
            if (isSeatShown) SpritePen.Put(_ring, spot.Pillow(_lesson.AnswerSeat), RingSize * spot.Scale * (1f + 0.1f * pulse));

            if (!isAiming || (hand.IsTouched && !hand.IsRefused)) _idle = 0f;
            else if (!hand.IsTouched) _idle += seconds;
            IsCoaching = _idle > IdleSeconds && !hand.IsTouched;
            SpritePen.Show(_paw, IsCoaching);
            if (IsCoaching) Coach(play, hand, place, layout, spot, cue, answer);
        }

        private bool Teaches(CaromControl control) => (_lesson.Controls & control) != 0;

        // 가르치는 손짓, 띠로 가기, 당기기, 쉬기. 가르치는 것을 벌써 했으면 당기기만 한다.
        private void Coach(CaromPlay play, CaromTableHand hand, TipLayout place, TableLayout layout, RailSpot spot, Vector2 cue, Vector2 answer)
        {
            bool isTaught = !IsTurnLeft(play, answer) && !IsTipLeft(hand) && !play.CanMoveTo(_lesson.AnswerSeat);
            float teach = isTaught ? 0f : TeachSeconds + MoveSeconds;
            float time = Mathf.Repeat(_idle - IdleSeconds, teach + PullSeconds + RestSeconds);
            Vector2 knob = layout.ToTable(layout.KnobAt(0f));
            Vector2 at;
            float size = CoachSize;
            float alpha = 1f;
            if (time < teach - MoveSeconds)
            {
                at = TeachAt(time / TeachSeconds, play, place, layout, spot, cue, answer, ref size);
            }
            else if (time < teach)
            {
                at = Vector2.Lerp(TeachAt(1f, play, place, layout, spot, cue, answer, ref size), knob, Mathf.SmoothStep(0f, 1f, (time - TeachSeconds) / MoveSeconds));
                size = CoachSize;
            }
            else
            {
                float pulled = Mathf.SmoothStep(0f, 1f, (time - teach) / PullSeconds);
                float power = ((float)_lesson.Answer.Power + (float)_lesson.MostPower) * 0.5f;
                at = layout.ToTable(layout.KnobAt(power * pulled));
                alpha = Mathf.Clamp01(1f - (time - teach - PullSeconds) / RestSeconds * 2f);
            }

            SpritePen.Put(_paw, at, size);
            SpritePen.Fade(_paw, alpha * CoachAlpha);
        }

        private bool IsTurnLeft(CaromPlay play, Vector2 answer)
        {
            const float NearDegrees = 3f;
            return Teaches(CaromControl.Aim) && Mathf.Abs(DegreesTo(play, answer)) > NearDegrees;
        }

        private bool IsTipLeft(CaromTableHand hand)
        {
            return Teaches(CaromControl.Tip) && Vector2.Dot(hand.Tip, new Vector2((float)_lesson.Answer.TipX, (float)_lesson.Answer.TipY)) < EnoughTip;
        }

        private Vector2 TeachAt(float share, CaromPlay play, TipLayout place, TableLayout layout, RailSpot spot, Vector2 cue, Vector2 answer, ref float size)
        {
            float eased = Mathf.SmoothStep(0f, 1f, share);
            if (Teaches(CaromControl.Seat))
            {
                // 내 고양이에서 그 방석으로 가서 톡 한다
                const float Arrive = 0.7f;
                if (share > Arrive) size *= Pressed;
                return Vector2.Lerp(spot.Pillow(play.SeatOf(CaromPlay.Me)), spot.Pillow(_lesson.AnswerSeat), Mathf.SmoothStep(0f, 1f, share / Arrive));
            }

            if (Teaches(CaromControl.Tip))
            {
                size *= Pressed;
                var tip = new Vector2((float)_lesson.Answer.TipX, (float)_lesson.Answer.TipY);
                return layout.ToTable(place.Button + tip * (eased * place.Travel));
            }

            // 손가락은 선보다 더 많이 돈다 (Feel 의 TurnShare)
            const float FingerShare = 2.5f;
            float aimed = Mathf.Atan2((float)play.AimY, (float)play.AimX) * Mathf.Rad2Deg;
            return cue + (Vector2)(Quaternion.Euler(0f, 0f, aimed + DegreesTo(play, answer) * FingerShare * eased) * Vector2.right) * CoachRadius;
        }

        private static float DegreesTo(CaromPlay play, Vector2 answer)
        {
            return Vector2.SignedAngle(new Vector2((float)play.AimX, (float)play.AimY), answer);
        }
    }
}
