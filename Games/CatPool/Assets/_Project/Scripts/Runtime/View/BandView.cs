using UnityEngine;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 아래의 세기 띠 (허브 §5): 눈금 열 칸, 당긴 만큼 차는 색, 앞발 손잡이, 지난 샷의 초크 자국. 칠 때면 손잡이에서 꺾쇠가 흘러 당기라고 한다.
    /// 띠의 안쪽 폭이 곧 당긴 길이라 손잡이가 손가락을 그대로 따라간다.
    /// </summary>
    internal sealed class BandView
    {
        private const int Ticks = 9;
        private const int Chevrons = 3;
        private const float Knob = 52f;
        private const float Track = 34f;
        private const float RestingAlpha = 0.25f;

        private readonly SpriteRenderer _track;
        private readonly SpriteRenderer _fill;
        private readonly SpriteRenderer _knob;
        private readonly SpriteRenderer _print;
        private readonly SpriteRenderer _chalk;
        private readonly SpriteRenderer[] _ticks;
        private readonly SpriteRenderer[] _chevrons;
        private float _lastPower;
        private float _clock;

        public BandView(SpritePen pen, PoolShapesAsset shapes, Color paw)
        {
            _track = pen.AddPanel("Band", shapes.Panel, ViewOrder.Panel, PoolPalette.Board);
            _fill = pen.AddPanel("BandFill", shapes.Plate, ViewOrder.PanelFill, PoolPalette.Of(MatchPlay.Me));
            _ticks = pen.AddMany("BandTick", shapes.Square, ViewOrder.PanelTick, PoolPalette.Chalk, Ticks);
            _chevrons = pen.AddMany("BandChevron", shapes.Chevron, ViewOrder.PanelTick, PoolPalette.Of(MatchPlay.Me), Chevrons);
            _chalk = pen.Add("BandChalk", shapes.MarkOf(MatchPlay.Me), ViewOrder.PanelMark, PoolPalette.Chalk);
            _knob = pen.Add("BandKnob", shapes.Ball, ViewOrder.PanelMark, paw);
            _print = pen.Add("BandPrint", shapes.PawPrint, ViewOrder.PanelTop, PoolPalette.Ink);
        }

        /// <summary>지난 샷의 자국을 남긴다. 0 이면 지운다.</summary>
        public void Leave(float power)
        {
            _lastPower = power;
        }

        public void Draw(MatchPlay play, TableLayout layout, float power, bool isPulling, bool isTooWeak, float seconds)
        {
            _clock += seconds;
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            float unit = Knob * point;
            Vector2 middle = layout.ToTable(layout.Band.center);
            float left = middle.x - layout.FullPull * 0.5f * point;
            float run = layout.FullPull * point;
            bool isMine = play.Stage == PlayStage.Aim;

            // 자리를 고르는 동안에는 그 자리에 안내의 글이 선다
            float alpha = isMine ? 1f : play.Stage == PlayStage.Seat ? 0f : RestingAlpha;

            SpritePen.Resize(_track, middle, new Vector2(layout.BandWidth, Track) * point, unit);
            SpritePen.Fade(_track, alpha);
            SpritePen.Show(_fill, isMine && isPulling);
            if (isPulling)
            {
                SpritePen.Resize(_fill, new Vector2(left + run * power * 0.5f, middle.y), new Vector2(run * power + Track * 0.7f * point, Track * 0.7f * point), unit * 0.6f);
                SpritePen.Fade(_fill, isTooWeak ? RestingAlpha : 1f);
            }

            for (int i = 0; i < Ticks; i++)
            {
                const int Middle = 4;
                SpriteRenderer tick = _ticks[i];
                SpritePen.Show(tick, true);
                float share = (i + 1f) / (Ticks + 1f);
                tick.transform.localPosition = new Vector2(left + run * share, middle.y);
                tick.transform.localScale = new Vector3(1.5f * point, (i == Middle ? 20f : 12f) * point, 1f);
                SpritePen.Fade(tick, alpha * 0.7f);
            }

            SpritePen.Show(_chalk, _lastPower > 0f);
            SpritePen.Put(_chalk, new Vector2(left + run * _lastPower, middle.y), 15f * point);
            SpritePen.Fade(_chalk, alpha);
            var knob = new Vector2(left + run * (isPulling ? power : 0f), middle.y);
            SpritePen.Put(_knob, knob, Knob * point);
            SpritePen.Put(_print, knob, Knob * 0.62f * point);
            SpritePen.Fade(_knob, alpha);
            SpritePen.Fade(_print, alpha);
            for (int i = 0; i < Chevrons; i++)
            {
                SpriteRenderer chevron = _chevrons[i];
                bool isShown = isMine && !isPulling;
                SpritePen.Show(chevron, isShown);
                if (!isShown) continue;
                float phase = Mathf.Repeat(_clock * 0.6f - i * 0.16f, 1f);
                SpritePen.Put(chevron, knob + Vector2.right * ((40f + 22f * i) * point), 20f * point);
                SpritePen.Fade(chevron, Mathf.Clamp01(1f - Mathf.Abs(phase - 0.5f) * 2f));
            }
        }
    }
}
