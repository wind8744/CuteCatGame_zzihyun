using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 두 고양이의 고개가 어디로 가나 (허브 §13). 겨누면 노리는 공, 끝 구름에 앞발 호에 들락 말락 하는 공이 있으면 둘 다 그 공, 정적에는 저마다 가까운 공,
    /// 툭 하면 떨어지는 공을 끝까지 내려다보고 딴 데를 본다. 흰 공을 떨어뜨린 고양이는 내려다본 뒤 나를 한 번 본다. 아무것도 정하지 않는다.
    /// </summary>
    internal sealed class GazeView
    {
        private const float Full = 1f;
        private const float Half = 0.5f;
        private const float Down = -0.8f;
        private const float AfterSeconds = 0.6f;

        private readonly MatchSetup _setup;
        private readonly Vector2[] _before;
        private readonly CatGaze[] _gazes = new CatGaze[PoolMatch.Sides];
        private readonly float[] _after = new float[PoolMatch.Sides];
        private readonly bool[] _isCue = new bool[PoolMatch.Sides];
        private int _teetering = BallSet.None;

        public GazeView(MatchSetup setup)
        {
            _setup = setup;
            _before = new Vector2[setup.BallCount];
        }

        /// <summary>앞발이 막 공을 떨어뜨렸다.</summary>
        public void Drop(int side, int ball)
        {
            _after[side] = AfterSeconds;
            _isCue[side] = ball == BallSet.Cue;
        }

        /// <summary>멎어 가며 어느 앞발의 끝에 들락 말락 하는 공이 있나.</summary>
        public bool IsTeetering => _teetering != BallSet.None;

        public CatGaze Of(int side) => _gazes[side];

        public void Draw(MatchPlay play, float seconds)
        {
            FindTeetering(play, seconds);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                bool isTapping = play.Stage == PlayStage.Tap && play.TapSide == side;
                if (!isTapping) _after[side] -= seconds;
                _gazes[side] = Look(play, side, isTapping);
            }
        }

        private CatGaze Look(MatchPlay play, int side, bool isTapping)
        {
            Vector2 hole = HoleOf(play, side);
            if (isTapping)
            {
                bool isDropped = !play.IsTapInVain && !play.IsBallShown(play.TapBall);
                return isDropped ? new CatGaze(hole, Down) : LookAt(play, play.TapBall, Full);
            }

            if (_after[side] > 0f) return LookAway(hole, side);
            switch (play.Stage)
            {
                case PlayStage.Aim:
                case PlayStage.RivalAim:
                    float crane = play.Turn == side ? Full : Half;
                    return play.Preview.Hit == ShotEventKind.Ball ? LookAt(play, play.Preview.HitIndex, crane) : new CatGaze(new Vector2((float)play.Preview.GhostX, (float)play.Preview.GhostY), crane);
                case PlayStage.Roll:
                    return _teetering != BallSet.None ? LookAt(play, _teetering, Full) : play.IsBallShown(BallSet.Cue) ? LookAt(play, BallSet.Cue, 0f) : default;
                case PlayStage.Hush:
                    int nearest = Nearest(play, hole);
                    return nearest != BallSet.None ? LookAt(play, nearest, Half) : default;
                case PlayStage.Tap:
                    return play.IsBallShown(play.TapBall) ? LookAt(play, play.TapBall, Half) : default;
                case PlayStage.RivalThink:
                case PlayStage.Seat:
                    return side == MatchPlay.Rival && play.TryGetLook(out int ball, out _) && ball != BallSet.None ? LookAt(play, ball, Half) : default;
                default:
                    return default;
            }
        }

        // 시치미를 뗀다: 당구대의 바깥을 본다. 흰 공이었으면 고개를 들고 똑바로 나를 본다.
        private CatGaze LookAway(Vector2 hole, int side)
        {
            const float Far = 0.35f;
            if (_isCue[side]) return new CatGaze(hole, Full);
            float outward = hole.x < (float)_setup.Table.Width * 0.5f ? -1f : 1f;
            return new CatGaze(hole + Vector2.right * (outward * Far), 0f);
        }

        // 멎어 가며 어느 앞발의 끝에 들락 말락 하는 공
        private void FindTeetering(MatchPlay play, float seconds)
        {
            const float Slow = 0.3f;
            const float Stopped = 0.002f;
            const float Margin = 0.05f;
            _teetering = BallSet.None;
            float least = Margin;
            for (int ball = 0; ball < _before.Length; ball++)
            {
                if (!play.IsBallShown(ball)) continue;
                Vector2 place = PlaceOf(play, ball);
                float speed = seconds > 0f ? (place - _before[ball]).magnitude / seconds : 0f;
                _before[ball] = place;
                if (play.Stage != PlayStage.Roll || speed > Slow || speed < Stopped) continue;
                for (int side = 0; side < PoolMatch.Sides; side++)
                {
                    float off = Mathf.Abs((place - HoleOf(play, side)).magnitude - (float)_setup.ReachOf(side));
                    if (off >= least) continue;
                    least = off;
                    _teetering = ball;
                }
            }
        }

        private int Nearest(MatchPlay play, Vector2 hole)
        {
            int nearest = BallSet.None;
            float least = float.PositiveInfinity;
            for (int ball = 0; ball < _before.Length; ball++)
            {
                if (!play.IsBallShown(ball)) continue;
                float far = (PlaceOf(play, ball) - hole).sqrMagnitude;
                if (far >= least) continue;
                least = far;
                nearest = ball;
            }

            return nearest;
        }

        private Vector2 HoleOf(MatchPlay play, int side)
        {
            ref readonly Pocket hole = ref _setup.Table.PocketAt(play.SeatOf(side));
            return new Vector2((float)hole.X, (float)hole.Y);
        }

        private static CatGaze LookAt(MatchPlay play, int ball, float crane) => new CatGaze(PlaceOf(play, ball), crane);

        private static Vector2 PlaceOf(MatchPlay play, int ball)
        {
            play.BallAt(ball, out double x, out double y);
            return new Vector2((float)x, (float)y);
        }
    }
}
