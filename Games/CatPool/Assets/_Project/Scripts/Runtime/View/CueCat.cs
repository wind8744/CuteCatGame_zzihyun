using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 흰 공을 치러 나온 고양이 (허브 §13): 구멍에서 흰 공 뒤로 뛰어와 웅크리고 엉덩이를 씰룩이다가, 앞발로 치고, 0.2초 안에 구멍으로 돌아간다.
    /// 앞발은 흰 공의 바로 뒤에 붙어 있고 몸이 거기에 이어진다: 위와 옆으로 칠 때는 앞발을 뻗은 자세 그림을 앞발을 축으로 돌리고, 아래로 칠 때는 앞을 보고 서서 턱 밑에서 앞다리를 뻗는다.
    /// 공이 그 구멍에 더 빨리 닿는 샷이면 더 빨리 돌아간다: 규칙에서 고양이는 늘 앉아 있다. 공통 자세 그림만 쓰고 크기를 바꾸지 않는다.
    /// </summary>
    internal sealed class CueCat
    {
        private const float RunSeconds = 0.2f;
        private const float ShoveShare = 0.35f;
        private const float StepLength = 0.075f;
        private const float FrameSeconds = 0.05f;
        private const float DotsPerUnit = 100f;

        // 몸의 한가운데는 발에서 이만큼 위다 (그림의 픽셀)
        private const float MiddleHeight = 62f;

        // 앞으로 뻗은 앞다리: 그림의 1 이 월드의 이만큼이고, 발의 한가운데는 끝에서 Toe 다
        private const float LegUnit = 0.26f;
        private const float Toe = 0.1f;
        private const float ShortestLeg = 0.42f;

        // 뿌리는 턱 밑까지 올라가 고개에 가린다
        private const float UnderChin = 0.034f;

        private const float JawLine = 3.6f;
        private const float JawInk = 0.02f;

        private readonly MatchSetup _setup;
        private readonly TablePlan _plan;
        private readonly PrintView _prints;
        private readonly CatLooksAsset.Look _look;
        private readonly SpriteRenderer _body;
        private readonly SpriteRenderer _leg;
        private readonly SpriteRenderer _head;
        private readonly SpriteRenderer _jaw;
        private readonly Sprite _chin;
        private readonly float _otherHeight;
        private readonly int _side;
        private float _out;
        private float _clock;
        private float _back = RunSeconds;
        private bool _isReturning;
        private Vector2 _stepped;
        private CueStance _found;
        private Vector2 _foundCue;
        private Vector2 _foundWay;
        private int _foundSeat = PoolMatch.NoSeat;

        public CueCat(SpritePen pen, MatchSetup setup, TablePlan plan, PrintView prints, CatLooksAsset.Look look, CatLooksAsset.Look other, int side)
        {
            _setup = setup;
            _plan = plan;
            _prints = prints;
            _look = look;
            _side = side;
            _otherHeight = other.Calm.Height * other.SeatScale;
            _body = pen.Add("CueCat" + side, null, ViewOrder.CueCat, look.Tint);
            _leg = pen.AddPanel("CueLeg" + side, look.Push, ViewOrder.CueLeg, look.Tint);
            _chin = look.Chin.Cut(look.Poses.GetSprite(CatPose.Stand));
            _head = pen.Add("CueHead" + side, _chin, ViewOrder.CueHead, look.Tint);

            // 그림의 턱에는 먹선이 군데군데만 있다. 다리 위에서 끊기지 않게 같은 고개를 먹색으로 조금 내려 뒤에 깐다.
            _jaw = pen.Add("CueJaw" + side, _chin, ViewOrder.CueJaw, new Color(JawInk, JawInk, JawInk));
            SpritePen.Show(_body, false);
            ShowReach(false);
        }

        /// <summary>구멍을 비웠다.</summary>
        public bool IsOut => _out > 0f;

        /// <summary>서 있는 자세와 자리.</summary>
        public CueStance Stance { get; private set; }

        /// <summary>코드로 자른 그림은 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_chin);
        }

        /// <summary>방금 쳤다. 공이 제 구멍에 닿기 전에 돌아가야 한다. 당기지 않고 친 샷(말로 치는 창구)이면 그 자리에 서 있던 셈이다.</summary>
        public void Strike(MatchPlay play, Vector2 cue)
        {
            const float Quick = 0.5f;
            if (_out <= 0f) SetOut(play);
            if (_out < 1f)
            {
                Stand(play, cue, Quick);
                Walk(Stance.Body);
            }

            _out = 1f;
            _isReturning = true;
            _back = RunSeconds;
            int seat = play.Match.SeatOf(_side);
            for (int i = 0; i < play.Record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref play.Record.EventAt(i);
                if (happened.Time >= _back) break;
                if (happened.Kind != ShotEventKind.Cat || happened.Other != seat) continue;
                _back = (float)happened.Time;
                break;
            }
        }

        /// <param name="power">당긴 세기 0–1.</param>
        public void Draw(MatchPlay play, float power, bool isPulling, float seconds)
        {
            const float RivalPower = 0.5f;
            _clock += seconds;
            bool isRival = _side == MatchPlay.Rival && !play.IsDuo;
            bool isWanted = isRival ? play.Stage == PlayStage.RivalAim : play.Stage == PlayStage.Aim && isPulling && play.Turn == _side;
            if (isWanted)
            {
                if (_out <= 0f) SetOut(play);
                _isReturning = false;
                BallSet balls = play.Match.Balls;
                Stand(play, new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue)), isRival ? RivalPower : power);
                _out = Mathf.Min(1f, _out + seconds / RunSeconds);
            }
            else if (_isReturning)
            {
                float share = _back > 0f && play.Stage == PlayStage.Roll ? (float)play.StageTime / _back : 1f;
                _out = Mathf.Clamp01(1f - (share - ShoveShare) / (1f - ShoveShare));
                if (_out <= 0f) _isReturning = false;
            }
            else
            {
                _out = Mathf.Max(0f, _out - seconds / RunSeconds);
            }

            SpritePen.Show(_body, IsOut);
            ShowReach(_out >= 1f && Stance.Pose == CuePose.Front);
            if (!IsOut) return;
            Vector2 hole = HoleOf(play);
            Vector2 place = Vector2.Lerp(hole, Stance.Body, _out);
            if (_out >= 1f) DrawAtBall(isWanted, isRival ? RivalPower : power);
            else DrawRun(place, isWanted ? Stance.Body - hole : hole - Stance.Body);

            // 돌아가는 길에는 남기지 않는다: 길마다 두 줄이 되면 겨눔선 밑이 어지럽다
            if (isWanted) Walk(place);
        }

        private void SetOut(MatchPlay play)
        {
            _stepped = HoleOf(play);
            _prints.Begin(_side);
        }

        // 자리는 겨눔이 바뀔 때만 다시 찾는다. 당기는 동안에는 그 자리에서 물러나기만 한다.
        private void Stand(MatchPlay play, Vector2 cue, float power)
        {
            int seat = play.Match.SeatOf(1 - _side);
            var way = new Vector2((float)play.AimX, (float)play.AimY);
            if (cue != _foundCue || way != _foundWay || seat != _foundSeat)
            {
                _found = CueStance.Find(_plan, cue, way, SeatSpot.Body(_setup.Table, seat, _otherHeight));
                _foundCue = cue;
                _foundWay = way;
                _foundSeat = seat;
            }

            Stance = _found.PulledTo(cue, power);
        }

        // 엉덩이만 씰룩인다: 앞발은 흰 공 뒤에 멎어 있다. 칠 때는 앞발이 흰 공이 있던 데까지 나간다.
        private void DrawAtBall(bool isAiming, float power)
        {
            const float LeastDegrees = 1f;
            const float MoreDegrees = 3.5f;
            const float LeastSwings = 2f;
            const float MoreSwings = 3f;
            const float Lunge = -0.35f;
            float wiggle = isAiming ? (LeastDegrees + MoreDegrees * power) * Mathf.Sin(_clock * 2f * Mathf.PI * (LeastSwings + MoreSwings * power)) : 0f;
            CueStance stance = isAiming ? Stance : _found.PulledTo(_foundCue, Lunge);
            if (stance.Pose == CuePose.Front)
            {
                Anchor(_body, _look.Poses.GetSprite(CatPose.Stand), _look.Shoulder, stance.Shoulder, stance.IsFlipped, wiggle);
                var chin = new Vector2(_look.Chin.Middle, _look.Chin.Line) - _look.Shoulder;
                if (stance.IsFlipped) chin.x = -chin.x;
                _head.flipX = stance.IsFlipped;
                Quaternion turned = Quaternion.Euler(0f, 0f, wiggle);
                SpritePen.Put(_head, stance.Shoulder + (Vector2)(turned * chin) * _look.RunScale, _look.RunScale);
                _head.transform.localRotation = turned;
                _jaw.flipX = stance.IsFlipped;
                SpritePen.Put(_jaw, stance.Shoulder + (Vector2)(turned * (chin + Vector2.down * JawLine)) * _look.RunScale, _look.RunScale);
                _jaw.transform.localRotation = turned;
                SpritePen.PutLeg(_leg, stance.Paw + stance.Arm * (Toe * LegUnit), stance.Arm, stance.Reach + Toe * LegUnit + UnderChin, LegUnit, ShortestLeg);
                return;
            }

            bool isBack = stance.Pose == CuePose.Back;
            Sprite sprite = _look.Actions.GetSprite(isBack ? CatActionPose.ShoveBack : CatActionPose.ShoveSide);
            Anchor(_body, sprite, isBack ? _look.BackPaw : _look.SidePaw, stance.Paw, stance.IsFlipped, stance.Degrees + wiggle);
        }

        private void ShowReach(bool isShown)
        {
            SpritePen.Show(_leg, isShown);
            SpritePen.Show(_head, isShown);
            SpritePen.Show(_jaw, isShown);
        }

        // 그림의 그 점(픽셀)이 at 에 오게 놓고 그 점을 축으로 돌린다
        private void Anchor(SpriteRenderer shown, Sprite sprite, Vector2 pixel, Vector2 at, bool isFlipped, float degrees)
        {
            if (shown.sprite != sprite) shown.sprite = sprite;
            shown.flipX = isFlipped;
            Vector2 off = pixel - sprite.pivot;
            if (isFlipped) off.x = -off.x;
            Quaternion turned = Quaternion.Euler(0f, 0f, degrees);
            SpritePen.Put(shown, at - (Vector2)(turned * off) * _look.RunScale, _look.RunScale * DotsPerUnit);
            shown.transform.localRotation = turned;
        }

        private void DrawRun(Vector2 place, Vector2 way)
        {
            bool isBack = IsBack(way);
            bool isEven = (int)(_clock / FrameSeconds) % 2 == 0;
            Sprite sprite = isBack
                ? _look.RunBack.GetSprite(isEven ? CatRunBackStep.Left : CatRunBackStep.Right)
                : _look.Actions.GetSprite(isEven ? CatActionPose.RunSideA : CatActionPose.RunSideB);
            Put(sprite, place, !isBack && way.x < 0f, 0f);
        }

        private void Put(Sprite sprite, Vector2 middle, bool isFlipped, float degrees)
        {
            if (_body.sprite != sprite) _body.sprite = sprite;
            _body.flipX = isFlipped;
            SpritePen.Put(_body, middle + Vector2.down * (MiddleHeight * _look.RunScale), _look.RunScale * DotsPerUnit);
            _body.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        // 뛰는 만큼 발자국을 남긴다. 한 프레임에 여러 걸음을 가도 걸음의 사이는 같다.
        private void Walk(Vector2 place)
        {
            Vector2 way = place - _stepped;
            float far = way.magnitude;
            if (far < StepLength) return;
            Vector2 toward = way / far;
            for (float at = StepLength; at <= far; at += StepLength)
            {
                _stepped += toward * StepLength;
                _prints.Step(_side, _stepped, toward);
            }
        }

        private Vector2 HoleOf(MatchPlay play)
        {
            ref readonly Pocket hole = ref _setup.Table.PocketAt(play.Match.SeatOf(_side));
            return new Vector2((float)hole.X, (float)hole.Y);
        }

        private static bool IsBack(Vector2 way) => way.y > Mathf.Abs(way.x);
    }
}
