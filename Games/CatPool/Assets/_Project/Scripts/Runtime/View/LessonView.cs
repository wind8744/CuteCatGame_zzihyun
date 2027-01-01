using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 한 수의 귀띔 (허브 §9). 세 번 못 풀면 앉을 구멍에 고리가, 여섯 번이면 거기 앉았을 때 칠 방향이 옅게 보인다. 자리를 묻지 않는 문제는 세 번에 방향이 보인다. 고리는 다른 데 앉아 겨누는 동안에도 남아 힌트가 더 있음을 알린다. 맨 처음의 문제에서는 가만히 있으면 앞발 하나가 돌리고 당기는 손짓을 해 보인다: 글로 된 설명을 대신한다.
    /// </summary>
    internal sealed class LessonView
    {
        /// <summary>이만큼 못 풀면 앉을 구멍이, 칠 방향이 보인다.</summary>
        public const int TriesToSeat = 3;
        public const int TriesToAim = 6;

        /// <summary>이 문제에서 칠 방향이 보이기까지 못 푸는 수. 자리를 묻지 않으면 고리로 알려 줄 것이 없으므로 방향이 그때 나온다.</summary>
        public static int TriesToAimOf(OneShot problem) => problem.AsksSeat ? TriesToAim : TriesToSeat;

        /// <summary>앞발이 손짓을 가르치는 문제.</summary>
        public const int CoachedProblem = 1;

        private const int Dots = 7;
        private const float DotStep = 0.055f;
        private const float DotSize = 0.02f;
        private const float DotAlpha = 0.75f;
        private const float RingSize = 0.25f;

        // 손짓 한 바퀴: 돌리고, 띠로 가서 당기고, 놓는다 (초)
        private const float IdleSeconds = 1.6f;
        private const float TurnSeconds = 1.4f;
        private const float MoveSeconds = 0.5f;
        private const float PullSeconds = 1f;
        private const float RestSeconds = 0.9f;
        private const float CoachRadius = 0.27f;
        private const float CoachSize = 0.15f;
        private const float CoachAlpha = 0.9f;

        private readonly SpriteRenderer[] _dots;
        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _paw;
        private float _idle;

        public LessonView(SpritePen pen, PoolShapesAsset shapes, CatLooksAsset.Look mine)
        {
            _dots = pen.AddMany("HintDot", shapes.Disc, ViewOrder.Ghost, PoolPalette.Lamp, Dots);
            _ring = pen.Add("HintSeat", shapes.RingInk, ViewOrder.HintSeat, PoolPalette.Lamp);
            _paw = pen.Add("CoachPaw", mine.Palm, ViewOrder.Coach, mine.Tint);
            SpritePen.Show(_ring, false);
            SpritePen.Show(_paw, false);
        }

        /// <summary>지금 앞발이 손짓을 하고 있나.</summary>
        public bool IsCoaching { get; private set; }

        /// <param name="tries">이 문제를 못 푼 수.</param>
        /// <param name="isTouched">손가락이 닿아 있다.</param>
        public void Draw(MatchPlay play, TableLayout layout, int tries, bool isTouched, float pulse, float seconds)
        {
            OneShot problem = play.Problem;
            bool isSeatShown = problem.AsksSeat && tries >= TriesToSeat && (play.Stage == PlayStage.Seat || play.Stage == PlayStage.Aim);
            SpritePen.Show(_ring, isSeatShown);
            if (isSeatShown)
            {
                ref readonly Pocket hole = ref play.Setup.Table.PocketAt(problem.AnswerSeat);
                SpritePen.Put(_ring, new Vector2((float)hole.X, (float)hole.Y), RingSize * (1f + 0.1f * pulse));
            }

            // 다른 자리에 앉았으면 그 방향은 답이 아니다
            bool isAimShown = play.Stage == PlayStage.Aim && tries >= TriesToAimOf(problem) && play.SeatOf(MatchPlay.Me) == problem.AnswerSeat;
            var cue = new Vector2((float)play.Match.Balls.X(BallSet.Cue), (float)play.Match.Balls.Y(BallSet.Cue));
            var answer = new Vector2((float)problem.AnswerX, (float)problem.AnswerY).normalized;
            for (int i = 0; i < Dots; i++)
            {
                SpritePen.Show(_dots[i], isAimShown);
                if (!isAimShown) continue;
                SpritePen.Put(_dots[i], cue + answer * (DotStep * (i + 1.5f)), DotSize);
                SpritePen.Fade(_dots[i], DotAlpha);
            }

            bool isWaiting = play.Stage == PlayStage.Aim && !isTouched && problem.Number == CoachedProblem;
            _idle = isWaiting ? _idle + seconds : 0f;
            IsCoaching = _idle > IdleSeconds;
            SpritePen.Show(_paw, IsCoaching);
            if (IsCoaching) Coach(play, layout, cue, answer, (float)problem.AnswerPower);
        }

        // 선을 답 쪽으로 돌리는 손짓, 띠를 당기는 손짓. 벌써 답 쪽이면 당기기만 한다.
        private void Coach(MatchPlay play, TableLayout layout, Vector2 cue, Vector2 answer, float power)
        {
            const float NearDegrees = 1f;
            float aimed = Mathf.Atan2((float)play.AimY, (float)play.AimX) * Mathf.Rad2Deg;
            float off = Mathf.DeltaAngle(aimed, Mathf.Atan2(answer.y, answer.x) * Mathf.Rad2Deg);
            float turn = Mathf.Abs(off) > NearDegrees ? TurnSeconds + MoveSeconds : 0f;
            float time = Mathf.Repeat(_idle - IdleSeconds, turn + PullSeconds + RestSeconds);
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            Vector2 knob = layout.ToTable(layout.KnobAt(0f));

            // 손가락은 선보다 더 많이 돈다 (Feel 의 TurnShare)
            const float FingerShare = 2.5f;
            Vector2 At(float share) => cue + (Vector2)(Quaternion.Euler(0f, 0f, aimed + off * FingerShare * share) * Vector2.right) * CoachRadius;
            Vector2 place;
            float alpha = 1f;
            if (time < turn - MoveSeconds)
            {
                place = At(Mathf.SmoothStep(0f, 1f, time / TurnSeconds));
            }
            else if (time < turn)
            {
                place = Vector2.Lerp(At(1f), knob, Mathf.SmoothStep(0f, 1f, (time - TurnSeconds) / MoveSeconds));
            }
            else
            {
                float pulled = Mathf.SmoothStep(0f, 1f, (time - turn) / PullSeconds);
                place = layout.ToTable(layout.KnobAt(power * pulled));
                alpha = Mathf.Clamp01(1f - (time - turn - PullSeconds) / RestSeconds * 2f);
            }

            SpritePen.Put(_paw, place, CoachSize);
            SpritePen.Fade(_paw, alpha * CoachAlpha);
        }
    }
}
