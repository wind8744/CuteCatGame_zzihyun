using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 대진 카드에서 가져갈 소품 하나를 고른다 (허브 §8). 배열의 자리는 ItemKind 의 번호 − 1 이다.
    /// 고른 것은 경기가 기억하고, 여기서는 프레임의 값을 그리기만 한다. 아직 못 얻은 소품은 자물쇠가 걸려 있고, 누르면 어떻게 얻는지 알려 준다.
    /// </summary>
    public sealed class ItemPicker : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons = Array.Empty<Button>();
        [SerializeField] private Image[] _plates = Array.Empty<Image>();
        [SerializeField] private CanvasGroup[] _notes = Array.Empty<CanvasGroup>();
        [SerializeField] private RectTransform _pointer;
        [SerializeField] private Image[] _pictures = Array.Empty<Image>();
        [SerializeField] private GameObject[] _locks = Array.Empty<GameObject>();
        [SerializeField] private CanvasGroup _lockedNote;

        // 카드에 선 내 고양이가 든 소품
        [SerializeField] private Image _mine;
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();

        // 저절로 시작하기까지 남은 시간
        [SerializeField] private Image _timer;
        [SerializeField] private CanvasGroup _startHint;
        [SerializeField] private AudioSetAsset _audio;

        [Header("Feel")]
        [SerializeField] private Color _plainColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.white;
        [SerializeField] private float _pickedScale = 1.1f;
        [SerializeField] private Color _lockedColor = new Color(1f, 1f, 1f, 0.35f);

        private EventBus _bus;
        private UnityAction[] _picks;
        private ItemKind _shown;
        private int _locked;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _picks = new UnityAction[_buttons.Length];
            for (int i = 0; i < _picks.Length; i++)
            {
                var kind = (ItemKind)(i + 1);
                _picks[i] = () => Pick(kind);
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

        /// <summary>아직 못 얻은 소품들 (ItemKind 의 번호가 비트의 자리). 카드가 꺼져 있을 때도 부른다.</summary>
        public void SetLocked(int locked)
        {
            _locked = locked;
            for (int i = 0; i < _locks.Length; i++)
            {
                bool isLocked = IsLocked((ItemKind)(i + 1));
                _locks[i].SetActive(isLocked);
                _pictures[i].color = isLocked ? _lockedColor : Color.white;
            }
        }

        private bool IsLocked(ItemKind kind)
        {
            return (_locked & (1 << (int)kind)) != 0;
        }

        private void Pick(ItemKind kind)
        {
            // 단추에 소리를 달지 않고 여기서 낸다: 잠긴 것은 다른 소리다
            bool isLocked = IsLocked(kind);
            if (Services.TryGet(out SoundPlayer player)) player.Play(_audio.Get(isLocked ? SoundId.UiDeny : SoundId.UiTap));
            if (!isLocked)
            {
                // 잠긴 것을 눌러 본 뒤 같은 것을 다시 골라도 풀이가 돌아온다
                if (kind == _shown) Show(kind);
                _bus.Publish(new ItemPicked(kind));
                return;
            }

            _lockedNote.alpha = 1f;
            foreach (CanvasGroup note in _notes) note.alpha = 0f;
        }

        private void Show(ItemKind kind)
        {
            _shown = kind;
            _lockedNote.alpha = 0f;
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
            _mine.sprite = _icons[picked];
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            if (frame.Item != ItemKind.None && frame.Item != _shown) Show(frame.Item);
            _timer.fillAmount = frame.CardLeft;
            _startHint.alpha = frame.CanSkip ? 1f : 0f;
        }
    }
}
