using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 당점 (M2 §5.4): 띠의 먼 쪽 끝의 흰 공과, 누르는 동안 띠 자리에 서는 큰 공. 지금의 당점은 치는 편의 색과 표시, 지난 샷의 것은 옅은 점이다.
    /// </summary>
    internal sealed class TipView
    {
        // 공에 대한 점의 지름
        private const float DotShare = 0.27f;
        private const float SmallDotShare = 0.32f;
        private const float LastAlpha = 0.35f;
        private const float HeldScale = 0.94f;

        private readonly SpriteRenderer _button;
        private readonly SpriteRenderer _buttonDot;
        private readonly SpriteRenderer _big;
        private readonly SpriteRenderer _bigDot;
        private readonly SpriteRenderer _last;
        private readonly PoolShapesAsset _shapes;
        private int _holder = CaromPlay.Me;

        public TipView(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art)
        {
            _shapes = shapes;
            Color mine = PoolPalette.Of(_holder);
            _button = pen.Add("TipButton", art.TipBall, ViewOrder.TipBall, Color.white);
            _big = pen.Add("TipBall", art.TipBall, ViewOrder.TipBall, Color.white);
            _last = pen.Add("TipLast", shapes.Disc, ViewOrder.PanelTick, PoolPalette.Ink);
            _buttonDot = pen.Add("TipButtonDot", shapes.MarkOf(_holder), ViewOrder.PanelMark, mine);
            _bigDot = pen.Add("TipDot", shapes.MarkOf(_holder), ViewOrder.PanelMark, mine);
            SpritePen.Fade(_last, LastAlpha);
        }

        public void Draw(CaromPlay play, CaromTableHand hand, TipLayout place, TableLayout layout)
        {
            if (_holder != play.Holder) Dress(play.Holder);

            // 당점을 아직 안 배운 연습에는 단추가 없다
            bool isMine = play.CanUse(CaromControl.Tip);
            bool isOpen = isMine && hand.IsTipOpen;
            SpritePen.Show(_button, isMine);
            SpritePen.Show(_buttonDot, isMine);
            SpritePen.Show(_big, isOpen);
            SpritePen.Show(_bigDot, isOpen);
            SpritePen.Show(_last, isOpen && hand.LastTip != Vector2.zero);
            if (!isMine) return;
            float unit = 1f / layout.PixelsPerUnit;
            float small = place.ButtonRadius * 2f * (isOpen ? HeldScale : 1f);
            SpritePen.Put(_button, layout.ToTable(place.Button), small * unit);
            SpritePen.Put(_buttonDot, layout.ToTable(place.Button + hand.Tip * place.EdgeOf(small * 0.5f)), small * SmallDotShare * unit);
            if (!isOpen) return;
            float size = place.BigRadius * 2f;
            SpritePen.Put(_big, layout.ToTable(place.BigBall), size * unit);
            SpritePen.Put(_bigDot, layout.ToTable(place.BigBall + hand.Tip * place.EdgeOf(place.BigRadius)), size * DotShare * unit);
            SpritePen.Put(_last, layout.ToTable(place.BigBall + hand.LastTip * place.EdgeOf(place.BigRadius)), size * DotShare * unit);
        }

        private void Dress(int holder)
        {
            _holder = holder;
            Dress(_buttonDot, holder);
            Dress(_bigDot, holder);
        }

        private void Dress(SpriteRenderer dot, int holder)
        {
            dot.sprite = _shapes.MarkOf(holder);
            dot.color = PoolPalette.Of(holder);
        }
    }
}
