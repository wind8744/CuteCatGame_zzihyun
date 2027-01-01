using UnityEngine;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 구멍 속에 앉은 고양이 하나: 구멍에서 나온 윗몸, 목 앞에 서는 편의 색 앞 테와 편의 모양 표시, 몸 뒤의 꼬리, 뻗는 앞발. 뒤 테와 검은 구멍은 TableView 가 몸 뒤에 그린다.
    /// 고개를 빼고, 기울이고, 구멍 속으로 내려간다. 그림의 크기는 바꾸지 않는다: 앞 테 밑으로 내려간 데는 보이지 않는다.
    /// 뻗는 앞다리는 가슴과 테와 공의 위고, 고개의 밑이다: 턱까지의 고개 모양으로 가려서 털 밑에서 나온 것처럼 보인다.
    /// </summary>
    internal sealed class SeatedCat
    {
        /// <summary>앉은 구멍의 테의 그림과 몸이 보이는 창의 그림의 폭. 파이프라인의 SEAT_WIDTH, WINDOW_WIDTH 와 같다.</summary>
        public const float RimWidth = 0.156f;
        private const float WindowWidth = 0.36f;

        private const float BellSize = 0.044f;
        private const float BellDrop = 0.068f;

        // 비운 구멍의 한가운데에 남는 편의 표시
        private const float AwaySize = 0.062f;
        private const float LegUnit = 0.26f;
        private const float ShortestLeg = 0.55f;
        private const float ShortestReach = 0.4f;
        private const float WaitingAlpha = 0.6f;
        private const float BobHeight = 0.004f;
        private const float BobsPerSecond = 1.1f;
        private const float LeanDegrees = 5f;
        private const float GazePerSecond = 13f;

        // 진 고양이는 눈까지만 내민다
        private const float EyesShare = 0.62f;
        private const float SinkSeconds = 0.35f;
        private const float PressSeconds = 0.3f;
        private const float PressDepth = 0.012f;

        // 제 키의 이만큼 넘게 내려가면 구멍 안쪽만 보인다: 볼과 귀가 테 밖에서 잘려 남지 않는다.
        // 정수리의 높이로 재지 않는다: 키 작은 고양이는 가만히 앉아도 낮다.
        private const float DeepShare = 0.16f;
        private const float DeepWidth = 0.116f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer _body;
        private readonly SpriteMask _window;
        private readonly Sprite _seated;
        private readonly Sprite _deep;
        private readonly SpriteRenderer _front;
        private readonly SpriteRenderer _badge;
        private readonly SpriteRenderer _tail;
        private readonly SpriteRenderer _leg;
        private readonly SpriteMask _chin;
        private readonly Sprite _chinShape;
        private readonly SpriteRenderer _waitingLeg;
        private readonly Sprite _calm;
        private readonly Sprite _glad;
        private readonly float _scale;
        private readonly float _height;
        private readonly float _half;
        private int _shownSeat = PoolMatch.NoSeat;
        private int _hopFrom = PoolMatch.NoSeat;
        private float _hop = 1f;
        private float _gladness;
        private float _clock;
        private float _wag;
        private float _lean;
        private float _crane;
        private bool _isBeaten;
        private bool _isReaching;
        private float _sunk;
        private float _press = 1f;
        private Vector2 _push;

        public SeatedCat(SpritePen pen, PoolShapesAsset shapes, PoolTable table, CatLooksAsset.Look look, int side)
        {
            _table = table;
            _calm = look.Bust;
            _glad = look.GladBust;
            _scale = look.SeatScale;
            _height = look.Calm.Height * _scale;
            _half = Mathf.Max(look.Calm.Half, look.Glad.Half) * _scale;
            Width = look.Calm.Half * 2f * _scale;
            int order = ViewOrder.Cat + side * ViewOrder.CatLayers;
            _body = pen.Add("Cat" + side, _calm, order, look.Tint);
            _body.flipX = look.IsFlipped;
            _body.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _seated = shapes.SeatWindow;
            _deep = shapes.Disc;
            _window = pen.AddMask("CatWindow" + side, _seated, order);
            _front = pen.Add("SeatFront" + side, shapes.SeatFront, order + 1, PoolPalette.Of(side));
            _badge = pen.Add("Badge" + side, shapes.MarkOf(side), order + 2, PoolPalette.Of(side));
            _tail = pen.Add("Tail" + side, look.Tail, ViewOrder.Tail, look.Tint);
            _tail.flipY = true;
            _leg = pen.AddPanel("Leg" + side, look.Reach, ViewOrder.Arm + side, look.Tint);
            _leg.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            _chinShape = look.Chin.Cut(look.Poses.GetSprite(CatPose.Stand));
            _chin = pen.AddMask("LegMask" + side, _chinShape, ViewOrder.Arm + side);

            // 몸에 붙어 함께 기울고 들썩인다. 두 그림은 같은 자세 그림에서 잘라 잘린 줄만 다르다.
            float facing = look.IsFlipped ? -1f : 1f;
            _chin.transform.SetParent(_body.transform, false);
            _chin.transform.localPosition = new Vector3((look.Chin.Middle - look.Calm.Middle) * facing, look.Chin.Line - look.Calm.Line, 0f);
            _chin.transform.localScale = new Vector3(facing, 1f, 1f);
            _waitingLeg = pen.AddPanel("WaitingLeg" + side, look.Leg, ViewOrder.WaitingLeg, look.Tint);
            SpritePen.Fade(_waitingLeg, WaitingAlpha);
            HidePaw();
            HideWaiting();
        }

        /// <summary>윗몸의 그림의 한 픽셀이 당구대의 얼마인가.</summary>
        public float Scale => _scale;

        /// <summary>구멍 속으로 내려가 있어 구멍 안쪽만 보이나.</summary>
        internal bool IsDeep => _window.sprite == _deep;

        /// <summary>수염까지의 폭과 잘린 줄 위의 키 (당구대의 단위).</summary>
        public float Width { get; }
        public float Height => _height;

        public int Seat => _shownSeat;

        /// <summary>기뻐하는 얼굴로 잠깐 바꾼다.</summary>
        public void Cheer(float seconds)
        {
            _gladness = seconds;
        }

        /// <summary>그 구멍에서 지금 자리로 옮겨 앉는 움직임을 시작한다.</summary>
        public void HopFrom(int pocket)
        {
            _hopFrom = pocket;
            _hop = 0f;
        }

        /// <summary>지금 자리에서 쏙 올라온다. 떠난 자리에서는 이미 사라진 뒤다.</summary>
        public void Rise()
        {
            _hop = 0.5f;
        }

        /// <summary>졌다: 구멍 속으로 들어가 눈까지만 내민다.</summary>
        public void Sink()
        {
            _isBeaten = true;
        }

        /// <summary>공이 배에 닿았다. toward 는 공에서 배로 가는 쪽이다.</summary>
        public void Press(Vector2 toward)
        {
            _push = toward.normalized;
            _press = 0f;
        }

        /// <param name="seat">앉은 구멍.</param>
        /// <param name="isBusy">제 차례라 들썩인다.</param>
        /// <param name="isAway">흰 공 뒤로 뛰어나갔다. 편의 표시가 구멍의 한가운데에 남아 막힌 구멍임을 말한다.</param>
        /// <param name="isTrial">자리를 고르며 미리 앉혀 본 것이다. 편의 표시와 꼬리가 없다.</param>
        public void Draw(int seat, bool isBusy, bool isAway, in CatGaze gaze, bool isTrial, float seconds, float hopSeconds)
        {
            _clock += seconds;

            // 뻗은 앞다리를 가리는 고개는 늘 보통 얼굴의 것이다. 기뻐하기는 거둔 뒤에 한다.
            if (!_isReaching) _gladness -= seconds;
            _hop = Mathf.Min(1f, _hop + seconds / hopSeconds);
            _press = Mathf.Min(1f, _press + seconds / PressSeconds);
            _shownSeat = _hop < 0.5f && _hopFrom != PoolMatch.NoSeat ? _hopFrom : seat;
            if (_isBeaten) _sunk = Mathf.Min(1f, _sunk + seconds / SinkSeconds);
            Follow(gaze, seconds);

            bool isGlad = _gladness > 0f && !_isReaching;
            Sprite face = isGlad ? _glad : _calm;
            if (_body.sprite != face) _body.sprite = face;
            Vector2 push = _push * (PressDepth * Mathf.Sin(_press * Mathf.PI));
            Vector2 foot = SeatSpot.CatFoot(_table, _shownSeat, _half) + push;
            float down = _height * Mathf.Max(1f - Mathf.Abs(_hop * 2f - 1f), Mathf.SmoothStep(0f, 1f - EyesShare, _sunk));
            float bob = isBusy || isGlad ? BobHeight * (1f + Mathf.Sin(_clock * BobsPerSecond * 2f * Mathf.PI)) : 0f;
            Vector2 hole = Hole() + push;
            foot.x = Mathf.Lerp(foot.x, hole.x, down / _height);
            SpritePen.Show(_body, !isAway);
            SpritePen.Put(_body, foot + Vector2.up * (_crane * SeatSpot.Crane + bob - down), _scale);
            _body.transform.localRotation = Quaternion.Euler(0f, 0f, _lean);
            bool isDeep = down > _height * DeepShare;
            Sprite window = isDeep ? _deep : _seated;
            if (_window.sprite != window) _window.sprite = window;
            SpritePen.Put(_window, hole, isDeep ? DeepWidth : WindowWidth);
            SpritePen.Show(_front, !isAway);
            SpritePen.Put(_front, hole, RimWidth);
            SpritePen.Show(_badge, !isTrial);
            SpritePen.Put(_badge, isAway ? hole : hole + Vector2.down * BellDrop, isAway ? AwaySize : BellSize);
            DrawTail(foot, isBusy, isAway || isTrial || down > 0f, seconds);
        }

        /// <summary>앞발을 뻗는다. outward 가 1 이면 발끝이 target 에 닿는다.</summary>
        public void Reach(Vector2 target, float outward)
        {
            const float Least = 0.01f;
            Vector2 from = Shoulder();
            Vector2 tip = Vector2.Lerp(from, target, outward);
            float far = (tip - from).magnitude;
            _isReaching = true;
            SpritePen.Show(_leg, far > Least);
            SpritePen.Show(_chin, far > Least);

            // 막 나올 때는 앞발이 통째로 작다: 길이만 줄이면 뿌리가 고개의 반대쪽으로 삐져나온다
            float unit = Mathf.Min(LegUnit, Mathf.Max(far, Least) / ShortestReach);
            SpritePen.PutLeg(_leg, tip, target - from, far, unit, ShortestReach);
        }

        /// <summary>떨어뜨릴 공으로 옅은 앞발을 뻗어 둔다: 그 공이 이 고양이의 것이라는 뜻이다.</summary>
        public void Wait(Vector2 target)
        {
            Vector2 from = Shoulder();
            SpritePen.Show(_waitingLeg, true);
            SpritePen.PutLeg(_waitingLeg, target, target - from, (target - from).magnitude, LegUnit, ShortestLeg);
        }

        public void HidePaw()
        {
            _isReaching = false;
            SpritePen.Show(_leg, false);
            SpritePen.Show(_chin, false);
        }

        public void HideWaiting()
        {
            SpritePen.Show(_waitingLeg, false);
        }

        /// <summary>코드로 자른 그림은 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_chinShape);
        }

        private void Follow(in CatGaze gaze, float seconds)
        {
            const float FullLeanAt = 0.35f;
            float share = 1f - Mathf.Exp(-GazePerSecond * seconds);
            float aside = gaze.HasTarget ? Mathf.Clamp((gaze.Target.x - Hole().x) / FullLeanAt, -1f, 1f) : 0f;
            _lean = Mathf.Lerp(_lean, -aside * LeanDegrees, share);
            _crane = Mathf.Lerp(_crane, gaze.Crane, share);
        }

        // 꼬리는 몸 뒤에서 바깥쪽 귀 곁으로 올라온다. 바깥이 없는 쥐구멍에는 없다.
        private void DrawTail(Vector2 foot, bool isBusy, bool isHidden, float seconds)
        {
            const float Aside = 0.05f;
            const float Up = 0.035f;
            const float Tilt = 16f;
            const float Degrees = 11f;
            const float Calm = 0.35f;
            const float SwingsPerSecond = 1.2f;
            float outward = SeatSpot.Outward(_table, _shownSeat);
            bool isShown = !isHidden && outward != 0f;
            SpritePen.Show(_tail, isShown);
            if (!isShown) return;
            _wag += seconds * (isBusy ? SwingsPerSecond : SwingsPerSecond * Calm);
            _tail.flipX = outward < 0f;
            SpritePen.Put(_tail, foot + new Vector2(outward * Aside, Up));

            // 끝이 안쪽으로 말리고 안쪽으로만 살랑인다: 바깥은 화면의 끝이다
            float swing = (0.5f + 0.5f * Mathf.Sin(_wag * 2f * Mathf.PI)) * (isBusy ? Degrees : Degrees * Calm);
            _tail.transform.localRotation = Quaternion.Euler(0f, 0f, -outward * (Tilt - swing));
        }

        private Vector2 Hole()
        {
            ref readonly Pocket hole = ref _table.PocketAt(_shownSeat);
            return new Vector2((float)hole.X, (float)hole.Y);
        }

        // 앞다리는 턱 밑에서 나온다. 옆으로 뻗어도 뿌리의 아랫단까지 고개 모양에 가린다.
        private Vector2 Shoulder()
        {
            const float Low = 0.01f;
            return Hole() + Vector2.down * Low;
        }
    }
}
