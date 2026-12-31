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
        private const float HeldAlpha = 0.5f;

        private readonly PoolFeelAsset _feel;
        private readonly MatchSetup _setup;
        private readonly GameObject _root;
        private readonly TableView _table;
        private readonly BallsView _balls;
        private readonly AimView _aim;
        private readonly BandView _band;
        private readonly BoardView _board;
        private readonly SparkView _sparks;
        private readonly LookView _look;
        private readonly PipView _pips;
        private readonly TurnView _turn;
        private readonly SeatedCat[] _cats = new SeatedCat[PoolMatch.Sides];
        private readonly PawArc[] _arcs = new PawArc[PoolMatch.Sides];
        private readonly PawArc[] _choices;
        private float _clock;
        private float _peek;
        private int _peekSide;
        private Vector2 _cueFell;

        public MatchView(MatchSetup setup, PoolFeelAsset feel, PoolShapesAsset shapes, CatLooksAsset looks, string rival)
        {
            _setup = setup;
            _feel = feel;
            var pen = new SpritePen(null, shapes.Material, nameof(MatchView));
            _root = pen.Root.gameObject;
            var both = new[] { looks.Mine, looks.Find(rival) };
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _cats[side] = new SeatedCat(pen, shapes, setup.Table, both[side], side);
                _arcs[side] = new PawArc(pen.Root, shapes.Material, setup.Table, "Arc" + side);
            }

            _table = new TableView(pen, shapes, setup.Table, _cats[MatchPlay.Me].Face, both[MatchPlay.Me]);
            _choices = new PawArc[setup.Table.PocketCount];
            for (int i = 0; i < _choices.Length; i++) _choices[i] = new PawArc(pen.Root, shapes.Material, setup.Table, "Choice" + i);
            _balls = new BallsView(pen, shapes, setup);
            _aim = new AimView(pen, shapes, setup, both[MatchPlay.Me].Paw, both[MatchPlay.Rival].Paw);
            _band = new BandView(pen, shapes, both[MatchPlay.Me].Paw);
            _board = new BoardView(pen, shapes, _cats, both, setup.Rack.Target);
            _sparks = new SparkView(pen, shapes);
            _look = new LookView(pen, shapes, setup);
            _pips = new PipView(pen, shapes);
            _turn = new TurnView(pen, shapes);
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
        public void On(MatchPlay play, in PlayMoment moment)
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
                    Fall(moment, place);
                    if (moment.Ball != BallSet.Cue) _cats[moment.Side].Cheer(CheerSeconds);
                    break;
                case PlayMomentKind.Again:
                    _turn.Give(moment.Side, place);
                    break;
                case PlayMomentKind.AgainLost:
                    _turn.Lose(moment.Side, _cueFell);
                    break;
                case PlayMomentKind.CueReturned:
                    _balls.ReturnCue();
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
            _aim.Draw(play, (float)hand.Power, hand.IsPulling);
            _look.Draw(play, pulse, seconds);
            DrawCats(play, seconds);
            _band.Draw(play, layout, (float)hand.Power, hand.IsPulling, hand.IsTooWeak, seconds);
            _pips.Draw(_board, seconds);
            _board.Draw(play, _pips, layout, pulse, seconds);
            _turn.Draw(play, _board, pulse, seconds);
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
            const float QuietRim = 0.12f;
            bool isHolding = play.HeldSeat != PoolMatch.NoSeat;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                // 앞발이 나올 때도 또렷해진다: 누구 차례든 그 앞발의 자리에서 일어난 일이다
                bool isBright = (_peek > 0f && _peekSide == side) || (play.Stage == PlayStage.Tap && play.TapSide == side);
                _arcs[side].Show(play.SeatOf(side), EdgeReach(side), PoolPalette.Of(side), isBright ? PeekFill : Fill, isBright ? 1f : Rim);
            }

            // 고를 수 있는 자리마다 앉으면 닿을 데를 옅게 보인다. 하나를 누르고 있으면 나머지는 물러난다.
            for (int i = 0; i < _choices.Length; i++)
            {
                bool isShown = play.Stage == PlayStage.Seat && i != play.SeatOf(MatchPlay.Me) && play.Match.CanSit(i);
                if (isShown) _choices[i].Show(i, EdgeReach(MatchPlay.Me), PoolPalette.Of(MatchPlay.Me), 0f, isHolding ? QuietRim : ChoiceRim);
                else _choices[i].Hide();
            }
        }

        // 규칙은 공의 중심으로 잰다. 호를 공의 반지름만큼 안쪽에 그리면 "호에 닿은 공은 앞발이 닿는 공" 이 꼭 맞는 말이 된다.
        private double EdgeReach(int side) => _setup.ReachOf(side) - _setup.Tuning.BallRadius;

        private void DrawCats(MatchPlay play, float seconds)
        {
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                SeatedCat cat = _cats[side];
                bool isBusy = play.Turn == side && play.Stage != PlayStage.Opening && play.Stage != PlayStage.Over && play.Stage != PlayStage.Roll;
                bool isHeld = side == MatchPlay.Me && play.HeldSeat != PoolMatch.NoSeat && play.HeldSeat != play.Match.SeatOf(side);
                cat.Draw(play.SeatOf(side), isBusy, isHeld ? HeldAlpha : 1f, seconds, _feel.Hop);
                bool isTapping = play.Stage == PlayStage.Tap && play.TapSide == side;
                if (isTapping) Tap(play, cat);
                else cat.HidePaw();
                if (!isTapping && TryGetWaiting(play, side, out Vector2 target)) cat.Wait(target);
                else cat.HideWaiting();
            }
        }

        // 옅은 앞발이 기다리는 데: 지금 떨어뜨릴 공, 없으면 상대가 받으려는 공이 설 자리
        private bool TryGetWaiting(MatchPlay play, int side, out Vector2 target)
        {
            int ball = play.DropOf(side);
            if (ball == BallSet.None || !play.IsBallShown(ball)) return _look.TryGetCatch(play, out target) && side == MatchPlay.Rival;
            play.BallAt(ball, out double x, out double y);
            target = new Vector2((float)x, (float)y);
            return true;
        }

        // 앞발이 천천히 나와 닿고, 빨리 거둔다
        private void Tap(MatchPlay play, SeatedCat cat)
        {
            var progress = (float)play.TapProgress;
            play.Record.PositionAt(play.TapBall, play.Record.Duration, out double x, out double y);
            var target = new Vector2((float)x, (float)y);
            if (play.IsTapInVain)
            {
                Miss(play, cat, target, progress);
                return;
            }

            float outward = progress < _feel.TapTouch ? Mathf.SmoothStep(0f, 1f, progress / _feel.TapTouch) : 1f - (progress - _feel.TapTouch) / (1f - _feel.TapTouch);
            cat.Reach(target, outward);
        }

        // 끝까지 뻗어도 공의 바로 앞이다: 허공을 두 번 젓고 거둔다. 발끝은 호의 끝을 넘지 않는다.
        private void Miss(MatchPlay play, SeatedCat cat, Vector2 ball, float progress)
        {
            const float OutShare = 0.25f;
            const float BackShare = 0.8f;
            const float Swings = 2f;
            const float SwingDegrees = 13f;
            ref readonly Pocket hole = ref _setup.Table.PocketAt(play.Match.SeatOf(play.TapSide));
            var from = new Vector2((float)hole.X, (float)hole.Y);
            float swing = Mathf.Clamp01((progress - OutShare) / (BackShare - OutShare));
            float angle = SwingDegrees * Mathf.Sin(swing * Swings * 2f * Mathf.PI);
            Vector2 tip = (ball - from).normalized * (float)EdgeReach(play.TapSide);
            float outward = progress < OutShare ? progress / OutShare : progress > BackShare ? (1f - progress) / (1f - BackShare) : 1f;
            cat.Reach(from + (Vector2)(Quaternion.Euler(0f, 0f, angle) * tip), Mathf.SmoothStep(0f, 1f, outward));
        }

        private void Fall(in PlayMoment moment, Vector2 from)
        {
            ref readonly Pocket hole = ref _setup.Table.PocketAt(moment.Other);
            var to = new Vector2((float)hole.X, (float)hole.Y);
            _balls.Drop(moment.Ball, from, to);
            if (moment.Ball == BallSet.Cue)
            {
                // 앞발이 떨어뜨렸으면 가위표가 고양이의 얼굴을 덮지 않게 공이 있던 데에 뜬다
                _cueFell = moment.Kind == PlayMomentKind.Tapped ? from : to;
                return;
            }

            _sparks.Ring(to, PoolPalette.Of(moment.Side));
            _pips.Fly(moment.Side, to);
        }
    }
}
