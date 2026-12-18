using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 설비 하나가 월드에 선 모습 (M11b). Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리, 그림, 칸의 점은 AtelierController 가 정한다.
    /// 켜져 있는 동안만 동작의 대상으로 찾아진다. 할 일은 그때그때 주인에게 묻는다: 다 된 것이 있으면 꺼내기 (Collect), 없고 빈 칸이 있으면 넣기 (Load), 둘 다 아니면 없다.
    /// 그림 위의 점이 칸을 말한다 (숫자와 남은 시간은 적지 않는다). 색을 못 가려도 모양으로 갈린다: 다 된 칸은 체크가 든 큰 초록 점, 익는 칸은 아래가 찬 호박색 점,
    /// 빈 칸은 빈 고리다. 왼쪽부터 다 됨, 익는 중, 빔의 순서다. 익는 점은 밤이 지날수록 더 찬 그림이 된다 (밤이 여럿인 설비, S18). 점은 주인이 바뀐 때에만 다시 그린다.
    /// 다 된 것이 하나라도 있으면 판에 짙은 테가 둘리고 판과 점이 가끔 통통 뛴다 (표지판의 딱지와 같은 뜀, S16). 넣거나 꺼내면 그림이 한 번 눌렸다 편다 (Bump).
    /// 판과 점 (Row) 은 설비의 그림과 따로 제 높이로 앞뒤가 가려진다: 설비 뒤 (위 칸) 에 선 몸을 덮지 않는다. 그 몸이 내 고양이면 판이 귀 위로 비켜 뜬다 (S18):
    /// 월드의 표시는 고양이의 얼굴을 덮지 않고, 고양이의 머리 뒤로 숨지도 않는다.
    /// Update 는 이 자리와 크기만 옮기고 할당하지 않는다.
    /// </summary>
    public sealed class StationProp : Interactable
    {
        // 판과 점은 한 번에 두 번 통통 뛴다. 둘째 뜀은 첫째의 이 비율만큼만 뜬다 (표지판의 딱지와 같다).
        private const float HopCount = 2f;
        private const float SecondHopRatio = 0.55f;

        // 이웃한 설비가 한꺼번에 뛰지 않고 차례로 뛰게, 설비의 번호마다 이만큼(초) 늦춘다.
        private const float HopStagger = 0.16f;

        // 눌릴 때 가로로 퍼지는 몫 (세로로 눌린 만큼에 대한 비율).
        private const float BumpWidthRatio = 0.6f;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 참조는 빌더가 넣어 둔다.
        [SerializeField] private AtelierController _atelier;
        [SerializeField] private int _index;
        [Tooltip("Root of everything drawn (the picture, the plate and the dots). Its origin is the station's feet. The build cue scales it.")]
        [SerializeField] private Transform _pictureRoot;
        [SerializeField] private SpriteRenderer _sprite;
        [Tooltip("Root of the plate and the dots. Sorted on its own, by its own height: a cat standing behind the station is drawn over it, never under it.")]
        [SerializeField] private Transform _row;
        [Tooltip("Cream pill behind the slot dots. Sliced: resized to the number of dots.")]
        [SerializeField] private SpriteRenderer _plate;
        [Tooltip("One renderer per slot the station can ever have. Extra ones stay off.")]
        [SerializeField] private SpriteRenderer[] _dots = new SpriteRenderer[0];
        [Tooltip("The plate while nothing is ready.")]
        [SerializeField] private Sprite _plateIdle;
        [Tooltip("The plate with a dark, thick rim, shown while at least one slot is ready.")]
        [SerializeField] private Sprite _plateReady;
        [SerializeField] private Sprite _dotEmpty;
        [Tooltip("The busy dot, from the least filled picture to the most filled. A slot shows the one nearest to its share of nights gone.")]
        [SerializeField] private Sprite[] _dotBusySteps = new Sprite[0];
        [SerializeField] private Sprite _dotReady;
        [Tooltip("World units from one dot to the next.")]
        [SerializeField, Min(0.01f)] private float _dotSpacing = 0.26f;
        [Tooltip("World units from the top of the picture to the middle of the dots.")]
        [SerializeField] private float _dotLift = 0.14f;
        [Tooltip("World size of the plate around one dot: its height, and the width it has beyond the dots.")]
        [SerializeField] private Vector2 _platePadding = new Vector2(0.12f, 0.32f);

        [Tooltip("Where the hop of the ready plate comes from: the same height, length and period as the badge on the expansion signs.")]
        [SerializeField] private ExpansionSettings _settings;
        [Tooltip("Seconds the picture takes to squash and spring back when something goes in or comes out.")]
        [SerializeField, Min(0.01f)] private float _bumpSeconds = 0.26f;
        [Tooltip("How far the picture squashes, as a share of its height.")]
        [SerializeField, Range(0f, 0.5f)] private float _bumpAmount = 0.12f;

        [Tooltip("The cat the row makes way for (its feet). While it stands behind the station, in the row's place, the row floats above its ears.")]
        [SerializeField] private Transform _avoid;
        [Tooltip("World units from that cat's feet to the tips of its ears.")]
        [SerializeField, Min(0f)] private float _avoidHeight = 0.7f;
        [Tooltip("Half the world width of that cat.")]
        [SerializeField, Min(0f)] private float _avoidHalfWidth = 0.3f;
        [Tooltip("World units kept between the cat's ears and the plate.")]
        [SerializeField, Min(0f)] private float _avoidGap = 0.1f;
        [Tooltip("World units per second the row moves aside and back (real time: it settles while the game is paused too).")]
        [SerializeField, Min(0.01f)] private float _avoidSpeed = 6f;

        private int _shownDots;
        private int _shownReady;
        private int _shownBusy;
        private float _rowHeight;
        private float _lift;
        private bool _hasSettled;
        private float _bumpStart;
        private bool _isBumping;

        /// <summary>그림 (대상 표시의 꺾쇠가 이 범위를 감싼다. 점은 넣지 않는다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>동작 버튼의 할 일. 주인이 지금의 칸으로 답한다 (할당 없음).</summary>
        public override ActionKind ActionKind => _atelier.GetAction(_index);

        /// <summary>지금 누르면 가방의 재료 하나가 들어가는가 (넣기가 할 일이고 그 재료가 가방에 있다). 누른 채 이어 넣기가 묻는다. 할당 없음.</summary>
        public bool CanLoad => _atelier.CanLoad(_index);

        /// <summary>그리는 것 전부의 뿌리 (원점이 발). 짓는 연출이 이것의 크기를 바꾼다.</summary>
        public Transform PictureRoot => _pictureRoot;

        /// <summary>지금 보이는 점의 수 (그 설비의 칸의 수).</summary>
        public int ShownDots => _shownDots;

        /// <summary>지금 다 됨으로 보이는 점의 수.</summary>
        public int ShownReady => _shownReady;

        /// <summary>지금 익는 중으로 보이는 점의 수.</summary>
        public int ShownBusy => _shownBusy;

        /// <summary>넣거나 꺼내어 그림이 눌렸다 펴지는 중이면 true.</summary>
        public bool IsBumping => _isBumping;

        /// <summary>다 된 것이 있어 판이 짙은 테의 것이면 true.</summary>
        public bool IsCalling => _plate.enabled && _plate.sprite == _plateReady;

        /// <summary>판과 점의 뿌리 (판의 가운데가 원점). 제 높이로 앞뒤가 가려진다.</summary>
        public Transform Row => _row;

        /// <summary>판과 점이 고양이를 비켜 쉬는 자리보다 떠 있는 높이 (월드 단위). 비킬 고양이가 없으면 0.</summary>
        public float Lift => _lift;

        /// <summary>판과 점이 비키거나 돌아오는 중이면 true.</summary>
        public bool IsMakingWay => !_hasSettled || !Mathf.Approximately(_lift, FindLift());

        private void OnDisable()
        {
            StopBump();
            _lift = 0f;
            _hasSettled = false;
            PlaceRow(0f);
        }

        // 판과 점이 뒤에 선 고양이를 비켜 뜨고, 다 된 것이 있는 동안 주기마다 한 번, 두 번 통통 뛰고, 넣거나 꺼낸 뒤에는 그림이 눌렸다 편다.
        // 자리와 크기만 옮긴다 (할당 없음). 비키는 것은 실제 시간으로 움직인다: 창이 떠 게임이 멈춘 동안에도 제자리를 찾는다.
        private void Update()
        {
            float lift = FindLift();
            if (!_hasSettled)
            {
                // 막 켜졌다: 미끄러지지 않고 그 자리에서 시작한다.
                _lift = lift;
                _hasSettled = true;
            }
            else if (!Mathf.Approximately(_lift, lift))
            {
                _lift = Mathf.MoveTowards(_lift, lift, _avoidSpeed * Time.unscaledDeltaTime);
            }

            PlaceRow(_lift + (_shownReady > 0 ? FindHop(Time.time - _index * HopStagger) : 0f));
            if (_isBumping)
            {
                TickBump();
            }
        }

        public override void Interact()
        {
            _atelier.Use(_index);
        }

        /// <summary>그 자리 (설비의 발) 에 그 그림으로 켠다. 동작은 그 자리가 든 칸으로 찾고, 꺾쇠는 그 그림 (Picture) 을 감싼다.</summary>
        public void Show(Vector3 position, Sprite sprite)
        {
            transform.position = position;
            _sprite.sprite = sprite;
            _hasSettled = false;
            gameObject.SetActive(true);
        }

        /// <summary>끈다 (그 단계에 아직 없는 설비거나, 공방이 없거나, 그 지역을 떠났다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>그림이 발을 딛고 한 번 눌렸다 편다 (넣거나 꺼낸 순간). 점과 판은 그대로다. 짓는 연출의 크기 (PictureRoot) 와 겹쳐도 된다. 할당이 없다.</summary>
        public void Bump()
        {
            _bumpStart = Time.time;
            _isBumping = true;
        }

        /// <summary>
        /// 칸의 점을 다시 그린다: 칸이 capacity 개이고 그 가운데 ready 개가 다 됐고 busy 개가 익는 중이다 (왼쪽부터 다 됨, 익는 중, 빔).
        /// 칸보다 많이 든 것은 보이는 칸까지만 그린다 (다 된 것이 먼저다). 점의 렌더러보다 칸이 많으면 렌더러의 수까지만 그린다.
        /// 익는 점의 그림은 지난 밤의 몫이다: nights 는 그 설비가 익히는 밤의 수, nightsLeft 의 i 번째는 왼쪽에서 i 번째 익는 칸의 남은 밤의 수다
        /// (null 이거나 모자라면 막 넣은 것으로 그린다). 숫자는 적지 않는다: 밤이 하나인 설비는 늘 반이고, 둘인 설비는 넣은 날 조금, 다음 날 거의 찬다.
        /// 할당이 없다.
        /// </summary>
        public void Paint(int capacity, int ready, int busy, int nights, int[] nightsLeft)
        {
            int count = Mathf.Clamp(capacity, 0, _dots.Length);
            _shownDots = count;
            _shownReady = Mathf.Clamp(ready, 0, count);
            _shownBusy = Mathf.Clamp(busy, 0, count - _shownReady);
            _plate.enabled = count > 0;
            _plate.sprite = _shownReady > 0 ? _plateReady : _plateIdle;
            Sprite picture = _sprite.sprite;
            float top = picture != null ? picture.bounds.max.y : 0f;
            _rowHeight = top + _dotLift;
            float left = -(count - 1) * 0.5f * _dotSpacing;
            for (int i = 0; i < _dots.Length; i++)
            {
                SpriteRenderer dot = _dots[i];
                if (i >= count)
                {
                    dot.enabled = false;
                    continue;
                }

                dot.enabled = true;
                dot.sprite = FindDotSprite(i, nights, nightsLeft);
                dot.transform.localPosition = new Vector3(left + i * _dotSpacing, 0f, 0f);
            }

            if (count > 0)
            {
                _plate.size = new Vector2(count * _dotSpacing + _platePadding.x, _platePadding.y);
            }

            PlaceRow(_lift);
        }

        // 왼쪽에서 i 번째 점의 그림.
        private Sprite FindDotSprite(int i, int nights, int[] nightsLeft)
        {
            if (i < _shownReady)
            {
                return _dotReady;
            }

            int busy = i - _shownReady;
            if (busy >= _shownBusy)
            {
                return _dotEmpty;
            }

            // 넣은 날이 첫 걸음이고 밤마다 한 걸음이다: 밤이 n 인 설비의 걸음 k (1..n) 는 k / (n + 1) 만큼 찬 그림에 가장 가까운 것을 쓴다.
            int total = Mathf.Max(nights, 1);
            int left = nightsLeft != null && busy < nightsLeft.Length ? Mathf.Clamp(nightsLeft[busy], 1, total) : total;
            int steps = _dotBusySteps.Length;
            int step = Mathf.RoundToInt((total - left + 1) * (steps + 1) / (float)(total + 1)) - 1;
            return _dotBusySteps[Mathf.Clamp(step, 0, steps - 1)];
        }

        // 판과 점이 쉬는 자리보다 떠야 하는 높이 (월드 단위): 비킬 고양이가 설비 뒤에서 판의 자리에 걸쳐 섰으면 그 귀 위까지, 아니면 0.
        private float FindLift()
        {
            if (_avoid == null || _shownDots == 0 || !_avoid.gameObject.activeInHierarchy)
            {
                return 0f;
            }

            Vector3 feet = transform.position;
            Vector3 body = _avoid.position;
            if (Mathf.Abs(body.x - feet.x) >= _plate.size.x * 0.5f + _avoidHalfWidth)
            {
                return 0f;
            }

            // 발이 판의 위를 지난 몸과, 귀가 판의 아래에 닿지 않는 몸은 판과 겹치지 않는다: 그대로 둔다.
            float rest = feet.y + _rowHeight;
            float half = _platePadding.y * 0.5f;
            float clear = body.y + _avoidHeight + _avoidGap + half;
            return body.y < rest + half && clear > rest ? clear - rest : 0f;
        }

        // 그 시각의 뜀의 높이 (월드 단위). 쉬는 동안은 0.
        private float FindHop(float time)
        {
            float phase = Mathf.Repeat(time, _settings.BadgeHopPeriod) / _settings.BadgeHopSeconds;
            if (phase >= 1f)
            {
                return 0f;
            }

            float hop = phase * HopCount;
            float height = hop < 1f ? 1f : SecondHopRatio;
            return _settings.BadgeHopHeight * height * Mathf.Sin((hop - Mathf.Floor(hop)) * Mathf.PI);
        }

        // 판과 점을 쉬는 자리에서 lift 만큼 띄운다.
        private void PlaceRow(float lift)
        {
            _row.localPosition = new Vector3(0f, _rowHeight + lift, 0f);
        }

        // 먼저 눌리고 (세로가 줄고 가로가 퍼진다) 제 키를 조금 넘었다 잦아든다.
        private void TickBump()
        {
            float progress = (Time.time - _bumpStart) / _bumpSeconds;
            if (progress >= 1f)
            {
                StopBump();
                return;
            }

            float squash = _bumpAmount * Mathf.Sin(progress * Mathf.PI * 2f) * (1f - progress);
            _sprite.transform.localScale = new Vector3(1f + squash * BumpWidthRatio, 1f - squash, 1f);
        }

        private void StopBump()
        {
            _isBumping = false;
            _sprite.transform.localScale = Vector3.one;
        }
    }
}
