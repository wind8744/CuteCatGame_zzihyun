using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 지금 그릴 공과 고양이: 앞 틱과 지금 틱 사이를 이은 자리다 (허브 §12).
    /// 느려진 동안에는 틱이 1초에 12번뿐이라, 이것이 없으면 가장 좋은 순간이 뚝뚝 끊긴다. 상태를 읽기만 한다.
    /// </summary>
    public readonly struct PlayPose
    {
        private PlayPose(Vector2 ball, float ballLift, Vector2 cat, float catLift, CatMode catMode, bool hasCatnip)
        {
            Ball = ball;
            BallLift = ballLift;
            Cat = cat;
            CatLift = catLift;
            CatMode = catMode;
            HasCatnip = hasCatnip;
        }

        public Vector2 Ball { get; }

        /// <summary>뜬 높이 (0–1). 가장 높을 때 1 이다.</summary>
        public float BallLift { get; }

        /// <summary>구르는 동안의 고양이. 공이 서 있을 때는 CatPlace 가 정한다.</summary>
        public Vector2 Cat { get; }
        public float CatLift { get; }
        public CatMode CatMode { get; }

        /// <summary>이번 타에 캣닢을 밟아 빠르다.</summary>
        public bool HasCatnip { get; }

        public static PlayPose Read(HolePlay play)
        {
            return Read(play.Session, play.Field.Tuning, play.Blend);
        }

        /// <summary>blend 는 앞 틱에서 지금 틱까지의 자리다 (0–1).</summary>
        public static PlayPose Read(HoleSession session, ShotTuning tuning, float blend)
        {
            Stroke stroke = session.Stroke;
            if (!session.IsRolling && !session.IsHoled) return new PlayPose(ToVector(session.BallX, session.BallY), 0f, default, 0f, CatMode.Waiting, false);

            int tick = stroke.CurrentTick;
            int before = Mathf.Max(0, tick - 1);
            ref readonly BallState from = ref stroke.BallAt(before);
            ref readonly BallState to = ref stroke.BallAt(tick);
            CatState catFrom = stroke.CatAt(before);
            CatState cat = stroke.CatAt(tick);

            // 상자로 들어가 다른 상자로 나오는 사이는 잇지 않는다: 방을 가로질러 날아가는 것으로 보인다
            bool isBallCarried = (to.Touch & BallTouch.Box) != 0;
            bool isCatCarried = catFrom.Mode == CatMode.InBox || cat.Mode == CatMode.InBox;
            Vector2 ball = isBallCarried ? ToVector(from.X, from.Y) : Vector2.Lerp(ToVector(from.X, from.Y), ToVector(to.X, to.Y), blend);
            Vector2 catPoint = isCatCarried ? ToVector(cat.X, cat.Y) : Vector2.Lerp(ToVector(catFrom.X, catFrom.Y), ToVector(cat.X, cat.Y), blend);

            float airTicks = SimClock.ToTicks(tuning.BatAirTime);
            float air = Mathf.Lerp(from.AirTicks, to.AirTicks, blend) / airTicks;
            float leap = stroke.HasPounced ? (before + blend - (stroke.ContactTick - stroke.LeapTicks)) / stroke.LeapTicks : 0f;
            return new PlayPose(ball, Arc(air), catPoint, Arc(leap), cat.Mode, session.IsRolling && cat.HasCatnip);
        }

        // 0 에서 떠서 1 에 내려앉는 포물선
        private static float Arc(float part)
        {
            const float Peak = 4f;
            return part > 0f && part < 1f ? Peak * part * (1f - part) : 0f;
        }

        private static Vector2 ToVector(double x, double y)
        {
            return new Vector2((float)x, (float)y);
        }
    }
}
