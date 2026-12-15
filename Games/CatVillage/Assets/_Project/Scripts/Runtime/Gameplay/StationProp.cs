using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 설비 하나가 월드에 선 모습 (M11b). Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리, 그림, 칸의 점은 AtelierController 가 정한다.
    /// 켜져 있는 동안만 동작의 대상으로 찾아진다. 할 일은 그때그때 주인에게 묻는다: 다 된 것이 있으면 꺼내기 (Collect), 없고 빈 칸이 있으면 넣기 (Load), 둘 다 아니면 없다.
    /// 그림 위의 점이 칸을 말한다 (숫자와 남은 시간은 적지 않는다): 다 된 칸은 큰 초록 점, 익는 칸은 노란 점, 빈 칸은 빈 고리다. 왼쪽부터 다 됨, 익는 중, 빔의 순서다.
    /// 프레임마다 도는 메시지가 없다. 점은 주인이 바뀐 때에만 다시 그린다.
    /// </summary>
    public sealed class StationProp : Interactable
    {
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
        [SerializeField] private Sprite _dotEmpty;
        [SerializeField] private Sprite _dotBusy;
        [SerializeField] private Sprite _dotReady;
        [Tooltip("World units from one dot to the next.")]
        [SerializeField, Min(0.01f)] private float _dotSpacing = 0.26f;
        [Tooltip("World units from the top of the picture to the middle of the dots.")]
        [SerializeField] private float _dotLift = 0.14f;
        [Tooltip("World size of the plate around one dot: its height, and the width it has beyond the dots.")]
        [SerializeField] private Vector2 _platePadding = new Vector2(0.12f, 0.32f);

        private int _shownDots;
        private int _shownReady;
        private int _shownBusy;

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
            Sprite picture = _sprite.sprite;
            float top = picture != null ? picture.bounds.max.y : 0f;
            float y = top + _dotLift;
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
                dot.transform.localPosition = new Vector3(left + i * _dotSpacing, y, 0f);
            }

            if (count > 0)
            {
                _plate.transform.localPosition = new Vector3(0f, y, 0f);
                _plate.size = new Vector2(count * _dotSpacing + _platePadding.x, _platePadding.y);
            }
        }
    }
}
