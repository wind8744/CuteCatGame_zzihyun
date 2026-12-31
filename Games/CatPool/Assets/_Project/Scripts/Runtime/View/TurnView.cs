using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 이 차례에 칠 수 있는 샷 (허브 §6.3): 차례인 쪽의 점수 칸 밑에 발자국으로 선다. 지금 칠 것은 그 편의 색이고, 바로 넣으면 생길 것은 비어 있다.
    /// 바로 넣으면 그 구멍에서 발자국이 날아와 빈 것을 채운다: 한 번 더. 색 하나만 남았으면 이번이 마지막이다.
    /// 흰 공을 잃으면 가위표가 거기서 날아와 남은 발자국을 지운다: 잃는 것은 점수가 아니라 차례다.
    /// </summary>
    internal sealed class TurnView
    {
        private const int Room = 4;
        private const float GiveSeconds = 0.6f;
        private const float PopSeconds = 0.35f;
        private const float GiveSize = 0.15f;
        private const float GrowSeconds = 0.14f;
        private const float HoldSeconds = 0.5f;
        private const float FlySeconds = 0.4f;
        private const float StaySeconds = 0.9f;
        private const float CrossSize = 0.11f;
        private const float EmptyAlpha = 0.4f;

        private readonly SpriteRenderer[][] _paws = new SpriteRenderer[PoolMatch.Sides][];
        private readonly SpriteRenderer _given;
        private readonly SpriteRenderer _cross;
        private readonly int _most;
        private int _givenSide = PoolMatch.NoSide;
        private Vector2 _givenFrom;
        private float _givenTime;
        private int _lostSide = PoolMatch.NoSide;
        private int _lostShots;
        private Vector2 _lostFrom;
        private float _lostTime;

        public TurnView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup)
        {
            _most = Mathf.Min(Room, (int)setup.Tuning.TurnShotLimit);
            for (int side = 0; side < PoolMatch.Sides; side++) _paws[side] = pen.AddMany("TurnPaw" + side + "_", shapes.PawPrint, ViewOrder.PanelMark, PoolPalette.Of(side), _most);
            _given = pen.Add("GivenPaw", shapes.PawPrint, ViewOrder.Pip, Color.white);
            _cross = pen.Add("PotCross", shapes.Cross, ViewOrder.PipLoss, PoolPalette.Loss);
            SpritePen.Show(_given, false);
            SpritePen.Show(_cross, false);
        }

        /// <summary>바로 넣은 공이 빠진 구멍에서 발자국 하나가 나온다.</summary>
        public void Give(int side, Vector2 hole)
        {
            _givenSide = side;
            _givenFrom = hole;
            _givenTime = 0f;
            _given.color = PoolPalette.Of(side);
        }

        /// <summary>흰 공을 잃은 데에 가위표가 떴다가 남은 발자국으로 간다.</summary>
        /// <param name="shots">잃기 전에 남아 있던 샷. 방금 친 것도 센다.</param>
        public void Lose(int side, int shots, Vector2 place)
        {
            _lostSide = side;
            _lostShots = shots;
            _lostFrom = place;
            _lostTime = 0f;
        }

        /// <param name="board">발자국이 설 자리를 안다. 먼저 그려져 있어야 한다.</param>
        public void Draw(MatchPlay play, BoardView board, float pulse, float seconds)
        {
            _givenTime += seconds;
            _lostTime += seconds;
            if (_givenTime >= GiveSeconds + PopSeconds) _givenSide = PoolMatch.NoSide;

            // 자리를 고르는 동안에는 지워진 차례가 그대로 남는다
            bool isStillMine = play.Stage == PlayStage.Seat && play.Match.Shooter == _lostSide;
            if (_lostTime >= GrowSeconds + HoldSeconds + FlySeconds + StaySeconds && !isStillMine) _lostSide = PoolMatch.NoSide;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                bool isLost = side == _lostSide;
                int left = Mathf.Min(_most, isLost ? _lostShots : play.Turn == side ? play.ShotsLeft : 0);
                DrawPaws(side, left, isLost && _lostTime >= GrowSeconds + HoldSeconds + FlySeconds, board, pulse);
            }

            DrawGiven(board);
            DrawCross(board);
        }

        private void DrawPaws(int side, int left, bool isStruckOut, BoardView board, float pulse)
        {
            int now = _most - left;
            bool isComing = side == _givenSide && _givenTime < GiveSeconds;
            float pop = side == _givenSide ? Mathf.Clamp01(1f - (_givenTime - GiveSeconds) / PopSeconds) : 0f;
            for (int i = 0; i < _most; i++)
            {
                SpriteRenderer paw = _paws[side][i];
                SpritePen.Show(paw, i >= now);
                if (i < now) continue;
                bool isLit = i == now && !isComing && !isStruckOut;
                float swell = isLit ? 1f + 0.08f * pulse + (isComing ? 0f : pop) : 1f;
                SpritePen.Put(paw, board.PawAt(side, i), board.PawSize * swell);
                SpritePen.Tint(paw, isLit ? PoolPalette.Of(side) : PoolPalette.Chalk, isLit ? 1f : EmptyAlpha);
            }
        }

        // 구멍 위에 잠깐 떴다가 빈 발자국으로 간다
        private void DrawGiven(BoardView board)
        {
            const float RestShare = 0.35f;
            bool isShown = _givenSide != PoolMatch.NoSide && _givenTime < GiveSeconds;
            SpritePen.Show(_given, isShown);
            if (!isShown) return;
            float share = Mathf.SmoothStep(0f, 1f, (_givenTime / GiveSeconds - RestShare) / (1f - RestShare));
            float grown = Mathf.Min(1f, _givenTime / GrowSeconds);
            SpritePen.Put(_given, Vector2.Lerp(_givenFrom, board.PawAt(_givenSide, _most - 1), share), Mathf.Lerp(GiveSize * grown, board.PawSize, share));
        }

        private void DrawCross(BoardView board)
        {
            bool isShown = _lostSide != PoolMatch.NoSide;
            SpritePen.Show(_cross, isShown);
            if (!isShown) return;
            float share = Mathf.SmoothStep(0f, 1f, (_lostTime - GrowSeconds - HoldSeconds) / FlySeconds);
            float grown = Mathf.Min(1f, _lostTime / GrowSeconds);
            SpritePen.Put(_cross, Vector2.Lerp(_lostFrom, board.PawAt(_lostSide, _most - 1), share), Mathf.Lerp(CrossSize * grown, board.PawSize, share));
        }
    }
}
