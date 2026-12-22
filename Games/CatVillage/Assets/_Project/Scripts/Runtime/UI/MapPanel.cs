using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 지도 창 (M10c S6). 지역 카드와 그 사이의 길은 빌더가 놓고, 이 창은 띄울 때마다 "여기" 표시, 잠김, 얼굴만 바꾼다.
    /// 카드를 누르면 그 카드의 번호로 닫히고, Close 나 바깥(Blocker)이나 지금 지역의 카드를 누르면 NoCard 로 닫힌다. 잠긴 카드는 눌리지 않는다.
    /// 얼굴은 선 자세 그림을 동그란 틀 안에 머리만 보이게 놓는다 (머리의 자리는 그림마다의 데이터다). 글자는 전부 씬의 라벨이다.
    /// 잠긴 카드로 가는 길은 옅게 그린다 (M10c R2).
    /// Game 에서 MapController 가 ShowAsync 로 띄운다 (시계가 멈춘 독점 흐름).
    /// </summary>
    public sealed class MapPanel : MonoBehaviour
    {
        /// <summary>고른 카드가 없다 (Close, 지금 지역의 카드).</summary>
        public const int NoCard = -1;

        [SerializeField] private GameObject _content;
        [SerializeField] private Button _closeButton;
        [Tooltip("The full-screen blocker behind the window. Tapping it closes the map like Close.")]
        [SerializeField] private Button _blockerButton;
        [SerializeField] private Button[] _cards;
        [SerializeField] private GameObject[] _hereMarks;
        [SerializeField] private GameObject[] _lockMarks;
        [Tooltip("The cat image inside the round face frame of each card's here mark. Same order as Cards.")]
        [SerializeField] private Image[] _playerFaces;
        [Tooltip("Face frames of the residents, card by card: card * Faces Per Card + slot.")]
        [SerializeField] private GameObject[] _residentFrames;
        [Tooltip("The cat image inside each resident face frame. Same order as Resident Frames.")]
        [SerializeField] private Image[] _residentFaces;
        [SerializeField, Min(1)] private int _facesPerCard = 1;
        [Tooltip("Color of a face whose resident is indoors.")]
        [SerializeField] private Color _indoorColor = new Color(1f, 1f, 1f, 0.45f);
        [Tooltip("The roads between cards.")]
        [SerializeField] private Image[] _paths;
        [Tooltip("The two card numbers each road joins: road * 2 and road * 2 + 1.")]
        [SerializeField] private int[] _pathEnds;
        [SerializeField] private Color _pathColor = Color.white;
        [Tooltip("Color of a road that leads to a locked card.")]
        [SerializeField] private Color _lockedPathColor = new Color(1f, 1f, 1f, 0.35f);

        private UnityAction[] _cardActions;
        private bool[] _isHere;
        private bool[] _isLocked;
        private bool _isOpen;
        private int _picked = NoCard;

        /// <summary>창이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>카드의 수.</summary>
        public int CardCount => _cards.Length;

        /// <summary>카드 하나에 놓을 수 있는 주민 얼굴의 수.</summary>
        public int FacesPerCard => _facesPerCard;

        /// <summary>카드 사이 길의 수.</summary>
        public int PathCount => _paths == null ? 0 : _paths.Length;

        private void Awake()
        {
            int count = _cards.Length;
            _cardActions = new UnityAction[count];
            _isHere = new bool[count];
            _isLocked = new bool[count];
            for (int i = 0; i < count; i++)
            {
                // 핸들러는 여기서 한 번만 만든다. 람다가 루프 변수가 아니라 이 카드의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _cardActions[i] = () => OnCardClicked(index);
            }
        }

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(OnCloseButtonClicked);
            if (_blockerButton != null)
            {
                _blockerButton.onClick.AddListener(OnCloseButtonClicked);
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].onClick.AddListener(_cardActions[i]);
            }
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            if (_blockerButton != null)
            {
                _blockerButton.onClick.RemoveListener(OnCloseButtonClicked);
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].onClick.RemoveListener(_cardActions[i]);
            }
        }

        /// <summary>그 카드가 지금 지역인지(여기 표시)와 잠겼는지(회색, 자물쇠, 안내, 눌리지 않음)를 정한다.</summary>
        public void SetCard(int card, bool isHere, bool isLocked)
        {
            _isHere[card] = isHere;
            _isLocked[card] = isLocked;
            _hereMarks[card].SetActive(isHere);
            _lockMarks[card].SetActive(isLocked);
            _cards[card].interactable = !isLocked;
            RefreshPaths();
        }

        /// <summary>그 길이 잠긴 카드로 이어져 옅게 그려지면 true.</summary>
        public bool IsPathFaint(int path)
        {
            return IsLockedEnd(path);
        }

        /// <summary>"여기" 표시의 얼굴을 그 그림과 머리 자리로 바꾼다 (카드마다 같은 얼굴).</summary>
        public void SetPlayerFace(Sprite stand, Rect face)
        {
            for (int i = 0; i < _playerFaces.Length; i++)
            {
                PlaceFace(_playerFaces[i], stand, face);
            }
        }

        /// <summary>모든 카드의 주민 얼굴을 끈다.</summary>
        public void ClearResidentFaces()
        {
            for (int i = 0; i < _residentFrames.Length; i++)
            {
                _residentFrames[i].SetActive(false);
            }
        }

        /// <summary>그 카드의 slot 번째 주민 얼굴을 켠다. 집 안이면 흐리게 그린다. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public void SetResidentFace(int card, int slot, Sprite stand, Rect face, bool isIndoors)
        {
            if (slot < 0 || slot >= _facesPerCard)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            int index = card * _facesPerCard + slot;
            _residentFrames[index].SetActive(true);
            Image image = _residentFaces[index];
            PlaceFace(image, stand, face);
            image.color = isIndoors ? _indoorColor : Color.white;
        }

        /// <summary>
        /// 창을 띄우고 닫힐 때까지 기다린다. 고른 카드의 번호를, 고르지 않고 닫혔으면 NoCard 를 돌려준다.
        /// 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 창을 끈다.
        /// </summary>
        public async Awaitable<int> ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("지도 창이 이미 떠 있다: " + name);
            }

            _picked = NoCard;
            _isOpen = true;
            _content.SetActive(true);
            WindowAnnouncer.Opened();
            try
            {
                while (_isOpen)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }

                return _picked;
            }
            finally
            {
                _isOpen = false;
                if (this != null)
                {
                    _content.SetActive(false);
                    WindowAnnouncer.Closed();
                }
            }
        }

        // 길마다 한쪽 끝이 잠긴 카드면 옅은 색, 아니면 보통 색.
        private void RefreshPaths()
        {
            for (int i = 0; i < PathCount; i++)
            {
                _paths[i].color = IsLockedEnd(i) ? _lockedPathColor : _pathColor;
            }
        }

        private bool IsLockedEnd(int path)
        {
            return _isLocked[_pathEnds[path * 2]] || _isLocked[_pathEnds[path * 2 + 1]];
        }

        // 머리의 사각형이 틀(부모)을 꽉 채우게 그림을 키우고, 머리의 가운데를 틀의 가운데에 둔다. 틀이 동그란 마스크라 머리만 보인다.
        private static void PlaceFace(Image image, Sprite stand, Rect face)
        {
            image.sprite = stand;
            if (face.width <= 0f || face.height <= 0f)
            {
                face = new Rect(0f, 0f, 1f, 1f);
            }

            RectTransform rect = image.rectTransform;
            Vector2 frame = ((RectTransform)rect.parent).rect.size;
            var middle = new Vector2(0.5f, 0.5f);
            rect.anchorMin = middle;
            rect.anchorMax = middle;
            rect.pivot = face.center;
            rect.sizeDelta = new Vector2(frame.x / face.width, frame.y / face.height);
            rect.anchoredPosition = Vector2.zero;
        }

        // 지금 지역의 카드는 건너뛸 곳이 아니라 닫기다. 잠긴 카드는 버튼이 꺼져 있어 여기 오지 않지만 한 번 더 막는다.
        private void OnCardClicked(int index)
        {
            if (!_isOpen || _isLocked[index])
            {
                return;
            }

            _picked = _isHere[index] ? NoCard : index;
            _isOpen = false;
            if (_picked != NoCard && Services.TryGet(out EventBus bus))
            {
                bus.Publish(new MapRegionPicked());
            }
        }

        private void OnCloseButtonClicked()
        {
            _picked = NoCard;
            _isOpen = false;
        }
    }
}
