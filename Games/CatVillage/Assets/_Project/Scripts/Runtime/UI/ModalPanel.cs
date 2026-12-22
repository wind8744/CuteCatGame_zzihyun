using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 글자와 버튼 한두 개를 띄우고 버튼이 눌릴 때까지 기다리는 패널. 씬에는 꺼진 채로 두고 ShowAsync 가 켰다 끈다.
    /// 잠자기 확인, 하루 정산, 새 게임 확인, 대사 창이 모두 이 컴포넌트의 인스턴스다.
    /// 대사 창의 둘째 버튼(선물 "주기")은 띄울 때마다 보일지와 그 안의 그림을 SetSecondary 로 정한다.
    /// 넓히기 확인의 첫 버튼("넓히기")은 띄울 때마다 눌리는지를 SetPrimaryInteractable 로 정한다 (재화가 모자라면 끈다).
    /// 넓히기 확인에는 본문 아래에 값의 줄(동전 그림 옆의 숫자)과 그 아래의 한 줄(모자란 수)이 있고 SetCost 로 채운다.
    /// 넓히기 확인의 첫 버튼의 글자는 띄우는 쪽이 SetPrimaryLabel 로 쓴다 (M11b: 공방은 "짓기", 그 밖은 "넓히기").
    /// </summary>
    public sealed class ModalPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _primaryButton;
        [Tooltip("Optional label of the primary button, when the opener writes it (the expand confirmation). Set with SetPrimaryLabel.")]
        [SerializeField] private TMP_Text _primaryLabel;
        [SerializeField] private Button _secondaryButton;
        [Tooltip("Optional picture inside the secondary button (the item to give). Set with SetSecondary.")]
        [SerializeField] private Image _secondaryIcon;
        [Tooltip("Optional number next to a coin picture, under the body (the price). Set with SetCost.")]
        [SerializeField] private TMP_Text _cost;
        [Tooltip("Optional line under the price (how many coins are missing). Set with SetCost.")]
        [SerializeField] private TMP_Text _costNote;

        private bool _isOpen;
        private bool _hasAnswer;
        private bool _answer;

        /// <summary>패널이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>제목 글자. 제목이 없는 패널이면 빈 문자열.</summary>
        public string TitleText => _title != null ? _title.text : string.Empty;

        /// <summary>본문 글자.</summary>
        public string BodyText => _body.text;

        /// <summary>첫 버튼의 글자. 띄우는 쪽이 쓰는 글자 칸이 없는 패널이면 빈 문자열.</summary>
        public string PrimaryLabelText => _primaryLabel != null ? _primaryLabel.text : string.Empty;

        /// <summary>첫 버튼이 눌리는 상태면 true.</summary>
        public bool IsPrimaryInteractable => _primaryButton.interactable;

        /// <summary>둘째 버튼이 있고 켜져 있으면 true.</summary>
        public bool IsSecondaryShown => _secondaryButton != null && _secondaryButton.gameObject.activeSelf;

        /// <summary>둘째 버튼 안의 그림. 그림 칸이 없으면 null.</summary>
        public Sprite SecondaryIcon => _secondaryIcon != null ? _secondaryIcon.sprite : null;

        /// <summary>값의 줄의 글자 (동전 그림 옆의 숫자). 값의 줄이 없는 패널이면 빈 문자열.</summary>
        public string CostText => _cost != null ? _cost.text : string.Empty;

        /// <summary>값 아래의 줄의 글자 (모자란 수). 그 줄이 없는 패널이면 빈 문자열.</summary>
        public string CostNoteText => _costNote != null ? _costNote.text : string.Empty;

        private void OnEnable()
        {
            _primaryButton.onClick.AddListener(OnPrimaryButtonClicked);
            if (_secondaryButton != null)
            {
                _secondaryButton.onClick.AddListener(OnSecondaryButtonClicked);
            }
        }

        private void OnDisable()
        {
            _primaryButton.onClick.RemoveListener(OnPrimaryButtonClicked);
            if (_secondaryButton != null)
            {
                _secondaryButton.onClick.RemoveListener(OnSecondaryButtonClicked);
            }
        }

        /// <summary>
        /// 씬에 들어 있는 글자 그대로 패널을 띄우고 버튼을 기다린다. 첫 버튼이면 true, 둘째 버튼이면 false.
        /// 이미 떠 있으면 InvalidOperationException, 취소되면 OperationCanceledException 이다. 어느 경우든 끝나면 패널을 끈다.
        /// </summary>
        public async Awaitable<bool> ShowAsync(CancellationToken cancellationToken)
        {
            if (_isOpen)
            {
                throw new InvalidOperationException("패널이 이미 떠 있다: " + name);
            }

            _isOpen = true;
            _hasAnswer = false;
            _answer = false;
            gameObject.SetActive(true);
            WindowAnnouncer.Opened();
            try
            {
                while (!_hasAnswer)
                {
                    await Awaitable.NextFrameAsync(cancellationToken);
                }

                return _answer;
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

        /// <summary>제목과 본문을 바꾼 뒤 띄운다. 제목 글자가 없는 패널에서는 title 을 무시한다.</summary>
        public Awaitable<bool> ShowAsync(string title, string body, CancellationToken cancellationToken)
        {
            if (_title != null)
            {
                _title.text = title;
            }

            _body.text = body;
            return ShowAsync(cancellationToken);
        }

        /// <summary>
        /// 첫 버튼이 눌리는지를 정한다. 꺼진 버튼은 흐리게 보이고 탭과 단축 키를 받지 않는다 (둘째 버튼으로만 닫힌다).
        /// 다시 정할 때까지 그대로다. 떠 있는 동안 불러도 된다.
        /// </summary>
        public void SetPrimaryInteractable(bool isInteractable)
        {
            _primaryButton.interactable = isInteractable;
        }

        /// <summary>
        /// 첫 버튼의 글자를 정한다 (이미 그 언어의 글자). 띄우는 쪽이 쓰는 글자 칸이 없는 패널에서는 아무것도 하지 않는다.
        /// 다시 정할 때까지 그대로다.
        /// </summary>
        public void SetPrimaryLabel(string label)
        {
            if (_primaryLabel != null)
            {
                _primaryLabel.text = label;
            }
        }

        /// <summary>
        /// 둘째 버튼을 보이거나 숨기고, 그림 칸이 있으면 icon 을 넣는다 (null 이면 그림을 숨긴다). 둘째 버튼이 없는 패널에서는 아무것도 하지 않는다.
        /// 떠 있는 동안 불러도 된다.
        /// </summary>
        public void SetSecondary(bool isShown, Sprite icon)
        {
            if (_secondaryButton == null)
            {
                return;
            }

            _secondaryButton.gameObject.SetActive(isShown);
            if (_secondaryIcon != null)
            {
                _secondaryIcon.sprite = icon;
                _secondaryIcon.enabled = icon != null;
            }
        }

        /// <summary>
        /// 값의 줄의 숫자와 그 아래의 한 줄을 정한다 (note 가 비었으면 그 줄은 빈다). 그 줄들이 없는 패널에서는 아무것도 하지 않는다.
        /// 다시 정할 때까지 그대로다. 떠 있는 동안 불러도 된다.
        /// </summary>
        public void SetCost(string cost, string note)
        {
            if (_cost != null)
            {
                _cost.text = cost;
            }

            if (_costNote != null)
            {
                _costNote.text = note;
            }
        }

        private void OnPrimaryButtonClicked()
        {
            Answer(true);
        }

        private void OnSecondaryButtonClicked()
        {
            Answer(false);
        }

        // 먼저 눌린 버튼이 답이다.
        private void Answer(bool value)
        {
            if (_hasAnswer)
            {
                return;
            }

            _answer = value;
            _hasAnswer = true;
        }
    }
}
