using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 주인공의 걸음 소리 (M10e §4.2). 걷는 그림이 통 튀었다가 내려앉는 순간마다 하나이고, 밟은 칸에 그려진 바닥의 소리다.
    /// 벽을 밀면 그림은 튀어도 몸이 나아가지 않는다. 그래서 지난 착지부터 실제로 옮겨 간 거리가 있어야 소리를 낸다.
    /// 조작이 잠기거나 전환 중이면 조용하고, 지도로 건넌 거리는 걸은 것이 아니다. 그림과 자리를 읽기만 한다. 할당이 없다.
    /// </summary>
    public sealed class Footsteps : MonoBehaviour
    {
        // 한 프레임에 이보다 멀리 옮겼으면 걸은 것이 아니라 옮겨 놓은 것이다 (칸)
        private const float JumpDistance = 1f;

        [SerializeField] private SoundBoard _board;
        [SerializeField] private WorldController _world;
        [SerializeField] private CatAnimator _cat;

        private EventBus _bus;
        private Vector2 _lastPlace;
        private float _lastLift;
        private float _walked;
        private bool _isFalling;
        private bool _isLocked;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            Restart();
        }

        // 그림의 트윈(CatAnimator.Update)과 걸음이 이 프레임의 자리를 정한 뒤에 본다
        private void LateUpdate()
        {
            Vector2 place = _cat.transform.position;
            float lift = _cat.Renderer.transform.localPosition.y;
            float moved = (place - _lastPlace).magnitude;
            if (_isLocked || _world.IsTransitioning || _cat.State != CatAnimState.Walk || moved > JumpDistance)
            {
                Restart();
                return;
            }

            _walked += moved;
            bool hasLanded = _isFalling && lift >= _lastLift;
            _isFalling = lift < _lastLift;
            _lastPlace = place;
            _lastLift = lift;
            if (!hasLanded)
            {
                return;
            }

            bool isWalking = _walked >= _board.Audio.StepMinDistance;
            _walked = 0f;
            if (isWalking && TryGetStep(place, out SoundId step))
            {
                _board.RequestStep(step);
            }
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        // 덮개(잠긴 밭의 잡초)가 있으면 그것을 밟는다. 가구처럼 바닥의 표에 없는 것은 그 밑의 바닥이다
        private bool TryGetStep(Vector2 place, out SoundId step)
        {
            Region region = _world.CurrentRegion;
            if (region == null)
            {
                step = default;
                return false;
            }

            Vector2Int cell = region.WorldToCell(place);
            return _board.Audio.TryGetStep(region.GetDecorTile(cell), out step) || _board.Audio.TryGetStep(region.GetGroundTile(cell), out step);
        }

        private void Restart()
        {
            _lastPlace = _cat.transform.position;
            _lastLift = _cat.Renderer.transform.localPosition.y;
            _walked = 0f;
            _isFalling = false;
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
        }
    }
}
