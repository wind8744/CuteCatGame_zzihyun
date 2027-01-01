using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 당구대: 난간과 천의 그림, 구멍, 열린 쥐구멍. 보통 대의 쥐구멍에는 마개가 꽂혀 있다 (그림에 들어 있다). 구멍은 늘 검다. 열린 구멍은 둘레에 불빛이 새고, 막힌 구멍은 앉은 편의 색 두꺼운 테를 두른다: 앞쪽 절반은 고양이의 목 앞에 한 번 더 선다 (SeatedCat).
    /// 자리를 누르고 있으면 그 둘만 말한다: 누른 구멍은 끊긴 고리로 막히고, 떠날 구멍은 빈자리의 자국을 남기며 빛살과 함께 열린다. 나머지는 다시 검은 구멍이다.
    /// 자리를 고를 때 고를 수 있는 빈 구멍은 안이 밝아지고 고르는 편의 고양이가 제 색으로 들어앉아 본다. 고리는 구멍의 테 위에만 선다: 둘레의 쿠션 모서리를 덮지 않는다.
    /// </summary>
    internal sealed class TableView
    {
        private const float GlowSize = 2.1f;
        private const float RimSize = 1.22f;
        private const float HintSize = 1.26f;
        private const float HintSwell = 0.08f;
        private const float HeldSize = 1.34f;
        private const float SitterSize = 0.7f;
        private const float RaysSize = 2f;
        private const float LeftSize = 0.8f;
        private const float LeftAlpha = 0.9f;
        private const float PressSeconds = 0.3f;
        private const float PressDepth = 0.008f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer[] _glows;
        private readonly SpriteRenderer[] _holes;
        private readonly SpriteRenderer[] _rims;
        private readonly SpriteRenderer[] _hints;
        private readonly Sprite _openRim;
        private readonly Sprite _seatRim;
        private readonly SpriteRenderer[] _sitters;
        private readonly SpriteRenderer _heldRing;
        private readonly SpriteRenderer _leftRing;
        private readonly SpriteRenderer _rays;
        private readonly SeatedCat[] _cats;
        private readonly CatLooksAsset.Look[] _looks;
        private int _holder = MatchPlay.Me;
        private readonly Vector2[] _pushes;
        private readonly float[] _presses;

        /// <param name="cats">두 편의 앉은 고양이. 고르는 편의 것을 고를 수 있는 구멍마다 작게 앉혀 본다.</param>
        public TableView(SpritePen pen, PoolShapesAsset shapes, TableStyle style, PoolTable table, SeatedCat[] cats, CatLooksAsset.Look[] looks)
        {
            _table = table;
            _cats = cats;
            _looks = looks;
            _openRim = shapes.Ring;
            _seatRim = shapes.SeatRim;
            _pushes = new Vector2[table.PocketCount];
            _presses = new float[table.PocketCount];
            pen.Add("Table", style.Table, ViewOrder.Table, Color.white);
            _glows = pen.AddMany("Glow", shapes.Glow, ViewOrder.HoleGlow, PoolPalette.Lamp, table.PocketCount);
            _holes = pen.AddMany("Hole", shapes.Disc, ViewOrder.Hole, PoolPalette.Hole, table.PocketCount);
            _rims = pen.AddMany("HoleRim", shapes.Ring, ViewOrder.HoleRim, PoolPalette.Lamp, table.PocketCount);
            _hints = pen.AddMany("SeatHint", shapes.Ring, ViewOrder.SeatHint, PoolPalette.Of(MatchPlay.Me), table.PocketCount);
            _sitters = pen.AddMany("SeatCat", looks[_holder].Bust, ViewOrder.SeatFace, looks[_holder].Tint, table.PocketCount);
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
                _presses[i] = 1f;
                if (hole.FacesY) SpritePen.Put(pen.Add("MouseHole", style.MouseHole, ViewOrder.TablePatch, Color.white), place);
                SpritePen.Show(_rims[i], true);
            }

            Dress(_holder);
        }

        /// <summary>공이 앉은 고양이의 배에 닿았다: 막힌 구멍이 그쪽으로 폭 들어갔다 나온다.</summary>
        public void Press(int pocket, Vector2 toward)
        {
            _pushes[pocket] = toward.normalized;
            _presses[pocket] = 0f;
        }

        /// <summary>지금 그 구멍을 고를 수 있다고 말하고 있나. 옮겨 볼 자리를 누르고 있으면 앉은 뒤의 모습 그대로라 아무 데도 아니다.</summary>
        public static bool IsChoice(MatchPlay play, int pocket)
        {
            bool isMoving = play.HeldSeat != PoolMatch.NoSeat && play.HeldSeat != play.Match.SeatOf(play.Holder);
            return play.Stage == PlayStage.Seat && !isMoving && play.Match.CanSit(pocket);
        }

        /// <param name="aimed">상대가 노리는 구멍. 노리는 고리만 남기고 불빛을 뺀다. 내가 앉을 수 있는 구멍이면 다른 자리와 똑같이 두고, 노리는 고리가 그 바깥에 선다.</param>
        public void Draw(MatchPlay play, int aimed, float pulse, float seconds)
        {
            int mine = play.SeatOf(MatchPlay.Me);
            int theirs = play.SeatOf(MatchPlay.Rival);
            bool isSeating = play.Stage == PlayStage.Seat;
            bool isMoving = play.HeldSeat != PoolMatch.NoSeat && play.HeldSeat != play.Match.SeatOf(play.Holder);
            if (_holder != play.Holder) Dress(play.Holder);
            float sitterScale = _cats[_holder].Scale * SitterSize;
            float sitterHeight = _cats[_holder].Height * SitterSize;
            DrawMove(play, isMoving, pulse);
            for (int i = 0; i < _holes.Length; i++)
            {
                DrawPress(i, seconds);
                bool isOpen = i != mine && i != theirs;
                bool isChoice = IsChoice(play, i);
                bool isGivingWay = i == aimed && !isChoice;
                Color color = isOpen ? PoolPalette.Lamp : PoolPalette.Of(i == mine ? MatchPlay.Me : MatchPlay.Rival);
                SpritePen.Show(_glows[i], isOpen && !isGivingWay);
                SpritePen.Show(_rims[i], !isOpen || !isGivingWay);
                _rims[i].color = color;
                Sprite rim = isOpen ? _openRim : _seatRim;
                if (_rims[i].sprite != rim) _rims[i].sprite = rim;
                float rimSize = isOpen ? (float)_table.PocketAt(i).Radius * 2f * RimSize : SeatedCat.RimWidth;
                _rims[i].transform.localScale = new Vector3(rimSize, rimSize, 1f);
                _holes[i].color = isOpen && isSeating && !isMoving ? PoolPalette.Lit : PoolPalette.Hole;

                // 앉을 수 있는 자리는 지금 자리까지 다섯이다. 빈 구멍에는 내 고양이가 앉아 본다.
                // 옮겨 볼 자리를 누르고 있으면 그 자리와 떠날 자리는 따로 그리고 나머지는 그냥 열린 구멍이다.
                SpritePen.Show(_hints[i], isChoice);
                SpritePen.Show(_sitters[i], isChoice && isOpen);
                if (!isChoice) continue;
                ref readonly Pocket hole = ref _table.PocketAt(i);
                var place = new Vector2((float)hole.X, (float)hole.Y);
                float across = (float)hole.Radius * 2f;
                SpritePen.Put(_hints[i], place, across * (HintSize + HintSwell * pulse));
                Transform cat = _sitters[i].transform;
                cat.localPosition = place + Vector2.down * (sitterHeight * 0.5f);
                cat.localScale = Vector3.one * sitterScale;
            }
        }

        // 고르는 편이 바뀌면 앉혀 보는 고양이와 고리의 색도 그 편의 것이다
        private void Dress(int side)
        {
            _holder = side;
            Color color = PoolPalette.Of(side);
            foreach (SpriteRenderer hint in _hints) hint.color = color;
            foreach (SpriteRenderer cat in _sitters)
            {
                cat.sprite = _looks[side].Bust;
                cat.color = _looks[side].Tint;
                cat.flipX = _looks[side].IsFlipped;
            }

            _heldRing.color = color;
            _leftRing.color = color;
        }

        private void DrawPress(int i, float seconds)
        {
            if (_presses[i] >= 1f) return;
            _presses[i] = Mathf.Min(1f, _presses[i] + seconds / PressSeconds);
            ref readonly Pocket hole = ref _table.PocketAt(i);
            Vector2 place = new Vector2((float)hole.X, (float)hole.Y) + _pushes[i] * (PressDepth * Mathf.Sin(_presses[i] * Mathf.PI));
            _holes[i].transform.localPosition = place;
            _rims[i].transform.localPosition = place;
        }

        private void DrawMove(MatchPlay play, bool isMoving, float pulse)
        {
            SpritePen.Show(_heldRing, isMoving);
            SpritePen.Show(_leftRing, isMoving);
            SpritePen.Show(_rays, isMoving);
            if (!isMoving) return;
            ref readonly Pocket held = ref _table.PocketAt(play.HeldSeat);
            ref readonly Pocket left = ref _table.PocketAt(play.Match.SeatOf(play.Holder));
            float across = (float)left.Radius * 2f;
            var from = new Vector2((float)left.X, (float)left.Y);
            SpritePen.Put(_heldRing, new Vector2((float)held.X, (float)held.Y), across * (HeldSize + HintSwell * pulse));
            SpritePen.Put(_leftRing, from, across * LeftSize);
            SpritePen.Fade(_leftRing, LeftAlpha);
            SpritePen.Put(_rays, from, across * (RaysSize + 0.25f * pulse));
        }
    }
}
