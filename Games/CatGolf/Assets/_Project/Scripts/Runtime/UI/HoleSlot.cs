using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>규칙서의 홀 한 칸: 번호, 작은 배치 그림, 가장 적은 타수, 도장 셋. 잠긴 칸은 눌러도 조용히 고개만 젓는다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class HoleSlot : MonoBehaviour
    {
        private const float NodTime = 0.36f;
        private const float NodDistance = 5f;
        private const float NodTurns = 2.5f;
        private const float LockedAlpha = 0.35f;

        [SerializeField] private Image _plate;
        [SerializeField] private Sprite _open;
        [SerializeField] private Sprite _now;
        [SerializeField] private Sprite _locked;
        [Tooltip("Shakes when a locked hole is pressed.")]
        [SerializeField] private RectTransform _body;
        [SerializeField] private Image _map;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private TMP_Text _best;
        [SerializeField] private StampSlot[] _stamps = Array.Empty<StampSlot>();

        private Button _button;
        private float _nodLeft;

        public event Action<HoleSlot> Pressed;

        public int Number { get; private set; }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
            _nodLeft = 0f;
            Draw();
        }

        private void Update()
        {
            if (_nodLeft <= 0f) return;
            _nodLeft = Mathf.Max(0f, _nodLeft - Time.unscaledDeltaTime);
            Draw();
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        /// <param name="isOpen">할 수 있는 홀이다.</param>
        /// <param name="isNow">이어서 할 홀이다.</param>
        public void Show(int number, HoleMark mark, bool isOpen, bool isNow, Sprite map)
        {
            Number = number;
            _plate.sprite = !isOpen ? _locked : isNow ? _now : _open;
            _map.sprite = map;
            Color color = _map.color;
            color.a = isOpen ? 1f : LockedAlpha;
            _map.color = color;
            _lock.SetActive(!isOpen);
            _number.text = number.ToString();
            _best.gameObject.SetActive(mark.IsHoled);
            _best.text = mark.BestStrokes.ToString();
            _stamps[(int)StampKind.Trick].SetTarget(HoleNumbers.BestStrokesOf(number));
            for (int i = 0; i < _stamps.Length; i++) _stamps[i].Show(mark.Has((StampKind)i));
        }

        /// <summary>고개를 젓는다.</summary>
        public void Nod()
        {
            _nodLeft = NodTime;
        }

        private void Draw()
        {
            float left = _nodLeft / NodTime;
            _body.anchoredPosition = new Vector2(Mathf.Sin(left * NodTurns * 2f * Mathf.PI) * NodDistance * left, 0f);
        }

        private void OnClicked()
        {
            Pressed?.Invoke(this);
        }
    }
}
