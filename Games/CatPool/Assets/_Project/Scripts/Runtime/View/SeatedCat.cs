using UnityEngine;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 구멍에 앉은 고양이 하나: 구멍에서 나온 윗몸, 편의 색 목걸이와 편의 모양 방울, 몸 뒤의 꼬리, 뻗는 앞발. 목걸이와 방울은 몸과 함께 움직인다.
    /// 고개를 빼고, 기울이고, 구멍 속으로 내려간다. 그림의 크기는 바꾸지 않는다: 내려가는 동안만 구멍의 앞 테가 서서 가린다.
    /// </summary>
    internal sealed class SeatedCat
    {
        private const float BellSize = 0.044f;
        private const float BellDrop = 0.017f;

        // 비운 구멍의 한가운데에 남는 편의 표시
        private const float AwaySize = 0.062f;
        private const float LegUnit = 0.26f;
        private const float WaitingAlpha = 0.6f;
        private const float BobHeight = 0.004f;
        private const float BobsPerSecond = 1.1f;
        private const float LeanDegrees = 5f;
        private const float GazePerSecond = 13f;

        // 진 고양이는 귀만 남긴다
        private const float EarsShare = 0.42f;
        private const float SinkSeconds = 0.35f;
        private const float PressSeconds = 0.3f;
        private const float PressDepth = 0.012f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer _body;
        private readonly SpriteMask _window;
        private readonly SpriteRenderer _collar;
        private readonly SpriteRenderer _lip;
        private readonly SpriteRenderer _badge;
        private readonly SpriteRenderer _tail;
        private readonly SpriteRenderer _leg;
        private readonly SpriteRenderer _waitingLeg;
        private readonly Sprite _calm;
        private readonly Sprite _glad;
        private readonly float _scale;
        private readonly float _height;
        private int _shownSeat = PoolMatch.NoSeat;
        private int _hopFrom = PoolMatch.NoSeat;
        private float _hop = 1f;
        private float _gladness;
        private float _clock;
        private float _wag;
        private float _lean;
        private float _crane;
        private bool _isBeaten;
        private float _sunk;
        private float _press = 1f;
        private Vector2 _push;

        public SeatedCat(SpritePen pen, PoolShapesAsset shapes, TableArtAsset art, PoolTable table, CatLooksAsset.Look look, int side)
        {
            _table = table;
            _calm = look.Calm.Cut(look.Poses.GetSprite(CatPose.Stand));
            _glad = look.Glad.Cut(look.Poses.GetSprite(CatPose.Happy));
            _scale = look.SeatScale;
            _height = look.Calm.Height * _scale;
            Width = look.Calm.Half * 2f * _scale;
            int order = ViewOrder.Cat + side * ViewOrder.CatLayers;
            _body = pen.Add("Cat" + side, _calm, order, look.Tint);
            _body.flipX = look.IsFlipped;
            _body.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _window = pen.AddMask("CatWindow" + side, shapes.Square, order);
            _collar = pen.Add("Collar" + side, look.Collar, order + 1, PoolPalette.Of(side));
            _badge = pen.Add("Badge" + side, shapes.MarkOf(side), order + 2, PoolPalette.Of(side));
            _lip = pen.Add("Lip" + side, art.Lip, ViewOrder.Lip, PoolPalette.Of(side));
            _tail = pen.Add("Tail" + side, look.Tail, ViewOrder.Tail, look.Tint);
            _tail.flipY = true;
            _leg = pen.AddPanel("Leg" + side, look.Leg, ViewOrder.Arm, look.Tint);
            _waitingLeg = pen.AddPanel("WaitingLeg" + side, look.Leg, ViewOrder.WaitingLeg, look.Tint);
            SpritePen.Fade(_waitingLeg, WaitingAlpha);
            HidePaw();
            HideWaiting();
        }

        /// <summary>윗몸의 그림. 한 픽셀이 1 이고, 당구대에서의 크기는 Scale 을 곱한 것이다.</summary>
        public Sprite Face => _calm;
        public float Scale => _scale;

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

        /// <summary>졌다: 구멍 속으로 들어가 귀만 남긴다.</summary>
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
        /// <param name="alpha">자리를 고르며 미리 앉혀 본 것이면 옅고, 방울이 없다.</param>
        public void Draw(int seat, bool isBusy, bool isAway, in CatGaze gaze, float alpha, float seconds, float hopSeconds)
        {
            _clock += seconds;
            _gladness -= seconds;
            _hop = Mathf.Min(1f, _hop + seconds / hopSeconds);
            _press = Mathf.Min(1f, _press + seconds / PressSeconds);
            _shownSeat = _hop < 0.5f && _hopFrom != PoolMatch.NoSeat ? _hopFrom : seat;
            if (_isBeaten) _sunk = Mathf.Min(1f, _sunk + seconds / SinkSeconds);
            Follow(gaze, seconds);

            bool isGlad = _gladness > 0f;
            Sprite face = isGlad ? _glad : _calm;
            if (_body.sprite != face) _body.sprite = face;
            Vector2 foot = SeatSpot.CatFoot(_table, _shownSeat, _height) + _push * (PressDepth * Mathf.Sin(_press * Mathf.PI));
            float down = _height * Mathf.Max(1f - Mathf.Abs(_hop * 2f - 1f), Mathf.SmoothStep(0f, 1f - EarsShare, _sunk));
            float bob = isBusy || isGlad ? BobHeight * (1f + Mathf.Sin(_clock * BobsPerSecond * 2f * Mathf.PI)) : 0f;
            SpritePen.Show(_body, !isAway);
            Vector2 neck = foot + Vector2.up * (_crane * SeatSpot.Crane + bob - down);
            Quaternion lean = Quaternion.Euler(0f, 0f, _lean);
            SpritePen.Put(_body, neck, _scale);
            _body.transform.localRotation = lean;
            SpritePen.Fade(_body, alpha);
            DrawCollar(neck, lean, isAway, down > 0f, alpha);

            // 고개를 빼면 창의 밑도 따라 올라간다: 목걸이 밑으로 아랫몸이 비치지 않게
            Rect window = SeatSpot.Window(_table, _shownSeat, _height);
            window.yMin += Mathf.Max(0f, neck.y - foot.y);
            SpritePen.Cover(_window, window);
            SpritePen.Show(_lip, down > 0f && !isAway);
            SpritePen.Put(_lip, foot);
            DrawTail(foot, isBusy, isAway || alpha < 1f || down > 0f, seconds);
        }

        /// <summary>앞발을 뻗는다. outward 가 1 이면 발끝이 target 에 닿는다.</summary>
        public void Reach(Vector2 target, float outward)
        {
            Vector2 from = Hole();
            SpritePen.Show(_leg, true);
            Stretch(_leg, from, Vector2.Lerp(from, target, outward), target - from);
        }

        /// <summary>떨어뜨릴 공으로 옅은 앞발을 뻗어 둔다: 그 공이 이 고양이의 것이라는 뜻이다.</summary>
        public void Wait(Vector2 target)
        {
            Vector2 from = Hole();
            SpritePen.Show(_waitingLeg, true);
            Stretch(_waitingLeg, from, target, target - from);
        }

        public void HidePaw()
        {
            SpritePen.Show(_leg, false);
        }

        public void HideWaiting()
        {
            SpritePen.Show(_waitingLeg, false);
        }

        /// <summary>코드로 자른 그림은 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_calm);
            Object.Destroy(_glad);
        }

        private void Follow(in CatGaze gaze, float seconds)
        {
            const float FullLeanAt = 0.35f;
            float share = 1f - Mathf.Exp(-GazePerSecond * seconds);
            float aside = gaze.HasTarget ? Mathf.Clamp((gaze.Target.x - Hole().x) / FullLeanAt, -1f, 1f) : 0f;
            _lean = Mathf.Lerp(_lean, -aside * LeanDegrees, share);
            _crane = Mathf.Lerp(_crane, gaze.Crane, share);
        }

        // 내려가는 동안에는 같은 색의 앞 테가 그 자리를 대신한다
        private void DrawCollar(Vector2 neck, Quaternion lean, bool isAway, bool isDown, float alpha)
        {
            SpritePen.Show(_collar, !isAway && !isDown);
            SpritePen.Put(_collar, neck);
            _collar.transform.localRotation = lean;
            SpritePen.Fade(_collar, alpha);
            SpritePen.Show(_badge, alpha >= 1f && (isAway || !isDown));
            if (isAway) SpritePen.Put(_badge, Hole(), AwaySize);
            else SpritePen.Put(_badge, neck + (Vector2)(lean * Vector2.down) * BellDrop, BellSize);
            _badge.transform.localRotation = isAway ? Quaternion.identity : lean;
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

        private static void Stretch(SpriteRenderer leg, Vector2 from, Vector2 tip, Vector2 toward)
        {
            const float Behind = 0.03f;
            SpritePen.PutLeg(leg, tip, toward, (tip - from).magnitude + Behind, LegUnit);
        }
    }
}
