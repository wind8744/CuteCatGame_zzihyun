using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 온라인 경기의 대진 카드에서 소품 고르기의 모습 (M2 §3.7): "다 골랐다" 단추, 나와 상대가 골랐는지의 표시, 남은 시간, 드러난 상대의 소품.
    /// 소품 줄 자체는 ItemPicker 가 그린다 (혼자 하는 경기와 같은 줄). 내가 잠그면 줄이 눌리지 않고 옅어진다.
    /// 상대의 소품은 고르기가 닫힐 때까지 가려 둔다. 씬에서는 모두 꺼져 있고 PickChanged 가 올 때만 깨운다:
    /// 혼자 하는 경기에서는 보이지 않고 글꼴에 글자를 청하지도 않는다. 카드가 꺼져 있을 때도 들어야 하므로 캔버스에 붙는다.
    /// </summary>
    public sealed class PickBar : MonoBehaviour
    {
        // 카드에 얹은 것들의 뿌리. 대진 카드와 함께 켜지고 꺼진다.
        [SerializeField] private GameObject _root;
        [SerializeField] private Button _ready;

        // 나와 상대의 표시: 고르는 중과 다 고름의 글, 불
        [SerializeField] private GameObject _mineChoosing;
        [SerializeField] private GameObject _mineLocked;
        [SerializeField] private GameObject _rivalChoosing;
        [SerializeField] private GameObject _rivalLocked;
        [SerializeField] private Image _mineLamp;
        [SerializeField] private Image _rivalLamp;
        [SerializeField] private Sprite _lampOff;
        [SerializeField] private Sprite _lampOn;

        // 남은 시간
        [SerializeField] private GameObject _timerTrack;
        [SerializeField] private Image _timer;

        // 상대의 발치에 드러나는 소품. 아이콘의 자리는 ItemKind 의 번호 − 1 이다.
        [SerializeField] private GameObject _rivalItem;
        [SerializeField] private Image _rivalIcon;

        // 상대 편의 둘째 사람의 것 (2:2). 첫 사람의 것과 함께 드러난다.
        [SerializeField] private GameObject _rivalMateItem;
        [SerializeField] private Image _rivalMateIcon;

        // 상대의 표시 (글과 불). 상대 편에 사람이 없으면 (협동) 내지 않는다.
        [SerializeField] private GameObject _rivalChip;

        // 같은 편의 다른 사람이 지금 고른 것과 잠갔는지의 불 (M2 S7b). 그 고양이의 발치에 서고, 고르는 동안에도 보인다.
        [SerializeField] private GameObject _allyItem;
        [SerializeField] private Image _allyIcon;
        [SerializeField] private Image _allyLamp;
        [SerializeField] private Sprite[] _icons = Array.Empty<Sprite>();

        // 소품 줄 (ItemPicker 의 것)
        [SerializeField] private CanvasGroup _tray;

        [Header("Feel")]
        [SerializeField] private float _lockedTrayAlpha = 0.6f;
        [SerializeField] private Color _timerColor = Color.white;
        [SerializeField] private Color _rushColor = Color.red;

        // 남은 몫이 이 아래면 서두르라는 색이다
        [SerializeField] private float _rushShare = 0.25f;

        private EventBus _bus;
        private bool _isOpen;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<LineupReady>(OnLineupReady);
            _bus.Subscribe<PickChanged>(OnPickChanged);
            _bus.Subscribe<MatchFrame>(OnMatchFrame);
            _ready.onClick.AddListener(OnReadyButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<LineupReady>(OnLineupReady);
            _bus.Unsubscribe<PickChanged>(OnPickChanged);
            _bus.Unsubscribe<MatchFrame>(OnMatchFrame);
            _ready.onClick.RemoveListener(OnReadyButtonClicked);
        }

        // 새 경기: 혼자 하는 경기의 모습으로 돌아간다. 온라인이면 바로 뒤에 PickChanged 가 온다.
        private void OnLineupReady(LineupReady lineup)
        {
            _isOpen = false;
            _root.SetActive(false);
            _rivalItem.SetActive(false);
            _rivalMateItem.SetActive(false);
            _allyItem.SetActive(false);
            SetTray(true);
        }

        private void OnPickChanged(PickChanged pick)
        {
            _isOpen = pick.IsOpen;

            // 고를 것이 없는 경기 (열린 적도 잠근 적도 없다) 에는 깨우지 않는다
            if (!_root.activeSelf && !pick.IsOpen && !pick.IsMineLocked) return;
            _root.SetActive(true);
            _ready.gameObject.SetActive(pick.IsOpen && !pick.IsMineLocked);
            _mineChoosing.SetActive(!pick.IsMineLocked);
            _mineLocked.SetActive(pick.IsMineLocked);
            _mineLamp.sprite = pick.IsMineLocked ? _lampOn : _lampOff;
            _rivalChoosing.SetActive(!pick.IsRivalLocked);
            _rivalLocked.SetActive(pick.IsRivalLocked);
            _rivalLamp.sprite = pick.IsRivalLocked ? _lampOn : _lampOff;
            if (_rivalChip.activeSelf != pick.HasRival) _rivalChip.SetActive(pick.HasRival);
            _timerTrack.SetActive(pick.IsOpen);
            SetTray(pick.IsOpen && !pick.IsMineLocked);

            bool isRevealed = pick.RivalItem != ItemKind.None;
            if (isRevealed) _rivalIcon.sprite = _icons[(int)pick.RivalItem - 1];
            if (_rivalItem.activeSelf != isRevealed) _rivalItem.SetActive(isRevealed);
            bool isMateRevealed = pick.RivalMateItem != ItemKind.None;
            if (isMateRevealed) _rivalMateIcon.sprite = _icons[(int)pick.RivalMateItem - 1];
            if (_rivalMateItem.activeSelf != isMateRevealed) _rivalMateItem.SetActive(isMateRevealed);
            bool hasAlly = pick.AllyItem != ItemKind.None;
            if (hasAlly)
            {
                _allyIcon.sprite = _icons[(int)pick.AllyItem - 1];
                _allyLamp.sprite = pick.IsAllyLocked ? _lampOn : _lampOff;
            }

            if (_allyItem.activeSelf != hasAlly) _allyItem.SetActive(hasAlly);
        }

        private void OnMatchFrame(MatchFrame frame)
        {
            if (!_isOpen) return;
            _timer.fillAmount = frame.CardLeft;
            _timer.color = frame.CardLeft <= _rushShare ? _rushColor : _timerColor;
        }

        private void SetTray(bool canPick)
        {
            _tray.interactable = canPick;
            _tray.alpha = canPick ? 1f : _lockedTrayAlpha;
        }

        private void OnReadyButtonClicked()
        {
            _bus.Publish(new PickLockRequested());
        }
    }
}
