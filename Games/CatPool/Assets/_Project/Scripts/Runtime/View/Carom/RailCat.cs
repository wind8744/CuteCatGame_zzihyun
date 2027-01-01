using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 난간 너머의 고양이 하나 (M2 §5.3): 윗몸, 가슴 앞의 방석과 그 위의 편의 표시, 바깥쪽의 꼬리, 공을 잡는 앞발. 비어 있는 동안에도 방석과 표시는 남는다.
    /// 포켓볼의 SeatedCat 과 같은 그림과 몸짓이고, 구멍이 없어 창과 테 대신 방석 뒤로 내려간다.
    /// </summary>
    internal sealed class RailCat
    {
        private const float BadgeSize = 0.05f;
        private const float AwaySize = 0.062f;
        private const float LegUnit = 0.26f;
        private const float ShortestReach = 0.4f;
        private const float BobHeight = 0.004f;
        private const float BobsPerSecond = 1.1f;
        private const float LeanDegrees = 6f;
        private const float CraneHeight = 0.014f;
        private const float GazePerSecond = 13f;
        private const float FloorAlpha = 0.5f;

        // 진 고양이는 방석 뒤에서 눈까지만 내민다
        private const float EyesShare = 0.66f;
        private const float SinkSeconds = 0.35f;

        private readonly RailSpot _spot;
        private readonly SpriteRenderer _body;
        private readonly SpriteMask _window;
        private readonly SpriteRenderer _pillow;
        private readonly SpriteRenderer _badge;
        private readonly SpriteRenderer _tail;
        private readonly SpriteRenderer _leg;
        private readonly SpriteMask _chin;
        private readonly Sprite _chinShape;
        private readonly Sprite _calm;
        private readonly Sprite _glad;
        private readonly float _scale;
        private readonly float _height;
        private int _shownSeat;
        private int _hopFrom = CaromMatch.NoSeat;
        private float _hop = 1f;
        private float _gladness;
        private float _clock;
        private float _wag;
        private float _lean;
        private float _crane;
        private bool _isBeaten;
        private bool _isReaching;
        private float _sunk;

        public RailCat(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art, RailSpot spot, CatLooksAsset.Look look, int side)
        {
            _spot = spot;
            _calm = look.Bust;
            _glad = look.GladBust;
            _scale = look.SeatScale;
            _height = look.Calm.Height * _scale;
            int order = ViewOrder.Cat + side * ViewOrder.CatLayers;
            _body = pen.Add("RailCat" + side, _calm, order, look.Tint);
            _body.flipX = look.IsFlipped;

            // 방석보다 아래로 내려간 데는 보이지 않는다
            _body.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _window = pen.AddMask("RailWindow" + side, shapes.Square, order);
            _pillow = pen.Add("Pillow" + side, art.Pillow, order + 1, Color.white);
            _badge = pen.Add("Badge" + side, shapes.MarkOf(side), order + 2, PoolPalette.Of(side));
            _tail = pen.Add("Tail" + side, look.Tail, ViewOrder.Tail, look.Tint);
            _tail.flipY = true;
            _leg = pen.AddPanel("Leg" + side, look.Reach, ViewOrder.Arm + side, look.Tint);
            _leg.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            _chinShape = look.Chin.Cut(look.Poses.GetSprite(CatPose.Stand));
            _chin = pen.AddMask("LegMask" + side, _chinShape, ViewOrder.Arm + side);
            float facing = look.IsFlipped ? -1f : 1f;
            _chin.transform.SetParent(_body.transform, false);
            _chin.transform.localPosition = new Vector3((look.Chin.Middle - look.Calm.Middle) * facing, look.Chin.Line - look.Calm.Line, 0f);
            _chin.transform.localScale = new Vector3(facing, 1f, 1f);
            HidePaw();
        }

        /// <summary>잘린 줄 위의 키 (당구대의 단위). 좁은 화면에서 줄이기 전의 것이다.</summary>
        public float Height => _height;

        /// <summary>고양이의 얼굴의 한가운데.</summary>
        public Vector2 Face => _spot.Pillow(_shownSeat) + Vector2.up * (_height * _spot.Scale * 0.55f);

        /// <summary>기뻐하는 얼굴로 잠깐 바꾼다.</summary>
        public void Cheer(float seconds)
        {
            _gladness = seconds;
        }

        /// <summary>그 자리에서 지금 자리로 옮겨 앉는 움직임을 시작한다.</summary>
        public void HopFrom(int seat)
        {
            _hopFrom = seat;
            _hop = 0f;
        }

        /// <summary>지금 자리에서 쏙 올라온다. 떠난 자리에서는 이미 사라진 뒤다.</summary>
        public void Rise()
        {
            _hop = 0.5f;
        }

        /// <summary>졌다: 방석 뒤로 들어가 눈까지만 내민다.</summary>
        public void Sink()
        {
            _isBeaten = true;
        }

        /// <summary>이 연습에는 이 고양이가 없다.</summary>
        public void Hide()
        {
            SpritePen.Show(_body, false);
            SpritePen.Show(_pillow, false);
            SpritePen.Show(_badge, false);
            SpritePen.Show(_tail, false);
            SpritePen.Show(_window, false);
            HidePaw();
        }

        /// <param name="isBusy">제 차례라 들썩인다.</param>
        /// <param name="isAway">공 뒤로 뛰어나갔다. 방석과 편의 표시는 남는다.</param>
        /// <param name="isTrial">자리를 고르며 미리 앉혀 본 것이다: 옅다.</param>
        public void Draw(int seat, bool isBusy, bool isAway, in CatGaze gaze, bool isTrial, float seconds, float hopSeconds)
        {
            _clock += seconds;
            if (!_isReaching) _gladness -= seconds;
            _hop = Mathf.Min(1f, _hop + seconds / hopSeconds);
            _shownSeat = _hop < 0.5f && _hopFrom != CaromMatch.NoSeat ? _hopFrom : seat;
            if (_isBeaten) _sunk = Mathf.Min(1f, _sunk + seconds / SinkSeconds);
            Vector2 pillow = _spot.Pillow(_shownSeat);
            Follow(pillow, gaze, seconds);

            bool isGlad = _gladness > 0f && !_isReaching;
            Sprite face = isGlad ? _glad : _calm;
            if (_body.sprite != face) _body.sprite = face;
            float size = _spot.Scale;
            float down = _height * size * Mathf.Max(1f - Mathf.Abs(_hop * 2f - 1f), Mathf.SmoothStep(0f, 1f - EyesShare, _sunk));
            float bob = isBusy || isGlad ? BobHeight * (1f + Mathf.Sin(_clock * BobsPerSecond * 2f * Mathf.PI)) : 0f;
            SpritePen.Show(_body, !isAway);
            SpritePen.Put(_body, pillow + Vector2.up * (_crane * CraneHeight + bob - down), _scale * size);
            _body.transform.localRotation = Quaternion.Euler(0f, 0f, _lean);
            const float Wide = 0.4f;
            const float Tall = 0.3f;
            SpritePen.Cover(_window, new Rect(pillow.x - Wide * 0.5f, pillow.y, Wide, Tall));
            SpritePen.Put(_pillow, pillow, size);
            SpritePen.Fade(_pillow, isTrial ? FloorAlpha : 1f);
            SpritePen.Put(_badge, pillow, (isAway ? AwaySize : BadgeSize) * size);
            DrawTail(pillow, isBusy, isAway || isTrial || down > 0f, seconds);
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
            float unit = Mathf.Min(LegUnit * _spot.Scale, Mathf.Max(far, Least) / ShortestReach);
            SpritePen.PutLeg(_leg, tip, target - from, far, unit, ShortestReach);
        }

        public void HidePaw()
        {
            _isReaching = false;
            SpritePen.Show(_leg, false);
            SpritePen.Show(_chin, false);
        }

        /// <summary>코드로 자른 그림은 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_chinShape);
        }

        private void Follow(Vector2 pillow, in CatGaze gaze, float seconds)
        {
            const float FullLeanAt = 0.35f;
            float share = 1f - Mathf.Exp(-GazePerSecond * seconds);
            float aside = gaze.HasTarget ? Mathf.Clamp((gaze.Target.x - pillow.x) / FullLeanAt, -1f, 1f) : 0f;
            _lean = Mathf.Lerp(_lean, -aside * LeanDegrees, share);
            _crane = Mathf.Lerp(_crane, gaze.Crane, share);
        }

        // 꼬리는 몸 뒤에서 바깥쪽 귀 곁으로 올라온다. 먼 난간과 앞 난간에는 바깥이 없다.
        private void DrawTail(Vector2 foot, bool isBusy, bool isHidden, float seconds)
        {
            const float Aside = 0.05f;
            const float Up = 0.035f;
            const float Tilt = 16f;
            const float Degrees = 11f;
            const float Calm = 0.35f;
            const float SwingsPerSecond = 1.2f;
            float outward = _spot.Outward(_shownSeat);
            bool isShown = !isHidden && outward != 0f;
            SpritePen.Show(_tail, isShown);
            if (!isShown) return;
            _wag += seconds * (isBusy ? SwingsPerSecond : SwingsPerSecond * Calm);
            _tail.flipX = outward < 0f;
            SpritePen.Put(_tail, foot + new Vector2(outward * Aside, Up) * _spot.Scale, _spot.Scale);
            float swing = (0.5f + 0.5f * Mathf.Sin(_wag * 2f * Mathf.PI)) * (isBusy ? Degrees : Degrees * Calm);
            _tail.transform.localRotation = Quaternion.Euler(0f, 0f, -outward * (Tilt - swing));
        }

        // 앞다리는 턱 밑에서 나온다. 뿌리는 고개의 모양에 가린다.
        private Vector2 Shoulder()
        {
            const float Chest = 0.045f;
            return _spot.Pillow(_shownSeat) + Vector2.up * (Chest * _spot.Scale);
        }
    }
}
