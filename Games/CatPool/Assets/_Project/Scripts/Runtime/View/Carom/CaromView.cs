using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 옆 당구대의 한 판의 그림 (포켓볼의 MatchView 와 같은 짜임). 일이 나면 On 으로 듣고, 프레임마다 CaromPlay 의 지금을 그대로 옮긴다.
    /// 만든 뒤에는 그림을 켜고 끄고 옮기기만 한다: 치는 동안 할당하지 않는다.
    /// </summary>
    internal sealed class CaromView
    {
        private const float PulseSeconds = 1.4f;
        private const float CheerSeconds = 1.6f;

        // 친 순간 잡고 있던 앞발을 거두는 때
        private const float LetGoSeconds = 0.12f;
        private const float RivalPower = 0.5f;

        private readonly CaromSetup _setup;
        private readonly TablePlan _plan;
        private readonly TableStyle _style;
        private readonly PoolFeelAsset _feel;
        private readonly GameObject _root;
        private readonly RoomView _room;
        private readonly CaromTableView _table;
        private readonly RailSpot _spot;
        private readonly RailCat[] _cats = new RailCat[CaromMatch.Sides];
        private readonly CueCat[] _cueCats = new CueCat[CaromMatch.Sides];
        private readonly PawArc[] _arcs = new PawArc[CaromMatch.Sides];
        private readonly PawArc[] _choices;
        private readonly PrintView _prints;
        private readonly SpinBallsView _balls;
        private readonly CaromAimView _aim;
        private readonly CaromLookView _look;
        private readonly HoldView _hold;
        private readonly CushionView _cushions;
        private readonly BeadRow _beads;
        private readonly TrailView _trail;
        private readonly CaromLessonView _lesson;
        private readonly BandView _band;
        private readonly TipView _tip;
        private readonly BoardView _board;
        private readonly SparkView _sparks;
        private readonly float[] _reaches = new float[CaromMatch.Sides];
        private readonly Vector2[] _reachedTo = new Vector2[CaromMatch.Sides];
        private float _clock;

        /// <param name="style">고른 꾸미기와 흔들림 줄이기.</param>
        /// <param name="rival">상대 고양이의 이름.</param>
        /// <param name="lesson">연습이면 그 연습.</param>
        public CaromView(CaromSetup setup, PoolFeelAsset feel, PoolShapesAsset shapes, CaromArtAsset art, TableStyle style, string rival, NightSky sky, CaromLesson lesson = null)
        {
            _setup = setup;
            _feel = feel;
            _style = style;
            _root = new GameObject(nameof(CaromView));
            var room = new SpritePen(_root.transform, shapes.Material, "Room");
            var pen = new SpritePen(_root.transform, shapes.Material, "Table");
            var panel = new SpritePen(_root.transform, shapes.Material, "Panel");
            var radius = (float)setup.Tuning.BallRadius;
            _plan = TablePlan.Of(setup.Table, radius);
            _spot = new RailSpot(_plan);
            _prints = new PrintView(pen, shapes, style, _plan);
            var both = new[] { style.Mine, style.Find(rival) };
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                _cats[side] = new RailCat(pen, shapes, art, _spot, both[side], side);
                _cueCats[side] = new CueCat(pen, _plan, _prints, both[side], both[1 - side], side);
                _arcs[side] = new PawArc(pen.Root, shapes.Material, _plan, "Arc" + side);
            }

            _choices = new PawArc[_plan.SeatCount];
            for (int i = 0; i < _choices.Length; i++) _choices[i] = new PawArc(pen.Root, shapes.Material, _plan, "Choice" + i);
            _table = new CaromTableView(pen, shapes, art, style.Cloth, _plan, _spot);
            _room = new RoomView(room, style, sky, (float)setup.Table.Width, (float)setup.Table.Length);
            _balls = new SpinBallsView(pen, shapes, art, setup.BallCount, radius);
            _aim = new CaromAimView(pen, shapes, setup);
            _look = new CaromLookView(pen, shapes, radius);
            _hold = new HoldView(pen, shapes, art, setup, style.IsCalm);
            _cushions = new CushionView(pen, shapes, art, setup, style.IsCalm);
            _beads = new BeadRow(panel, shapes, art, setup.Game == CaromGame.Three ? setup.Cushions : 0, style.IsCalm);
            if (lesson != null)
            {
                _trail = new TrailView(pen, shapes);
                _lesson = new CaromLessonView(panel, shapes, both[CaromPlay.Me], lesson);
            }

            _band = new BandView(panel, shapes, style, both);
            _tip = new TipView(panel, shapes, art);

            // 연습은 한 번 넣으면 끝난다
            _board = new BoardView(panel, shapes, style.Art, both, lesson == null ? setup.TargetOf(CaromPlay.Me) : 1, lesson == null ? setup.TargetOf(CaromPlay.Rival) : 0);
            _sparks = new SparkView(pen, shapes);
        }

        /// <summary>차례의 숫자와 가위표 (시험이 본다).</summary>
        internal HoldView Hold => _hold;
        internal CushionView Cushions => _cushions;
        internal BeadRow Beads => _beads;
        internal TrailView Trail => _trail;
        internal CaromLessonView Lesson => _lesson;
        internal SpinBallsView Balls => _balls;

        /// <summary>띠에 그 편의 초크 자국을 남긴다.</summary>
        public void LeaveChalk(int side, double power)
        {
            _band.Leave(side, (float)power);
        }

        /// <summary>잠긴 것을 만졌다: 무엇을 해야 하는지 바로 보인다.</summary>
        public void Coach() => _lesson?.Hurry();

        /// <summary>방금 일어난 일을 그림에 보탠다.</summary>
        public void On(CaromPlay play, in CaromMoment moment)
        {
            var place = new Vector2((float)moment.X, (float)moment.Y);
            var strength = (float)(moment.Speed / _setup.Tuning.TopSpeed);
            switch (moment.Kind)
            {
                case CaromMomentKind.Struck:
                    _cushions.Begin();
                    Strike(play, moment.Side, place, strength);
                    break;
                case CaromMomentKind.BallHit:
                    _sparks.Star(place, strength);
                    break;
                case CaromMomentKind.First:
                    _hold.Pop(moment.Ball);
                    _sparks.Ring(BallAt(play, moment.Ball), PoolPalette.Of(moment.Side));
                    break;
                case CaromMomentKind.Scored:
                    _hold.Pop(moment.Ball);
                    _sparks.Ring(BallAt(play, moment.Ball), PoolPalette.Lamp);
                    _cats[moment.Side].Cheer(CheerSeconds);
                    break;
                case CaromMomentKind.CushionCounted:
                    _cushions.Stamp(place, moment.Cushions);
                    _beads.Count(moment.Cushions - moment.Worth);
                    break;
                case CaromMomentKind.CameShort:
                    _beads.Shake();
                    break;
                case CaromMomentKind.LaidAgain:
                    _trail.Keep(play.Record, _setup.TickTime);
                    break;
                case CaromMomentKind.Solved:
                    _cats[moment.Side].Cheer(float.PositiveInfinity);
                    break;
                case CaromMomentKind.WrongFirst:
                case CaromMomentKind.RivalTouched:
                    _hold.Miss(BallAt(play, moment.Ball));
                    break;
                case CaromMomentKind.Seated:
                    // 사구의 사람은 누르고 있는 동안 이미 거기 앉아 보였다. 그 밖에는 떠난 자리에서 뛰어온다.
                    if (moment.Other == play.Match.SeatOf(moment.Side)) break;
                    if (play.IsByHand(moment.Side) && _setup.Game == CaromGame.Four) _cats[moment.Side].Rise();
                    else _cats[moment.Side].HopFrom(moment.Other);
                    break;
                case CaromMomentKind.Pawed:
                    _sparks.Star(place, 0f);
                    break;
                case CaromMomentKind.Won:
                    _cats[moment.Side].Cheer(float.PositiveInfinity);
                    _cats[1 - moment.Side].Sink();
                    break;
            }
        }

        /// <param name="isBoardFree">칠판의 줄에 글이 없다: 삼구의 알이 그 자리에 선다.</param>
        public void Draw(CaromPlay play, CaromTableHand hand, TipLayout place, TableLayout layout, bool isBoardFree, float seconds)
        {
            if (_spot.Fit(-layout.ToTable(layout.Safe.min).x)) _table.Place();
            _clock += seconds;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_clock * 2f * Mathf.PI / PulseSeconds);
            _room.Draw(layout);
            _table.Draw(play, pulse);
            DrawArcs(play);
            _balls.Draw(play);
            DrawCueCats(play, hand, seconds);
            _prints.Draw(play.Stage == CaromStage.Aim || play.Stage == CaromStage.Seat, seconds);
            _aim.Draw(play);
            _look.Draw(play, pulse, seconds);
            _hold.Draw(play, pulse, seconds);
            _cushions.Draw(play, pulse, seconds);
            _beads.Draw(play, isBoardFree, layout, seconds);
            _trail?.Draw(play);
            _lesson?.Draw(play, hand, place, layout, _spot, pulse, seconds);
            for (int side = 0; side < CaromMatch.Sides; side++) DrawCat(play, side, seconds);
            bool isBandMine = play.Stage == CaromStage.Aim && !hand.IsTipOpen;
            bool isBandTaken = hand.IsTipOpen || play.Stage == CaromStage.Seat || play.Stage == CaromStage.Pass || play.Stage == CaromStage.Over;
            _band.Draw(play.Holder, isBandMine, isBandTaken, layout, (float)hand.Power, hand.IsPulling, hand.IsCalledOff, seconds);
            _tip.Draw(play, hand, place, layout);
            int lit = play.Stage == CaromStage.Over ? play.Match.Winner : play.Stage != CaromStage.Opening ? play.Turn : CaromMatch.NoSide;
            _board.Draw(lit, play.ScoreOf(CaromPlay.Me), play.ScoreOf(CaromPlay.Rival), layout, pulse, seconds);
            _sparks.Draw(seconds);
        }

        public void Release()
        {
            foreach (RailCat cat in _cats) cat.Release();
            foreach (CueCat cat in _cueCats) cat.Release();
            foreach (PawArc arc in _arcs) arc.Release();
            foreach (PawArc arc in _choices) arc.Release();
            _aim.Release();
            _trail?.Release();
            Object.Destroy(_root);
        }

        private void Strike(CaromPlay play, int side, Vector2 cue, float strength)
        {
            var way = new Vector2((float)play.AimX, (float)play.AimY);
            _cueCats[side].Strike(HomeOf(play, side), BodyOf(play, 1 - side), cue, way);
            _sparks.Star(cue, strength);
            if (!_style.IsCalm) _sparks.Puff(cue, way, _style.ChalkOf(side), strength);
        }

        private void DrawCueCats(CaromPlay play, CaromTableHand hand, float seconds)
        {
            var way = new Vector2((float)play.AimX, (float)play.AimY);
            float rolled = play.Stage == CaromStage.Roll ? (float)play.StageTime : float.PositiveInfinity;
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                // 놓아도 안 쳐질 때는 고양이가 물러난다
                bool isRival = !play.IsByHand(side);
                bool isWanted = isRival ? play.Stage == CaromStage.RivalAim && !play.IsHopping : play.Stage == CaromStage.Aim && side == play.Holder && hand.IsPulling && !hand.IsCalledOff;
                Vector2 cue = BallAt(play, CaromBalls.OwnOf(side));
                _cueCats[side].Draw(isWanted, HomeOf(play, side), BodyOf(play, 1 - side), cue, way, isRival ? RivalPower : (float)hand.Power, rolled, seconds);
            }
        }

        // 앞발이 닿는 데는 자리가 뜻을 가질 때만 보인다: 고를 때와 공을 끌어올 때
        private void DrawArcs(CaromPlay play)
        {
            const float Fill = 0.16f;
            const float Rim = 0.85f;
            const float ChoiceRim = 0.3f;
            bool isSeating = play.Stage == CaromStage.Seat;
            bool isPulling = play.Stage == CaromStage.Paws || (play.Stage == CaromStage.Opening && _setup.Game == CaromGame.Four);
            double reach = _setup.Tuning.PawReach - _setup.Tuning.BallRadius;
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                if ((isSeating || isPulling) && play.SeatOf(side) != CaromMatch.NoSeat) _arcs[side].Show(play.SeatOf(side), reach, PoolPalette.Of(side), Fill, Rim);
                else _arcs[side].Hide();
            }

            for (int i = 0; i < _choices.Length; i++)
            {
                bool isShown = isSeating && play.HeldSeat == CaromMatch.NoSeat && i != play.SeatOf(play.Holder) && play.Match.CanSit(i);
                if (isShown) _choices[i].Show(i, reach, PoolPalette.Of(play.Holder), 0f, ChoiceRim);
                else _choices[i].Hide();
            }
        }

        private void DrawCat(CaromPlay play, int side, float seconds)
        {
            RailCat cat = _cats[side];
            if (play.SeatOf(side) == CaromMatch.NoSeat)
            {
                cat.Hide();
                return;
            }

            bool isBusy = play.Turn == side && (play.HasLine || play.Stage == CaromStage.Seat || play.Stage == CaromStage.RivalThink || play.Stage == CaromStage.Pass);
            bool isTrial = side == play.Holder && play.HeldSeat != CaromMatch.NoSeat && play.HeldSeat != play.Match.SeatOf(side);
            bool isAway = _cueCats[side].IsOut;
            cat.Draw(play.SeatOf(side), isBusy, isAway, GazeOf(play, side), isTrial, seconds, _feel.Hop);
            if (isAway)
            {
                _reaches[side] = 0f;
                cat.HidePaw();
                return;
            }

            float wanted = WantedReach(play, side, out Vector2 ball);
            if (wanted > 0f)
            {
                _reaches[side] = wanted;
                _reachedTo[side] = ball;
            }
            else
            {
                _reaches[side] = Mathf.Max(0f, _reaches[side] - seconds / LetGoSeconds);
            }

            if (_reaches[side] > 0f) cat.Reach(Edge(cat, _reachedTo[side]), Mathf.SmoothStep(0f, 1f, _reaches[side]));
            else cat.HidePaw();
        }

        // 앞발을 얼마나 뻗고 있어야 하나. 기다리는 고양이는 다음 샷까지 잡고 있고, 칠 고양이는 끌어온 뒤에 거둔다.
        private float WantedReach(CaromPlay play, int side, out Vector2 ball)
        {
            ball = default;
            if (play.Stage == CaromStage.Paws)
            {
                CaromPull pull = play.Match.PullOf(side);
                if (pull.Ball == CaromBalls.None) return 0f;
                ball = BallAt(play, pull.Ball);
                bool isWaiting = side != play.Match.Shooter;
                float reach = (float)play.ReachOf(side);
                return isWaiting || play.DragOf(side) < 1.0 ? reach : 0f;
            }

            int held = play.HeldBall;
            if (held != CaromBalls.None && side != play.Match.Shooter)
            {
                ball = BallAt(play, held);
                return 1f;
            }

            // 누르고 있는 자리에 앉으면 끌어올 공
            if (play.Stage != CaromStage.Seat || side != play.Holder || play.HeldSeat == CaromMatch.NoSeat) return 0f;
            int mine = play.Trial.PullOf(side).Ball;
            if (mine == CaromBalls.None) return 0f;
            ball = BallAt(play, mine);
            return 1f;
        }

        // 발끝이 공의 가까운 쪽에 얹힌다: 공이 다 가려지지 않는다
        private Vector2 Edge(RailCat cat, Vector2 ball)
        {
            const float On = 0.35f;
            Vector2 back = cat.Face - ball;
            return ball + back.normalized * ((float)_setup.Tuning.BallRadius * On);
        }

        private CatGaze GazeOf(CaromPlay play, int side)
        {
            const float Crane = 0.6f;
            if (play.Stage == CaromStage.Opening || play.Stage == CaromStage.Over) return default;
            if (play.HasLine && side == play.Match.Shooter)
            {
                CaromPreview preview = play.Preview;
                return new CatGaze(new Vector2((float)preview.PointX(preview.GhostIndex), (float)preview.PointY(preview.GhostIndex)), Crane);
            }

            return new CatGaze(BallAt(play, CaromBalls.OwnOf(play.Turn)), play.Stage == CaromStage.Roll ? 1f : 0f);
        }

        // 난간에 없는 고양이는 (연습) 당구대의 앞에서 뛰어나온다
        private Vector2 HomeOf(CaromPlay play, int side)
        {
            const float Before = 0.12f;
            int seat = play.SeatOf(side);
            return seat == CaromMatch.NoSeat ? new Vector2((float)_plan.Width * 0.5f, -Before) : _spot.Pillow(seat);
        }

        private Rect BodyOf(CaromPlay play, int side)
        {
            const float Nowhere = -10f;
            int seat = play.SeatOf(side);
            return seat == CaromMatch.NoSeat ? new Rect(Nowhere, Nowhere, 0f, 0f) : _spot.Body(seat, _cats[side].Height);
        }

        private static Vector2 BallAt(CaromPlay play, int ball)
        {
            play.BallAt(ball, out double x, out double y);
            return new Vector2((float)x, (float)y);
        }
    }
}
