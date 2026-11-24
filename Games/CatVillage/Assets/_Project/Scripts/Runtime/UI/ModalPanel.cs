using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 글자와 버튼 한두 개를 띄우고 버튼이 눌릴 때까지 기다리는 패널. 씬에는 꺼진 채로 두고 ShowAsync 가 켰다 끈다.
    /// 잠자기 확인, 하루 정산, 새 게임 확인이 모두 이 컴포넌트의 인스턴스다.
    /// </summary>
    public sealed class ModalPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _primaryButton;
        [SerializeField] private Button _secondaryButton;

        private bool _isOpen;
        private bool _hasAnswer;
        private bool _answer;

        /// <summary>패널이 떠 있으면 true.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>제목 글자. 제목이 없는 패널이면 빈 문자열.</summary>
        public string TitleText => _title != null ? _title.text : string.Empty;

        /// <summary>본문 글자.</summary>
        public string BodyText => _body.text;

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
