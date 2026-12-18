using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 넓어지는 순간의 값싼 연출 (M11 S8, R1). 보여 주기만 하고 아무것도 막지 않는다: 입력, 걷기, 밭일은 산 그 프레임부터 그대로 된다.
    /// - 걷히는 덮개 (Lift): 덮개 타일은 산 순간 이미 걷혔다. 그 자리에 같은 그림을 올려 두었다가 제 차례에, 풀밭 바탕은 움직이지 않고 먼지 한 뭉치에 가린 채
    ///   흙으로 바뀌고 (제자리에서 사라진다), 바탕이 투명한 "풀만" 그림이 떠오르며 사라진다. 바탕까지 통째로 띄우면 초록 네모 카드로 보였다 (R1).
    /// - 새 동물의 등장 (Arrive): 축사 문에서 튀어나와 문 앞에 내려선 뒤 제 자리까지 통통 뛰어간다. 문은 표지판 곁이라 고양이가 보는 곳에서 시작한다.
    ///   오는 동안은 가는 쪽을 보고, 닿으면 제 방향을 본다. 동물은 이미 제 자리에 있고 바로 돌볼 수 있다 (그림만 옮긴다). 목장의 스크립트는 프레임마다 돌지 않으므로 그 트윈을 여기서 돌린다.
    /// - 새로 선 것 (Raise, M11b): 공방의 오두막과 설비가 발밑의 먼지와 함께 땅에서 솟아 제 크기를 조금 넘었다 돌아온다. 이미 제 자리에 서 있고 바로 쓸 수 있다
    ///   (그림의 크기만 바꾼다). 공방의 스크립트는 프레임마다 돌지 않으므로 그 트윈을 여기서 돌린다.
    /// - 표지판의 퇴장 (Retire): 다 넓힌 표지판의 그림이 제자리에서 줄어들고 먼지 한 뭉치가 핀다. 표지판은 이미 꺼졌다.
    /// - 고양이 (Celebrate): 넓어진 쪽을 보고 기쁨을 한 번 그린다.
    /// 그림은 빌더가 미리 놓은 렌더러를 돌려 쓴다 (모자라면 가장 오래된 것을 다시 쓴다). 지역이 바뀌면 전부 끈다. LateUpdate 는 할당하지 않는다.
    /// 시간은 게임 시간(Time.time)이다. 수치는 ExpansionSettings 에 있다.
    /// </summary>
    public sealed class ExpansionCues : MonoBehaviour
    {
        // 조각의 종류: 발밑의 작은 먼지, 칸을 덮는 먼지, 반짝임.
        private const byte DustBit = 0;
        private const byte CloudBit = 1;
        private const byte SparkBit = 2;

        // 떠오르는 풀이 사라지는 동안 줄어드는 몫 (처음 크기에 대한 비율). 풀이 뽑혀 올라가는 느낌만 준다.
        private const float TuftShrink = 0.2f;

        // 칸을 덮는 먼지: 덮개가 바뀌기 이만큼(초) 전에 피기 시작해 바뀌는 순간에 제 크기(칸 하나)가 되고, 그 뒤로 이 몫만큼 더 커지며 걷힌다.
        private const float CloudLeadSeconds = 0.06f;
        private const float CloudStartScale = 0.55f;
        private const float CloudGrowth = 0.3f;

        // 작은 먼지의 처음 크기와 사라지는 동안 커지는 몫, 풀의 떠오름에 대한 먼지의 떠오름의 비율.
        private const float DustStartScale = 0.55f;
        private const float DustGrowth = 0.75f;
        private const float DustRiseRatio = 0.25f;

        // 먼지가 칸마다 같은 자리에 같은 크기로 줄지어 서지 않게, 풀의 번호로 자리(월드 단위)와 크기를 조금씩 달리한다.
        // 번호에 걸음을 곱해 가짓수로 나눈 나머지를 쓴다 (걸음과 가짓수가 서로소라 이웃한 번호가 고르게 흩어진다).
        private const float CloudJitter = 0.06f;
        private const float CloudSizeStep = 0.05f;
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

        // 문에서 나온 동물이 내려서는 거리 (칸). 반 칸이면 문 앞의 길(문 칸의 아랫변 언저리)에 발이 닿는다.
        // 한 칸이면 서쪽으로 가는 길이 문 옆 표지판의 기둥을 지난다 (M11 R1 의 캡처). 반 칸이면 표지판과 고양이의 뒤로 지나간다.
        private const float ArriveStepOut = 0.5f;

        // 새 동물의 발밑 먼지: 동물의 키에 대한 크기와, 발에서 양옆으로 벌어지는 거리 (동물의 키에 대한 비율). 동물보다 작다.
        private const float FootDustSize = 0.8f;
        private const float FootDustSide = 0.38f;

        // 솟는 것의 발밑 먼지: 그림의 폭에 대한 크기와 발에서 양옆으로 벌어지는 거리 (폭에 대한 비율), 먼지의 크기의 위아래 끝.
        private const float RaiseDustSize = 0.8f;
        private const float RaiseDustSide = 0.36f;
        private const float RaiseDustMin = 0.8f;
        private const float RaiseDustMax = 1.6f;

        // 솟는 동안의 가로 크기: 처음에 이만큼 좁게 시작해 고르게 제 폭이 된다 (세로는 넘쳤다 돌아온다). 땅에서 밀려 올라오는 느낌을 준다.
        private const float RaiseStartWidth = 0.7f;

        // 퇴장하는 표지판의 먼지의 크기와, 발에서 판의 가운데까지의 높이 (월드 단위).
        private const float SignDustSize = 1.3f;
        private const float SignDustLift = 0.55f;

        [SerializeField] private ExpansionSettings _settings;
        [Tooltip("Pooled renderers that stand in for the grassy ground of a lifted weed cover. Sorted under the cats. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _covers = new SpriteRenderer[0];
        [Tooltip("Pooled renderers for the weeds that rise off a lifted cover. Sorted over the dust. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _tufts = new SpriteRenderer[0];
        [Tooltip("Pooled renderers for the dust puffs and sparkles. Sorted over the cats. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _bits = new SpriteRenderer[0];
        [Tooltip("Pooled renderers that stand in for a sign that is shrinking away (its board and its badge). Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _ghosts = new SpriteRenderer[0];
        [SerializeField] private Sprite _dust;
        [Tooltip("The dust cloud that hides one cell while its cover turns into soil.")]
        [SerializeField] private Sprite _cloud;
        [SerializeField] private Sprite _spark;
        [Tooltip("How many animals can hop in at once. One past this just appears.")]
        [SerializeField, Min(0)] private int _arrivalSlots;
        [Tooltip("How many freshly built things can rise at once. One past this just appears.")]
        [SerializeField, Min(0)] private int _raiseSlots;
        [Tooltip("The player's mover and cat. They turn toward the new land and cheer.")]
        [SerializeField] private CatMover _playerMover;
        [SerializeField] private CatStateDriver _playerCat;

        private EventBus _bus;
        private float[] _coverStarts;
        private Vector3[] _tuftOrigins;
        private float[] _tuftStarts;
        private Vector3[] _bitOrigins;
        private float[] _bitStarts;
        private byte[] _bitKinds;
        private float[] _bitSizes;
        private Vector3[] _ghostScales;
        private float[] _ghostStarts;
        private Animal[] _arrivals;
        private float[] _arrivalStarts;
        private Vector3[] _arrivalDoors;
        private Vector3[] _arrivalFeet;
        private int[] _arrivalHops;
        private int _arrivingCount;
        private Transform[] _raises;
        private float[] _raiseStarts;
        private int _raisingCount;
        private int _nextCover;
        private int _nextTuft;
        private int _nextBit;
        private int _nextGhost;
        private int _activeCount;

        /// <summary>지금 켜져 있는 연출 조각의 수: 덮개의 바탕, 떠오르는 풀, 먼지, 반짝임, 퇴장하는 표지판 (시험이 본다).</summary>
        public int ActiveCount => _activeCount;

        /// <summary>아직 걸려 있는 연출이 있으면 true: 조각이든 뛰어오는 동물이든 솟는 것이든 (기다리는 것 포함).</summary>
        public bool IsBusy => _activeCount > 0 || _arrivingCount > 0 || _raisingCount > 0;

        /// <summary>Lift 를 받은 횟수 (시험이 본다).</summary>
        public int LiftCount { get; private set; }

        /// <summary>Arrive 를 받은 횟수 (시험이 본다).</summary>
        public int ArriveCount { get; private set; }

        /// <summary>Raise 를 받은 횟수 (시험이 본다).</summary>
        public int RaiseCount { get; private set; }

        /// <summary>Retire 를 받은 횟수 (시험이 본다).</summary>
        public int RetireCount { get; private set; }

        /// <summary>Celebrate 를 받은 횟수 (시험이 본다).</summary>
        public int CelebrateCount { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _coverStarts = new float[_covers.Length];
            _tuftOrigins = new Vector3[_tufts.Length];
            _tuftStarts = new float[_tufts.Length];
            _bitOrigins = new Vector3[_bits.Length];
            _bitStarts = new float[_bits.Length];
            _bitKinds = new byte[_bits.Length];
            _bitSizes = new float[_bits.Length];
            _ghostScales = new Vector3[_ghosts.Length];
            _ghostStarts = new float[_ghosts.Length];
            _arrivals = new Animal[_arrivalSlots];
            _arrivalStarts = new float[_arrivalSlots];
            _arrivalDoors = new Vector3[_arrivalSlots];
            _arrivalFeet = new Vector3[_arrivalSlots];
            _arrivalHops = new int[_arrivalSlots];
            _raises = new Transform[_raiseSlots];
            _raiseStarts = new float[_raiseSlots];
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
            float now = Time.time;
            if (_arrivingCount > 0)
            {
                TickArrivals(now);
            }

            if (_raisingCount > 0)
            {
                TickRaises(now);
            }

            if (_activeCount == 0)
            {
                return;
            }

            TickCovers(now);
            TickTufts(now);
            TickBits(now);
            TickGhosts(now);
        }

        /// <summary>
        /// 그 자리(칸의 가운데)의 덮개 하나가 delay 초 뒤에 걷힌다: ground(바탕까지 든 덮개 그림)는 그때까지 그대로 보이다가 제자리에서 먼지에 가려 사라지고,
        /// tufts(같은 덮개의 풀만)가 떠오르며 사라진다. withSpark 면 걷힌 자리에서 반짝임 하나가 뒤따른다. 그림이 null 이면 그 몫은 건너뛴다 (먼지는 핀다).
        /// 이 코드는 할당하지 않는다 (풀의 렌더러가 처음 켜질 때의 엔진 쪽 할당만 있다).
        /// </summary>
        public void Lift(Vector3 position, Sprite ground, Sprite tufts, float delay, bool withSpark)
        {
            LiftCount++;
            float start = Time.time + delay;
            if (ground != null && _covers.Length > 0)
            {
                int index = _nextCover;
                _nextCover = (_nextCover + 1) % _covers.Length;
                SpriteRenderer renderer = _covers[index];
                _coverStarts[index] = start;
                renderer.sprite = ground;
                renderer.transform.position = new Vector3(position.x, position.y, renderer.transform.position.z);
                renderer.color = Color.white;
                Enable(renderer);
            }

            if (tufts != null && _tufts.Length > 0)
            {
                int index = _nextTuft;
                _nextTuft = (_nextTuft + 1) % _tufts.Length;
                SpriteRenderer renderer = _tufts[index];
                _tuftOrigins[index] = new Vector3(position.x, position.y, renderer.transform.position.z);
                _tuftStarts[index] = start;
                renderer.sprite = tufts;
                renderer.transform.position = _tuftOrigins[index];
                renderer.transform.localScale = Vector3.one;

                // 제 차례까지는 보이지 않는다 (바탕의 그림에 같은 풀이 들어 있다).
                renderer.color = Color.clear;
                Enable(renderer);
            }

            // 먼지는 바뀌는 순간보다 조금 먼저 피어, 바뀔 때 칸을 덮고 있다.
            StartBit(position, _cloud, start - CloudLeadSeconds, CloudBit, 1f);
            if (withSpark)
            {
                Sparkle(position, delay + _settings.RevealSeconds * SparkDelayRatio);
            }
        }

        /// <summary>그 자리(칸의 가운데)의 조금 위에서 delay 초 뒤에 반짝임 하나가 커졌다 작아진다. 이 코드는 할당하지 않는다.</summary>
        public void Sparkle(Vector3 position, float delay)
        {
            StartBit(position + Vector3.up * SparkLift, _spark, Time.time + delay, SparkBit, 1f);
        }

        /// <summary>
        /// 그 동물이 delay 초 뒤에 문(door)에서 튀어나와 문 앞에 내려선 뒤 제 자리(feet)까지 통통 뛰어간다. 그때까지는 보이지 않는다 (크기 0).
        /// door 와 feet 는 동물이 서는 자리(칸의 가운데)다. 나올 때와 닿을 때 발밑 양옆에 작은 먼지가 피고 (크기는 동물의 키 height 에 맞춘다. 칸),
        /// 닿으면 머리 위에서 반짝임 하나가 뜬다. 동물은 이미 켜져 제 자리에 있어야 한다. 자리가 모자라면 그냥 나타난다. 이 코드는 할당하지 않는다.
        /// </summary>
        public void Arrive(Animal animal, Vector3 door, Vector3 feet, float height, float delay)
        {
            ArriveCount++;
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

            Vector3 front = door + Vector3.down * ArriveStepOut;
            int hops = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(front, feet) / _settings.ArriveHopLength));
            _arrivals[slot] = animal;
            _arrivalStarts[slot] = Time.time + delay;
            _arrivalDoors[slot] = door;
            _arrivalFeet[slot] = feet;
            _arrivalHops[slot] = hops;
            animal.PoseArrival(0f, door - feet);

            // 동물의 발은 뿌리(칸의 가운데)보다 아래에 있고 (Animal.FeetY) 머리는 거기서 키만큼 위다.
            float feetY = animal.FeetY;
            FootDust(front, feetY, height, delay + _settings.ArriveSeconds);
            float landing = delay + _settings.ArriveSeconds + hops * _settings.ArriveHopSeconds;
            FootDust(feet, feetY, height, landing);
            Sparkle(feet + Vector3.up * (feetY + height), landing);
        }

        /// <summary>
        /// 그 그림 (발이 피벗인 오두막이나 설비의 그림 뿌리) 이 delay 초 뒤에 땅에서 솟는다: 크기 0 에서 제 크기를 조금 넘었다 돌아온다. 그때까지는 보이지 않는다.
        /// 솟기 시작할 때 발밑 양옆에 먼지가 피고 (크기는 그림의 폭 width 에 맞춘다), 다 서면 머리 위 (발에서 height 위) 에서 반짝임 하나가 뜬다.
        /// 그림은 이미 켜져 제 자리에 있어야 하고 쉬는 크기는 1 이다. 자리가 모자라면 그냥 서 있다. 이 코드는 할당하지 않는다.
        /// </summary>
        public void Raise(Transform picture, float width, float height, float delay)
        {
            RaiseCount++;
            if (picture == null)
            {
                return;
            }

            int slot = -1;
            for (int i = 0; i < _raises.Length; i++)
            {
                if (_raises[i] == picture)
                {
                    slot = i;
                    break;
                }

                if (slot < 0 && _raises[i] == null)
                {
                    slot = i;
                }
            }

            if (slot < 0)
            {
                return;
            }

            if (_raises[slot] == null)
            {
                _raisingCount++;
            }

            _raises[slot] = picture;
            _raiseStarts[slot] = Time.time + delay;
            picture.localScale = new Vector3(0f, 0f, 1f);

            Vector3 feet = picture.position;
            float dust = Mathf.Clamp(width * RaiseDustSize, RaiseDustMin, RaiseDustMax);
            Vector3 side = Vector3.right * (width * RaiseDustSide);
            StartBit(feet - side, _dust, Time.time + delay, DustBit, dust);
            StartBit(feet + side, _dust, Time.time + delay, DustBit, dust);
            Sparkle(feet + Vector3.up * height, delay + _settings.RaiseSeconds);
        }

        /// <summary>그 그림이 아직 솟는 중이면 true (기다리는 동안 포함).</summary>
        public bool IsRaising(Transform picture)
        {
            for (int i = 0; i < _raises.Length; i++)
            {
                if (_raises[i] == picture)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 동물이 아직 오는 중이면 true (기다리는 동안 포함).</summary>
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

        /// <summary>
        /// 다 넓힌 표지판의 퇴장: 그 그림들(판, 딱지)의 지금 모습을 본뜬 그림이 제자리에서 줄어들어 사라지고 먼지 한 뭉치가 핀다.
        /// 표지판은 부른 쪽이 바로 끈다 (칸은 그 프레임부터 지나갈 수 있다). badge 는 null 이어도 된다. 이 코드는 할당하지 않는다.
        /// </summary>
        public void Retire(SpriteRenderer board, SpriteRenderer badge)
        {
            RetireCount++;
            if (board == null)
            {
                return;
            }

            // 판은 발(피벗)로, 딱지도 판의 발로 줄어든다: 본뜬 그림의 자리를 판의 발에 두고 그림만큼 옮겨 그린다.
            Vector3 feet = board.transform.position;
            StartGhost(board, feet);
            if (badge != null && badge.enabled && badge.gameObject.activeInHierarchy)
            {
                StartGhost(badge, feet);
            }

            StartBit(feet + Vector3.up * SignDustLift, _dust, Time.time, DustBit, SignDustSize);
        }

        /// <summary>플레이어 고양이가 그 점 쪽(왼쪽이나 오른쪽)을 보고 기쁨을 한 번 그린다. 입력과 걸음은 그대로다. 이 코드는 할당하지 않는다.</summary>
        public void Celebrate(Vector3 lookAt)
        {
            CelebrateCount++;
            if (_playerMover == null || _playerCat == null || !_playerCat.isActiveAndEnabled || _playerCat.IsAsleep)
            {
                return;
            }

            _playerMover.FaceToward(lookAt);
            _playerCat.Cheer();
        }

        // 덮개의 바탕: 제 차례까지 그대로 보이다가, 움직이지 않고 그 자리에서 사라진다 (먼지에 가려 있다).
        private void TickCovers(float now)
        {
            float seconds = _settings.RevealSwapSeconds;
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
                    continue;
                }

                if (progress >= 1f)
                {
                    Disable(cover);
                    continue;
                }

                cover.color = new Color(1f, 1f, 1f, 1f - progress);
            }
        }

        // 떠오르는 풀: 제 차례에 나타나 처음에 빨리 들리고 천천히 멎으며 사라진다.
        private void TickTufts(float now)
        {
            float seconds = _settings.RevealSeconds;
            float rise = _settings.RevealRise;
            for (int i = 0; i < _tufts.Length; i++)
            {
                SpriteRenderer tuft = _tufts[i];
                if (!tuft.enabled)
                {
                    continue;
                }

                float progress = (now - _tuftStarts[i]) / seconds;
                if (progress < 0f)
                {
                    continue;
                }

                if (progress >= 1f)
                {
                    Disable(tuft);
                    continue;
                }

                float eased = 1f - (1f - progress) * (1f - progress);
                tuft.transform.position = _tuftOrigins[i] + Vector3.up * (rise * eased);
                float scale = 1f - TuftShrink * eased;
                tuft.transform.localScale = new Vector3(scale, scale, 1f);
                tuft.color = new Color(1f, 1f, 1f, 1f - progress * progress);
            }
        }

        private void TickBits(float now)
        {
            float seconds = _settings.RevealSeconds;
            float rise = _settings.RevealRise;
            for (int i = 0; i < _bits.Length; i++)
            {
                SpriteRenderer bit = _bits[i];
                if (!bit.enabled)
                {
                    continue;
                }

                float elapsed = now - _bitStarts[i];
                if (elapsed < 0f)
                {
                    continue;
                }

                byte kind = _bitKinds[i];
                if (kind == CloudBit)
                {
                    TickCloud(bit, i, elapsed, seconds, rise);
                    continue;
                }

                float progress = elapsed / seconds;
                if (progress >= 1f)
                {
                    Disable(bit);
                    continue;
                }

                if (kind == SparkBit)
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

        // 칸을 덮는 먼지: 덮개가 바뀌기 직전에 피어 바뀌는 순간에 제 크기가 되고, 그 뒤로 조금 더 커지고 떠오르며 걷힌다.
        private void TickCloud(SpriteRenderer bit, int index, float elapsed, float seconds, float rise)
        {
            float size = _bitSizes[index];
            if (elapsed < CloudLeadSeconds)
            {
                float grown = elapsed / CloudLeadSeconds;
                float scale = (CloudStartScale + (1f - CloudStartScale) * grown) * size;
                bit.transform.position = _bitOrigins[index];
                bit.transform.localScale = new Vector3(scale, scale, 1f);
                bit.color = Color.white;
                return;
            }

            float progress = (elapsed - CloudLeadSeconds) / seconds;
            if (progress >= 1f)
            {
                Disable(bit);
                return;
            }

            float eased = 1f - (1f - progress) * (1f - progress);
            float cleared = (1f + CloudGrowth * eased) * size;
            bit.transform.position = _bitOrigins[index] + Vector3.up * (rise * DustRiseRatio * eased);
            bit.transform.localScale = new Vector3(cleared, cleared, 1f);
            bit.color = new Color(1f, 1f, 1f, 1f - progress * progress);
        }

        // 퇴장하는 표지판: 본뜬 그림이 발을 중심으로 처음에 천천히, 끝에 빨리 줄어든다.
        private void TickGhosts(float now)
        {
            float seconds = _settings.SignExitSeconds;
            for (int i = 0; i < _ghosts.Length; i++)
            {
                SpriteRenderer ghost = _ghosts[i];
                if (!ghost.enabled)
                {
                    continue;
                }

                float progress = (now - _ghostStarts[i]) / seconds;
                if (progress >= 1f)
                {
                    Disable(ghost);
                    continue;
                }

                float left = 1f - progress * progress;
                ghost.transform.parent.localScale = new Vector3(left, left, 1f);
            }
        }

        // 오는 동물마다: 문에서 크기 0 으로 시작해 제 크기를 조금 넘었다 돌아오며 (ease-out-back) 문 앞에 내려서고, 거기서 제 자리까지 고르게 여러 번 뛴다.
        // 높이는 뜀마다 반 사인이다 (CatAnimator.Nudge 와 같은 결). 기다리는 동안에도 프레임마다 크기 0 으로 그린다 (목장이 그 사이에 다시 그려도 미리 보이지 않는다).
        private void TickArrivals(float now)
        {
            float popSeconds = _settings.ArriveSeconds;
            float hopSeconds = _settings.ArriveHopSeconds;
            float hop = _settings.ArriveHop;
            for (int i = 0; i < _arrivals.Length; i++)
            {
                Animal animal = _arrivals[i];
                if (animal == null)
                {
                    continue;
                }

                Vector3 feet = _arrivalFeet[i];
                Vector3 door = _arrivalDoors[i];
                float elapsed = now - _arrivalStarts[i];
                if (elapsed < 0f)
                {
                    animal.PoseArrival(0f, door - feet);
                    continue;
                }

                // 프레임마다 정한다: 막 켜진 몸은 첫 프레임에 제 방향을 잡고 (CreatureBody.Start), 오는 중에 누르면 고양이를 본다.
                Vector3 front = door + Vector3.down * ArriveStepOut;
                animal.FaceAlong(feet.x - front.x);
                if (elapsed < popSeconds)
                {
                    float progress = elapsed / popSeconds;
                    float back = progress - 1f;
                    float size = 1f + (ArriveOvershoot + 1f) * back * back * back + ArriveOvershoot * back * back;
                    Vector3 at = Vector3.Lerp(door, front, progress) + Vector3.up * (hop * Mathf.Sin(progress * Mathf.PI));
                    animal.PoseArrival(size, at - feet);
                    continue;
                }

                int hops = _arrivalHops[i];
                float travelled = (elapsed - popSeconds) / (hops * hopSeconds);
                if (travelled >= 1f)
                {
                    animal.PoseArrival(1f, Vector2.zero);
                    animal.FaceHome();
                    _arrivals[i] = null;
                    _arrivingCount--;
                    continue;
                }

                float inHop = travelled * hops;
                inHop -= Mathf.Floor(inHop);
                Vector3 along = Vector3.Lerp(front, feet, travelled) + Vector3.up * (hop * Mathf.Sin(inHop * Mathf.PI));
                animal.PoseArrival(1f, along - feet);
            }
        }

        // 솟는 것마다: 제 차례까지 크기 0 으로 두고, 세로는 제 크기를 조금 넘었다 돌아오며 (ease-out-back) 가로는 좁게 시작해 고르게 제 폭이 된다.
        private void TickRaises(float now)
        {
            float seconds = _settings.RaiseSeconds;
            for (int i = 0; i < _raises.Length; i++)
            {
                Transform picture = _raises[i];
                if (picture == null)
                {
                    continue;
                }

                float progress = (now - _raiseStarts[i]) / seconds;
                if (progress < 0f)
                {
                    continue;
                }

                if (progress >= 1f)
                {
                    picture.localScale = Vector3.one;
                    _raises[i] = null;
                    _raisingCount--;
                    continue;
                }

                float back = progress - 1f;
                float tall = 1f + (ArriveOvershoot + 1f) * back * back * back + ArriveOvershoot * back * back;
                float wide = RaiseStartWidth + (1f - RaiseStartWidth) * (1f - back * back);
                picture.localScale = new Vector3(wide, Mathf.Max(0f, tall), 1f);
            }
        }

        // 그 자리(칸의 가운데)에 선 동물의 발밑 (거기서 feetY 위) 양옆의 작은 먼지 둘. 동물보다 작다.
        private void FootDust(Vector3 position, float feetY, float height, float delay)
        {
            float start = Time.time + delay;
            Vector3 ground = position + Vector3.up * feetY;
            Vector3 side = Vector3.right * (FootDustSide * height);
            StartBit(ground - side, _dust, start, DustBit, FootDustSize * height);
            StartBit(ground + side, _dust, start, DustBit, FootDustSize * height);
        }

        // 먼지나 반짝임 하나를 start 에 시작하게 건다. 그때까지는 보이지 않는다. size 는 그 조각의 배율이다.
        private void StartBit(Vector3 position, Sprite sprite, float start, byte kind, float size)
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
            if (kind == CloudBit)
            {
                int half = JitterSpan / 2;
                x += (index * JitterStepX % JitterSpan - half) * CloudJitter / half;
                y += (index * JitterStepY % JitterSpan - half) * CloudJitter / half;
                size *= 1f + (index * SizeStep % SizeSpan - SizeSpan / 2) * CloudSizeStep;
            }

            _bitOrigins[index] = new Vector3(x, y, bit.transform.position.z);
            _bitStarts[index] = start;
            _bitKinds[index] = kind;
            _bitSizes[index] = size;
            bit.sprite = sprite;
            bit.transform.SetPositionAndRotation(_bitOrigins[index], Quaternion.identity);
            bit.color = Color.clear;
            Enable(bit);
        }

        // 그 그림의 지금 모습을 본뜬다. 본뜬 그림은 feet 에 놓인 축(부모)의 자식이라, 축을 줄이면 그 점으로 줄어든다.
        private void StartGhost(SpriteRenderer source, Vector3 feet)
        {
            if (_ghosts.Length == 0)
            {
                return;
            }

            int index = _nextGhost;
            _nextGhost = (_nextGhost + 1) % _ghosts.Length;
            SpriteRenderer ghost = _ghosts[index];
            Transform pivot = ghost.transform.parent;
            pivot.position = new Vector3(feet.x, feet.y, pivot.position.z);
            pivot.localScale = Vector3.one;
            ghost.transform.position = source.transform.position;
            ghost.transform.localScale = source.transform.lossyScale;
            ghost.sprite = source.sprite;
            ghost.color = source.color;
            ghost.sortingOrder = source.sortingOrder;
            _ghostStarts[index] = Time.time;
            Enable(ghost);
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

        private void Disable(SpriteRenderer renderer)
        {
            renderer.enabled = false;
            _activeCount--;
        }

        // 지역 인스턴스가 바뀌었다. 옛 지역의 자리에 남은 조각을 새 지역에 그리지 않는다.
        private void OnRegionEntered(RegionEntered message)
        {
            HideAll();
        }

        private void HideAll()
        {
            HideEach(_covers);
            HideEach(_tufts);
            HideEach(_bits);
            HideEach(_ghosts);
            _activeCount = 0;

            // 오던 동물은 제 모습으로 돌려 둔다 (다시 켜질 때 반쯤 온 채로 남지 않는다).
            for (int i = 0; i < _arrivals.Length; i++)
            {
                if (_arrivals[i] != null)
                {
                    _arrivals[i].PoseArrival(1f, Vector2.zero);
                    _arrivals[i].FaceHome();
                    _arrivals[i] = null;
                }
            }

            _arrivingCount = 0;

            // 솟던 것도 제 크기로 돌려 둔다.
            for (int i = 0; i < _raises.Length; i++)
            {
                if (_raises[i] != null)
                {
                    _raises[i].localScale = Vector3.one;
                    _raises[i] = null;
                }
            }

            _raisingCount = 0;
        }

        private static void HideEach(SpriteRenderer[] renderers)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = false;
            }
        }
    }
}
