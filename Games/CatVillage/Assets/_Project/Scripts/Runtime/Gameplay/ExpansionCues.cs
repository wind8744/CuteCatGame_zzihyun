using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 넓어지는 순간의 값싼 연출 (M11 S8). 보여 주기만 하고 아무것도 막지 않는다: 입력, 걷기, 밭일은 산 그 프레임부터 그대로 된다.
    /// - 걷히는 덮개 (Lift): 덮개 타일은 산 순간 이미 걷혔다. 그 자리에 같은 그림을 올려 두었다가 제 차례에 떠오르며 사라지게 하고, 먼지 한 뭉치가 함께 피어난다.
    /// - 새 동물의 등장 (Arrive): 그림이 0 에서 제 크기를 조금 넘었다 돌아오며 한 번 뛰고, 발밑에 먼지와 반짝임이 핀다 (Puff).
    ///   동물은 이미 그 자리에 있고 바로 돌볼 수 있다. 목장의 스크립트는 프레임마다 돌지 않으므로 그 트윈을 여기서 돌린다.
    /// 그림은 빌더가 미리 놓은 렌더러를 돌려 쓴다 (모자라면 가장 오래된 것을 다시 쓴다). 지역이 바뀌면 전부 끈다. LateUpdate 는 할당하지 않는다.
    /// 시간은 게임 시간(Time.time)이다. 수치는 ExpansionSettings 에 있다.
    /// </summary>
    public sealed class ExpansionCues : MonoBehaviour
    {
        // 걷히는 덮개가 사라지는 동안 줄어드는 몫 (처음 크기에 대한 비율). 풀이 뽑혀 올라가는 느낌만 준다.
        // 커지게 하면 반투명한 이웃끼리 겹친 자리가 짙은 격자로 보인다 (캡처로 확인).
        private const float CoverShrink = 0.2f;

        // 먼지의 처음 크기와 사라지는 동안 커지는 몫, 덮개의 떠오름에 대한 먼지의 떠오름의 비율.
        private const float DustStartScale = 0.55f;
        private const float DustGrowth = 0.75f;
        private const float DustRiseRatio = 0.5f;

        // 먼지가 칸마다 같은 자리에 같은 크기로 줄지어 서지 않게, 풀의 번호로 자리(월드 단위)와 크기를 조금씩 달리한다.
        // 번호에 걸음을 곱해 가짓수로 나눈 나머지를 쓴다 (걸음과 가짓수가 서로소라 이웃한 번호가 고르게 흩어진다).
        private const float DustJitter = 0.14f;
        private const float DustSizeStep = 0.08f;
        private const int JitterSpan = 7;
        private const int JitterStepX = 5;
        private const int JitterStepY = 3;
        private const int SizeSpan = 5;
        private const int SizeStep = 2;

        // 반짝임은 덮개가 반쯤 걷힌 때에 시작해 커졌다 작아지며 이만큼 돈다 (도). 칸 가운데보다 이만큼 위에서 뜬다 (월드 단위).
        private const float SparkDelayRatio = 0.5f;
        private const float SparkTurnDegrees = 60f;
        private const float SparkLift = 0.18f;

        // 나타날 때 크기가 넘쳤다 돌아오는 세기 (ease-out-back 의 상수). 1.7 이면 가장 클 때 제 크기의 약 1.1 배다.
        private const float ArriveOvershoot = 1.70158f;

        [SerializeField] private ExpansionSettings _settings;
        [Tooltip("Pooled renderers that replay a lifted weed cover. Sorted under the cats. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _covers = new SpriteRenderer[0];
        [Tooltip("Pooled renderers for the dust puffs and sparkles. Sorted over the cats. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _bits = new SpriteRenderer[0];
        [SerializeField] private Sprite _dust;
        [SerializeField] private Sprite _spark;
        [Tooltip("How many animals can pop in at once. One past this just appears.")]
        [SerializeField, Min(0)] private int _arrivalSlots;

        private EventBus _bus;
        private Vector3[] _coverOrigins;
        private float[] _coverStarts;
        private Vector3[] _bitOrigins;
        private float[] _bitStarts;
        private bool[] _bitIsSpark;
        private float[] _bitSizes;
        private Animal[] _arrivals;
        private float[] _arrivalStarts;
        private int _arrivingCount;
        private int _nextCover;
        private int _nextBit;
        private int _activeCount;

        /// <summary>지금 켜져 있는 연출 조각의 수: 걷히는 덮개, 먼지, 반짝임 (시험이 본다).</summary>
        public int ActiveCount => _activeCount;

        /// <summary>아직 걸려 있는 연출이 있으면 true: 조각이든 나타나는 동물이든 (기다리는 것 포함).</summary>
        public bool IsBusy => _activeCount > 0 || _arrivingCount > 0;

        /// <summary>Lift 를 받은 횟수 (시험이 본다).</summary>
        public int LiftCount { get; private set; }

        /// <summary>Puff 를 받은 횟수 (시험이 본다).</summary>
        public int PuffCount { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _coverOrigins = new Vector3[_covers.Length];
            _coverStarts = new float[_covers.Length];
            _bitOrigins = new Vector3[_bits.Length];
            _bitStarts = new float[_bits.Length];
            _bitIsSpark = new bool[_bits.Length];
            _bitSizes = new float[_bits.Length];
            _arrivals = new Animal[_arrivalSlots];
            _arrivalStarts = new float[_arrivalSlots];
            HideAll();
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            HideAll();
        }

        private void LateUpdate()
        {
            if (_arrivingCount > 0)
            {
                TickArrivals(Time.time);
            }

            if (_activeCount == 0)
            {
                return;
            }

            float now = Time.time;
            float seconds = _settings.RevealSeconds;
            float rise = _settings.RevealRise;
            for (int i = 0; i < _covers.Length; i++)
            {
                SpriteRenderer cover = _covers[i];
                if (!cover.enabled)
                {
                    continue;
                }

                float progress = (now - _coverStarts[i]) / seconds;
                if (progress < 0f)
                {
                    // 아직 제 차례가 아니다. 걷히기 전의 덮개 그대로 보인다.
                    continue;
                }

                if (progress >= 1f)
                {
                    cover.enabled = false;
                    _activeCount--;
                    continue;
                }

                // 처음에 빨리 들리고 천천히 멎는다.
                float eased = 1f - (1f - progress) * (1f - progress);
                cover.transform.position = _coverOrigins[i] + Vector3.up * (rise * eased);
                float scale = 1f - CoverShrink * eased;
                cover.transform.localScale = new Vector3(scale, scale, 1f);
                cover.color = new Color(1f, 1f, 1f, 1f - progress * progress);
            }

            for (int i = 0; i < _bits.Length; i++)
            {
                SpriteRenderer bit = _bits[i];
                if (!bit.enabled)
                {
                    continue;
                }

                float progress = (now - _bitStarts[i]) / seconds;
                if (progress < 0f)
                {
                    continue;
                }

                if (progress >= 1f)
                {
                    bit.enabled = false;
                    _activeCount--;
                    continue;
                }

                if (_bitIsSpark[i])
                {
                    // 커졌다 작아지며 조금 돈다.
                    float size = Mathf.Sin(progress * Mathf.PI);
                    bit.transform.SetPositionAndRotation(
                        _bitOrigins[i], Quaternion.Euler(0f, 0f, SparkTurnDegrees * progress));
                    bit.transform.localScale = new Vector3(size, size, 1f);
                    bit.color = Color.white;
                }
                else
                {
                    bit.transform.position = _bitOrigins[i] + Vector3.up * (rise * DustRiseRatio * progress);
                    float scale = (DustStartScale + DustGrowth * progress) * _bitSizes[i];
                    bit.transform.localScale = new Vector3(scale, scale, 1f);
                    bit.color = new Color(1f, 1f, 1f, 1f - progress * progress);
                }
            }
        }

        /// <summary>
        /// 그 자리(칸의 가운데)에서 덮개 그림 하나가 delay 초 뒤에 떠오르며 사라지고 먼지가 함께 핀다. 그때까지는 걷히기 전 그대로 보인다.
        /// withSpark 면 걷힌 자리에서 반짝임 하나가 뒤따른다. cover 가 null 이면 먼지(와 반짝임)만 핀다. 이 코드는 할당하지 않는다 (풀의 렌더러가 처음 켜질 때의 엔진 쪽 할당만 있다).
        /// </summary>
        public void Lift(Vector3 position, Sprite cover, float delay, bool withSpark)
        {
            LiftCount++;
            float start = Time.time + delay;
            if (cover != null && _covers.Length > 0)
            {
                int index = _nextCover;
                _nextCover = (_nextCover + 1) % _covers.Length;
                SpriteRenderer renderer = _covers[index];
                _coverOrigins[index] = new Vector3(position.x, position.y, renderer.transform.position.z);
                _coverStarts[index] = start;
                renderer.sprite = cover;
                renderer.transform.position = _coverOrigins[index];
                renderer.transform.localScale = Vector3.one;
                renderer.color = Color.white;
                Enable(renderer);
            }

            StartBit(position, _dust, start, false);
            if (withSpark)
            {
                StartBit(position + Vector3.up * SparkLift, _spark, start + _settings.RevealSeconds * SparkDelayRatio, true);
            }
        }

        /// <summary>
        /// 그 동물이 delay 초 뒤에 통 튀며 나타나고 발밑(feet)에 먼지와 반짝임이 핀다. 그때까지는 보이지 않는다 (크기 0).
        /// 동물은 이미 켜져 제 자리에 있어야 한다. 자리가 모자라면 그냥 나타난다. 이 코드는 할당하지 않는다.
        /// </summary>
        public void Arrive(Animal animal, Vector3 feet, float delay)
        {
            Puff(feet, delay);
            int slot = -1;
            for (int i = 0; i < _arrivals.Length; i++)
            {
                if (_arrivals[i] == animal)
                {
                    slot = i;
                    break;
                }

                if (slot < 0 && _arrivals[i] == null)
                {
                    slot = i;
                }
            }

            if (slot < 0)
            {
                return;
            }

            if (_arrivals[slot] == null)
            {
                _arrivingCount++;
            }

            _arrivals[slot] = animal;
            _arrivalStarts[slot] = Time.time + delay;
            animal.PoseArrival(0f, 0f);
        }

        /// <summary>그 동물이 아직 나타나는 중이면 true (기다리는 동안 포함).</summary>
        public bool IsArriving(Animal animal)
        {
            for (int i = 0; i < _arrivals.Length; i++)
            {
                if (_arrivals[i] == animal)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 자리에서 delay 초 뒤에 먼지 한 뭉치가 피고 반짝임 하나가 뒤따른다 (새 동물의 발밑). 이 코드는 할당하지 않는다.</summary>
        public void Puff(Vector3 position, float delay)
        {
            PuffCount++;
            float start = Time.time + delay;
            StartBit(position, _dust, start, false);
            StartBit(position + Vector3.up * SparkLift, _spark, start + _settings.RevealSeconds * SparkDelayRatio, true);
        }

        // 나타나는 동물마다: 크기는 0 에서 제 크기를 조금 넘었다 돌아오고 (ease-out-back), 높이는 반 사인으로 한 번 뛴다 (CatAnimator.Nudge 와 같은 결).
        // 기다리는 동안에도 프레임마다 크기 0 으로 그린다 (목장이 그 사이에 다시 그려도 미리 보이지 않는다).
        private void TickArrivals(float now)
        {
            float seconds = _settings.ArriveSeconds;
            float hop = _settings.ArriveHop;
            for (int i = 0; i < _arrivals.Length; i++)
            {
                Animal animal = _arrivals[i];
                if (animal == null)
                {
                    continue;
                }

                float progress = (now - _arrivalStarts[i]) / seconds;
                if (progress >= 1f)
                {
                    animal.PoseArrival(1f, 0f);
                    _arrivals[i] = null;
                    _arrivingCount--;
                    continue;
                }

                if (progress < 0f)
                {
                    animal.PoseArrival(0f, 0f);
                    continue;
                }

                float back = progress - 1f;
                float size = 1f + (ArriveOvershoot + 1f) * back * back * back + ArriveOvershoot * back * back;
                animal.PoseArrival(size, hop * Mathf.Sin(progress * Mathf.PI));
            }
        }

        // 먼지나 반짝임 하나를 start 에 시작하게 건다. 그때까지는 보이지 않는다.
        private void StartBit(Vector3 position, Sprite sprite, float start, bool isSpark)
        {
            if (_bits.Length == 0 || sprite == null)
            {
                return;
            }

            int index = _nextBit;
            _nextBit = (_nextBit + 1) % _bits.Length;
            SpriteRenderer bit = _bits[index];
            float x = position.x;
            float y = position.y;
            _bitSizes[index] = 1f;
            if (!isSpark)
            {
                int half = JitterSpan / 2;
                x += (index * JitterStepX % JitterSpan - half) * DustJitter / half;
                y += (index * JitterStepY % JitterSpan - half) * DustJitter / half;
                _bitSizes[index] = 1f + (index * SizeStep % SizeSpan - SizeSpan / 2) * DustSizeStep;
            }

            _bitOrigins[index] = new Vector3(x, y, bit.transform.position.z);
            _bitStarts[index] = start;
            _bitIsSpark[index] = isSpark;
            bit.sprite = sprite;
            bit.transform.SetPositionAndRotation(_bitOrigins[index], Quaternion.identity);
            bit.color = Color.clear;
            Enable(bit);
        }

        // 돌려 쓰는 렌더러가 이미 켜져 있으면 (풀이 모자라 가장 오래된 것을 다시 쓴다) 수는 그대로다.
        private void Enable(SpriteRenderer renderer)
        {
            if (!renderer.enabled)
            {
                renderer.enabled = true;
                _activeCount++;
            }
        }

        // 지역 인스턴스가 바뀌었다. 옛 지역의 자리에 남은 조각을 새 지역에 그리지 않는다.
        private void OnRegionEntered(RegionEntered message)
        {
            HideAll();
        }

        private void HideAll()
        {
            for (int i = 0; i < _covers.Length; i++)
            {
                _covers[i].enabled = false;
            }

            for (int i = 0; i < _bits.Length; i++)
            {
                _bits[i].enabled = false;
            }

            _activeCount = 0;

            // 나타나던 동물은 제 모습으로 돌려 둔다 (다시 켜질 때 반쯤 나타난 채로 남지 않는다).
            for (int i = 0; i < _arrivals.Length; i++)
            {
                if (_arrivals[i] != null)
                {
                    _arrivals[i].PoseArrival(1f, 0f);
                    _arrivals[i] = null;
                }
            }

            _arrivingCount = 0;
        }
    }
}
