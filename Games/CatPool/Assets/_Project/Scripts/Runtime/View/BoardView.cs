using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 위의 칠판 (허브 §12): 두 고양이의 얼굴, 편의 모양으로 뚫린 점수 칸, 지금 누구 차례인가. 점수 칸 밑은 지금 칠 샷의 발자국 (TurnView) 자리다. 칠판의 글은 화면의 UI 가 그 위에 적는다.
    /// 차례인 쪽은 얼굴 뒤가 제 색으로 켜지고, 아닌 쪽은 흐려진다.
    /// </summary>
    internal sealed class BoardView
    {
        private const float Margin = 12f;
        private const float Widest = 460f;
        private const float Face = 40f;
        private const float RowHeight = 48f;
        private const float Under = 4f;
        private const float SlotStep = 19f;
        private const float SlotSize = 17f;

        // 한 줄을 점수 칸과 발자국이 위아래로 나눠 쓴다
        private const float SlotLift = 6f;
        private const float PawDrop = 13f;
        private const float PawPoints = 16f;
        private const float First = 14f;
        private const float WaitingAlpha = 0.45f;
        private const float PopSeconds = 0.35f;

        // 가리킬 때 칸이 차례로 뛴다
        private const float WaveSeconds = 0.9f;
        private const float WaveStep = 0.09f;
        private const float WavePop = 0.4f;

        private readonly SpriteRenderer _panel;
        private readonly SpriteRenderer[] _lamps;
        private readonly SpriteRenderer[] _faces = new SpriteRenderer[PoolMatch.Sides];
        private readonly SpriteRenderer[][] _slots = new SpriteRenderer[PoolMatch.Sides][];
        private readonly int[] _shown = new int[PoolMatch.Sides];
        private readonly float[] _pops = new float[PoolMatch.Sides];
        private readonly Vector2[] _nextSlots = new Vector2[PoolMatch.Sides];
        private readonly Vector2[] _paws = new Vector2[PoolMatch.Sides];
        private readonly float[] _faceScales = new float[PoolMatch.Sides];
        private float _pointing;

        public BoardView(SpritePen pen, PoolShapesAsset shapes, TableArtAsset art, CatLooksAsset.Look[] looks, int mine, int theirs)
        {
            _panel = pen.AddPanel("Board", art.Board, ViewOrder.Panel, Color.white);
            _lamps = pen.AddMany("BoardLamp", shapes.Disc, ViewOrder.PanelFill, Color.white, PoolMatch.Sides);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _faces[side] = pen.Add("BoardFace" + side, looks[side].Bust, ViewOrder.PanelTop, looks[side].Tint);
                _faces[side].flipX = looks[side].IsFlipped;
                _faceScales[side] = 1f / (looks[side].Calm.Half * 2f);
                _lamps[side].color = PoolPalette.Of(side);
                _slots[side] = pen.AddMany("BoardSlot" + side + "_", shapes.MarkOf(side), ViewOrder.PanelMark, PoolPalette.Slot, side == MatchPlay.Me ? mine : theirs);
            }
        }

        /// <summary>그 편이 다음에 켤 칸의 자리.</summary>
        public Vector2 NextSlot(int side) => _nextSlots[side];

        /// <summary>발자국의 크기.</summary>
        public float PawSize { get; private set; }

        /// <summary>그 편의 발자국이 서는 자리.</summary>
        public Vector2 PawAt(int side) => _paws[side];

        /// <summary>칸을 몇 번 크게 뛰게 한다: 이것을 다 채우면 이긴다.</summary>
        public void Point(float seconds)
        {
            _pointing = seconds;
        }

        /// <summary>칠판을 화면의 위에 놓는다. 엔딩의 칠판도 같은 자리다.</summary>
        public static void Place(SpriteRenderer panel, TableLayout layout, out Vector2 top, out float width)
        {
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            width = WidthOn(layout);
            top = layout.ToTable(new Vector2(layout.Safe.center.x, layout.Safe.yMax));
            Rect area = AreaOn(layout);
            SpritePen.Resize(panel, area.center, area.size, Face * point);
        }

        /// <summary>칠판이 덮는 네모 (당구대의 단위).</summary>
        public static Rect AreaOn(TableLayout layout)
        {
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            Vector2 top = layout.ToTable(new Vector2(layout.Safe.center.x, layout.Safe.yMax));
            Vector2 size = new Vector2(WidthOn(layout), TableLayout.BoardHeight - 2f * Under) * point;
            return new Rect(top.x - size.x * 0.5f, top.y - Under * point - size.y, size.x, size.y);
        }

        private static float WidthOn(TableLayout layout) => Mathf.Min(Widest, layout.Safe.width / layout.PixelsPerPoint - 2f * Margin);

        /// <param name="pips">날아오고 있는 점수는 닿은 뒤에 켠다.</param>
        public void Draw(MatchPlay play, PipView pips, TableLayout layout, float pulse, float seconds)
        {
            int lit = play.Stage == PlayStage.Over ? play.Match.Winner : play.Stage != PlayStage.Opening ? play.Turn : PoolMatch.NoSide;
            Draw(lit, play.ScoreOf(MatchPlay.Me) - pips.FlyingOf(MatchPlay.Me), play.ScoreOf(MatchPlay.Rival) - pips.FlyingOf(MatchPlay.Rival), layout, pulse, seconds);
        }

        /// <param name="lit">얼굴이 켜지는 편: 차례인 쪽이나 이긴 쪽.</param>
        /// <param name="mine">켜진 점수 칸의 수.</param>
        public void Draw(int lit, int mine, int theirs, TableLayout layout, float pulse, float seconds)
        {
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            Place(_panel, layout, out Vector2 top, out float width);
            _pointing -= seconds;
            float row = top.y - (Under + RowHeight * 0.5f) * point;
            PawSize = PawPoints * point;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                float outward = side == MatchPlay.Me ? -1f : 1f;
                bool isActive = lit == side;
                var face = new Vector2(top.x + outward * (width * 0.5f - Face * 0.5f - 6f) * point, row);
                SpritePen.Show(_lamps[side], isActive);
                SpritePen.Put(_lamps[side], face, (Face + 3f + 3f * pulse) * point);
                SpritePen.Put(_faces[side], face + Vector2.down * (Face * 0.38f * point), Face * 0.95f * point * _faceScales[side]);
                SpritePen.Fade(_faces[side], isActive ? 1f : WaitingAlpha);
                _paws[side] = face + new Vector2(-outward * (Face * 0.5f + First), -PawDrop) * point;
                DrawSlots(side == MatchPlay.Me ? mine : theirs, side, face + Vector2.up * (SlotLift * point), -outward, width * 0.5f, isActive, point, seconds);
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
                if (_pointing > 0f) pop += WavePop * Mathf.Max(0f, Mathf.Sin((_pointing + i * WaveStep) / WaveSeconds * 2f * Mathf.PI));
                SpritePen.Show(slots[i], true);
                SpritePen.Put(slots[i], face + Vector2.right * (inward * (Face * 0.5f + First + step * i) * point), Mathf.Min(SlotSize, step) * (1f + pop) * point);
                SpritePen.Tint(slots[i], isWon ? PoolPalette.Of(side) : PoolPalette.Slot, isWon || isActive ? 1f : 0.7f);
            }
        }
    }
}
