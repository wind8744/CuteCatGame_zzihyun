using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 칠판의 글 줄 자리에 꿰인 알 (M2 §5.6): 맞혀야 할 쿠션의 수만큼이고, 구르는 동안 센 만큼 찬다. 내가 겨누는 동안에는 선이 센 만큼이 옅게 찬다.
    /// 둘째 공에 닿았는데 모자랐으면 빈 알이 흔들린다.
    /// </summary>
    internal sealed class BeadRow
    {
        // BoardLines 의 줄과 같은 높이 (pt, 안전 영역의 위에서)
        private const float Down = 65f;
        private const float Size = 19f;
        private const float Step = 25f;
        private const float WireHeight = 2f;
        private const float WireMore = 16f;
        private const float ForeseenAlpha = 0.45f;
        private const float PopSeconds = 0.25f;
        private const float PopMore = 0.55f;
        private const float ShakeSeconds = 0.7f;
        private const float ShakePoints = 3.5f;
        private const float ShakesPerSecond = 7f;

        private readonly SpriteRenderer _wire;
        private readonly SpriteRenderer[] _empty;
        private readonly SpriteRenderer[] _full;
        private readonly bool _isCalm;
        private int _before;
        private float _pop = 1f;
        private float _shake;

        /// <param name="needed">맞혀야 할 쿠션의 수. 사구면 0 이고 아무것도 그리지 않는다.</param>
        public BeadRow(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art, int needed, bool isCalm)
        {
            _isCalm = isCalm;
            _wire = pen.Add("BeadWire", shapes.Square, ViewOrder.PanelFill, PoolPalette.Slot);
            _empty = pen.AddMany("BeadEmpty", art.Bead, ViewOrder.PanelTick, PoolPalette.Slot, needed);
            _full = pen.AddMany("BeadFull", art.Bead, ViewOrder.PanelTop, PoolPalette.Lamp, needed);
            SpritePen.Show(_wire, false);
        }

        /// <summary>찬 알의 수. 안 보이면 0 이다 (시험이 본다).</summary>
        public int FullCount { get; private set; }
        public bool IsShown => _wire.gameObject.activeSelf;

        /// <summary>빈 알이 흔들리고 있나.</summary>
        public bool IsShaking => _shake > 0f;

        /// <summary>방금 쿠션을 셌다. before 는 그 앞까지의 수다: 그 뒤의 알이 튄다.</summary>
        public void Count(int before)
        {
            _before = before;
            _pop = 0f;
        }

        /// <summary>모자란 채로 둘째 공에 닿았다.</summary>
        public void Shake()
        {
            _shake = ShakeSeconds;
        }

        /// <param name="isShown">칠판의 줄을 알이 쓰나. 글이 있으면 글이 먼저다.</param>
        public void Draw(CaromPlay play, bool isShown, TableLayout layout, float seconds)
        {
            isShown &= _empty.Length > 0;
            _pop = Mathf.Min(1f, _pop + seconds / PopSeconds);
            _shake = Mathf.Max(0f, _shake - seconds);
            SpritePen.Show(_wire, isShown);
            bool isForeseen = play.Stage == CaromStage.Aim;
            int counted = isForeseen ? Foreseen(play.Preview) : play.CushionsNow;
            FullCount = isShown && !isForeseen ? Mathf.Min(counted, _empty.Length) : 0;
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            Vector2 middle = layout.ToTable(new Vector2(layout.Safe.center.x, layout.Safe.yMax - Down * layout.PixelsPerPoint));
            float half = (_empty.Length - 1) * Step * 0.5f;
            if (isShown) SpritePen.Stretch(_wire, middle + Vector2.left * ((half + WireMore) * point), middle + Vector2.right * ((half + WireMore) * point), WireHeight * point);
            for (int i = 0; i < _empty.Length; i++)
            {
                bool isFull = i < counted;
                SpritePen.Show(_empty[i], isShown && (!isFull || isForeseen));
                SpritePen.Show(_full[i], isShown && isFull);
                if (!isShown) continue;
                float aside = isFull || _isCalm || _shake <= 0f ? 0f : Mathf.Sin(_shake * ShakesPerSecond * 2f * Mathf.PI) * ShakePoints * (_shake / ShakeSeconds);
                Vector2 place = middle + Vector2.right * ((i * Step - half + aside) * point);
                SpritePen.Put(_empty[i], place, Size * point);
                float pop = !isForeseen && !_isCalm && i >= _before ? PopMore * (1f - _pop) : 0f;
                SpritePen.Put(_full[i], place, Size * point * (1f + pop));
                SpritePen.Fade(_full[i], isForeseen ? ForeseenAlpha : 1f);
            }
        }

        private static int Foreseen(CaromPreview preview)
        {
            int counted = 0;
            for (int i = 0; i < preview.CushionCount; i++) counted = Mathf.Max(counted, preview.CushionAt(i).Worth > 0 ? preview.CushionAt(i).Cushions : 0);
            return counted;
        }
    }
}
