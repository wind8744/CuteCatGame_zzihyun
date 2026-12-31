using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 위의 칠판 (허브 §12): 두 고양이의 얼굴, 편의 모양으로 뚫린 점수 칸, 지금 누구 차례인가. 점수 칸 밑은 이 차례의 발자국 (TurnView) 자리다. 칠판의 글은 화면의 UI 가 그 위에 적는다.
    /// 차례인 쪽은 얼굴 뒤가 제 색으로 켜지고, 아닌 쪽은 흐려진다.
    /// </summary>
    internal sealed class BoardView
    {
        private const float Margin = 12f;
        private const float Widest = 460f;
        private const float Face = 40f;
        private const float RowHeight = 48f;
        private const float SlotStep = 19f;
        private const float SlotSize = 17f;

        // 한 줄을 점수 칸과 발자국이 위아래로 나눠 쓴다
        private const float SlotLift = 6f;
        private const float PawDrop = 13f;
        private const float PawStep = 20f;
        private const float PawPoints = 16f;
        private const float First = 14f;
        private const float WaitingAlpha = 0.45f;
        private const float PopSeconds = 0.35f;

        private readonly SpriteRenderer _panel;
        private readonly SpriteRenderer[] _lamps;
        private readonly SpriteRenderer[] _faces = new SpriteRenderer[PoolMatch.Sides];
        private readonly SpriteRenderer[][] _slots = new SpriteRenderer[PoolMatch.Sides][];
        private readonly int[] _shown = new int[PoolMatch.Sides];
        private readonly float[] _pops = new float[PoolMatch.Sides];
        private readonly Vector2[] _nextSlots = new Vector2[PoolMatch.Sides];
        private readonly Vector2[] _firstPaws = new Vector2[PoolMatch.Sides];
        private readonly float _faceWidth;

        public BoardView(SpritePen pen, PoolShapesAsset shapes, SeatedCat[] cats, CatLooksAsset.Look[] looks, int target)
        {
            _panel = pen.AddPanel("Board", shapes.Panel, ViewOrder.Panel, PoolPalette.Board);
            _lamps = pen.AddMany("BoardLamp", shapes.Disc, ViewOrder.PanelFill, Color.white, PoolMatch.Sides);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _faces[side] = pen.Add("BoardFace" + side, cats[side].Face, ViewOrder.PanelTop, looks[side].Tint);
                _faces[side].flipX = looks[side].IsFlipped;
                _lamps[side].color = PoolPalette.Of(side);
                _slots[side] = pen.AddMany("BoardSlot" + side + "_", shapes.MarkOf(side), ViewOrder.PanelMark, PoolPalette.Slot, target);
            }

            _faceWidth = cats[0].Face.bounds.size.x;
        }

        /// <summary>그 편이 다음에 켤 칸의 자리.</summary>
        public Vector2 NextSlot(int side) => _nextSlots[side];

        /// <summary>이 차례의 발자국의 크기와, 얼굴 쪽에서 세어 몇 번째 것의 자리.</summary>
        public float PawSize { get; private set; }

        public Vector2 PawAt(int side, int index)
        {
            float inward = side == MatchPlay.Me ? 1f : -1f;
            return _firstPaws[side] + Vector2.right * (inward * index * PawSize * (PawStep / PawPoints));
        }

        /// <param name="pips">날아오고 있는 점수는 닿은 뒤에 켠다.</param>
        public void Draw(MatchPlay play, PipView pips, TableLayout layout, float pulse, float seconds)
        {
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            float width = Mathf.Min(Widest, layout.Safe.width / layout.PixelsPerPoint - 2f * Margin);
            Vector2 top = layout.ToTable(new Vector2(layout.Safe.center.x, layout.Safe.yMax));
            const float Under = 4f;
            float height = TableLayout.BoardHeight - 2f * Under;
            SpritePen.Resize(_panel, top + Vector2.down * ((height * 0.5f + Under) * point), new Vector2(width, height) * point, Face * point);
            float row = top.y - (Under + RowHeight * 0.5f) * point;
            PawSize = PawPoints * point;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                float outward = side == MatchPlay.Me ? -1f : 1f;
                bool isOver = play.Stage == PlayStage.Over;
                bool isActive = isOver ? play.Match.Winner == side : play.Stage != PlayStage.Opening && play.Turn == side;
                var face = new Vector2(top.x + outward * (width * 0.5f - Face * 0.5f - 6f) * point, row);
                SpritePen.Show(_lamps[side], isActive);
                SpritePen.Put(_lamps[side], face, (Face + 3f + 3f * pulse) * point);
                SpritePen.Put(_faces[side], face + Vector2.down * (Face * 0.42f * point), Face * 0.92f * point / _faceWidth);
                SpritePen.Fade(_faces[side], isActive ? 1f : WaitingAlpha);
                _firstPaws[side] = face + new Vector2(-outward * (Face * 0.5f + First), -PawDrop) * point;
                DrawSlots(play.ScoreOf(side) - pips.FlyingOf(side), side, face + Vector2.up * (SlotLift * point), -outward, width * 0.5f, isActive, point, seconds);
            }
        }

        private void DrawSlots(int score, int side, Vector2 face, float inward, float room, bool isActive, float point, float seconds)
        {
            if (score > _shown[side]) _pops[side] = 1f;
            _shown[side] = score;
            _pops[side] = Mathf.Max(0f, _pops[side] - seconds / PopSeconds);
            SpriteRenderer[] slots = _slots[side];

            // 좁은 화면에서는 칸을 당겨 한가운데의 단추와 겹치지 않게 한다
            const float MenuHalf = 16f;
            float step = Mathf.Min(SlotStep, (room - Face - 6f - First - MenuHalf - SlotSize * 0.5f) / Mathf.Max(1, slots.Length - 1));
            for (int i = 0; i < slots.Length; i++)
            {
                bool isWon = i < score;
                if (i == Mathf.Clamp(score, 0, slots.Length - 1)) _nextSlots[side] = face + Vector2.right * (inward * (Face * 0.5f + First + step * i) * point);
                float pop = i == score - 1 ? _pops[side] : 0f;
                SpritePen.Show(slots[i], true);
                SpritePen.Put(slots[i], face + Vector2.right * (inward * (Face * 0.5f + First + step * i) * point), Mathf.Min(SlotSize, step) * (1f + pop) * point);
                SpritePen.Tint(slots[i], isWon ? PoolPalette.Of(side) : PoolPalette.Slot, isWon || isActive ? 1f : 0.7f);
            }
        }
    }
}
