using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 새 게임의 털 고르기 (CatVillage 문서 §8.15, M10b S5). 털 후보마다 선 자세 그림과 이름의 카드가 있고, 카드를 누르면 고르고 Start 로 정한다.
    /// 씬에는 꺼진 채로 두고 TitleScreen 이 PickAsync 로 띄운다. 처음 고른 것은 기본 털(후보의 첫 줄)이다.
    /// </summary>
    public sealed class FurPickerPanel : MonoBehaviour
    {
        [SerializeField] private PlayerFurSettings _settings;
        [SerializeField] private Button[] _cardButtons;
        [SerializeField] private GameObject[] _cardSelections;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _backButton;

        private UnityAction[] _cardActions;
        private bool _isOpen;
        private bool _hasAnswer;
        private bool _confirmed;
        private int _selected;

        /// <summary>패널이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>지금 고른 카드의 번호 (후보의 순서).</summary>
        public int SelectedIndex => _selected;

        /// <summary>카드의 수.</summary>
        public int CardCount => _cardButtons.Length;

        private void Awake()
        {
            if (_cardButtons.Length != _settings.Count || _cardSelections.Length != _settings.Count)
            {
                throw new InvalidOperationException(
                    "[FurPickerPanel] 카드의 수가 털 후보의 수와 다르다: " + _cardButtons.Length + " / " + _settings.Count);
            }

            _cardActions = new UnityAction[_cardButtons.Length];
            for (int i = 0; i < _cardButtons.Length; i++)
            {
                // 람다가 루프 변수가 아니라 이 카드의 번호를 잡게 지역 변수에 담는다.
                int index = i;
                _cardActions[i] = () => Select(index);
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _cardButtons.Length; i++)
            {
                _cardButtons[i].onClick.AddListener(_cardActions[i]);
            }

            _confirmButton.onClick.AddListener(OnConfirmButtonClicked);
            _backButton.onClick.AddListener(OnBackButtonClicked);
        }

        private void OnDisable()
        {
            for (int i = 0; i < _cardButtons.Length; i++)
            {
                _cardButtons[i].onClick.RemoveListener(_cardActions[i]);
            }

            _confirmButton.onClick.RemoveListener(OnConfirmButtonClicked);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        /// <summary>
        /// 패널을 띄우고 Start 나 Back 을 기다린다. Start 면 고른 털의 id, Back 이면 null.
        /// 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 패널을 끈다.
        /// </summary>
        public async Awaitable<string> PickAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("[FurPickerPanel] 패널이 이미 떠 있다");
            }

            _isOpen = true;
            _hasAnswer = false;
            _confirmed = false;
            gameObject.SetActive(true);
            WindowAnnouncer.Opened();
            Select(0);
            try
            {
                while (!_hasAnswer)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }

                return _confirmed ? _settings.GetFurId(_selected) : null;
            }
            finally
            {
                _isOpen = false;
                if (this != null)
                {
                    gameObject.SetActive(false);
                    WindowAnnouncer.Closed();
                }
            }
        }

        /// <summary>index 번째 카드를 고른다 (선택 표시를 그 카드로 옮긴다). 범위 밖이면 아무것도 하지 않는다.</summary>
        public void Select(int index)
        {
            if (index < 0 || index >= _cardButtons.Length)
            {
                return;
            }

            _selected = index;
            for (int i = 0; i < _cardSelections.Length; i++)
            {
                _cardSelections[i].SetActive(i == index);
            }
        }

        private void OnConfirmButtonClicked()
        {
            Answer(true);
        }

        private void OnBackButtonClicked()
        {
            Answer(false);
        }

        // 먼저 눌린 버튼이 답이다.
        private void Answer(bool confirmed)
        {
            if (_hasAnswer)
            {
                return;
            }

            _confirmed = confirmed;
            _hasAnswer = true;
        }
    }
}
