using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 첫 실행의 4초 (허브 §10.3): 불 꺼진 당구장의 창으로 내 고양이가 들어와 초크 곁을 지나 천을 가로질러 제 구멍에 쏙 들어간다. 모찌가 맞은편에서 고개를 내민다.
    /// 끝난 그림이 첫 한 수의 그림 그대로라 이어서 바로 칠 수 있다.
    /// </summary>
    internal sealed class ArrivalScene : TableScene
    {
        private const float Peek = 0.35f;
        private const float Peeked = 0.95f;
        private const float Climb = 1.25f;
        private const float Climbed = 1.5f;
        internal const float Leap = 1.65f;
        internal const float Landed = 2.1f;
        internal const float Home = 2.8f;
        internal const float RivalUp = 3.2f;
        private const float End = 4f;
        private const float DarkAtFirst = 0.62f;
        private const float StepLength = 0.075f;

        private readonly RunnerCat _runner;
        private readonly PrintView _prints;
        private readonly SeatedCat[] _cats = new SeatedCat[PoolMatch.Sides];
        private readonly SpritePen[] _pens = new SpritePen[PoolMatch.Sides];
        private readonly int[] _seats;
        private readonly float _sill;
        private readonly Vector2 _landing;
        private readonly Vector2 _home;
        private readonly float _hopSeconds;
        private Vector2 _stepped;

        public ArrivalScene(PoolShapesAsset shapes, TableStyle style, PoolTable table, OneShot first, PoolTuning tuning, NightSky sky, float hopSeconds)
            : base(shapes, style, table, sky, new[] { End })
        {
            const float Aside = 0.72f;
            const float Down = 0.7f;
            const float ShadowAlpha = 0.25f;
            _hopSeconds = hopSeconds;
            _sill = RoomView.SillTop((float)table.Length);
            _landing = new Vector2(Aside, (float)table.Length * Down);
            _seats = new[] { first.Seat, first.RivalSeat };
            ref readonly Pocket hole = ref table.PocketAt(first.Seat);
            _home = new Vector2((float)hole.X, (float)hole.Y);
            _runner = new RunnerCat(Pen, style.Mine, "Runner");
            _runner.IsOutside = true;
            _prints = new PrintView(Pen, shapes, style, TablePlan.Of(table));
            var both = new[] { style.Mine, style.Find(first.Cat) };
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _pens[side] = new SpritePen(Pen.Root, shapes.Material, "Seat" + side);
                _cats[side] = new SeatedCat(_pens[side], shapes, table, both[side], side);
                _pens[side].Root.gameObject.SetActive(false);
            }

            SpriteMask outside = Pen.AddMask("Outside", shapes.Square, ViewOrder.Outside);
            SpritePen.Cover(outside, new Rect(-1f, _sill, (float)table.Width + 2f, 1f));

            Color shadow = PoolPalette.Ink;
            shadow.a = ShadowAlpha;
            MatchState laid = first.Lay(first.Seat, false);
            for (int ball = 0; ball < laid.Xs.Length; ball++)
            {
                var place = new Vector2((float)laid.Xs[ball], (float)laid.Ys[ball]);
                float across = (float)tuning.BallRadius * 2f;
                SpritePen.Put(Pen.Add("Shadow" + ball, shapes.Disc, ViewOrder.BallShadow, shadow), place + BallsView.ShadowOffset, across);
                SpritePen.Put(Pen.Add("Ball" + ball, style.Art.Ball(ball), ViewOrder.Ball, Color.white), place, across);
            }
        }

        protected override float Darkness => DarkAtFirst * (1f - Mathf.SmoothStep(0f, 1f, ShareOf(Landed, RivalUp)));

        public override void Release()
        {
            foreach (SeatedCat cat in _cats) cat.Release();
            base.Release();
        }

        protected override void Play(TableLayout layout, float seconds)
        {
            DrawRunner();
            _prints.Draw(false, seconds);
            Seat(MatchPlay.Me, Home, seconds);
            Seat(MatchPlay.Rival, RivalUp, seconds);
        }

        private void DrawRunner()
        {
            const float Hidden = 0.4f;
            const float LeapHeight = 0.12f;
            var sill = new Vector2(_landing.x - 0.12f, _sill);
            if (Time < Climb)
            {
                _runner.Sit(sill + Vector2.down * (Hidden * (1f - Mathf.SmoothStep(0f, 1f, ShareOf(Peek, Peeked))) + 0.05f));
                return;
            }

            _runner.IsOutside = false;
            if (Time < Leap)
            {
                _runner.Sit(sill + Vector2.up * (0.06f * Mathf.Sin(ShareOf(Climb, Climbed) * Mathf.PI)));
            }
            else if (Time < Landed)
            {
                float share = ShareOf(Leap, Landed);
                _runner.Run(Vector2.Lerp(sill, _landing, share) + Vector2.up * (LeapHeight * Mathf.Sin(share * Mathf.PI)), Vector2.right, Time);
                _stepped = _landing;
            }
            else if (Time < Home)
            {
                Vector2 place = Vector2.Lerp(_landing, _home, ShareOf(Landed, Home));
                _runner.Run(place, _home - _landing, Time);
                Walk(place);
            }
            else
            {
                _runner.Hide();
            }
        }

        private void Walk(Vector2 place)
        {
            Vector2 toward = (_home - _landing).normalized;
            while ((place - _stepped).magnitude >= StepLength)
            {
                _stepped += toward * StepLength;
                _prints.Step(MatchPlay.Me, _stepped, toward);
            }
        }

        private void Seat(int side, float from, float seconds)
        {
            GameObject shown = _pens[side].Root.gameObject;
            if (Time < from) return;
            if (!shown.activeSelf)
            {
                shown.SetActive(true);
                _cats[side].Rise();
            }

            _cats[side].Draw(_seats[side], false, false, default, false, seconds, _hopSeconds);
        }
    }
}
