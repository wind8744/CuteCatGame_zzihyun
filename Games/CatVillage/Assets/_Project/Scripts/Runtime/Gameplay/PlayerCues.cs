using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 두 엄지 조작의 값싼 반응 (M10d R2). 엄지가 버튼을 덮고 있어도 화면 가운데에서 보인다.
    /// - 빈 누름·거절: 동작 버튼을 눌렀는데 아무 일도 없었거나(PlayerController.RefusedCount), 받아들인 일이 안 됐으면(가방 가득, 철 지난 씨앗, 공방의 설비에 넣을 재료 없음) 고양이가 짧게 갸웃한다.
    /// - 밭일 한 칸(FieldWorked)마다: 고양이가 작게 통 튀고(CatAnimator.Nudge, 걷기를 끊지 않는다) 그 칸에서 흙·물 조각이 WorkBitSeconds 동안 떠오르며 사라진다.
    /// - 공방의 설비에 넣거나 꺼낸 때(StationUsed, M11b)도 같은 통 튐이다 (조각은 없다).
    /// 조각은 빌더가 미리 놓은 렌더러 몇 개를 돌려 쓴다 (모자라면 가장 오래된 것을 다시 쓴다). LateUpdate 와 이벤트 처리는 할당하지 않는다.
    /// </summary>
    public sealed class PlayerCues : MonoBehaviour
    {
        // 조각이 사라지는 동안 커지는 몫 (처음 크기에 대한 비율). 흩어지는 느낌만 준다.
        private const float BitGrowth = 0.4f;

        [SerializeField] private PlayerController _player;
        [SerializeField] private CatAnimator _animator;
        [SerializeField] private ControlSettings _settings;
        [Tooltip("Pooled renderers for the soil and water bits. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _bits = new SpriteRenderer[0];
        [SerializeField] private Sprite _soilBit;
        [SerializeField] private Sprite _waterBit;

        private EventBus _bus;
        private Vector3[] _origins;
        private float[] _startTimes;
        private int _nextBit;
        private int _seenRefused;

        /// <summary>지금 보이는 흙·물 조각의 수 (시험이 본다).</summary>
        public int ActiveBitCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _bits.Length; i++)
                {
                    if (_bits[i].enabled)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>갸웃한 횟수 (시험이 본다).</summary>
        public int TiltCount { get; private set; }

        /// <summary>밭일 칸마다 통 튄 횟수 (시험이 본다).</summary>
        public int BumpCount { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _origins = new Vector3[_bits.Length];
            _startTimes = new float[_bits.Length];
            for (int i = 0; i < _bits.Length; i++)
            {
                _bits[i].enabled = false;
            }
        }

        private void OnEnable()
        {
            _seenRefused = _player.RefusedCount;
            _bus.Subscribe<FieldWorked>(OnFieldWorked);
            _bus.Subscribe<InventoryFull>(OnInventoryFull);
            _bus.Subscribe<SeedOutOfSeason>(OnSeedOutOfSeason);
            _bus.Subscribe<StationIngredientMissing>(OnStationIngredientMissing);
            _bus.Subscribe<StationUsed>(OnStationUsed);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<FieldWorked>(OnFieldWorked);
            _bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            _bus.Unsubscribe<SeedOutOfSeason>(OnSeedOutOfSeason);
            _bus.Unsubscribe<StationIngredientMissing>(OnStationIngredientMissing);
            _bus.Unsubscribe<StationUsed>(OnStationUsed);
            for (int i = 0; i < _bits.Length; i++)
            {
                _bits[i].enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (_player.RefusedCount != _seenRefused)
            {
                _seenRefused = _player.RefusedCount;
                Tilt();
            }

            float now = Time.time;
            float seconds = _settings.WorkBitSeconds;
            for (int i = 0; i < _bits.Length; i++)
            {
                SpriteRenderer bit = _bits[i];
                if (!bit.enabled)
                {
                    continue;
                }

                float progress = (now - _startTimes[i]) / seconds;
                if (progress >= 1f)
                {
                    bit.enabled = false;
                    continue;
                }

                bit.transform.position = _origins[i] + Vector3.up * (_settings.WorkBitRise * progress);
                float scale = 1f + progress * BitGrowth;
                bit.transform.localScale = new Vector3(scale, scale, 1f);
                Color color = bit.color;
                color.a = 1f - progress * progress;
                bit.color = color;
            }
        }

        // 고개를 바라보는 쪽으로 기울였다 돌아온다.
        private void Tilt()
        {
            float degrees = _settings.RefuseTiltDegrees;
            _animator.Nudge(0f, _animator.IsFacingLeft ? degrees : -degrees, _settings.RefuseTiltSeconds);
            TiltCount++;
        }

        private void OnFieldWorked(FieldWorked worked)
        {
            _animator.Nudge(_settings.WorkBumpHeight, 0f, _settings.WorkBumpSeconds);
            BumpCount++;
            if (_bits.Length == 0)
            {
                return;
            }

            int index = _nextBit;
            _nextBit = (_nextBit + 1) % _bits.Length;
            SpriteRenderer bit = _bits[index];
            bit.sprite = worked.Kind == ActionKind.Water ? _waterBit : _soilBit;
            _origins[index] = new Vector3(worked.Position.x, worked.Position.y, bit.transform.position.z);
            _startTimes[index] = Time.time;
            bit.transform.position = _origins[index];
            bit.transform.localScale = Vector3.one;
            bit.color = Color.white;
            bit.enabled = true;
        }

        // 받아들인 일이 안 됐다 (안내가 따로 뜬다). 플레이어가 조작 중일 때만 갸웃한다 (창 안의 일은 창이 알린다).
        private void OnInventoryFull(InventoryFull message)
        {
            if (_player.isActiveAndEnabled)
            {
                Tilt();
            }
        }

        private void OnSeedOutOfSeason(SeedOutOfSeason message)
        {
            if (_player.isActiveAndEnabled)
            {
                Tilt();
            }
        }

        // 공방의 설비에 넣을 재료가 가방에 없었다 (안내가 따로 뜬다).
        private void OnStationIngredientMissing(StationIngredientMissing message)
        {
            if (_player.isActiveAndEnabled)
            {
                Tilt();
            }
        }

        // 공방의 설비에 넣었거나 꺼냈다: 밭일 한 칸과 같은 작은 통 튐 (조각은 설비 쪽이 낸다).
        private void OnStationUsed(StationUsed used)
        {
            _animator.Nudge(_settings.WorkBumpHeight, 0f, _settings.WorkBumpSeconds);
            BumpCount++;
        }
    }
}
