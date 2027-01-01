using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 지금 칠 샷 하나 (허브 §6.4): 차례인 쪽의 점수 칸 밑에 발자국 하나로 서고, 치면 없어진다. 앞으로 생길지 모르는 샷은 그리지 않는다.
    /// 바로 넣으면 그 구멍에서 새 발자국이 날아온다: 한 번 더. 바로 넣고도 흰 공을 잃으면 날아왔을 발자국이 옅게 서고 가위표가 지운다.
    /// </summary>
    internal sealed class TurnView
    {
        private const float GiveSeconds = 0.6f;
        private const float PopSeconds = 0.35f;
        private const float GiveSize = 0.15f;
        private const float GrowSeconds = 0.14f;
        private const float HoldSeconds = 0.5f;
        private const float FlySeconds = 0.4f;
        private const float StaySeconds = 0.9f;
        private const float CrossSize = 0.11f;
        private const float LostAlpha = 0.4f;

        private readonly SpriteRenderer[] _paws;
        private readonly SpriteRenderer _given;
        private readonly SpriteRenderer _cross;
        private int _givenSide = PoolMatch.NoSide;
        private Vector2 _givenFrom;
        private float _givenTime;
        private int _lostSide = PoolMatch.NoSide;
        private Vector2 _lostFrom;
        private float _lostTime;

        public TurnView(SpritePen pen, PoolShapesAsset shapes)
        {
            _paws = pen.AddMany("TurnPaw", shapes.PawPrint, ViewOrder.PanelMark, Color.white, PoolMatch.Sides);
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

        /// <summary>흰 공을 잃은 데에 가위표가 떴다가 없어진 한 번 더로 간다.</summary>
        public void Lose(int side, Vector2 place)
        {
            _lostSide = side;
            _lostFrom = place;
            _lostTime = 0f;
        }

        /// <param name="board">발자국이 설 자리를 안다. 먼저 그려져 있어야 한다.</param>
        public void Draw(MatchPlay play, BoardView board, float pulse, float seconds)
        {
            _givenTime += seconds;
            _lostTime += seconds;
            if (_givenTime >= GiveSeconds + PopSeconds) _givenSide = PoolMatch.NoSide;

            // 자리를 고르는 동안에는 지워진 한 번 더가 그대로 남는다
            bool isStillMine = play.Stage == PlayStage.Seat && play.Match.Shooter == _lostSide;
            if (_lostTime >= GrowSeconds + HoldSeconds + FlySeconds + StaySeconds && !isStillMine) _lostSide = PoolMatch.NoSide;
            for (int side = 0; side < PoolMatch.Sides; side++) DrawPaw(side, play.HasShot && play.Turn == side, board, pulse);
            DrawGiven(board);
            DrawCross(board);
        }

        private void DrawPaw(int side, bool hasShot, BoardView board, float pulse)
        {
            bool isGiven = side == _givenSide;
            bool isLost = side == _lostSide;
            bool isLit = hasShot && !(isGiven && _givenTime < GiveSeconds);
            SpritePen.Show(_paws[side], isLit || isLost);
            float pop = isGiven ? Mathf.Clamp01(1f - (_givenTime - GiveSeconds) / PopSeconds) : 0f;
            SpritePen.Put(_paws[side], board.PawAt(side), board.PawSize * (isLit ? 1f + 0.08f * pulse + pop : 1f));
            SpritePen.Tint(_paws[side], isLit ? PoolPalette.Of(side) : PoolPalette.Chalk, isLit ? 1f : LostAlpha);
        }

        // 구멍 위에 잠깐 떴다가 제자리로 간다
        private void DrawGiven(BoardView board)
        {
            const float RestShare = 0.35f;
            bool isShown = _givenSide != PoolMatch.NoSide && _givenTime < GiveSeconds;
            SpritePen.Show(_given, isShown);
            if (!isShown) return;
            float share = Mathf.SmoothStep(0f, 1f, (_givenTime / GiveSeconds - RestShare) / (1f - RestShare));
            float grown = Mathf.Min(1f, _givenTime / GrowSeconds);
            SpritePen.Put(_given, Vector2.Lerp(_givenFrom, board.PawAt(_givenSide), share), Mathf.Lerp(GiveSize * grown, board.PawSize, share));
        }

        private void DrawCross(BoardView board)
        {
            bool isShown = _lostSide != PoolMatch.NoSide;
            SpritePen.Show(_cross, isShown);
            if (!isShown) return;
            float share = Mathf.SmoothStep(0f, 1f, (_lostTime - GrowSeconds - HoldSeconds) / FlySeconds);
            float grown = Mathf.Min(1f, _lostTime / GrowSeconds);
            SpritePen.Put(_cross, Vector2.Lerp(_lostFrom, board.PawAt(_lostSide), share), Mathf.Lerp(CrossSize * grown, board.PawSize, share));
        }
    }
}
