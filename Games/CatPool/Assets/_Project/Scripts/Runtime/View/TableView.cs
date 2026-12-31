using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 회색 당구대: 난간, 천, 구멍 여섯. 열린 구멍은 검고 둘레에 불빛이 샌다. 막힌 구멍은 앉은 편의 색으로 메워진다.
    /// 자리를 누르고 있으면 그 둘만 말한다: 누른 구멍은 끊긴 고리로 막히고, 떠날 구멍은 빈자리의 자국을 남기며 빛살과 함께 열린다. 나머지 자리는 물러난다.
    /// </summary>
    internal sealed class TableView
    {
        private const float RailWidth = 0.075f;
        private const float GlowSize = 2.1f;
        private const float RimSize = 1.22f;
        private const float HintSize = 1.5f;
        private const float SitterSize = 0.7f;
        private const float SitterAlpha = 0.5f;
        private const float QuietHint = 0.25f;
        private const float HeldFill = 0.45f;
        private const float RaysSize = 2f;
        private const float LeftSize = 0.8f;
        private const float LeftAlpha = 0.9f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer[] _glows;
        private readonly SpriteRenderer[] _holes;
        private readonly SpriteRenderer[] _rims;
        private readonly SpriteRenderer[] _hints;
        private readonly SpriteRenderer[] _sitters;
        private readonly SpriteRenderer _heldRing;
        private readonly SpriteRenderer _leftRing;
        private readonly SpriteRenderer _rays;
        private readonly float _sitterScale;
        private readonly float _sitterHeight;

        /// <param name="sitter">내 고양이의 앉은 그림. 고를 수 있는 구멍마다 옅게 앉혀 본다.</param>
        public TableView(SpritePen pen, PoolShapesAsset shapes, PoolTable table, Sprite sitter, CatLooksAsset.Look look)
        {
            const float Corner = 0.18f;
            _table = table;
            var middle = new Vector2((float)table.Width * 0.5f, (float)table.Length * 0.5f);
            var size = new Vector2((float)table.Width, (float)table.Length);
            SpritePen.Resize(pen.AddPanel("Rail", shapes.Panel, ViewOrder.Rail, PoolPalette.Rail), middle, size + Vector2.one * (RailWidth * 2f), Corner);
            pen.Add("Cloth", shapes.Square, ViewOrder.Cloth, PoolPalette.Cloth).transform.localScale = size;
            pen.Root.Find("Cloth").localPosition = middle;
            _glows = pen.AddMany("Glow", shapes.Glow, ViewOrder.HoleGlow, PoolPalette.Lamp, table.PocketCount);
            _holes = pen.AddMany("Hole", shapes.Disc, ViewOrder.Hole, PoolPalette.Hole, table.PocketCount);
            _rims = pen.AddMany("HoleRim", shapes.Ring, ViewOrder.HoleRim, PoolPalette.Lamp, table.PocketCount);
            _hints = pen.AddMany("SeatHint", shapes.Ring, ViewOrder.SeatHint, PoolPalette.Of(MatchPlay.Me), table.PocketCount);
            _sitters = pen.AddMany("SeatCat", sitter, ViewOrder.SeatHint, look.Tint, table.PocketCount);
            foreach (SpriteRenderer cat in _sitters) cat.flipX = look.IsFlipped;
            _sitterScale = SeatSpot.CatWidth * SitterSize / sitter.bounds.size.x;
            _sitterHeight = sitter.bounds.size.y * _sitterScale;
            _heldRing = pen.Add("HeldRing", shapes.DashRing, ViewOrder.SeatHint, PoolPalette.Of(MatchPlay.Me));
            _leftRing = pen.Add("LeftRing", shapes.DashRing, ViewOrder.SeatHint, PoolPalette.Of(MatchPlay.Me));
            _rays = pen.Add("OpenRays", shapes.Rays, ViewOrder.SeatHint, PoolPalette.Lamp);
            for (int i = 0; i < table.PocketCount; i++)
            {
                ref readonly Pocket hole = ref table.PocketAt(i);
                var place = new Vector2((float)hole.X, (float)hole.Y);
                float across = (float)hole.Radius * 2f;
                SpritePen.Put(_glows[i], place, across * GlowSize);
                SpritePen.Put(_holes[i], place, across);
                SpritePen.Put(_rims[i], place, across * RimSize);
                SpritePen.Show(_holes[i], true);
                SpritePen.Show(_rims[i], true);
            }
        }

        public void Draw(MatchPlay play, float pulse)
        {
            int mine = play.SeatOf(MatchPlay.Me);
            int theirs = play.SeatOf(MatchPlay.Rival);
            bool isSeating = play.Stage == PlayStage.Seat;
            bool isMoving = play.HeldSeat != PoolMatch.NoSeat && play.HeldSeat != play.Match.SeatOf(MatchPlay.Me);
            DrawMove(play, isMoving, pulse);
            for (int i = 0; i < _holes.Length; i++)
            {
                bool isOpen = i != mine && i != theirs;
                Color color = isOpen ? PoolPalette.Lamp : PoolPalette.Of(i == mine ? MatchPlay.Me : MatchPlay.Rival);
                SpritePen.Show(_glows[i], isOpen);
                _rims[i].color = color;
                _holes[i].color = isOpen ? PoolPalette.Hole : isMoving && i == mine ? Color.Lerp(PoolPalette.Hole, color, HeldFill) : color;

                // 앉을 수 있는 자리는 지금 자리까지 다섯이다. 빈 구멍에는 내 고양이가 옅게 앉아 본다.
                // 옮겨 볼 자리를 누르고 있으면 그 자리와 떠날 자리는 따로 그린다.
                bool isChoice = isSeating && play.Match.CanSit(i) && !(isMoving && (i == mine || i == play.Match.SeatOf(MatchPlay.Me)));
                SpritePen.Show(_hints[i], isChoice);
                SpritePen.Show(_sitters[i], isChoice && isOpen);
                if (!isChoice) continue;
                ref readonly Pocket hole = ref _table.PocketAt(i);
                var place = new Vector2((float)hole.X, (float)hole.Y);
                float across = (float)hole.Radius * 2f;
                SpritePen.Put(_hints[i], place, across * (HintSize + 0.2f * pulse));
                Transform cat = _sitters[i].transform;
                cat.localPosition = place + Vector2.down * (_sitterHeight * 0.5f);
                cat.localScale = Vector3.one * _sitterScale;
                SpritePen.Fade(_hints[i], isMoving ? QuietHint : 1f);
                SpritePen.Fade(_sitters[i], isMoving ? QuietHint : SitterAlpha);
            }
        }

        private void DrawMove(MatchPlay play, bool isMoving, float pulse)
        {
            SpritePen.Show(_heldRing, isMoving);
            SpritePen.Show(_leftRing, isMoving);
            SpritePen.Show(_rays, isMoving);
            if (!isMoving) return;
            ref readonly Pocket held = ref _table.PocketAt(play.HeldSeat);
            ref readonly Pocket left = ref _table.PocketAt(play.Match.SeatOf(MatchPlay.Me));
            float across = (float)left.Radius * 2f;
            var from = new Vector2((float)left.X, (float)left.Y);
            SpritePen.Put(_heldRing, new Vector2((float)held.X, (float)held.Y), across * (HintSize + 0.2f * pulse));
            SpritePen.Put(_leftRing, from, across * LeftSize);
            SpritePen.Fade(_leftRing, LeftAlpha);
            SpritePen.Put(_rays, from, across * (RaysSize + 0.25f * pulse));
        }
    }
}
