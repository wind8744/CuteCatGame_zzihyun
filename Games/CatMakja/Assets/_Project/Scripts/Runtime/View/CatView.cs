using UnityEngine;
using CatGames.Cats;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 고양이 하나를 그린다: 시뮬레이션의 몸 상태를 CatAnimator 의 표준 상태로 옮기고, 그 위에 발 구르기·쏠림·늘임·구르기를 더한다.
    /// 걷기와 달리기의 튐은 표준 상태의 트윈이 아니라 여기서 만든다 (간 거리로 세어 발이 미끄러지지 않고, 몸무게마다 다르다).
    /// 위로 달릴 때는 뒷모습 두 장을 걸음마다 바꾸고, 옆과 아래로 달릴 때는 옆모습 두 장(뻗음, 모음)을 한 번 뛸 때마다 바꾼다.
    /// 밀치는 순간은 늘이지 않고 밀치는 그림(옆, 위)을 치는 쪽으로 내민다. 모으는 동안에는 나아갈 쪽을 본다. 맞을 때와 멈출 때는 얼굴이 보인다.
    /// 내 고양이만 몸 밑에 흰 받침을 깐다 (바닥과 털의 밝기가 비슷해도 묻히지 않는다).
    /// 편(이어진 고리, 끊긴 고리), 깃발, 근성 칸, 내 고양이의 화살을 자세마다의 머리 높이에 맞춰 붙인다.
    /// 프리팹 `P_MatchCat`. 시간은 PaintedMatchView 가 넘긴다 (히트스톱 동안 몸은 0 초가 흐른다). 느낌의 수치는 CatMoveAsset 이다.
    /// </summary>
    public sealed class CatView : MonoBehaviour
    {
        // 발은 충돌 원의 가운데보다 아래다: 위에서 비스듬히 본 판이라 몸이 원의 자리를 덮는다
        internal const float FeetDrop = 0.36f;

        private const float FullTurn = Mathf.PI * 2f;
        private const float FaceDeadZone = 0.3f;
        private const float WatchDeadZone = 0.5f;
        private const float ChargeShakeRatio = 1.3f;
        private const float NoLimit = 1000f;

        // 집사의 손이 들어 옮기는 동안
        private const float CarryHeight = 1.1f;
        private const float CarryAlpha = 0.7f;

        // 떨어질 때 작아지는 끝 크기와 내려앉는 깊이, 다시 설 자리 위에서 내려오는 높이 (u)
        private const float FallSize = 0.3f;
        private const float FallDepth = 0.5f;
        private const float FallSpins = 1.2f;
        private const float ReturnHeight = 4f;

        // 다시 내려오는 시간의 이만큼에서 발이 닿는다. 그 뒤는 앉아서 쉰다.
        private const float ReturnLand = 0.55f;

        // 일어난 직후의 무적
        private const float BlinkSpeed = 18f;
        private const float BlinkAlpha = 0.55f;

        // 아주 높이 떠도 그림자는 점으로 남는다
        private const float MinShadow = 0.2f;

        // 깃대를 정수리에 이만큼 묻는다
        private const float FlagSink = 0.3f;

        // 뒷모습은 귀 사이의 정수리를 알므로 거기서 바로 묻는다 (귀의 높이가 고양이마다 달라 귀 끝에서 재면 뜬다)
        private const float RunBackFlagSink = 0.06f;
        private const float FlagFrameSeconds = 0.14f;
        private const float FlagIdleFrameSeconds = 0.4f;

        // 깃발의 천이 덮는 곳 (깃대 밑에서, 천이 나부끼는 쪽으로, u)
        private const float FlagClothNear = -0.1f;
        private const float FlagClothFar = 1.15f;
        private const float FlagClothLow = 0.6f;
        private const float FlagClothHigh = 1.5f;

        private const float ArrowGap = 0.3f;
        private const float ArrowAside = 0.45f;
        private const float ArrowScale = 1.3f;
        private const float ArrowBob = 0.08f;
        private const float ArrowBobSpeed = 6f;

        // 화살이 덮는 곳 (화살의 가운데에서, u). 남의 얼굴이 여기 들면 화살을 거둔다: 붙어 있을 때는 흰 받침이 내 고양이를 알린다.
        private const float ArrowCoverX = 0.6f;
        private const float ArrowCoverY = 0.7f;

        private const float PipAside = 0.95f;
        private const float PipGap = 0.38f;
        private const float PipBelowCrown = 0.12f;
        private const float PipLimitX = 3.65f;

        // 뒷모습의 꼬리 끝에서 근성 칸의 가운데까지
        private const float PipBesideTail = 0.24f;
        private const float PipPopSeconds = 0.3f;
        private const float PipPopScale = 0.9f;

        private const float AuraPulse = 0.06f;
        private const float AuraPulseSpeed = 14f;
        private const float AuraPopSeconds = 0.25f;
        private const float AuraPopScale = 0.7f;

        // 상자는 고양이를 통째로 덮는다 (구멍으로 눈만 보인다)
        private const float BoxSize = 1.15f;

        private const int ChargeStars = 3;
        private const float ChargeStarFlat = 0.45f;
        private const float ChargeStarSize = 0.5f;

        [SerializeField] private CatAnimator _animator;

        // CatAnimator 가 쓰는 것과 같은 표. 지금 상태가 어느 자세 그림인지 알아 머리의 자리를 고른다.
        [SerializeField] private CatMotion _motion;
        [SerializeField] private CatMoveAsset _move;
        [SerializeField] private Transform _lean;
        [SerializeField] private SpriteRenderer _shadow;
        [SerializeField] private SpriteRenderer _ring;
        [SerializeField] private SpriteRenderer _aura;
        [SerializeField] private SpriteRenderer _flag;
        [SerializeField] private SpriteRenderer _arrow;
        [SerializeField] private Transform _pipRoot;
        [SerializeField] private SpriteRenderer[] _pips;

        private readonly SpriteRenderer[] _chargeStars = new SpriteRenderer[ChargeStars];
        private SpriteRenderer _prop;
        private SpriteRenderer _guard;
        private SpriteRenderer _backing;
        private MatchArtAsset _art;
        private ItemFxAsset _itemFx;
        private CatLookAsset _look;
        private bool _isRunner;
        private bool _isPlayer;
        private bool _facingLeft;
        private bool _walking;
        private float _heaviness;
        private float _speed;
        private float _step;
        private float _phase;
        private bool _stepped;
        private bool _landed;
        private float _lastSpeed;
        private bool _isUpward;
        private float _upwardAge;
        private float _runBackCrownX;
        private bool _showsBack;
        private CatActionPose _action;
        private CatActionPose _shove;
        private Vector2 _reachAim;
        private float _reach;
        private bool _arrowCovers;
        private float _arrowAlpha;
        private float _turnLeft;
        private float _pitch;
        private float _spin;
        private float _airLength;
        private float _height;
        private float _flagTime;
        private float _flagAlpha;
        private float _flagLag;
        private float _flagFootY;
        private bool _flagCovers;
        private float _pipSide;
        private float _pipReach;
        private float _time;
        private float _screenTime;
        private float _jolt;
        private bool _wasReady;
        private float _pipPop;
        private float _auraPop;
        private Spring _leaning;
        private Spring _bounce;
        private Spring _flagTilt;
        private CatPose _pose;
        private CatState _last;
        private float _stateLength;
        private float _guardTime;

        /// <summary>몸을 그리는 것 (테스트가 자세와 보는 쪽을 본다).</summary>
        public CatAnimator Animator => _animator;

        /// <summary>깃발 (깃발 고양이일 때만 켜져 있다).</summary>
        public SpriteRenderer Flag => _flag;

        /// <summary>편 고리.</summary>
        public SpriteRenderer Ring => _ring;

        /// <summary>근성 칸의 자리 (이 오브젝트 기준). 깃발 고양이일 때만 켜져 있다.</summary>
        public Transform Pips => _pipRoot;

        /// <summary>지금 보이는 몸의 맨 위 (이 오브젝트의 y 기준, u).</summary>
        public float CrownY { get; private set; }

        /// <summary>
        /// 걸음의 위상 (0..1 을 되풀이한다). 0–0.5 는 왼발, 0.5–1 은 오른발로 떠 있고 0 과 0.5 에서 땅에 닿는다.
        /// 뒤뚱거림, 튐, 먼지가 모두 이 값 하나를 따른다. 발을 바꾸는 그림도 이것을 보면 박자가 맞는다.
        /// </summary>
        public float StepPhase => _phase;

        /// <summary>졸고 있는가. 서 있는 동안 자는 그림이 된다.</summary>
        public bool IsDozing { get; set; }

        /// <summary>생선 좌판에 한눈을 팔고 있는가.</summary>
        public bool IsGazing { get; set; }

        /// <summary>미리 보이는 시동 중인가 (온라인에서 내 누름이 세계에 들기 전). 서 있는 고양이를 시동 자세로 그린다. Render 전에 정한다.</summary>
        public bool IsStarting { get; set; }

        /// <summary>몸에 붙은 소품의 그림: 던지려 든 것, 쓴 상자, 탄 청소기 (테스트가 본다).</summary>
        public SpriteRenderer Prop => _prop;

        /// <summary>튕겨 내는 정면의 표시.</summary>
        public SpriteRenderer Guard => _guard;

        /// <summary>이번 프레임에 발이 땅에 닿았으면 true (먼지를 일으킨다).</summary>
        public bool SteppedThisFrame => _stepped;

        /// <summary>이번 프레임에 날아가던 몸이 땅에 닿았으면 true.</summary>
        public bool LandedThisFrame => _landed;

        /// <summary>씬에 한 번만 부른다.</summary>
        public void Build(MatchArtAsset art, ItemFxAsset itemFx)
        {
            _art = art;
            _itemFx = itemFx;
            _prop = SpriteKit.Place(_lean, "Prop", art.BoxWorn, art.SpriteMaterial, Vector2.zero, 0);
            _guard = SpriteKit.Place(transform, "Guard", art.FrontGuard, art.SpriteMaterial, new Vector2(0f, -FeetDrop), DrawOrder.Ring);
            _backing = SpriteKit.Place(_animator.Renderer.transform, "Backing", null, art.SpriteMaterial, Vector2.zero, 0);
            _prop.enabled = false;
            _guard.enabled = false;
            _backing.enabled = false;
            _arrow.sprite = art.PlayerArrow;
            _arrow.transform.localScale = Vector3.one * ArrowScale;
            _shadow.sprite = art.Shadow;
            _aura.sprite = art.GritAura;
            for (int i = 0; i < ChargeStars; i++)
            {
                _chargeStars[i] = SpriteKit.Place(transform, "ChargeStar" + i, art.StarSmall, art.SpriteMaterial, Vector2.zero, 0);
                _chargeStars[i].enabled = false;
            }

            // 시간은 우리가 넘긴다: 히트스톱에 몸도 멈추고, 깃발이 같은 프레임의 머리를 따라간다
            _animator.enabled = false;
        }

        /// <summary>이 턴에 맡은 고양이와 역할로 바꾸고 움직임을 처음으로 돌린다.</summary>
        public void Show(CatLookAsset look, float weight, bool isAlly, bool isPlayer, bool isRunner)
        {
            _look = look;
            _heaviness = _move.Heaviness(weight);
            _isRunner = isRunner;
            _isPlayer = isPlayer;
            _animator.SetPoses(look.Poses);
            _animator.SetRunBack(look.RunBack);
            _animator.SetRunBackStep(CatRunBackStep.None);
            _animator.SetActions(look.Actions);
            _animator.SetActionPose(CatActionPose.None);
            _action = CatActionPose.None;
            _shove = CatActionPose.ShoveSide;
            _showsBack = false;
            _reach = 0f;
            _reachAim = Vector2.zero;
            _arrowCovers = false;
            _arrowAlpha = 1f;
            _arrow.color = Color.white;
            _backing.enabled = false;
            _ring.sprite = isAlly ? _art.AllyRing : _art.EnemyRing;
            _flag.enabled = isRunner;
            _pipRoot.gameObject.SetActive(isRunner);
            _arrow.enabled = isPlayer;
            _aura.enabled = false;
            _walking = false;
            _speed = 0f;
            _step = 0f;
            _phase = 0f;
            _stepped = false;
            _landed = false;
            _lastSpeed = 0f;
            _isUpward = false;
            _upwardAge = _move.RunBackMinSeconds;
            _runBackCrownX = 0f;
            _turnLeft = 0f;
            _pitch = 0f;
            _spin = 0f;
            _height = 0f;
            _airLength = 0f;
            _flagAlpha = 1f;
            _flagLag = 0f;
            _flagFootY = look.GetAnchor(CatPose.Stand).Crown.y - FeetDrop - FlagSink;
            _flagCovers = false;
            _pipSide = 0f;
            _pipReach = PipAside;
            _jolt = 0f;
            _wasReady = false;
            _pipPop = 0f;
            _auraPop = 0f;
            _leaning.Reset();
            _bounce.Reset();
            _flagTilt.Reset();
            _last = CatState.Free;
            _stateLength = 0f;
            IsDozing = false;
            IsGazing = false;
            IsStarting = false;
            _animator.Renderer.enabled = true;
            _prop.enabled = false;
            _guard.enabled = false;
            _facingLeft = false;
            _animator.SetFacingLeft(false);
            ShowChargeStars(0f, 0f);
        }

        /// <summary>맞았다 (또는 부딪쳤다). 히트스톱 동안 떨고, 풀리면 출렁인다. power 는 밀치기의 세기다.</summary>
        public void Jolt(float power)
        {
            _jolt = power;
            _bounce.Kick(-_move.HitBounce * power);
        }

        /// <summary>근성 칸이 찼다 (칸이 톡 튀고, 다 차서 켜지면 뒤광이 터진다).</summary>
        public void PopGrit(bool isArmorOn)
        {
            _pipPop = 1f;
            if (isArmorOn) _auraPop = 1f;
        }

        /// <summary>깃발의 천이 그 점(세계 좌표)을 덮는가.</summary>
        public bool FlagCovers(Vector2 point)
        {
            if (!_flag.enabled) return false;
            Vector3 foot = _flag.transform.position;
            float along = (point.x - foot.x) * (_flag.flipX ? -1f : 1f);
            float up = point.y - foot.y;
            return along > FlagClothNear && along < FlagClothFar && up > FlagClothLow && up < FlagClothHigh;
        }

        /// <summary>깃발이 누군가의 얼굴 앞에 있는가. 그러면 비쳐 보이게 한다.</summary>
        public void SetFlagCovering(bool isCovering)
        {
            _flagCovers = isCovering;
        }

        /// <summary>내 화살이 그 점(세계 좌표)을 덮는가.</summary>
        public bool ArrowCovers(Vector2 point)
        {
            if (!_arrow.enabled) return false;
            Vector3 at = _arrow.transform.position;
            return Mathf.Abs(point.x - at.x) < ArrowCoverX && Mathf.Abs(point.y - at.y) < ArrowCoverY;
        }

        /// <summary>화살이 누군가의 얼굴 앞에 있는가. 그러면 거둔다.</summary>
        public void SetArrowCovering(bool isCovering)
        {
            _arrowCovers = isCovering;
        }

        /// <summary>얼굴의 자리 (세계 좌표).</summary>
        public Vector2 FacePoint()
        {
            PoseAnchor anchor = Anchor();
            Vector3 position = transform.position;
            return new Vector2(position.x, position.y - FeetDrop + _height + Mathf.Lerp(anchor.Center.y, anchor.Crown.y, 0.4f));
        }

        /// <summary>
        /// 한 프레임: 시뮬레이션의 고양이를 그린다. lag 는 그리는 자리가 마지막 틱보다 뒤인 시간이다.
        /// deltaTime 은 판의 시간(히트스톱 동안 0), screenDelta 는 화면의 시간이다.
        /// </summary>
        public void Render(World world, int index, float x, float y, float lag, float deltaTime, float screenDelta)
        {
            CatBody cat = world.GetCat(index);
            CatSnapshot now = world.Observe(index, 0);
            _time += deltaTime;
            _screenTime += screenDelta;
            _stepped = false;
            _landed = false;

            bool tumbling = cat.State == CatState.Air || cat.State == CatState.Roll;
            float vx = tumbling ? cat.Vx : now.Vx;
            float vy = tumbling ? cat.Vy : now.Vy;
            float speed = Mathf.Sqrt(vx * vx + vy * vy);
            _speed = Mathf.Lerp(_speed, speed, Smooth(_move.SpeedSmoothing, deltaTime));
            _walking = _walking ? _speed > _move.WalkOff : _speed > _move.WalkOn;

            // 미리 보이는 시동: 세계에서는 아직 서 있어도 자세는 시동이다
            CatState shown = IsStarting && cat.State == CatState.Free ? CatState.Windup : cat.State;
            if (!tumbling) Look(world, cat, shown, x);
            bool isBack = TurnBack(cat, shown, vy, speed, deltaTime);
            CatAnimState state = StateFor(cat, shown);
            bool isStepping = _walking && (shown == CatState.Free || shown == CatState.Charge);
            Step(isStepping, isBack, vx, speed, deltaTime, out Vector2 offset, out float stretch, out float tilt);
            stretch += Sway(tumbling, vx, speed, deltaTime);
            CatActionPose action = ActionFor(cat, shown, state, isBack);
            offset += Thrust(cat, deltaTime);

            float pitch = 0f;
            float swell = 1f;
            float charge = 0f;
            float done = FollowState(cat, lag);
            bool isDizzy = cat.State == CatState.Dizzy;
            float sway = 0f;
            float alpha = cat.Immune > 0f && cat.State == CatState.Free && Mathf.Sin(_time * BlinkSpeed) < 0f ? BlinkAlpha : 1f;
            _height = 0f;

            switch (shown)
            {
                case CatState.Free:
                    pitch = _walking && !isBack ? cat.FaceY * _move.WalkPitch : 0f;
                    break;
                case CatState.Windup:
                    // 치기 전에 반대로 웅크린다
                    stretch -= _move.WindupSquash;
                    pitch = cat.FaceY * _move.WindupPitch;
                    offset -= new Vector2(cat.FaceX, cat.FaceY) * _move.WindupPullBack;
                    break;
                case CatState.Charge:
                    charge = Mathf.Clamp01(cat.HoldTime / world.Tuning.ChargeMaxHold);
                    swell = 1f + _move.ChargeSwell * charge;
                    offset.x += Mathf.Sin(_time * _move.ChargeShakeSpeed) * _move.ChargeShake * charge;
                    offset.y += Mathf.Cos(_time * _move.ChargeShakeSpeed * ChargeShakeRatio) * _move.ChargeShake * charge;
                    break;
                case CatState.Lunge:
                    // 그림을 늘이지 않는다. 옆모습은 치는 쪽으로 머리를 숙이거나 들고 (아래로는 내리꽂는다), 뒷모습은 치는 쪽으로 기운다.
                    if (action == CatActionPose.ShoveSide) pitch = cat.LungeY * (cat.LungeY < 0f ? _move.LungeDivePitch : _move.LungePitch);
                    break;
                case CatState.Air:
                    float left = cat.StateTime + lag;
                    if (_last != CatState.Air || left > _airLength) _airLength = Mathf.Max(left, SimTuning.Dt);
                    float air = 1f - Mathf.Clamp01(left / _airLength);
                    _height = _move.ArcHeight.At(_heaviness) * Mathf.Clamp01(_airLength / _move.ArcFullSeconds) * 4f * air * (1f - air);
                    break;
                case CatState.Use:
                    // 웅크렸다 일어서며 소품을 낸다
                    stretch += _itemFx.UseSquash * (done * 2f - 1f);
                    _height = cat.Item == ItemKind.Vacuum ? _itemFx.RideLift * done : _itemFx.UseHop * done;
                    break;
                case CatState.Fly:
                    _height = _itemFx.FlyHeight * 4f * done * (1f - done);
                    stretch += _itemFx.FlyStretch * (1f - done * 2f);
                    break;
                case CatState.Startle:
                    // 뛰는 동안은 높이 솟고, 내린 뒤에는 굳어서 떤다
                    float jump = Mathf.Clamp01(done * _stateLength / world.Items.CucumberJumpSeconds);
                    _height = _itemFx.StartleHeight * 4f * jump * (1f - jump);
                    stretch += _itemFx.StartleStretch * (1f - jump);
                    if (jump >= 1f) offset.x += Mathf.Sin(_time * _move.JoltSpeed) * _itemFx.StartleShake * (1f - done);
                    break;
                case CatState.Ride:
                    _height = _itemFx.RideLift;
                    offset.x += Mathf.Sin(_time * _itemFx.RideShakeSpeed) * _itemFx.RideShake;
                    break;
                case CatState.Dizzy:
                    sway = Mathf.Sin(_time * _itemFx.DizzySpeed) * _itemFx.DizzySway * (1f - done);
                    break;
                case CatState.Fall:
                    float fallen = done * _stateLength;
                    float drop = world.Hazards.FallDropSeconds;
                    if (fallen < drop)
                    {
                        // 빙글 돌며 작아져 사라진다. 다친 모습은 없다 (허브 §4.4).
                        float away = Mathf.Clamp01(fallen / drop);
                        swell = Mathf.Lerp(1f, FallSize, away * away);
                        _height = -FallDepth * away * away;
                        alpha = 1f - away * away;
                        sway = away * FallSpins * 360f;
                    }
                    else
                    {
                        float back = Mathf.Clamp01((fallen - drop) / ((_stateLength - drop) * ReturnLand));
                        _height = ReturnHeight * (1f - back * back);
                        alpha = Mathf.Clamp01(back * 3f);
                        stretch += (1f - back) * _itemFx.FlyStretch;
                    }

                    break;
                case CatState.Carried:
                    _height = CarryHeight;
                    alpha = CarryAlpha;
                    break;
            }

            _landed = _last == CatState.Air && cat.State == CatState.Roll;
            _last = cat.State;
            PopWhenReady(cat, world.Tuning.ChargeMinHold);
            Spin(tumbling, vx, speed, deltaTime);
            _pitch = tumbling ? 0f : Mathf.Lerp(_pitch, pitch, Smooth(_move.PitchSmoothing, deltaTime));

            // 히트스톱 동안 맞은 몸이 떤다. 판의 시간이 다시 흐르면 멎는다.
            if (deltaTime > 0f) _jolt = 0f;
            else if (_jolt > 0f) offset.x += Mathf.Sin(_screenTime * _move.JoltSpeed) * _move.JoltSize * Mathf.Min(_jolt, 2f);

            _animator.SetState(state);
            ShowPicture(isBack, action, deltaTime);
            _animator.Tick(deltaTime);
            float turn = _turnLeft > 0f ? Mathf.Lerp(1f, _move.TurnWidth, _turnLeft / _move.TurnSeconds.At(_heaviness)) : 1f;
            var scale = new Vector2(swell * (1f - stretch * _move.StretchToWidth) * turn, swell * (1f + stretch));
            float lean = (_facingLeft ? -_pitch : _pitch) + _leaning.Value + tilt + sway;
            if (action == CatActionPose.ShoveBack) lean -= _reachAim.x * _move.ShoveBackTurn;
            PlaceBody(x, y, offset, scale, lean, tumbling, alpha);
            RenderProp(world, cat, done, alpha, deltaTime);
            ShowBacking();
            ShowChargeStars(isDizzy ? 1f : charge, isDizzy ? Crown(false).y + _itemFx.DizzyStarLift : MiddleY());
            RenderAura(world.ArmorActive && _isRunner, screenDelta);
            RenderBadges(x, world.Grit, vx, vy, tumbling, deltaTime, screenDelta);
            if (cat.State != CatState.Fall) return;

            // 깃발과 바닥의 표시도 함께 사라졌다 나타난다
            _flag.color = new Color(1f, 1f, 1f, alpha);
            _shadow.color = _ring.color = new Color(1f, 1f, 1f, alpha);
        }

        /// <summary>시뮬레이션 밖의 모습으로 한 자리에 선다 (턴이 끝난 뒤의 기쁨과 시무룩, 결승선의 응원).</summary>
        public void RenderPosed(CatAnimState state, float x, float y, float deltaTime)
        {
            _time += deltaTime;
            _screenTime += deltaTime;
            _stepped = false;
            _landed = false;
            _speed = 0f;
            _step = 0f;
            _height = 0f;
            _spin = 0f;
            _pitch = 0f;
            float stretch = Sway(false, 0f, 0f, deltaTime);
            _reach = 0f;
            _animator.SetState(state);
            ShowPicture(false, ActionFor(_motion.Get(state).Pose, false), deltaTime);
            _animator.Tick(deltaTime);
            PlaceBody(x, y, Vector2.zero, new Vector2(1f - stretch * _move.StretchToWidth, 1f + stretch), _leaning.Value, false, 1f);
            _prop.enabled = false;
            _guard.enabled = false;
            _animator.Renderer.enabled = true;
            ShowBacking();
            ShowChargeStars(0f, 0f);
            RenderAura(false, deltaTime);
            RenderBadges(x, 0, 0f, 0f, false, deltaTime, deltaTime);
        }

        private static float Smooth(float rate, float deltaTime)
        {
            return 1f - Mathf.Exp(-rate * deltaTime);
        }

        // 발 구르기: 간 거리로 위상을 밀고, 그 위상에서 튐·눌림·뒤뚱거림을 읽는다
        private void Step(bool isStepping, bool isBack, float vx, float speed, float deltaTime, out Vector2 offset, out float stretch, out float tilt)
        {
            float target = isStepping ? Mathf.Clamp01(speed / _move.FullStepSpeed) : 0f;
            _step = Mathf.Lerp(_step, target, Smooth(_move.StepBlend, deltaTime));
            if (isStepping)
            {
                float before = _phase;
                _phase += speed * _move.StridesPerUnit.At(_heaviness) * (isBack ? _move.RunBackStrideScale : _move.RunSideStrideScale) * deltaTime;
                _stepped = (int)(_phase * 2f) != (int)(before * 2f);
                _phase -= Mathf.Floor(_phase);
            }

            // 뒷모습은 발마다 한 번씩 튀고, 옆모습은 앞 절반(뻗은 그림)에 한 번 뛰고 뒤 절반(모은 그림)은 딛는다
            float side = Mathf.Sin(_phase * FullTurn);
            float lift = isBack ? Mathf.Abs(side) : Mathf.Max(0f, side);
            float landing = Mathf.Pow(1f - Mathf.Abs(side), _move.LandSharpness);
            offset = new Vector2(side * _move.WaddleShift.At(_heaviness), lift * _move.HopHeight.At(_heaviness)) * _step;
            stretch = (lift * _move.HopStretch.At(_heaviness) - landing * _move.LandSquash.At(_heaviness)) * _step;

            if (isBack)
            {
                tilt = side * _move.RunBackWaddleDegrees.At(_heaviness) * _step;
                return;
            }

            float across = speed > 0f ? Mathf.Abs(vx) / speed : 0f;
            float waddle = side * _move.WaddleDegrees.At(_heaviness);

            // 뛰어오를 때 머리가 들리고 내려앉을 때 숙는다
            float gallop = Mathf.Cos(_phase * FullTurn) * _move.GallopDegrees.At(_heaviness) * (_facingLeft ? -1f : 1f);
            tilt = Mathf.Lerp(waddle, gallop, across) * _step;
        }

        // 위로 걷는 중이거나 위를 겨눠 모으는 중이면 true. 방향의 여유 폭과 최소 시간은 걷는 방향에만 건다: 맞거나 멈추면 그 프레임에 앞을 본다.
        private bool TurnBack(CatBody cat, CatState shown, float vy, float speed, float deltaTime)
        {
            _upwardAge += deltaTime;
            if (shown == CatState.Charge || shown == CatState.Windup)
            {
                // 모으는 동안에는 겨눈 쪽이 나아갈 쪽이다
                _isUpward = cat.FaceY > (_isUpward ? _move.RunBackOff : _move.RunBackOn);
                return _isUpward;
            }

            bool isWalking = _walking && shown == CatState.Free;
            if (!isWalking || speed <= 0f) return isWalking && _isUpward;
            float up = vy / speed;
            bool isUpward = up > (_isUpward ? _move.RunBackOff : _move.RunBackOn);

            // 아래로 돌아서면 기다리지 않는다: 등을 보인 채 내려오면 뒷걸음질로 보인다
            if (isUpward != _isUpward && (_upwardAge >= _move.RunBackMinSeconds || up < 0f))
            {
                _isUpward = isUpward;
                _upwardAge = 0f;
            }

            return _isUpward;
        }

        // 이번 프레임의 몸싸움 자세. None 이면 표준 자세나 뒷모습이다.
        private CatActionPose ActionFor(CatBody cat, CatState shown, CatAnimState state, bool isBack)
        {
            switch (shown)
            {
                case CatState.Lunge:
                    // 등을 보이며 모았으면 비스듬히 위로 쳐도 등을 보인 채 친다
                    _shove = cat.LungeY > (_isUpward ? _move.RunBackOff : _move.RunBackOn) ? CatActionPose.ShoveBack : CatActionPose.ShoveSide;
                    return _shove;
                case CatState.Recover:
                    // 맞힌 뒤에는 내민 채로 잠깐 남는다. 헛친 뒤의 빈틈은 눈물 고인 얼굴이다 (아래의 표준 자세).
                    if (cat.HitDone) return _shove;
                    break;
                case CatState.Windup:
                    return isBack ? CatActionPose.None : CatActionPose.RunSideB;
                case CatState.Charge:
                    if (!_walking && !isBack) return cat.FaceY < _move.ChargeFrontBelow ? CatActionPose.None : CatActionPose.RunSideB;
                    break;
                case CatState.Fly:
                    return CatActionPose.RunSideA;
            }

            return ActionFor(_motion.Get(state).Pose, isBack);
        }

        // 이 게임은 표준 자세의 걷기와 시무룩 그림을 쓰지 않는다 (CatLookAsset.GetPicture 와 같은 약속)
        private CatActionPose ActionFor(CatPose pose, bool isBack)
        {
            if (pose == CatPose.Sad) return CatActionPose.Tearful;
            if (pose != CatPose.Walk || isBack) return CatActionPose.None;
            return _phase < 0.5f ? CatActionPose.RunSideA : CatActionPose.RunSideB;
        }

        // 밀치는 그림이 치는 쪽으로 빠르게 나갔다가 천천히 돌아온다. 히트스톱 동안에는 내민 채로 멈춘다.
        private Vector2 Thrust(CatBody cat, float deltaTime)
        {
            bool isOut = cat.State == CatState.Lunge;
            if (isOut) _reachAim = new Vector2(cat.LungeX, cat.LungeY);
            float target = !isOut ? 0f : cat.LungeCharged ? _move.LungeReachCharged : _move.LungeReach;
            _reach = Mathf.Lerp(_reach, target, Smooth(isOut ? _move.LungeReachOut : _move.LungeReachBack, deltaTime));
            return _reachAim * _reach;
        }

        // 뒷모습의 두 장은 발이 땅에 닿는 순간(위상 0 과 0.5)에 바뀐다. 옆모습의 두 장도 같은 순간에 바뀐다.
        private void ShowPicture(bool isBack, CatActionPose action, float deltaTime)
        {
            CatRunBackStep step = isBack ? RunBackStep() : CatRunBackStep.None;
            _animator.SetRunBackStep(step);
            _animator.SetActionPose(action);
            _action = action;

            // 등과 얼굴이 바뀌면 몸이 한 번 좁아졌다 돌아온다
            bool showsBack = _animator.IsShowingRunBack || action == CatActionPose.ShoveBack;
            if (showsBack != _showsBack) _turnLeft = _move.TurnSeconds.At(_heaviness);
            _showsBack = showsBack;
            if (_animator.IsShowingRunBack) _runBackCrownX = Mathf.Lerp(_runBackCrownX, _look.RunBack.GetCrown(step).x, Smooth(_move.RunBackCrownFollow, deltaTime));
        }

        // 내 고양이의 흰 받침: 몸과 같은 그림의 둘레가 몸 바로 밑에 깔린다
        private void ShowBacking()
        {
            SpriteRenderer body = _animator.Renderer;
            _backing.enabled = _isPlayer && _look.HasBackings && body.enabled;
            if (!_backing.enabled) return;
            _backing.sprite = _look.GetBacking(_pose, _animator.IsShowingRunBack ? RunBackStep() : CatRunBackStep.None, _action);
            _backing.flipX = body.flipX;
            _backing.color = body.color;
            _backing.sortingOrder = body.sortingOrder - DrawOrder.Body + DrawOrder.Under;
        }

        // 쏠림과 출렁임. 돌려주는 값은 세로로 늘어난 몫이다.
        private float Sway(bool tumbling, float vx, float speed, float deltaTime)
        {
            _turnLeft = Mathf.Max(0f, _turnLeft - deltaTime);
            float lean = tumbling ? 0f : Mathf.Clamp(-vx * _move.LeanPerSpeed, -_move.LeanMax, _move.LeanMax);
            _leaning.Step(lean, _move.LeanSpring.At(_heaviness), _move.LeanDamping.At(_heaviness), NoLimit, deltaTime);
            if (deltaTime > 0f)
            {
                if (!tumbling) _bounce.Kick((speed - _lastSpeed) * _move.BouncePerSpeed.At(_heaviness));
                _lastSpeed = speed;
            }

            _bounce.Step(0f, _move.BounceSpring.At(_heaviness), _move.BounceDamping, _move.BounceMax, deltaTime);
            return tumbling ? 0f : _bounce.Value;
        }

        // 모아 치기가 되는 문턱을 넘는 순간 몸이 한 번 튄다
        private void PopWhenReady(CatBody cat, float readyAt)
        {
            bool isReady = cat.State == CatState.Charge && cat.HoldTime >= readyAt;
            if (isReady && !_wasReady) _bounce.Kick(_move.ChargeReadyPop);
            _wasReady = isReady;
        }

        // 지금 상태가 얼마나 지났는가 (0..1). 상태의 길이는 들어선 순간에 남은 시간이다.
        private float FollowState(CatBody cat, float lag)
        {
            float left = cat.StateTime + lag;
            if (cat.State != _last || left > _stateLength) _stateLength = Mathf.Max(left, SimTuning.Dt);
            return 1f - Mathf.Clamp01(left / _stateLength);
        }

        // 몸에 붙은 소품: 쓰려고 든 것, 쓴 상자, 탄 청소기. 상자와 청소기는 튕겨 내는 정면도 바닥에 그린다.
        private void RenderProp(World world, CatBody cat, float done, float alpha, float deltaTime)
        {
            bool isRiding = cat.State == CatState.Ride;
            bool isUsing = cat.State == CatState.Use;
            bool isMounting = isUsing && cat.Item == ItemKind.Vacuum;
            _prop.enabled = isRiding || isUsing || cat.Boxed;
            _guard.enabled = isRiding || cat.Boxed;
            _animator.Renderer.enabled = !cat.Boxed;
            if (!_prop.enabled) return;

            int depth = _animator.Renderer.sortingOrder - DrawOrder.Body;
            float size = 1f;
            Vector2 at = Vector2.zero;
            if (isRiding || isMounting)
            {
                // 몸은 올라가고 청소기는 바닥에 남는다
                _prop.sprite = _art.Vacuum;
                at.y = -_height;
                size = isMounting ? Mathf.Lerp(0.6f, 1f, done * 2f) : 1f;
                _prop.flipX = cat.FaceX < 0f;
            }
            else if (cat.Boxed)
            {
                _prop.sprite = cat.BoxHits > 0 ? _art.BoxDented : _art.BoxWorn;
                size = BoxSize;
                _prop.flipX = _facingLeft;
            }
            else
            {
                _prop.sprite = HeldSprite(cat.Item);
                at.y = cat.IsRunner ? _itemFx.HeldChest : Anchor().Crown.y + _itemFx.HeldLift;
                size = Mathf.Lerp(0.4f, 1f, done * 2f);
                _prop.flipX = false;
            }

            _prop.color = new Color(1f, 1f, 1f, alpha);
            _prop.sortingOrder = depth + (isRiding || isMounting ? DrawOrder.Behind : DrawOrder.Front);
            _prop.transform.localPosition = at;
            _prop.transform.localScale = Vector3.one * size;
            if (!_guard.enabled) return;
            _guardTime += deltaTime;
            _guard.transform.localPosition = new Vector3(0f, _itemFx.GuardLift - FeetDrop, 0f);
            _guard.transform.localScale = Vector3.one * _itemFx.GuardSize;
            _guard.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-cat.FaceX, cat.FaceY) * Mathf.Rad2Deg);
            float pulse = (Mathf.Sin(_guardTime * _itemFx.GuardPulseSpeed) + 1f) * 0.5f;
            _guard.color = new Color(1f, 1f, 1f, Mathf.Lerp(_itemFx.GuardMinAlpha, 1f, pulse));
        }

        private Sprite HeldSprite(ItemKind kind)
        {
            return kind == ItemKind.Spring ? _art.SpringIdle : _art.YarnBall;
        }

        private CatAnimState StateFor(CatBody cat, CatState shown)
        {
            switch (shown)
            {
                case CatState.Windup:
                case CatState.Lunge:
                    return CatAnimState.Run;
                case CatState.Recover:
                    // 헛친 뒤의 빈틈은 눈물 고인 얼굴로 보인다 (받아치기를 노릴 때다)
                    return cat.HitDone ? CatAnimState.Idle : CatAnimState.Sad;
                case CatState.Air:
                case CatState.Roll:
                    return CatAnimState.Sleep;
                case CatState.GetUp:
                    return CatAnimState.Hurt;
                case CatState.Carried:
                    return CatAnimState.Sad;
                case CatState.Fall:
                    return CatAnimState.Hurt;
                case CatState.Fly:
                    return CatAnimState.Run;
                case CatState.Ride:
                    return CatAnimState.Happy;
                case CatState.Use:
                    return CatAnimState.Idle;
                case CatState.Startle:
                case CatState.Dizzy:
                    return CatAnimState.Hurt;
                default:
                    // 서서 위쪽을 겨눠 모을 때도 등을 보인다 (뒷모습은 걷는 자세의 그림이다)
                    if (cat.State == CatState.Charge && _isUpward) return CatAnimState.Walk;
                    if (!_walking && IsGazing) return CatAnimState.Happy;
                    if (!_walking) return IsDozing ? CatAnimState.Sleep : CatAnimState.Idle;
                    return cat.Chasing || _speed > _move.RunOn ? CatAnimState.Run : CatAnimState.Walk;
            }
        }

        // 걷거나 칠 때는 그쪽을, 서서 막을 때는 깃발 고양이 쪽을 본다. 위아래로만 움직이면 보던 쪽을 지킨다.
        private void Look(World world, CatBody cat, CatState shown, float x)
        {
            if (cat.State == CatState.Lunge)
            {
                if (Mathf.Abs(cat.LungeX) > FaceDeadZone) Face(cat.LungeX < 0f);
                return;
            }

            // 모으는 동안에는 겨눈 쪽을 보고, 친 뒤에는 친 쪽을 본 채로 남는다
            if (cat.State == CatState.Recover) return;
            if (shown == CatState.Charge || shown == CatState.Windup)
            {
                if (Mathf.Abs(cat.FaceX) > FaceDeadZone) Face(cat.FaceX < 0f);
                return;
            }

            if (_walking || _isRunner)
            {
                if (_walking && Mathf.Abs(cat.FaceX) > FaceDeadZone) Face(cat.FaceX < 0f);
                return;
            }

            float toRunner = world.Runner.X - x;
            if (Mathf.Abs(toRunner) > WatchDeadZone) Face(toRunner < 0f);
        }

        private void Face(bool left)
        {
            if (_facingLeft == left) return;
            _facingLeft = left;
            _turnLeft = _move.TurnSeconds.At(_heaviness);
            _animator.SetFacingLeft(left);
        }

        private void Spin(bool tumbling, float vx, float speed, float deltaTime)
        {
            if (!tumbling)
            {
                _spin = 0f;
                return;
            }

            if (_last == CatState.Roll && speed < _move.SettleSpeed)
            {
                _spin = Mathf.MoveTowardsAngle(_spin, 0f, _move.SettleDegreesPerSecond * deltaTime);
                return;
            }

            _spin += speed * _move.SpinDegreesPerUnit.At(_heaviness) * deltaTime * (vx >= 0f ? -1f : 1f);
        }

        // offset 은 그림만 움직인다: 그림자와 고리는 시뮬레이션의 자리에 남는다
        private void PlaceBody(float x, float y, Vector2 offset, Vector2 scale, float lean, bool tumbling, float alpha)
        {
            transform.localPosition = new Vector3(x, y, 0f);
            SpriteRenderer body = _animator.Renderer;
            _pose = _motion.Get(_animator.State).Pose;
            PoseAnchor anchor = Anchor();
            float mirror = body.flipX ? -1f : 1f;
            float feet = -FeetDrop + _height + offset.y;

            if (tumbling)
            {
                // 보이는 몸의 가운데를 축으로 돈다. 축은 충돌 원의 바로 위다.
                _lean.localPosition = new Vector3(offset.x, feet + anchor.Center.y, 0f);
                _lean.localRotation = Quaternion.Euler(0f, 0f, _spin);
                _animator.transform.localPosition = new Vector3(-anchor.Center.x * mirror, -anchor.Center.y, 0f);
            }
            else
            {
                _lean.localPosition = new Vector3(offset.x, feet, 0f);
                _lean.localRotation = Quaternion.Euler(0f, 0f, lean);
                _animator.transform.localPosition = Vector3.zero;
            }

            _lean.localScale = new Vector3(scale.x, scale.y, 1f);
            body.color = new Color(1f, 1f, 1f, alpha);
            _shadow.color = Color.white;
            _ring.color = Color.white;

            float grounded = Mathf.Max(MinShadow, 1f - _move.ShadowShrink * Mathf.Max(0f, _height + offset.y));
            _shadow.transform.localScale = new Vector3(grounded * scale.x, grounded * scale.x, 1f);

            int depth = DrawOrder.Depth(y - FeetDrop);
            _aura.sortingOrder = depth + DrawOrder.Behind;
            body.sortingOrder = depth + DrawOrder.Body;
            _flag.sortingOrder = depth + DrawOrder.Top;
        }

        // 모으는 힘이 차오르면 작은 별이 몸을 돌며 커진다. 뒤로 돌 때는 몸에 가린다.
        private void ShowChargeStars(float charge, float middle)
        {
            bool isShown = charge > 0f;
            int depth = _animator.Renderer.sortingOrder;
            for (int i = 0; i < ChargeStars; i++)
            {
                SpriteRenderer star = _chargeStars[i];
                star.enabled = isShown;
                if (!isShown) continue;
                float angle = (_time * _move.ChargeOrbitTurnsPerSecond * (1f + charge) + (float)i / ChargeStars) * FullTurn;
                star.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * _move.ChargeOrbit, middle + Mathf.Sin(angle) * _move.ChargeOrbit * ChargeStarFlat, 0f);
                star.transform.localScale = Vector3.one * (ChargeStarSize * charge * (_wasReady ? 1.5f : 1f));
                star.sortingOrder = Mathf.Sin(angle) > 0f ? depth - DrawOrder.Body : depth + DrawOrder.Body;
            }
        }

        private float MiddleY()
        {
            return -FeetDrop + Anchor().Center.y;
        }

        private void RenderAura(bool active, float screenDelta)
        {
            _auraPop = Mathf.Max(0f, _auraPop - screenDelta / AuraPopSeconds);
            _aura.enabled = active;
            if (!active) return;
            PoseAnchor anchor = Anchor();
            _aura.transform.localPosition = new Vector3(0f, -FeetDrop + _height + anchor.Center.y, 0f);
            _aura.transform.localScale = Vector3.one * (1f + AuraPulse * Mathf.Sin(_time * AuraPulseSpeed) + AuraPopScale * _auraPop);
        }

        private void RenderBadges(float x, int grit, float vx, float vy, bool tumbling, float deltaTime, float screenDelta)
        {
            Vector2 crown = Crown(tumbling);

            // 깃발의 천과 근성 칸은 뒤쪽으로, 화살은 앞쪽으로 비켜 얼굴을 가리지 않는다
            float behind = _facingLeft ? 1f : -1f;
            if (_isRunner)
            {
                RenderFlag(FlagFoot(crown), vx, vy, tumbling, deltaTime, screenDelta);
                _pipRoot.localPosition = new Vector3(PipX(x, behind, screenDelta), crown.y - PipBelowCrown, 0f);
                _pipPop = Mathf.Max(0f, _pipPop - screenDelta / PipPopSeconds);
                for (int i = 0; i < _pips.Length; i++)
                {
                    // 아래 칸부터 찬다. 막 찬 칸은 커졌다 제 크기로 돌아온다.
                    _pips[i].sprite = i < grit ? _art.GritFull : _art.GritEmpty;
                    _pips[i].transform.localPosition = new Vector3(0f, (i - (_pips.Length - 1)) * PipGap, 0f);
                    _pips[i].transform.localScale = Vector3.one * (1f + (i == grit - 1 ? PipPopScale * _pipPop : 0f));
                }
            }

            CrownY = crown.y;
            if (!_isPlayer) return;
            float aside = _isRunner ? -behind * ArrowAside : 0f;
            float bob = Mathf.Abs(Mathf.Sin(_time * ArrowBobSpeed)) * ArrowBob;
            _arrow.transform.localPosition = new Vector3(crown.x + aside, crown.y + ArrowGap + bob, 0f);
            _arrowAlpha = Mathf.MoveTowards(_arrowAlpha, _arrowCovers ? 0f : 1f, _move.FlagFadePerSecond * screenDelta);
            _arrow.color = new Color(1f, 1f, 1f, _arrowAlpha);
        }

        // 근성 칸의 x. 뒷모습은 꼬리가 걸음마다 양쪽으로 나오므로 그 밖에 세우고, 담에 막힐 때만 반대쪽으로 간다 (등을 보이는 동안 볼 쪽이 바뀌어도 오가지 않는다).
        private float PipX(float x, float behind, float deltaTime)
        {
            if (!_showsBack)
            {
                // 옆모습은 꼬리가 뒤로 길게 나온다. 그 밖에 서되, 서 있는 그림과 오갈 때 칸이 튀지 않게 미끄러져 간다.
                _pipSide = behind;
                bool isSide = _action == CatActionPose.RunSideA || _action == CatActionPose.RunSideB || _action == CatActionPose.ShoveSide;
                float reach = isSide ? Mathf.Max(PipAside, _look.SideReach + PipBesideTail) : PipAside;
                _pipReach = Mathf.Lerp(_pipReach, reach, Smooth(_move.RunBackCrownFollow, deltaTime));
                return Mathf.Clamp(x + behind * _pipReach, -PipLimitX, PipLimitX) - x;
            }

            float aside = _look.RunBackReach + PipBesideTail;
            if (_pipSide == 0f) _pipSide = behind;
            if (Mathf.Abs(x + _pipSide * aside) > PipLimitX) _pipSide = x > 0f ? -1f : 1f;
            return _pipSide * aside;
        }

        // 깃대의 밑은 정수리에 붙어 있고, 튐은 조금 늦게, 기울기는 지나쳤다가 돌아오며 따라온다
        private void RenderFlag(Vector2 foot, float vx, float vy, bool tumbling, float deltaTime, float screenDelta)
        {
            _flagTime += deltaTime;
            float seconds = _walking || tumbling ? FlagFrameSeconds : FlagIdleFrameSeconds;
            _flag.sprite = _art.GetFlag((int)(_flagTime / seconds) % _art.FlagCount);
            _flag.flipX = !_facingLeft;

            float moved = Mathf.Abs(vy) > Mathf.Abs(vx) ? vy * (_facingLeft ? -1f : 1f) * 0.5f : vx;
            float tilt = Mathf.Clamp(moved * _move.FlagTiltPerSpeed, -_move.FlagTiltMax, _move.FlagTiltMax);
            _flagTilt.Step(tilt, _move.FlagSpring, _move.FlagDamping, NoLimit, deltaTime);

            _flagLag += (_flagFootY - foot.y) * (deltaTime > 0f ? 1f : 0f);
            _flagFootY = foot.y;
            _flagLag = Mathf.Clamp(_flagLag * (1f - Smooth(_move.FlagFollow, deltaTime)), -_move.FlagLagMax, _move.FlagLagMax);
            _flag.transform.localPosition = new Vector3(foot.x, foot.y + _flagLag, 0f);
            _flag.transform.localRotation = Quaternion.Euler(0f, 0f, _flagTilt.Value);

            _flagAlpha = Mathf.MoveTowards(_flagAlpha, _flagCovers ? _move.FlagCoverAlpha : 1f, _move.FlagFadePerSecond * screenDelta);
            _flag.color = new Color(1f, 1f, 1f, _flagAlpha);
        }

        // 지금 자세의 정수리 (이 오브젝트 기준). 걷기의 튐과 기울기까지 따라가고, 구를 때는 돌지 않고 몸 위에 선다.
        private Vector2 Crown(bool tumbling)
        {
            PoseAnchor anchor = Anchor();
            if (tumbling) return new Vector2(0f, -FeetDrop + _height + anchor.Crown.y);
            if (!_animator.IsShowingRunBack)
            {
                // 뒷모습으로 바뀌면 여기서부터 부드럽게 옮겨 간다
                _runBackCrownX = anchor.Crown.x * (_animator.Renderer.flipX ? -1f : 1f);
            }

            return OnBody(_runBackCrownX, anchor.Crown.y);
        }

        // 깃대의 밑 (이 오브젝트 기준)
        private Vector2 FlagFoot(Vector2 crown)
        {
            // 몸싸움 자세와 뒷모습은 귀 사이의 정수리를 안다 (꼬리와 주먹이 머리보다 높아 그림의 맨 위에서 잴 수 없다)
            if (_animator.IsShowingAction) return OnBody(_runBackCrownX, _look.Actions.GetCrown(_action).y - RunBackFlagSink);
            if (!_animator.IsShowingRunBack) return new Vector2(crown.x, crown.y - FlagSink);
            return OnBody(_runBackCrownX, _look.RunBack.GetCrown(RunBackStep()).y - RunBackFlagSink);
        }

        // 그림 속의 점이 지금 보이는 곳 (이 오브젝트 기준)
        private Vector2 OnBody(float x, float y)
        {
            return transform.InverseTransformPoint(_animator.Renderer.transform.TransformPoint(new Vector3(x, y, 0f)));
        }

        private CatRunBackStep RunBackStep()
        {
            return _phase < 0.5f ? CatRunBackStep.Left : CatRunBackStep.Right;
        }

        // 지금 그림의 자리
        private PoseAnchor Anchor()
        {
            if (_animator.IsShowingAction) return _look.GetActionAnchor(_animator.ActionPose);
            return _animator.IsShowingRunBack ? _look.GetRunBackAnchor(RunBackStep()) : _look.GetAnchor(_pose);
        }
    }
}
