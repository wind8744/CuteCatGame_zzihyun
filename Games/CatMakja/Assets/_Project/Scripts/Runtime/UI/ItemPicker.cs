using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 대진 카드에서 가져갈 소품 하나를 고른다 (허브 §8). 배열의 자리는 ItemKind 의 번호 − 1 이다.
    /// 고른 것은 경기가 기억하고, 여기서는 프레임의 값을 그리기만 한다.
    /// </summary>
    public sealed class ItemPicker : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons = Array.Empty<Button>();
        [SerializeField] private Image[] _plates = Array.Empty<Image>();
        [SerializeField] private CanvasGroup[] _notes = Array.Empty<CanvasGroup>();
        [SerializeField] private RectTransform _pointer;

        // 상대마다 차려 둔 팀에서 내 고양이가 든 소품
        [SerializeField] private Image[] _mine = Array.Empty<Image>();
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();

        // 저절로 시작하기까지 남은 시간
        [SerializeField] private Image _timer;
        [SerializeField] private CanvasGroup _startHint;

        [Header("Feel")]
        [SerializeField] private Color _plainColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.white;
        [SerializeField] private float _pickedScale = 1.1f;

        private EventBus _bus;
        private UnityAction[] _picks;
        private ItemKind _shown;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _picks = new UnityAction[_buttons.Length];
            for (int i = 0; i < _picks.Length; i++)
            {
                var kind = (ItemKind)(i + 1);
                _picks[i] = () => _bus.Publish(new ItemPicked(kind));
            }
        }

        private void OnEnable()
        {
            _shown = ItemKind.None;
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.AddListener(_picks[i]);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.RemoveListener(_picks[i]);
        }

        private void Show(ItemKind kind)
        {
            _shown = kind;
            int picked = (int)kind - 1;
            for (int i = 0; i < _buttons.Length; i++)
            {
                bool isPicked = i == picked;
                _plates[i].color = isPicked ? _pickedColor : _plainColor;
                _buttons[i].transform.localScale = Vector3.one * (isPicked ? _pickedScale : 1f);
                _notes[i].alpha = isPicked ? 1f : 0f;
            }

            // 색을 못 봐도 고른 것이 보이게 화살이 가리킨다
            _pointer.SetParent(_buttons[picked].transform, false);
            foreach (Image mine in _mine) mine.sprite = _icons[picked];
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            if (frame.Item != ItemKind.None && frame.Item != _shown) Show(frame.Item);
            _timer.fillAmount = frame.CardLeft;
            _startHint.alpha = frame.CanSkip ? 1f : 0f;
        }
    }
}
