using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 설비 하나가 월드에 선 모습 (M11b). Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리, 그림, 칸의 점은 AtelierController 가 정한다.
    /// 켜져 있는 동안만 동작의 대상으로 찾아진다. 할 일은 그때그때 주인에게 묻는다: 다 된 것이 있으면 꺼내기 (Collect), 없고 빈 칸이 있으면 넣기 (Load), 둘 다 아니면 없다.
    /// 그림 위의 점이 칸을 말한다 (숫자와 남은 시간은 적지 않는다). 색을 못 가려도 모양으로 갈린다: 다 된 칸은 체크가 든 큰 초록 점, 익는 칸은 반이 찬 노란 점,
    /// 빈 칸은 빈 고리다. 왼쪽부터 다 됨, 익는 중, 빔의 순서다. 점은 주인이 바뀐 때에만 다시 그린다.
    /// 다 된 것이 하나라도 있으면 판에 밝은 테가 둘리고 판과 점이 가끔 통통 뛴다 (표지판의 딱지와 같은 뜀, S16). 넣거나 꺼내면 그림이 한 번 눌렸다 편다 (Bump).
    /// Update 는 이 둘의 자리와 크기만 옮기고 할당하지 않는다.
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
        [Tooltip("Dark pill behind the slot dots. Sliced: resized to the number of dots.")]
        [SerializeField] private SpriteRenderer _plate;
        [Tooltip("One renderer per slot the station can ever have. Extra ones stay off.")]
        [SerializeField] private SpriteRenderer[] _dots = new SpriteRenderer[0];
        [Tooltip("The plate while nothing is ready.")]
        [SerializeField] private Sprite _plateIdle;
        [Tooltip("The plate with a bright rim, shown while at least one slot is ready.")]
        [SerializeField] private Sprite _plateReady;
        [SerializeField] private Sprite _dotEmpty;
        [SerializeField] private Sprite _dotBusy;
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

        private int _shownDots;
        private int _shownReady;
        private int _shownBusy;
        private float _rowHeight;
        private float _bumpStart;
        private bool _isBumping;

        /// <summary>그림 (대상 표시의 꺾쇠가 이 범위를 감싼다. 점은 넣지 않는다).</summary>
        public override SpriteRenderer Picture => _sprite;

        /// <summary>동작 버튼의 할 일. 주인이 지금의 칸으로 답한다 (할당 없음).</summary>
        public override ActionKind ActionKind => _atelier.GetAction(_index);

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

        /// <summary>다 된 것이 있어 판이 밝은 테의 것이면 true.</summary>
        public bool IsCalling => _plate.enabled && _plate.sprite == _plateReady;

        private void OnDisable()
        {
            StopBump();
            PlaceRow(0f);
        }

        // 다 된 것이 있는 동안 판과 점이 주기마다 한 번, 두 번 통통 뛰고, 넣거나 꺼낸 뒤에는 그림이 눌렸다 편다. 자리와 크기만 옮긴다 (할당 없음).
        private void Update()
        {
            if (_shownReady > 0)
            {
                PlaceRow(FindHop(Time.time - _index * HopStagger));
            }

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
        /// 칸보다 많이 든 것은 보이는 칸까지만 그린다 (다 된 것이 먼저다). 점의 렌더러보다 칸이 많으면 렌더러의 수까지만 그린다. 할당이 없다.
        /// </summary>
        public void Paint(int capacity, int ready, int busy)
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
                dot.sprite = i < _shownReady ? _dotReady : (i < _shownReady + _shownBusy ? _dotBusy : _dotEmpty);
                dot.transform.localPosition = new Vector3(left + i * _dotSpacing, _rowHeight, 0f);
            }

            if (count > 0)
            {
                _plate.transform.localPosition = new Vector3(0f, _rowHeight, 0f);
                _plate.size = new Vector2(count * _dotSpacing + _platePadding.x, _platePadding.y);
            }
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

        // 판과 보이는 점을 쉬는 자리에서 lift 만큼 띄운다.
        private void PlaceRow(float lift)
        {
            float y = _rowHeight + lift;
            Transform plate = _plate.transform;
            plate.localPosition = new Vector3(plate.localPosition.x, y, 0f);
            for (int i = 0; i < _shownDots; i++)
            {
                Transform dot = _dots[i].transform;
                dot.localPosition = new Vector3(dot.localPosition.x, y, 0f);
            }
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
