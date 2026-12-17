using UnityEngine;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 경기의 카메라 (허브 §6.4, §7.3): 골목 폭이 늘 다 보이게 잡고, 주인 고양이를 따라가며, 맞을 때 누적식으로 흔들린다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MatchCamera : MonoBehaviour
    {
        private const float Depth = -10f;
        private const float HalfOf = 0.5f;
        private const float NoiseRowOffset = 0f;
        private const float NoiseRowAngle = 7.3f;
        private const float NoiseRowSide = 3.1f;

        // 미는 흔들림이 되돌아오는 빠르기 (초당). 히트스톱이 풀리면 거의 돌아와 있다.
        private const float PushReturn = 14f;

        // 훑기의 처음 얼마 동안은 결승선에 머문다
        private const float SweepHold = 0.2f;

        private Camera _camera;
        private FeelSettingsAsset _feel;
        private float _courseLength;
        private float _centerX;
        private float _centerY;
        private float _velocity;
        private float _velocityX;
        private float _zoom = 1f;
        private float _wide = 1f;
        private float _trauma;
        private float _noiseTime;
        private Vector2 _push;
        private bool _isLookingAhead;
        private float _aheadY;
        private float _aheadBlend;

        /// <summary>흔들림 줄이기 (기기 설정): 자리의 흔들림을 줄이고 회전을 없앤다.</summary>
        public bool IsShakeReduced { get; set; }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        /// <summary>코스와 느낌 수치를 받는다. 경기를 차릴 때 한 번 부른다.</summary>
        public void Init(FeelSettingsAsset feel, float courseLength)
        {
            _feel = feel;
            _courseLength = courseLength;
            _trauma = 0f;
            _velocity = 0f;
            _zoom = 1f;
            _wide = 1f;
            _isLookingAhead = false;
            _aheadBlend = 0f;
        }

        /// <summary>
        /// 달리는 턴의 준비 동안 길목으로 물러서는 상대 (rivalY 는 더 먼 쪽) 가 위쪽 점수판 밑으로 보이게 물러서서 올려다본다. 보이는 곳만 바뀐다.
        /// 끄면 그 뒤의 Follow 가 서서히 제 크기와 제자리로 돌려놓는다 (달리기가 시작될 때 화면이 튀지 않는다). 흔들림을 줄이면 하지 않는다.
        /// </summary>
        public void LookAhead(bool isOn, float rivalY)
        {
            isOn &= !IsShakeReduced;
            _isLookingAhead = isOn;
            if (!isOn) return;
            _aheadY = rivalY + _feel.CameraPrepRivalHead;
            _aheadBlend = 1f;
        }

        /// <summary>그만큼 다가간다 (1 이면 제 크기, 작을수록 가까이). 서서히 옮겨 가고, 흔들림을 줄이면 다가가지 않는다.</summary>
        public void Approach(float zoom, float deltaTime)
        {
            float target = IsShakeReduced ? 1f : zoom;
            _zoom = Mathf.Lerp(target, _zoom, Mathf.Exp(-_feel.ZoomRate * deltaTime));
        }

        /// <summary>다시 보기: 그 자리를 가까이 비춘다. isCut 이면 바로 옮기고 아니면 따라간다. 코스의 옆은 넘기지 않는다.</summary>
        public void Frame(Vector2 point, bool isCut, float deltaTime)
        {
            _zoom = _feel.ReplayZoom;
            _wide = 1f;
            _aheadBlend = 0f;
            _trauma = 0f;
            _push = Vector2.zero;
            float spare = (FullHeight() - ViewHeight()) * _camera.aspect * HalfOf;
            float x = Mathf.Clamp(point.x, -spare, spare);
            float y = Mathf.Min(point.y, _courseLength + _feel.CameraEndMargin - ViewHeight() * HalfOf);
            if (isCut)
            {
                _velocity = 0f;
                _velocityX = 0f;
                _centerX = x;
                _centerY = y;
            }
            else
            {
                _centerX = Mathf.SmoothDamp(_centerX, x, ref _velocityX, _feel.CameraDamping, Mathf.Infinity, deltaTime);
                _centerY = Mathf.SmoothDamp(_centerY, y, ref _velocity, _feel.CameraDamping, Mathf.Infinity, deltaTime);
            }

            Apply(deltaTime);
        }

        /// <summary>흔들림을 더한다 (누적식, 1 이 최대).</summary>
        public void AddShake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>그쪽으로 툭 밀었다가 돌아온다 (u).</summary>
        public void Push(Vector2 offset)
        {
            _push += offset;
        }

        /// <summary>결승선에서 출발선으로 훑는다. k 는 0..1 이고, 1 이면 Snap 의 자리다.</summary>
        public void Sweep(float k, float ownerY, float otherY, bool ownerRuns)
        {
            Widen(ownerY, ownerRuns);
            float finish = _courseLength + _feel.CameraEndMargin - ViewHeight() * HalfOf;
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SweepHold, 1f, k));
            _centerY = Mathf.Lerp(finish, Target(ownerY, otherY, ownerRuns), eased);
            _velocity = 0f;
            Apply(0f);
        }

        /// <summary>바로 그 자리로 옮긴다 (턴의 시작).</summary>
        public void Snap(float ownerY, float otherY, bool ownerRuns)
        {
            _zoom = 1f;
            _centerX = 0f;
            Widen(ownerY, ownerRuns);
            _centerY = Target(ownerY, otherY, ownerRuns);
            _velocity = 0f;
            _trauma = 0f;
            _push = Vector2.zero;
            Apply(0f);
        }

        /// <summary>한 프레임. owner 는 내 고양이, other 는 막는 턴의 깃발 고양이다.</summary>
        public void Follow(float ownerY, float otherY, bool ownerRuns, float deltaTime)
        {
            if (!_isLookingAhead) _aheadBlend = Mathf.MoveTowards(_aheadBlend, 0f, deltaTime / _feel.CameraPrepReturnSeconds);
            Widen(ownerY, ownerRuns);
            float target = Target(ownerY, otherY, ownerRuns);
            _centerY = Mathf.SmoothDamp(_centerY, target, ref _velocity, _feel.CameraDamping, _feel.CameraMaxSpeed, deltaTime);
            Apply(deltaTime);
        }

        /// <summary>판의 그 점이 화면의 어디인가 (왼쪽 아래가 0, 오른쪽 위가 1). 흔들림은 빼고 본다: 화면의 표시가 함께 떨지 않게.</summary>
        public Vector2 ToView(Vector2 point)
        {
            float height = ViewHeight();
            return new Vector2((point.x - _centerX) / (height * _camera.aspect) + HalfOf, (point.y - _centerY) / height + HalfOf);
        }

        /// <summary>승패가 갈린 고양이에게 간다. 막던 내가 코스 저 아래에 있어도 카드가 뜨기 전에 닿게 빠르기를 막지 않는다.</summary>
        public void FollowDecided(float runnerY, float deltaTime)
        {
            Widen(runnerY, true);
            _centerY = Mathf.SmoothDamp(_centerY, Target(runnerY, runnerY, true), ref _velocity, _feel.CameraDamping, Mathf.Infinity, deltaTime);
            Apply(deltaTime);
        }

        private float Target(float ownerY, float otherY, bool ownerRuns)
        {
            float half = ViewHeight() * HalfOf;
            float center;
            if (ownerRuns)
            {
                // 달리는 턴: 고양이를 화면 아래쪽에 두어 앞이 더 보이게 한다
                center = ownerY + (HalfOf - _feel.CameraOwnerHeight) * half * 2f;
                if (_aheadBlend > 0f)
                {
                    // 준비: 상대의 머리 끝을 정한 높이까지 끌어내린다. 이미 그보다 낮으면 그대로 두고, 내 고양이가 너무 내려가면 거기서 멈춘다 (그만큼은 Widen 이 물러서서 번다).
                    float ahead = _aheadY + (HalfOf - _feel.CameraPrepRivalHeight) * half * 2f;
                    float lowest = ownerY + (HalfOf - _feel.CameraPrepOwnerMin) * half * 2f;
                    center = Mathf.Lerp(center, Mathf.Clamp(ahead, center, lowest), Mathf.SmoothStep(0f, 1f, _aheadBlend));
                }
            }
            else
            {
                // 막는 턴: 깃발 고양이 쪽으로 치우치되 내 고양이는 화면 안쪽에 남긴다. 아래쪽 여백은 두 엄지가 덮는 띠보다 높아야 한다 (허브 §6.1)
                float lean = Mathf.Clamp((otherY - ownerY) * HalfOf, -_feel.CameraBlockLeadMax, _feel.CameraBlockLeadMax);
                center = ownerY + lean;
                float reach = half * (1f - 2f * _feel.CameraOwnerMargin);
                center = Mathf.Clamp(center, ownerY - reach, ownerY + reach);
            }

            // 결승선 너머는 조금만 보인다. 출발선 아래는 막지 않는다 (고양이의 높이를 지킨다).
            float high = _courseLength + _feel.CameraEndMargin - half;
            return center > high ? high : center;
        }

        // 준비의 넓은 화면: 내 고양이(아래)와 물러선 상대(위)가 정한 두 높이 사이에 함께 들어오게 물러선다. 그려 둔 옆 풍경의 폭은 넘지 않는다.
        private void Widen(float ownerY, bool ownerRuns)
        {
            float wide = 1f;
            if (ownerRuns && _aheadBlend > 0f)
            {
                float full = FullHeight();
                float needed = (_aheadY - ownerY) / (_feel.CameraPrepRivalHeight - _feel.CameraPrepOwnerMin) / full;
                float painted = _feel.CameraPrepMaxWidth / (full * _camera.aspect);
                wide = Mathf.Clamp(needed, 1f, Mathf.Max(1f, Mathf.Min(painted, _feel.CameraPrepZoomMax)));
            }

            _wide = Mathf.Lerp(1f, wide, Mathf.SmoothStep(0f, 1f, _aheadBlend));
        }

        private float ViewHeight()
        {
            return FullHeight() * _zoom * _wide;
        }

        private float FullHeight()
        {
            return Mathf.Max(_feel.CameraWidthUnits / _camera.aspect, _feel.CameraMinHeight);
        }

        private void Apply(float deltaTime)
        {
            _camera.orthographicSize = ViewHeight() * HalfOf;
            _trauma = Mathf.Max(0f, _trauma - _feel.ShakeDecayPerSecond * deltaTime);
            _noiseTime += deltaTime * _feel.ShakeFrequency;
            _push *= Mathf.Exp(-PushReturn * deltaTime);
            float scale = IsShakeReduced ? _feel.ShakeReducedScale : 1f;
            float power = _trauma * scale;
            float dx = (Mathf.PerlinNoise(_noiseTime, NoiseRowOffset) - HalfOf) * 2f * power * _feel.ShakeMaxOffset;
            float dy = (Mathf.PerlinNoise(_noiseTime, NoiseRowSide) - HalfOf) * 2f * power * _feel.ShakeMaxOffset;
            float angle = (Mathf.PerlinNoise(_noiseTime, NoiseRowAngle) - HalfOf) * 2f * _trauma * (IsShakeReduced ? 0f : _feel.ShakeMaxDegrees);
            transform.SetPositionAndRotation(new Vector3(_centerX + dx + _push.x * scale, _centerY + dy + _push.y * scale, Depth), Quaternion.Euler(0f, 0f, angle));
        }
    }
}
