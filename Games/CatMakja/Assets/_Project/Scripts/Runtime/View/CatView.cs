using UnityEngine;
using CatGames.Cats;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 고양이 하나를 그린다: 시뮬레이션의 몸 상태를 CatAnimator 의 표준 상태로 옮기고, 그 위에 기울기·늘임·구르기를 더한다.
    /// 편(이어진 고리, 끊긴 고리), 깃발, 근성 칸, 내 고양이의 화살을 자세마다의 머리 높이에 맞춰 붙인다.
    /// 프리팹 `P_MatchCat`. 시간은 PaintedMatchView 가 넘긴다 (히트스톱 동안 몸은 0 초가 흐른다).
    /// </summary>
    public sealed class CatView : MonoBehaviour
    {
        // 발은 충돌 원의 가운데보다 아래다: 위에서 비스듬히 본 판이라 몸이 원의 자리를 덮는다
        private const float FeetDrop = 0.36f;

        // 걷기의 켜짐과 꺼짐 (u/s). 사이를 벌려 AI 의 잔걸음에 자세가 깜빡이지 않게 한다.
        private const float WalkOn = 1.2f;
        private const float WalkOff = 0.5f;
        private const float RunOn = 3.4f;
        private const float SpeedSmoothing = 18f;

        // 옆모습 그림이 위아래로 달릴 때 코끝을 그쪽으로 든다 (도)
        private const float WalkPitch = 13f;
        private const float LungePitch = 26f;
        private const float WindupPitch = -12f;
        private const float PitchSmoothing = 20f;
        private const float FaceDeadZone = 0.3f;
        private const float WatchDeadZone = 0.5f;

        private const float LungeStretch = 0.16f;
        private const float WindupSquash = 0.16f;
        private const float StretchToWidth = 0.6f;
        private const float ChargeSwell = 0.3f;
        private const float ChargeShake = 0.05f;
        private const float ChargeShakeSpeed = 45f;
        private const float ChargeShakeRatio = 1.3f;

        // 날아감: 낮은 포물선을 그리며 돌고, 느려지면 바로 누워 멈춘다
        private const float ArcHeight = 0.75f;
        private const float ArcFullSeconds = 0.4f;
        private const float SpinDegreesPerUnit = 95f;
        private const float SettleSpeed = 3.2f;
        private const float SettleDegreesPerSecond = 1080f;
        private const float ShadowShrink = 0.35f;

        // 집사의 손이 들어 옮기는 동안
        private const float CarryHeight = 1.1f;
        private const float CarryAlpha = 0.7f;

        // 일어난 직후의 무적
        private const float BlinkSpeed = 18f;
        private const float BlinkAlpha = 0.55f;

        private const float FlagSink = 0.3f;
        private const float FlagFrameSeconds = 0.14f;
        private const float FlagIdleFrameSeconds = 0.4f;
        private const float FlagTiltPerSpeed = 1.6f;
        private const float FlagTiltMax = 14f;
        private const float FlagTiltSmoothing = 10f;

        private const float ArrowGap = 0.3f;
        private const float ArrowAside = 0.45f;
        private const float ArrowScale = 1.3f;
        private const float ArrowBob = 0.08f;
        private const float ArrowBobSpeed = 6f;

        private const float PipAside = 0.95f;
        private const float PipGap = 0.38f;
        private const float PipBelowCrown = 0.12f;
        private const float PipLimitX = 3.65f;

        private const float AuraPulse = 0.06f;
        private const float AuraPulseSpeed = 14f;

        [SerializeField] private CatAnimator _animator;

        // CatAnimator 가 쓰는 것과 같은 표. 지금 상태가 어느 자세 그림인지 알아 머리의 자리를 고른다.
        [SerializeField] private CatMotion _motion;
        [SerializeField] private Transform _lean;
        [SerializeField] private SpriteRenderer _shadow;
        [SerializeField] private SpriteRenderer _ring;
        [SerializeField] private SpriteRenderer _aura;
        [SerializeField] private SpriteRenderer _flag;
        [SerializeField] private SpriteRenderer _arrow;
        [SerializeField] private Transform _pipRoot;
        [SerializeField] private SpriteRenderer[] _pips;

        private MatchArtAsset _art;
        private CatLookAsset _look;
        private bool _isRunner;
        private bool _isPlayer;
        private bool _facingLeft;
        private bool _walking;
        private float _speed;
        private float _pitch;
        private float _spin;
        private float _airLength;
        private float _height;
        private float _flagTilt;
        private float _flagTime;
        private float _time;
        private CatPose _pose;
        private CatState _last;

        /// <summary>몸을 그리는 것 (테스트가 자세와 보는 쪽을 본다).</summary>
        public CatAnimator Animator => _animator;

        /// <summary>깃발 (깃발 고양이일 때만 켜져 있다).</summary>
        public SpriteRenderer Flag => _flag;

        /// <summary>편 고리.</summary>
        public SpriteRenderer Ring => _ring;

        /// <summary>지금 보이는 몸의 맨 위 (이 오브젝트의 y 기준, u).</summary>
        public float CrownY { get; private set; }

        /// <summary>씬에 한 번만 부른다.</summary>
        public void Build(MatchArtAsset art)
        {
            _art = art;
            _arrow.sprite = art.PlayerArrow;
            _arrow.transform.localScale = Vector3.one * ArrowScale;
            _shadow.sprite = art.Shadow;
            _aura.sprite = art.GritAura;

            // 시간은 우리가 넘긴다: 히트스톱에 몸도 멈추고, 깃발이 같은 프레임의 머리를 따라간다
            _animator.enabled = false;
        }

        /// <summary>이 턴에 맡은 고양이와 역할로 바꾸고 움직임을 처음으로 돌린다.</summary>
        public void Show(CatLookAsset look, bool isAlly, bool isPlayer, bool isRunner)
        {
            _look = look;
            _isRunner = isRunner;
            _isPlayer = isPlayer;
            _animator.SetPoses(look.Poses);
            _ring.sprite = isAlly ? _art.AllyRing : _art.EnemyRing;
            _flag.enabled = isRunner;
            _pipRoot.gameObject.SetActive(isRunner);
            _arrow.enabled = isPlayer;
            _aura.enabled = false;
            _walking = false;
            _speed = 0f;
            _pitch = 0f;
            _spin = 0f;
            _height = 0f;
            _flagTilt = 0f;
            _airLength = 0f;
            _last = CatState.Free;
            Face(false);
        }

        /// <summary>한 프레임: 시뮬레이션의 고양이를 그린다. lag 는 그리는 자리가 마지막 틱보다 뒤인 시간이다.</summary>
        public void Render(World world, int index, float x, float y, float lag, float deltaTime)
        {
            CatBody cat = world.GetCat(index);
            CatSnapshot now = world.Observe(index, 0);
            _time += deltaTime;

            bool tumbling = cat.State == CatState.Air || cat.State == CatState.Roll;
            float vx = tumbling ? cat.Vx : now.Vx;
            float vy = tumbling ? cat.Vy : now.Vy;
            float speed = Mathf.Sqrt(vx * vx + vy * vy);
            _speed = Mathf.Lerp(_speed, speed, Smooth(SpeedSmoothing, deltaTime));
            _walking = _walking ? _speed > WalkOff : _speed > WalkOn;

            if (!tumbling) Look(world, cat, x);
            CatAnimState state = StateFor(cat);
            float squash = 0f;
            float pitch = 0f;
            float swell = 1f;
            float alpha = cat.Immune > 0f && cat.State == CatState.Free && Mathf.Sin(_time * BlinkSpeed) < 0f ? BlinkAlpha : 1f;
            Vector2 shake = Vector2.zero;
            _height = 0f;

            switch (cat.State)
            {
                case CatState.Free:
                    pitch = _walking ? cat.FaceY * WalkPitch : 0f;
                    break;
                case CatState.Windup:
                    squash = -WindupSquash;
                    pitch = cat.FaceY * WindupPitch;
                    break;
                case CatState.Charge:
                    float k = Mathf.Clamp01(cat.HoldTime / world.Tuning.ChargeMaxHold);
                    swell = 1f + ChargeSwell * k;
                    shake.x = Mathf.Sin(_time * ChargeShakeSpeed) * ChargeShake * k;
                    shake.y = Mathf.Cos(_time * ChargeShakeSpeed * ChargeShakeRatio) * ChargeShake * k;
                    break;
                case CatState.Lunge:
                    // 옆으로 돌진하면 길게, 위아래로 돌진하면 높게 늘어난다
                    squash = LungeStretch * (Mathf.Abs(cat.LungeY) * 2f - 1f);
                    pitch = cat.LungeY * LungePitch;
                    break;
                case CatState.Air:
                    float left = cat.StateTime + lag;
                    if (_last != CatState.Air || left > _airLength) _airLength = Mathf.Max(left, SimTuning.Dt);
                    float air = 1f - Mathf.Clamp01(left / _airLength);
                    _height = ArcHeight * Mathf.Clamp01(_airLength / ArcFullSeconds) * 4f * air * (1f - air);
                    break;
                case CatState.Carried:
                    _height = CarryHeight;
                    alpha = CarryAlpha;
                    break;
            }

            _last = cat.State;
            Spin(tumbling, vx, speed, deltaTime);
            _pitch = tumbling ? 0f : Mathf.Lerp(_pitch, pitch, Smooth(PitchSmoothing, deltaTime));

            _animator.SetState(state);
            _animator.Tick(deltaTime);
            var scale = new Vector2(swell * (1f - squash * StretchToWidth), swell * (1f + squash));
            PlaceBody(x + shake.x, y + shake.y, scale, tumbling, alpha);
            RenderAura(world.ArmorActive && _isRunner);
            RenderBadges(x, world.Grit, vx, tumbling, deltaTime);
        }

        /// <summary>시뮬레이션 밖의 모습으로 한 자리에 선다 (턴이 끝난 뒤의 기쁨과 시무룩, 결승선의 응원).</summary>
        public void RenderPosed(CatAnimState state, float x, float y, float deltaTime)
        {
            _time += deltaTime;
            _speed = 0f;
            _height = 0f;
            _spin = 0f;
            _pitch = 0f;
            _animator.SetState(state);
            _animator.Tick(deltaTime);
            PlaceBody(x, y, Vector2.one, false, 1f);
            RenderAura(false);
            RenderBadges(x, 0, 0f, false, deltaTime);
        }

        private static float Smooth(float rate, float deltaTime)
        {
            return 1f - Mathf.Exp(-rate * deltaTime);
        }

        private CatAnimState StateFor(CatBody cat)
        {
            switch (cat.State)
            {
                case CatState.Windup:
                case CatState.Lunge:
                    return CatAnimState.Run;
                case CatState.Recover:
                    // 헛친 뒤의 빈틈은 시무룩한 얼굴로 보인다 (받아치기를 노릴 때다)
                    return cat.HitDone ? CatAnimState.Idle : CatAnimState.Sad;
                case CatState.Air:
                case CatState.Roll:
                    return CatAnimState.Sleep;
                case CatState.GetUp:
                    return CatAnimState.Hurt;
                case CatState.Carried:
                    return CatAnimState.Sad;
                default:
                    if (!_walking) return CatAnimState.Idle;
                    return cat.Chasing || _speed > RunOn ? CatAnimState.Run : CatAnimState.Walk;
            }
        }

        // 걷거나 칠 때는 그쪽을, 서서 막을 때는 깃발 고양이 쪽을 본다. 위아래로만 움직이면 보던 쪽을 지킨다.
        private void Look(World world, CatBody cat, float x)
        {
            if (cat.State == CatState.Lunge)
            {
                if (Mathf.Abs(cat.LungeX) > FaceDeadZone) Face(cat.LungeX < 0f);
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
            _facingLeft = left;
            _animator.SetFacingLeft(left);
        }

        private void Spin(bool tumbling, float vx, float speed, float deltaTime)
        {
            if (!tumbling)
            {
                _spin = 0f;
                return;
            }

            if (_last == CatState.Roll && speed < SettleSpeed)
            {
                _spin = Mathf.MoveTowardsAngle(_spin, 0f, SettleDegreesPerSecond * deltaTime);
                return;
            }

            _spin += speed * SpinDegreesPerUnit * deltaTime * (vx >= 0f ? -1f : 1f);
        }

        private void PlaceBody(float x, float y, Vector2 scale, bool tumbling, float alpha)
        {
            transform.localPosition = new Vector3(x, y, 0f);
            SpriteRenderer body = _animator.Renderer;
            _pose = _motion.Get(_animator.State).Pose;
            PoseAnchor anchor = _look.GetAnchor(_pose);
            float mirror = body.flipX ? -1f : 1f;
            float feet = -FeetDrop + _height;

            if (tumbling)
            {
                // 보이는 몸의 가운데를 축으로 돈다. 축은 충돌 원의 바로 위다.
                _lean.localPosition = new Vector3(0f, feet + anchor.Center.y, 0f);
                _lean.localRotation = Quaternion.Euler(0f, 0f, _spin);
                _animator.transform.localPosition = new Vector3(-anchor.Center.x * mirror, -anchor.Center.y, 0f);
            }
            else
            {
                _lean.localPosition = new Vector3(0f, feet, 0f);
                _lean.localRotation = Quaternion.Euler(0f, 0f, _facingLeft ? -_pitch : _pitch);
                _animator.transform.localPosition = Vector3.zero;
            }

            _lean.localScale = new Vector3(scale.x, scale.y, 1f);
            body.color = new Color(1f, 1f, 1f, alpha);

            float grounded = 1f - ShadowShrink * _height;
            _shadow.transform.localScale = new Vector3(grounded * scale.x, grounded * scale.x, 1f);

            int depth = DrawOrder.Depth(y - FeetDrop);
            _aura.sortingOrder = depth + DrawOrder.Behind;
            body.sortingOrder = depth + DrawOrder.Body;
            _flag.sortingOrder = depth + DrawOrder.Front;
        }

        private void RenderAura(bool active)
        {
            _aura.enabled = active;
            if (!active) return;
            PoseAnchor anchor = _look.GetAnchor(_pose);
            _aura.transform.localPosition = new Vector3(0f, -FeetDrop + _height + anchor.Center.y, 0f);
            _aura.transform.localScale = Vector3.one * (1f + AuraPulse * Mathf.Sin(_time * AuraPulseSpeed));
        }

        private void RenderBadges(float x, int grit, float vx, bool tumbling, float deltaTime)
        {
            Vector2 crown = Crown(tumbling);
            CrownY = crown.y;

            // 깃발의 천과 근성 칸은 뒤쪽으로, 화살은 앞쪽으로 비켜 얼굴을 가리지 않는다
            float behind = _facingLeft ? 1f : -1f;
            if (_isRunner)
            {
                _flagTime += deltaTime;
                float seconds = _walking || tumbling ? FlagFrameSeconds : FlagIdleFrameSeconds;
                _flag.sprite = _art.GetFlag((int)(_flagTime / seconds) % _art.FlagCount);
                _flag.flipX = !_facingLeft;
                float tilt = Mathf.Clamp(vx * FlagTiltPerSpeed, -FlagTiltMax, FlagTiltMax);
                _flagTilt = Mathf.Lerp(_flagTilt, tilt, Smooth(FlagTiltSmoothing, deltaTime));
                _flag.transform.localPosition = new Vector3(crown.x, crown.y - FlagSink, 0f);
                _flag.transform.localRotation = Quaternion.Euler(0f, 0f, _flagTilt);

                float pipX = Mathf.Clamp(x + behind * PipAside, -PipLimitX, PipLimitX) - x;
                _pipRoot.localPosition = new Vector3(pipX, crown.y - PipBelowCrown, 0f);
                for (int i = 0; i < _pips.Length; i++)
                {
                    // 아래 칸부터 찬다
                    _pips[i].sprite = i < grit ? _art.GritFull : _art.GritEmpty;
                    _pips[i].transform.localPosition = new Vector3(0f, (i - (_pips.Length - 1)) * PipGap, 0f);
                }
            }

            if (!_isPlayer) return;
            float aside = _isRunner ? -behind * ArrowAside : 0f;
            float bob = Mathf.Abs(Mathf.Sin(_time * ArrowBobSpeed)) * ArrowBob;
            _arrow.transform.localPosition = new Vector3(crown.x + aside, crown.y + ArrowGap + bob, 0f);
        }

        // 지금 자세의 정수리 (이 오브젝트 기준). 걷기의 튐과 기울기까지 따라가고, 구를 때는 돌지 않고 몸 위에 선다.
        private Vector2 Crown(bool tumbling)
        {
            PoseAnchor anchor = _look.GetAnchor(_pose);
            if (tumbling) return new Vector2(0f, -FeetDrop + _height + anchor.Crown.y);
            Transform body = _animator.Renderer.transform;
            float mirror = _animator.Renderer.flipX ? -1f : 1f;
            Vector3 world = body.TransformPoint(new Vector3(anchor.Crown.x * mirror, anchor.Crown.y, 0f));
            return transform.InverseTransformPoint(world);
        }
    }
}
