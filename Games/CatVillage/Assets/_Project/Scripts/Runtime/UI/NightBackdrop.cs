using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 정산 판의 바탕 (M10h S4): 방을 밤으로 물들이고 그 아래의 HUD 를 통째로 끈다. 침대의 고양이가 판 옆에 비친다.
    /// 밤은 덮는 막이 아니라 곱하기다 (M10h S8c, SH_NightBackdrop): 방에 푸른색 (DaySettings.NightColor) 을 곱하고,
    /// 침대 곁은 덜 어두운 달빛 (MoonColor) 으로 남겨 자는 고양이가 침대와 갈린다. 화면 전체의 그림 한 장이고 텍스처가 없다.
    /// 달빛의 자리는 침대 칸의 가운데를 카메라로 화면에 옮긴 것이다 (LightBed). 띄울 때 한 번 세고, 보는 틀 (화면 크기, 카메라) 이 바뀐 때만 다시 센다.
    /// 침대를 알려 주지 않으면 (침대가 없는 곳) 달빛 없이 고른 밤이다. 값은 실행 중에 만든 머티리얼의 복사본에 쓴다: 에셋 (MAT_NightBackdrop) 은 건드리지 않는다.
    /// 장면을 가리는 검은 막(ScreenFader)의 바로 아래에 그려진다: 검은 막이 다 가린 사이에 켜고(Show), 검은 막이 걷히면 밤이 보이고, 판이 닫히면 걷힌다(LiftAsync).
    /// 걷히는 것은 묶음(CanvasGroup)의 알파다: 셰이더가 그 알파만큼만 곱하므로 색이 튀지 않고 낮으로 돌아온다.
    /// HUD 는 요소마다의 묶음(CanvasGroup)의 알파로 끈다. HUD 의 켜짐과 상태는 건드리지 않는다. 캔버스 뿌리의 묶음 하나로는 안 된다:
    /// 뿌리의 알파가 0 이면 그 묶음을 따르지 않는 자식(ignoreParentGroups)까지 캔버스 전체가 그려지지 않는다 (실측).
    /// 켜져 있는 동안 아래의 조작을 막는다. 끄는 곳은 LiftAsync 의 끝과 Hide 이고, 흐름이 어떻게 끝나든 DayCycle 이 Hide 를 부른다.
    /// 밤의 꾸밈 (머티리얼, 달빛) 은 날 넘김과 정산의 길 위에서 준비된다. 그 준비가 던져도 그 길을 막지 않는다 (M10h S8d):
    /// 기록하고 밤 그림 없이, 또는 달빛 없이 간다. HUD 를 끄고 조작을 막는 일은 그대로 한다.
    /// 오브젝트는 쉬는 동안 꺼져 있다 (화면 전체의 투명한 그림을 그리지 않는다). 매 프레임의 갱신은 할당하지 않는다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NightBackdrop : MonoBehaviour
    {
        // SH_NightBackdrop 의 값들.
        private const string NightColorProperty = "_NightColor";
        private const string MoonColorProperty = "_MoonColor";
        private const string MoonProperty = "_Moon";
        private const string MoonRadiiProperty = "_MoonRadii";
        private const string MoonLightProperty = "_MoonLight";

        [SerializeField] private DaySettings _settings;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _tint;
        [Tooltip("The multiply material (MAT_NightBackdrop). Copied when the night first shows: the asset itself is never written to.")]
        [SerializeField] private Material _material;
        [Tooltip("The world camera. The moonlight is aimed at the bed through it.")]
        [SerializeField] private Camera _camera;
        [Tooltip("The groups of the HUD elements drawn below the night. The action button and the guide pointer are left out: they hide themselves while the controls are locked.")]
        [SerializeField] private CanvasGroup[] _hud = new CanvasGroup[0];

        private EventBus _bus;

        // 에셋의 복사본과 그 값들의 번호. 처음 덮을 때 만든다.
        private Material _night;
        private int _nightColorId;
        private int _moonColorId;
        private int _moonId;
        private int _moonRadiiId;
        private int _moonLightId;
        private RectTransform _screen;
        private Transform _cameraTransform;

        // 달빛을 둔 침대 칸의 가운데 (월드) 와, 그것을 화면에 옮길 때 본 틀.
        private bool _hasMoonlight;
        private Vector3 _bedCenter;
        private Vector3 _aimedPosition;
        private float _aimedSize;
        private float _aimedAspect;
        private Vector2 _aimedScreen;

        /// <summary>밤이 덮여 있으면 true (걷히는 중에도 true). 이 동안 HUD 는 다 보이지 않는다.</summary>
        public bool IsShown => gameObject.activeSelf;

        /// <summary>HUD 의 투명도. 평소에는 1, 밤에는 0 이다.</summary>
        public float HudAlpha { get; private set; } = 1f;

        /// <summary>침대 곁에 달빛이 있으면 true. 고른 밤이면 false 다.</summary>
        public bool HasMoonlight => _hasMoonlight;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void LateUpdate()
        {
            // 달빛의 자리는 띄울 때 센 것을 쓴다. 보는 틀이 바뀐 때만 다시 센다 (화면이 돌거나 나뉘었다, 카메라가 미끄러졌다).
            if (_hasMoonlight && HasViewChanged())
            {
                AimMoonlight();
            }
        }

        private void OnDestroy()
        {
            if (_night != null)
            {
                Destroy(_night);
            }
        }

        /// <summary>
        /// 바로 밤을 덮고 HUD 를 끈다. 검은 막이 다 가린 사이에 부른다. 이미 덮여 있으면 아무 일도 없다.
        /// 밤 그림을 준비하지 못해도 던지지 않는다: 기록하고, 방은 낮의 색인 채 HUD 만 꺼진다.
        /// </summary>
        public void Show()
        {
            if (IsShown)
            {
                return;
            }

            // 날을 넘기기 전에 불린다 (DayCycle). 여기서 던지면 날 넘김, "그동안" 의 날, 정산이 함께 막힌다.
            _hasMoonlight = false;
            bool isDressed = TryDressNight();
            if (_tint != null)
            {
                // 셰이더는 정점 알파만큼 곱한다. 그림의 색은 흰색, 알파 1 로 두어 묶음의 알파가 그대로 그 값이 되게 한다.
                // 꾸미지 못한 밤에는 투명하게 둔다: 흰 그림이 방을 덮지 않고, 아래의 누름은 그대로 막는다.
                _tint.color = isDressed ? Color.white : Color.clear;
            }

            _group.alpha = 1f;
            SetHudAlpha(0f);

            // 처음 켤 때 Awake 가 이 줄 안에서 돈다.
            gameObject.SetActive(true);
            _bus.Publish(new HudShownChanged(false));
        }

        /// <summary>
        /// 침대 칸의 가운데 (월드) 에 달빛을 둔다: 거기서 DaySettings 의 두 반지름에 걸쳐 밤의 색으로 번진다. 밤이 덮인 동안에만 듣는다.
        /// 다시 덮으면 (Show) 고른 밤으로 돌아가므로 덮을 때마다 부른다.
        /// </summary>
        public void LightBed(Vector3 bedCenter)
        {
            // 밤 그림이 없는 밤 (준비가 실패했다) 에는 달빛을 넣을 곳이 없다.
            if (!IsShown || _night == null)
            {
                return;
            }

            // 정산을 띄우는 길 위에서 불린다. 겨누지 못해도 (카메라나 캔버스가 없다) 기록하고 고른 밤으로 간다: 정산은 뜬다.
            try
            {
                _bedCenter = bedCenter;
                PrepareAim();
                AimMoonlight();
                _hasMoonlight = true;
            }
            catch (Exception exception)
            {
                _hasMoonlight = false;
                _night.SetFloat(_moonLightId, 0f);
                CatLog.Exception(exception, this);
            }
        }

        /// <summary>지정한 시간에 걸쳐 밤을 걷으며 HUD 를 되돌린다. 게임 시간 배속의 영향을 받지 않는다. 덮여 있지 않으면 바로 끝난다.</summary>
        public async Awaitable LiftAsync(float duration, CancellationToken cancellationToken)
        {
            float elapsed = 0f;
            while (IsShown && elapsed < duration)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                _group.alpha = 1f - progress;
                SetHudAlpha(progress);
            }

            Hide();
        }

        /// <summary>바로 걷고 HUD 를 되돌린다. 덮여 있지 않으면 아무 일도 없다.</summary>
        public void Hide()
        {
            if (!IsShown)
            {
                return;
            }

            gameObject.SetActive(false);
            _hasMoonlight = false;
            SetHudAlpha(1f);
            _bus.Publish(new HudShownChanged(true));
        }

        // 밤 그림을 준비하고 오늘 밤의 값 (고른 밤) 을 넣는다. 던지면 기록하고 false: 부른 쪽이 밤 그림 없이 간다.
        private bool TryDressNight()
        {
            try
            {
                PrepareNight();
                _night.SetColor(_nightColorId, _settings.NightColor);
                _night.SetColor(_moonColorId, _settings.MoonColor);
                _night.SetVector(_moonRadiiId, new Vector4(_settings.MoonInnerCells, _settings.MoonOuterCells, 0f, 0f));
                _night.SetFloat(_moonLightId, 0f);
                return true;
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception, this);
                return false;
            }
        }

        // 에셋의 머티리얼을 복사해 그림에 끼운다. 한 번만 한다: 값은 그 복사본에만 쓰므로 에셋이 실행 중에 바뀌지 않는다.
        // _night 는 다 된 뒤에만 넣는다: 도중에 던졌는데 반쯤 된 것이 남으면 다음 밤이 준비를 건너뛴다.
        private void PrepareNight()
        {
            if (_night != null)
            {
                return;
            }

            // 복사본을 만든 뒤에 던지면 그것이 남는다. 끼울 그림부터 본다.
            Image tint = _tint;
            if (tint == null)
            {
                throw new MissingReferenceException(nameof(_tint));
            }

            _nightColorId = Shader.PropertyToID(NightColorProperty);
            _moonColorId = Shader.PropertyToID(MoonColorProperty);
            _moonId = Shader.PropertyToID(MoonProperty);
            _moonRadiiId = Shader.PropertyToID(MoonRadiiProperty);
            _moonLightId = Shader.PropertyToID(MoonLightProperty);
            var night = new Material(_material);
            tint.material = night;
            _night = night;
        }

        // 달빛을 겨눌 때 보는 것들 (카메라, 화면 전체의 캔버스). 밤 그림과 따로 준비한다: 이것이 없어도 고른 밤은 덮인다.
        private void PrepareAim()
        {
            if (_screen != null)
            {
                return;
            }

            Transform cameraTransform = _camera.transform;
            _screen = (RectTransform)GetComponentInParent<Canvas>(true).rootCanvas.transform;
            _cameraTransform = cameraTransform;
        }

        // 침대 칸의 가운데와 한 칸의 크기를 카메라로 화면 (뷰포트) 에 옮겨, 밤의 사각형 안의 자리로 바꿔 머티리얼에 넣는다.
        // 뿌리 캔버스는 화면 전체다 (오버레이). 그래서 캔버스 안의 비율이 곧 뷰포트의 비율이다.
        private void AimMoonlight()
        {
            Vector2 bed = _camera.WorldToViewportPoint(_bedCenter);
            Vector2 next = _camera.WorldToViewportPoint(_bedCenter + new Vector3(1f, 1f, 0f));
            RectTransform frame = _tint.rectTransform;
            Rect screen = _screen.rect;
            Vector2 low = _screen.InverseTransformPoint(frame.TransformPoint(frame.rect.min));
            Vector2 high = _screen.InverseTransformPoint(frame.TransformPoint(frame.rect.max));
            Rect area = screen.width > 0f && screen.height > 0f
                ? Rect.MinMaxRect(
                    (low.x - screen.xMin) / screen.width, (low.y - screen.yMin) / screen.height,
                    (high.x - screen.xMin) / screen.width, (high.y - screen.yMin) / screen.height)
                : default;

            // 셀 수 없는 틀 (넓이가 없는 화면) 이면 고른 밤으로 둔다. 틀이 바뀌면 다시 센다.
            bool isAimed = MoonlightSpot.TryCompute(bed, next - bed, area, out Vector4 moon);
            _night.SetVector(_moonId, moon);
            _night.SetFloat(_moonLightId, isAimed ? 1f : 0f);

            _aimedPosition = _cameraTransform.position;
            _aimedSize = _camera.orthographicSize;
            _aimedAspect = _camera.aspect;
            _aimedScreen = screen.size;
        }

        private bool HasViewChanged()
        {
            return _cameraTransform.position != _aimedPosition
                || !Mathf.Approximately(_camera.orthographicSize, _aimedSize)
                || !Mathf.Approximately(_camera.aspect, _aimedAspect)
                || _screen.rect.size != _aimedScreen;
        }

        private void SetHudAlpha(float alpha)
        {
            HudAlpha = alpha;
            for (int i = 0; i < _hud.Length; i++)
            {
                _hud[i].alpha = alpha;
            }
        }
    }
}
