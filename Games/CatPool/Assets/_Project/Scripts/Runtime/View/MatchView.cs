using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>한 판의 그림 전부. 판을 열 때 만들고, 프레임마다 MatchPlay 가 주는 대로 놓는다. 아무것도 정하지 않는다. Draw 와 On 은 할당하지 않는다.</summary>
    public sealed class MatchView
    {
        private const float PulseSeconds = 0.9f;
        private const float CheerSeconds = 1.1f;
        private const float HeldAlpha = 0.8f;

        private readonly PoolFeelAsset _feel;
        private readonly MatchSetup _setup;
        private readonly GameObject _root;
        private readonly TableView _table;
        private readonly BallsView _balls;
        private readonly AimView _aim;
        private readonly BandView _band;
        private readonly BoardView _board;
        private readonly SparkView _sparks;
        private readonly SeatedCat[] _cats = new SeatedCat[PoolMatch.Sides];
        private readonly PawArc[] _arcs = new PawArc[PoolMatch.Sides];
        private readonly PawArc[] _choices;
        private float _clock;
        private float _peek;
        private int _peekSide;

        public MatchView(MatchSetup setup, PoolFeelAsset feel, PoolShapesAsset shapes, CatLooksAsset looks, string rival)
        {
            _setup = setup;
            _feel = feel;
            var pen = new SpritePen(null, shapes.Material, nameof(MatchView));
            _root = pen.Root.gameObject;
            var both = new[] { looks.Mine, looks.Find(rival) };
            _table = new TableView(pen, shapes, setup.Table);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _cats[side] = new SeatedCat(pen, shapes, setup.Table, both[side], side);
                _arcs[side] = new PawArc(pen.Root, shapes.Material, setup.Table, "Arc" + side);
            }

            _choices = new PawArc[setup.Table.PocketCount];
            for (int i = 0; i < _choices.Length; i++) _choices[i] = new PawArc(pen.Root, shapes.Material, setup.Table, "Choice" + i);
            _balls = new BallsView(pen, shapes, setup);
            _aim = new AimView(pen, shapes, setup, both[MatchPlay.Me].Paw, both[MatchPlay.Rival].Paw);
            _band = new BandView(pen, shapes, both[MatchPlay.Me].Paw);
            _board = new BoardView(pen, shapes, _cats, both, setup.Rack.Target);
            _sparks = new SparkView(pen, shapes);
        }

        /// <summary>고양이를 톡 했다: 그 앞발 호가 잠깐 또렷해진다.</summary>
        public void Peek(int side)
        {
            _peekSide = side;
            _peek = _feel.PeekSeconds;
        }

        /// <summary>띠에 초크 자국을 남긴다.</summary>
        public void LeaveChalk(double power)
        {
            _band.Leave((float)power);
        }

        /// <summary>방금 일어난 일을 그림에 보탠다.</summary>
        public void On(in PlayMoment moment)
        {
            var place = new Vector2((float)moment.X, (float)moment.Y);
            var strength = (float)(moment.Speed / _setup.Tuning.MaxSpeed);
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                case PlayMomentKind.BallHit:
                    _sparks.Star(place, strength);
                    break;
                case PlayMomentKind.Pocketed:
                case PlayMomentKind.Tapped:
                    Fall(moment.Ball, place, moment.Other, moment.Side);
                    if (moment.Ball != BallSet.Cue) _cats[moment.Side].Cheer(CheerSeconds);
                    break;
                case PlayMomentKind.Seated:
                    // 나는 누르고 있는 동안 이미 거기 앉아 보였다. 상대는 옮겼을 때만 뛴다.
                    if (moment.Side == MatchPlay.Rival && moment.HasMoved) _cats[moment.Side].HopFrom(moment.Other);
                    break;
                case PlayMomentKind.Won:
                    _cats[moment.Side].Cheer(float.PositiveInfinity);
                    break;
            }
        }

        public void Draw(MatchPlay play, TableHand hand, TableLayout layout, float seconds)
        {
            _clock += seconds;
            _peek -= seconds;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 2f * Mathf.PI / PulseSeconds);
            _table.Draw(play, pulse);
            DrawArcs(play);
            _balls.Draw(play, pulse, seconds);
            _aim.Draw(play, (float)hand.Power, hand.IsPulling, pulse);
            DrawCats(play, seconds);
            _band.Draw(play, layout, (float)hand.Power, hand.IsPulling, hand.IsTooWeak, seconds);
            _board.Draw(play, layout, pulse, seconds);
            _sparks.Draw(seconds);
        }

        public void Release()
        {
            foreach (SeatedCat cat in _cats) cat.Release();
            foreach (PawArc arc in _arcs) arc.Release();
            foreach (PawArc arc in _choices) arc.Release();
            Object.Destroy(_root);
        }

        private void DrawArcs(MatchPlay play)
        {
            const float Fill = 0.16f;
            const float Rim = 0.75f;
            const float PeekFill = 0.4f;
            const float ChoiceRim = 0.3f;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                bool isPeeked = _peek > 0f && _peekSide == side;
                _arcs[side].Show(play.SeatOf(side), _setup.ReachOf(side), PoolPalette.Of(side), isPeeked ? PeekFill : Fill, isPeeked ? 1f : Rim);
            }

            // 고를 수 있는 자리마다 앉으면 닿을 데를 옅게 보인다
            for (int i = 0; i < _choices.Length; i++)
            {
                bool isShown = play.Stage == PlayStage.Seat && i != play.SeatOf(MatchPlay.Me) && play.Match.CanSit(i);
                if (isShown) _choices[i].Show(i, _setup.ReachOf(MatchPlay.Me), PoolPalette.Of(MatchPlay.Me), 0f, ChoiceRim);
                else _choices[i].Hide();
            }
        }

        private void DrawCats(MatchPlay play, float seconds)
        {
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                bool isBusy = play.Turn == side && play.Stage != PlayStage.Opening && play.Stage != PlayStage.Over && play.Stage != PlayStage.Roll;
                bool isHeld = side == MatchPlay.Me && play.HeldSeat != PoolMatch.NoSeat;
                _cats[side].Draw(play.SeatOf(side), isBusy, isHeld ? HeldAlpha : 1f, seconds, _feel.Hop);
                if (play.Stage == PlayStage.Tap && play.TapSide == side) Tap(play, _cats[side]);
                else _cats[side].HidePaw();
            }
        }

        // 앞발이 천천히 나와 닿고, 빨리 거둔다
        private void Tap(MatchPlay play, SeatedCat cat)
        {
            var progress = (float)play.TapProgress;
            float outward = progress < _feel.TapTouch ? Mathf.SmoothStep(0f, 1f, progress / _feel.TapTouch) : 1f - (progress - _feel.TapTouch) / (1f - _feel.TapTouch);
            play.Record.PositionAt(play.TapBall, play.Record.Duration, out double x, out double y);
            cat.Reach(new Vector2((float)x, (float)y), outward);
        }

        private void Fall(int ball, Vector2 from, int pocket, int side)
        {
            ref readonly Pocket hole = ref _setup.Table.PocketAt(pocket);
            var to = new Vector2((float)hole.X, (float)hole.Y);
            _balls.Drop(ball, from, to);
            _sparks.Ring(to, PoolPalette.Of(side));
        }
    }
}
