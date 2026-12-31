using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>회색 당구대: 난간, 천, 구멍 여섯. 열린 구멍은 검고 둘레에 불빛이 샌다. 막힌 구멍은 앉은 편의 색으로 메워진다.</summary>
    internal sealed class TableView
    {
        private const float RailWidth = 0.075f;
        private const float GlowSize = 2.1f;
        private const float RimSize = 1.22f;
        private const float HintSize = 1.5f;
        private const float HintPrint = 0.09f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer[] _glows;
        private readonly SpriteRenderer[] _holes;
        private readonly SpriteRenderer[] _rims;
        private readonly SpriteRenderer[] _hints;
        private readonly SpriteRenderer[] _prints;

        public TableView(SpritePen pen, PoolShapesAsset shapes, PoolTable table)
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
            _prints = pen.AddMany("SeatPrint", shapes.PawPrint, ViewOrder.SeatHint, PoolPalette.Of(MatchPlay.Me), table.PocketCount);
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
            for (int i = 0; i < _holes.Length; i++)
            {
                bool isOpen = i != mine && i != theirs;
                Color color = isOpen ? PoolPalette.Lamp : PoolPalette.Of(i == mine ? MatchPlay.Me : MatchPlay.Rival);
                SpritePen.Show(_glows[i], isOpen);
                _rims[i].color = color;
                _holes[i].color = isOpen ? PoolPalette.Hole : color;

                // 앉을 수 있는 자리는 지금 자리까지 다섯이다. 빈 구멍에는 앉으라는 발자국이 뜬다.
                bool isChoice = isSeating && play.Match.CanSit(i);
                SpritePen.Show(_hints[i], isChoice);
                SpritePen.Show(_prints[i], isChoice && isOpen);
                if (!isChoice) continue;
                ref readonly Pocket hole = ref _table.PocketAt(i);
                var place = new Vector2((float)hole.X, (float)hole.Y);
                float across = (float)hole.Radius * 2f;
                SpritePen.Put(_hints[i], place, across * (HintSize + 0.2f * pulse));
                SpritePen.Put(_prints[i], place, HintPrint * (0.9f + 0.2f * pulse));
            }
        }
    }
}
