using System.Collections.Generic;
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

        /// <summary>앞발 호의 테의 짙기 (LooksTests 가 화면의 색을 잰다).</summary>
        internal const float ArcRim = 0.9f;

        /// <summary>안 닿은 앞발이 다 뻗고 젓기 시작하는 때 (TapProgress).</summary>
        internal const float VainSwingFrom = 0.25f;

        private readonly PoolFeelAsset _feel;
        private readonly TableStyle _style;
        private readonly MatchSetup _setup;
        private readonly GameObject _root;
        private readonly TableView _table;
        private readonly RoomView _room;
        private readonly NapView _naps;
        private readonly PrintView _prints;
        private readonly GazeView _gaze;
        private readonly SpritePen _tablePen;
        private readonly BallsView _balls;
        private readonly AimView _aim;
        private readonly BandView _band;
        private readonly BoardView _board;
        private readonly SparkView _sparks;
        private readonly LookView _look;
        private readonly PipView _pips;
        private readonly TurnView _turn;
        private readonly LessonView _lesson;
        private readonly SeatedCat[] _cats = new SeatedCat[PoolMatch.Sides];
        private readonly CueCat[] _cueCats = new CueCat[PoolMatch.Sides];
        private readonly PawArc[] _arcs = new PawArc[PoolMatch.Sides];
        private readonly PawArc[] _choices;
        private float _clock;
        private float _peek;
        private int _peekSide;
        private Vector2 _cueFell;
        private bool _isHard;
        private float _shake = 1f;

        internal MatchView(MatchSetup setup, PoolFeelAsset feel, PoolShapesAsset shapes, TableStyle style, string rival, NightSky sky, OneShot problem = null)
        {
            _setup = setup;
            _feel = feel;
            _style = style;
            TableArtAsset art = style.Art;
            _root = new GameObject(nameof(MatchView));

            // 흔들리는 것은 당구대뿐이다. 칠판과 띠, 방은 가만히 있다.
            var room = new SpritePen(_root.transform, shapes.Material, "Room");
            var pen = new SpritePen(_root.transform, shapes.Material, "Table");
            var panel = new SpritePen(_root.transform, shapes.Material, "Panel");
            _tablePen = pen;
            TablePlan plan = TablePlan.Of(setup.Table);
            _prints = new PrintView(pen, shapes, style, plan);
            var both = new[] { style.Mine, style.Find(rival) };
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _cats[side] = new SeatedCat(pen, shapes, setup.Table, both[side], side);
                _cueCats[side] = new CueCat(pen, setup, plan, _prints, both[side], both[1 - side], side);
                _arcs[side] = new PawArc(pen.Root, shapes.Material, plan, "Arc" + side);
            }

            _table = new TableView(pen, shapes, style, setup.Table, _cats, both);
            _room = new RoomView(room, style, sky, (float)setup.Table.Width, (float)setup.Table.Length);
            _naps = new NapView(pen, style, setup.Table, rival);
            _gaze = new GazeView(setup);
            _choices = new PawArc[setup.Table.PocketCount];
            for (int i = 0; i < _choices.Length; i++) _choices[i] = new PawArc(pen.Root, shapes.Material, plan, "Choice" + i);
            _balls = new BallsView(pen, shapes, art, setup);
            _aim = new AimView(pen, shapes, setup);
            _band = new BandView(panel, shapes, style, both);
            _board = new BoardView(panel, shapes, art, both, problem?.ColourCount ?? setup.Rack.Target, problem == null ? setup.Rack.Target : 0);
            _sparks = new SparkView(pen, shapes);
            _look = new LookView(pen, shapes, setup);
            _pips = new PipView(panel, shapes);
            _turn = new TurnView(panel, shapes);
            if (problem != null) _lesson = new LessonView(pen, shapes, both[MatchPlay.Me]);
        }

        /// <summary>그 편이 마지막으로 흰 공까지 뛰어나온 길의 발자국.</summary>
        public IReadOnlyList<Footprint> RunOf(int side) => _prints.RunOf(side);

        /// <summary>고양이를 톡 했다: 그 앞발 호가 잠깐 또렷해진다.</summary>
        public void Peek(int side)
        {
            _peekSide = side;
            _peek = _feel.PeekSeconds;
        }

        /// <summary>띠에 그 편의 초크 자국을 남긴다.</summary>
        public void LeaveChalk(int side, double power)
        {
            _band.Leave(side, (float)power);
        }

        /// <summary>이 한 수를 못 푼 수. 귀띔이 이것으로 나온다.</summary>
        public int Tries { get; set; }

        /// <summary>앞발이 손짓을 가르치고 있나.</summary>
        public bool IsCoaching => _lesson != null && _lesson.IsCoaching;

        /// <summary>느린 끝 구름에 앞발의 끝에서 들락 말락 하는 공이 있나.</summary>
        public bool IsTeetering => _gaze.IsTeetering;

        /// <summary>점수 칸을 가리킨다.</summary>
        public void PointAtSlots(float seconds)
        {
            _board.Point(seconds);
        }

        /// <summary>방금 일어난 일을 그림에 보탠다.</summary>
        public void On(MatchPlay play, in PlayMoment moment)
        {
            var place = new Vector2((float)moment.X, (float)moment.Y);
            var strength = (float)(moment.Speed / _setup.Tuning.MaxSpeed);
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    Strike(play, moment.Side, place, strength);
                    break;
                case PlayMomentKind.BallHit:
                    _sparks.Star(place, strength);
                    ShakeOnce();
                    break;
                case PlayMomentKind.SoftHit:
                    Press(moment.Other, place);
                    break;
                case PlayMomentKind.Pocketed:
                case PlayMomentKind.Tapped:
                    Fall(moment, place);
                    if (moment.Kind == PlayMomentKind.Tapped) _gaze.Drop(moment.Side, moment.Ball);
                    if (moment.Ball != BallSet.Cue && moment.Kind == PlayMomentKind.Pocketed) _cats[moment.Side].Cheer(CheerSeconds);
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
                    // 사람은 누르고 있는 동안 이미 거기 앉아 보였다. 상대는 옮겼을 때만 뛴다.
                    if (!moment.HasMoved) break;
                    if (!play.IsByHand(moment.Side)) _cats[moment.Side].HopFrom(moment.Other);
                    else _cats[moment.Side].Rise();
                    break;
                case PlayMomentKind.Solved:
                    _cats[moment.Side].Cheer(float.PositiveInfinity);
                    break;
                case PlayMomentKind.Won:
                    _cats[moment.Side].Cheer(float.PositiveInfinity);
                    _cats[1 - moment.Side].Sink();
                    break;
            }
        }

        public void Draw(MatchPlay play, TableHand hand, TableLayout layout, float seconds)
        {
            _clock += seconds;
            _peek -= seconds;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 2f * Mathf.PI / PulseSeconds);
            _room.Draw(layout);
            Shake(seconds);
            _table.Draw(play, _look.AimedHole(play), pulse, seconds);
            _naps.Draw(seconds);
            DrawArcs(play);
            _balls.Draw(play, pulse, seconds);

            // 놓아도 안 쳐질 때는 고양이가 앞발을 거두고 물러난다: 손가락이 띠를 가려도 보인다
            bool isAboutToShoot = hand.IsPulling && !hand.IsCalledOff;
            for (int side = 0; side < PoolMatch.Sides; side++) _cueCats[side].Draw(play, (float)hand.Power, isAboutToShoot, seconds);
            _prints.Draw(play.Stage == PlayStage.Aim || play.Stage == PlayStage.Seat, seconds);
            _aim.Draw(play);
            _look.Draw(play, pulse, seconds);
            _gaze.Draw(play, seconds);
            DrawCats(play, seconds);
            _band.Draw(play, layout, (float)hand.Power, hand.IsPulling, hand.IsCalledOff, seconds);
            _pips.Draw(_board, seconds);
            _board.Draw(play, _pips, layout, pulse, seconds);
            _turn.Draw(play, _board, pulse, seconds);
            _sparks.Draw(seconds);
            _lesson?.Draw(play, layout, Tries, hand.IsTouched, pulse, seconds);
        }

        public void Release()
        {
            foreach (SeatedCat cat in _cats) cat.Release();
            foreach (CueCat cat in _cueCats) cat.Release();
            foreach (PawArc arc in _arcs) arc.Release();
            foreach (PawArc arc in _choices) arc.Release();
            Object.Destroy(_root);
        }

        private void Strike(MatchPlay play, int side, Vector2 cue, float strength)
        {
            const float Hardest = 0.92f;
            _isHard = strength >= Hardest;
            _cueCats[side].Strike(play, cue);
            _sparks.Star(cue, strength);
            if (!_style.IsCalm) _sparks.Puff(cue, new Vector2((float)play.AimX, (float)play.AimY), _style.ChalkOf(side), strength);
        }

        private void Press(int pocket, Vector2 ball)
        {
            if (_naps.TryPress(ball, (float)_setup.Tuning.BallRadius)) return;
            ref readonly Pocket hole = ref _setup.Table.PocketAt(pocket);
            Vector2 toward = new Vector2((float)hole.X, (float)hole.Y) - ball;
            _table.Press(pocket, toward);
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                if (_cats[side].Seat == pocket) _cats[side].Press(toward);
            }
        }

        // 가장 센 샷의 첫 부딪힘에만 한 번
        private void ShakeOnce()
        {
            if (!_isHard) return;
            _isHard = false;
            if (!_style.IsCalm) _shake = 0f;
        }

        private void Shake(float seconds)
        {
            const float Seconds = 0.22f;
            const float Depth = 0.009f;
            const float Swings = 3f;
            if (_shake >= 1f) return;
            _shake = Mathf.Min(1f, _shake + seconds / Seconds);
            float off = Depth * (1f - _shake) * Mathf.Sin(_shake * Swings * 2f * Mathf.PI);
            _tablePen.Root.localPosition = new Vector3(off, off * 0.5f, 0f);
        }

        private void DrawArcs(MatchPlay play)
        {
            const float Fill = 0.16f;
            const float PeekFill = 0.4f;
            const float ChoiceRim = 0.3f;
            bool isHolding = play.HeldSeat != PoolMatch.NoSeat;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                // 앞발이 나올 때도 또렷해진다: 누구 차례든 그 앞발의 자리에서 일어난 일이다
                bool isBright = (_peek > 0f && _peekSide == side) || (play.Stage == PlayStage.Tap && play.TapSide == side);
                FindTouches(play, side);
                _arcs[side].Show(play.SeatOf(side), EdgeReach(side), PoolPalette.Of(side), isBright ? PeekFill : Fill, isBright ? 1f : ArcRim);
            }

            // 고를 수 있는 자리마다 앉으면 닿을 데를 옅게 보인다. 하나를 누르고 있으면 그 자리의 것만 남는다.
            for (int i = 0; i < _choices.Length; i++)
            {
                bool isShown = play.Stage == PlayStage.Seat && !isHolding && i != play.SeatOf(play.Holder) && play.Match.CanSit(i);
                if (isShown) _choices[i].Show(i, EdgeReach(play.Holder), PoolPalette.Of(play.Holder), 0f, ChoiceRim);
                else _choices[i].Hide();
            }
        }

        // 멎어 있는 공 가운데 호의 테에 걸친 것. 안에 다 든 공은 말할 것이 없다.
        private void FindTouches(MatchPlay play, int side)
        {
            PawArc arc = _arcs[side];
            arc.ClearTouches();
            if (play.Stage == PlayStage.Roll) return;
            ref readonly Pocket hole = ref _setup.Table.PocketAt(play.SeatOf(side));
            double reach = _setup.ReachOf(side);
            double inside = reach - 2.0 * _setup.Tuning.BallRadius;
            for (int ball = 0; ball < _setup.BallCount; ball++)
            {
                if (!play.IsBallShown(ball)) continue;
                play.BallAt(ball, out double x, out double y);
                if (hole.IsWithin(x, y, reach) && !hole.IsWithin(x, y, inside)) arc.Touch(new Vector2((float)x, (float)y));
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
                bool isHeld = side == play.Holder && play.HeldSeat != PoolMatch.NoSeat && play.HeldSeat != play.Match.SeatOf(side);
                cat.Draw(play.SeatOf(side), isBusy, _cueCats[side].IsOut, _gaze.Of(side), isHeld, seconds, _feel.Hop);
                bool isTapping = play.Stage == PlayStage.Tap && play.TapSide == side;
                if (isTapping) Tap(play, cat);
                else cat.HidePaw();
                if (!isTapping && !_cueCats[side].IsOut && TryGetWaiting(play, side, out Vector2 target)) cat.Wait(target);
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
            const float BackShare = 0.8f;
            const float Swings = 2f;
            const float SwingDegrees = 13f;
            ref readonly Pocket hole = ref _setup.Table.PocketAt(play.Match.SeatOf(play.TapSide));
            var from = new Vector2((float)hole.X, (float)hole.Y);
            float swing = Mathf.Clamp01((progress - VainSwingFrom) / (BackShare - VainSwingFrom));
            float angle = SwingDegrees * Mathf.Sin(swing * Swings * 2f * Mathf.PI);
            Vector2 tip = (ball - from).normalized * (float)EdgeReach(play.TapSide);
            float outward = progress < VainSwingFrom ? progress / VainSwingFrom : progress > BackShare ? (1f - progress) / (1f - BackShare) : 1f;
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
