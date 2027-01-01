using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 아래의 세기 띠 (허브 §5): 눈금 열 칸, 당긴 만큼 차는 색, 앞발 손잡이, 지난 샷의 초크 자국. 칠 때면 손잡이에서 꺾쇠가 흘러 당기라고 한다.
    /// 내가 칠 때가 아니면 빈 홈만 옅게 남는다: 겹친 것이 서로 비치지 않는다.
    /// 둘이서면 색과 손잡이와 자국이 지금 쥔 편의 것이다. 띠의 안쪽 폭이 곧 당긴 길이라 손잡이가 손가락을 그대로 따라간다.
    /// </summary>
    internal sealed class BandView
    {
        private const int Ticks = 9;

        /// <summary>눈금이 나누는 칸의 수. 소리와 진동이 이 칸마다 한 번이다.</summary>
        public const int Cells = Ticks + 1;
        private const int Chevrons = 3;
        private const float Knob = 52f;
        private const float Track = TableLayout.TrackHeight;
        private const float RestingAlpha = 0.25f;

        // 지금 놓으면 안 쳐지는 앞발
        private const float CalledOffAlpha = 0.4f;

        private readonly SpriteRenderer _track;
        private readonly SpriteRenderer _fill;
        private readonly SpriteRenderer _knob;
        private readonly SpriteRenderer _chalk;
        private readonly SpriteRenderer[] _ticks;
        private readonly SpriteRenderer[] _chevrons;
        private readonly float[] _lastPowers = new float[PoolMatch.Sides];
        private readonly PoolShapesAsset _shapes;
        private readonly TableStyle _style;
        private readonly CatLooksAsset.Look[] _looks;
        private int _holder = MatchPlay.Me;
        private float _clock;

        public BandView(SpritePen pen, PoolShapesAsset shapes, TableStyle style, CatLooksAsset.Look[] looks)
        {
            _shapes = shapes;
            _style = style;
            _looks = looks;
            _track = pen.AddPanel("Band", style.Art.Band, ViewOrder.Panel, Color.white);
            _fill = pen.AddPanel("BandFill", shapes.Plate, ViewOrder.PanelFill, PoolPalette.Of(MatchPlay.Me));
            _ticks = pen.AddMany("BandTick", shapes.Square, ViewOrder.PanelTick, PoolPalette.Chalk, Ticks);
            _chevrons = pen.AddMany("BandChevron", shapes.Chevron, ViewOrder.PanelTick, PoolPalette.Of(MatchPlay.Me), Chevrons);
            _chalk = pen.Add("BandChalk", shapes.MarkOf(MatchPlay.Me), ViewOrder.PanelMark, style.ChalkOf(MatchPlay.Me));
            _knob = pen.Add("BandKnob", looks[MatchPlay.Me].Palm, ViewOrder.PanelTop, looks[MatchPlay.Me].Tint);
        }

        /// <summary>그 편의 지난 샷의 자국을 남긴다. 0 이면 지운다.</summary>
        public void Leave(int side, float power)
        {
            _lastPowers[side] = power;
        }

        /// <param name="isCalledOff">당기고 있지만 지금 놓으면 안 쳐진다: 앞발과 찬 색이 흐려진다.</param>
        public void Draw(MatchPlay play, TableLayout layout, float power, bool isPulling, bool isCalledOff, float seconds)
        {
            // 자리를 고를 때는 안내가, 끝난 뒤에는 결과가 이 자리에 선다
            bool isTaken = play.Stage == PlayStage.Seat || play.Stage == PlayStage.Pass || play.Stage == PlayStage.Over;
            Draw(play.Holder, play.Stage == PlayStage.Aim, isTaken, layout, power, isPulling, isCalledOff, seconds);
        }

        /// <param name="holder">지금 띠를 쥔 편.</param>
        /// <param name="isMine">그 편이 칠 때다.</param>
        /// <param name="isTaken">다른 것이 이 자리에 선다: 빈 홈도 안 보인다.</param>
        public void Draw(int holder, bool isMine, bool isTaken, TableLayout layout, float power, bool isPulling, bool isCalledOff, float seconds)
        {
            _clock += seconds;
            if (_holder != holder) Dress(holder);
            float lastPower = _lastPowers[_holder];
            float point = layout.PixelsPerPoint / layout.PixelsPerUnit;
            float unit = Knob * point;
            Vector2 middle = layout.ToTable(layout.Band.center);

            // 왼손이면 오른쪽 끝에서 왼쪽으로 당긴다: 길이에 부호가 붙는다
            float run = layout.FullPull * layout.PullSign * point;
            float start = middle.x - run * 0.5f;
            float alpha = isMine ? 1f : isTaken ? 0f : RestingAlpha;

            SpritePen.Resize(_track, middle, new Vector2(layout.BandWidth, Track) * point, unit);
            SpritePen.Show(_track, alpha > 0f);
            SpritePen.Fade(_track, alpha);
            SpritePen.Show(_fill, isMine && isPulling);
            if (isPulling)
            {
                SpritePen.Resize(_fill, new Vector2(start + run * power * 0.5f, middle.y), new Vector2(Mathf.Abs(run) * power + Track * 0.7f * point, Track * 0.7f * point), unit * 0.6f);
                SpritePen.Fade(_fill, isCalledOff ? RestingAlpha : 1f);
            }

            for (int i = 0; i < Ticks; i++)
            {
                const int Middle = 4;
                SpriteRenderer tick = _ticks[i];
                SpritePen.Show(tick, isMine);
                float share = (i + 1f) / (Ticks + 1f);
                tick.transform.localPosition = new Vector2(start + run * share, middle.y);
                tick.transform.localScale = new Vector3(1.5f * point, (i == Middle ? 20f : 12f) * point, 1f);
                SpritePen.Fade(tick, 0.7f);
            }

            SpritePen.Show(_chalk, lastPower > 0f && isMine);
            SpritePen.Put(_chalk, new Vector2(start + run * lastPower, middle.y), 15f * point);
            var knob = new Vector2(start + run * (isPulling ? power : 0f), middle.y);
            SpritePen.Put(_knob, knob, Knob * point);
            SpritePen.Show(_knob, isMine);
            SpritePen.Fade(_knob, isCalledOff ? CalledOffAlpha : 1f);
            for (int i = 0; i < Chevrons; i++)
            {
                SpriteRenderer chevron = _chevrons[i];
                bool isShown = isMine && !isPulling;
                SpritePen.Show(chevron, isShown);
                if (!isShown) continue;
                float phase = Mathf.Repeat(_clock * 0.6f - i * 0.16f, 1f);
                SpritePen.Put(chevron, knob + Vector2.right * (layout.PullSign * (40f + 22f * i) * point), 20f * point);
                chevron.flipX = layout.IsLeftHanded;
                SpritePen.Fade(chevron, Mathf.Clamp01(1f - Mathf.Abs(phase - 0.5f) * 2f));
            }
        }

        private void Dress(int side)
        {
            _holder = side;
            _fill.color = PoolPalette.Of(side);
            foreach (SpriteRenderer chevron in _chevrons) chevron.color = PoolPalette.Of(side);
            _chalk.sprite = _shapes.MarkOf(side);
            _chalk.color = _style.ChalkOf(side);
            _knob.sprite = _looks[side].Palm;
            _knob.color = _looks[side].Tint;
        }
    }
}
