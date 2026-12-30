using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 가구 위에서 쉬는 고양이 (M10h S6). 집에서 밟는 가구 (깔개, 캣닙 쿠션) 위에 아무것도 누르지 않고 ControlSettings.RestDelaySeconds 동안 서 있으면
    /// 플레이어 고양이가 그 가구의 가운데로 폴짝 옮겨 앉아 웅크린다 (있는 자는 그림과 트윈).
    /// 손가락, 스틱, 버튼, 글쇠 어느 것이든 그 프레임에 깬다. 입력을 듣기만 하고 막지 않는다: 걷기와 동작은 PlayerController 가 같은 프레임에 이미 했고,
    /// 여기는 그 뒤 (LateUpdate) 에 모습만 바꾼다. 누른 채인 동안에는 시간을 세지 않는다.
    /// 보이는 것뿐이다: 시계, 능력치, 안내, 동작 버튼의 제안은 쉬는 동안에도 그대로다. 옮겨 앉는 것은 선 칸 안이라 저장되는 자리 (지역과 칸) 도 같다.
    /// 창과 흐름 (조작이 잠긴 동안), 지역 전환, 걷기, 가구가 치워짐은 쉬기를 끝내고 처음부터 다시 세게 한다.
    /// 24:00 의 억지 잠이 쉬는 고양이를 덮치면 흐름의 잠 (CatStateDriver.IsAsleep) 이 같은 그림으로 이어받는다: 일어나지 않고 그대로 검어진다.
    /// </summary>
    public sealed class PlayerRest : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private CatMover _mover;
        [SerializeField] private CatStateDriver _cat;
        [SerializeField] private WorldController _world;
        [SerializeField] private DecorController _decor;
        [SerializeField] private ControlSettings _settings;
        [Tooltip("Pass-through action bound to every finger, mouse button, key and pad button.")]
        [SerializeField] private InputActionReference _anyPressAction;

        // 다른 주인이 켜고 끄는 액션과 엮이지 않게 사본을 쓴다 (StickRestHint 와 같다).
        private InputAction _anyPress;

        // 지난번에 본 뒤로 무엇이든 눌렸다. 한 프레임 안에 눌렀다 뗀 것도 남는다.
        private bool _isStirred;

        // 가만히 선 칸과 그 칸에서 센 시간.
        private Vector2Int _cell;
        private float _waited;

        // 옮겨 앉기: 떠난 자리와 지난 시간.
        private Vector3 _settleFrom;
        private float _settled;

        /// <summary>쉬고 있으면 true.</summary>
        public bool IsResting { get; private set; }

        /// <summary>밟는 가구 위에 가만히 서 있은 시간 (초). 쉴 수 없는 동안은 0 이다.</summary>
        public float WaitedSeconds => _waited;

        private void Awake()
        {
            _anyPress = _anyPressAction.action.Clone();
        }

        private void OnEnable()
        {
            _anyPress.performed += OnAnyPress;
            _anyPress.Enable();
        }

        private void LateUpdate()
        {
            Advance(Time.deltaTime);
        }

        private void OnDisable()
        {
            _anyPress.performed -= OnAnyPress;
            _anyPress.Disable();
            _isStirred = false;
            _waited = 0f;
            IsResting = false;

            // 씬이 내려갈 때는 고양이가 먼저 파괴됐을 수 있다.
            if (_cat != null)
            {
                _cat.SetResting(false);
            }
        }

        private void OnDestroy()
        {
            _anyPress.Dispose();
        }

        /// <summary>한 프레임을 흘린다. LateUpdate 가 부르는 것과 같은 길이고 시험이 시간을 넘길 때도 쓴다. 할당이 없다.</summary>
        public void Advance(float seconds)
        {
            bool isStirred = _isStirred;
            _isStirred = false;
            if (!TryFindSpot(out Vector2Int cell, out Vector3 spot) || isStirred || IsAnythingHeld())
            {
                Wake();
                return;
            }

            // 걷지 않고 다른 가구 위로 옮겨졌다.
            if (cell != _cell)
            {
                Wake();
                _cell = cell;
            }

            if (!IsResting)
            {
                _waited += seconds;
                if (_waited < _settings.RestDelaySeconds)
                {
                    return;
                }

                CurlUp();
            }

            Settle(spot, seconds);
        }

        // 쉴 수 있는 자리에 가만히 서 있는가. 조작이 잠긴 동안 (창, 대화, 잠) 은 플레이어가 꺼져 있다. 낚시는 집에 물이 없어 겹치지 않는다.
        private bool TryFindSpot(out Vector2Int cell, out Vector3 spot)
        {
            Region region = _world.CurrentRegion;
            if (region == null || !_player.isActiveAndEnabled || _mover.IsMoving)
            {
                cell = default;
                spot = default;
                return false;
            }

            cell = region.WorldToCell(_player.transform.position);
            return _decor.TryGetRestSpot(cell, out spot);
        }

        private void CurlUp()
        {
            IsResting = true;
            _settled = 0f;
            _settleFrom = _player.transform.position;
            _cat.SetResting(true);
            _cat.Animator.Nudge(_settings.RestHopHeight, 0f, _settings.RestSettleSeconds);
        }

        // 가구의 가운데로 옮겨 앉는다. 그림만 옮기면 깰 때 돌아오는 만큼 첫 걸음이 늦어 보이므로 고양이를 옮긴다. 늘 선 칸 안이다.
        private void Settle(Vector3 spot, float seconds)
        {
            if (_settled >= _settings.RestSettleSeconds)
            {
                return;
            }

            _settled += seconds;
            _mover.Teleport(Vector3.Lerp(_settleFrom, spot, Mathf.SmoothStep(0f, 1f, _settled / _settings.RestSettleSeconds)));
        }

        private void Wake()
        {
            _waited = 0f;
            if (!IsResting)
            {
                return;
            }

            IsResting = false;
            _cat.SetResting(false);

            // 억지 잠이 이어받았으면 일어나지 않는다. 같은 프레임의 다른 짧은 트윈 (갸웃, 밭일의 튐) 은 덮지 않는다.
            if (!_cat.IsAsleep && !_cat.Animator.IsNudging)
            {
                _cat.Animator.Nudge(_settings.RestHopHeight, 0f, _settings.RestWakeSeconds);
            }
        }

        // 값이 바뀔 때마다 불린다. 가만히 둔 스틱의 떨림은 누름이 아니다.
        private void OnAnyPress(InputAction.CallbackContext context)
        {
            _isStirred |= context.control.IsPressed();
        }

        // 손가락이나 글쇠를 아직 쥐고 있는가. 액션의 단계가 아니라 컨트롤의 값으로 본다 (PlayerController.IsActHeld 와 같은 까닭).
        private bool IsAnythingHeld()
        {
            ReadOnlyArray<InputControl> controls = _anyPress.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i].IsPressed())
                {
                    return true;
                }
            }

            return false;
        }
    }
}
