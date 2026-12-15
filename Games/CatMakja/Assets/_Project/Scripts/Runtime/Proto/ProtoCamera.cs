using UnityEngine;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Proto
{
    /// <summary>
    /// 임시 판의 카메라 (허브 §6.4, §7.3): 골목 폭이 늘 다 보이게 잡고, 주인 고양이를 따라가며, 맞을 때 누적식으로 흔들린다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ProtoCamera : MonoBehaviour
    {
        private const float Depth = -10f;
        private const float HalfOf = 0.5f;
        private const float NoiseRowOffset = 0f;
        private const float NoiseRowAngle = 7.3f;
        private const float NoiseRowSide = 3.1f;

        private Camera _camera;
        private FeelSettingsAsset _feel;
        private float _courseLength;
        private float _centerY;
        private float _velocity;
        private float _trauma;
        private float _noiseTime;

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
        }

        /// <summary>흔들림을 더한다 (누적식, 1 이 최대).</summary>
        public void AddShake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>바로 그 자리로 옮긴다 (턴의 시작).</summary>
        public void Snap(float ownerY, float otherY, bool ownerRuns)
        {
            _centerY = Target(ownerY, otherY, ownerRuns);
            _velocity = 0f;
            Apply(0f);
        }

        /// <summary>한 프레임. owner 는 내 고양이, other 는 막는 턴의 깃발 고양이다.</summary>
        public void Follow(float ownerY, float otherY, bool ownerRuns, float deltaTime)
        {
            float target = Target(ownerY, otherY, ownerRuns);
            _centerY = Mathf.SmoothDamp(_centerY, target, ref _velocity, _feel.CameraDamping, _feel.CameraMaxSpeed, deltaTime);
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
            }
            else
            {
                // 막는 턴: 깃발 고양이 쪽으로 치우치되 내 고양이는 화면 안쪽에 남긴다
                float lean = Mathf.Clamp((otherY - ownerY) * HalfOf, -_feel.CameraBlockLeadMax, _feel.CameraBlockLeadMax);
                center = ownerY + lean;
                float reach = half * (1f - 2f * _feel.CameraOwnerMargin);
                center = Mathf.Clamp(center, ownerY - reach, ownerY + reach);
            }

            // 결승선 너머는 조금만 보인다. 출발선 아래는 막지 않는다 (고양이의 높이를 지킨다).
            float high = _courseLength + _feel.CameraEndMargin - half;
            return center > high ? high : center;
        }

        private float ViewHeight()
        {
            float aspect = _camera.aspect;
            return Mathf.Max(_feel.CameraWidthUnits / aspect, _feel.CameraMinHeight);
        }

        private void Apply(float deltaTime)
        {
            _camera.orthographicSize = ViewHeight() * HalfOf;
            _trauma = Mathf.Max(0f, _trauma - _feel.ShakeDecayPerSecond * deltaTime);
            _noiseTime += deltaTime * _feel.ShakeFrequency;
            float power = _trauma;
            float dx = (Mathf.PerlinNoise(_noiseTime, NoiseRowOffset) - HalfOf) * 2f * power * _feel.ShakeMaxOffset;
            float dy = (Mathf.PerlinNoise(_noiseTime, NoiseRowSide) - HalfOf) * 2f * power * _feel.ShakeMaxOffset;
            float angle = (Mathf.PerlinNoise(_noiseTime, NoiseRowAngle) - HalfOf) * 2f * power * _feel.ShakeMaxDegrees;
            transform.SetPositionAndRotation(new Vector3(dx, _centerY + dy, Depth), Quaternion.Euler(0f, 0f, angle));
        }
    }
}
