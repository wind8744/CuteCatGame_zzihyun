using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>크레딧 한 장과, 그 뒤로 함께 실린 글꼴과 코드의 라이선스 전문. 법의 글이라 옮기지 않고 받은 파일 그대로 보이므로 문구 표에 없다.</summary>
    public sealed class CreditsPages : MonoBehaviour
    {
        [Tooltip("The files that came with the fonts and packages.")]
        [SerializeField] private TextAsset[] _files = Array.Empty<TextAsset>();
        [SerializeField] private Button _back;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private TMP_Text _number;
        [SerializeField] private GameObject _credits;
        [SerializeField] private GameObject _reader;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private ScrollRect _scroll;

        private readonly List<string> _pages = new List<string>();

        /// <summary>돌아가기를 눌렀다.</summary>
        public event Action Left;

        /// <summary>크레딧까지 센 장 수.</summary>
        public int PageCount => _pages.Count + 1;

        /// <summary>보이는 장. 0 이 크레딧이다.</summary>
        public int Page { get; private set; }

        private void OnEnable()
        {
            _back.onClick.AddListener(OnBackClicked);
            _previous.onClick.AddListener(OnPreviousClicked);
            _next.onClick.AddListener(OnNextClicked);
        }

        private void OnDisable()
        {
            _back.onClick.RemoveListener(OnBackClicked);
            _previous.onClick.RemoveListener(OnPreviousClicked);
            _next.onClick.RemoveListener(OnNextClicked);
        }

        public void Open()
        {
            if (_pages.Count == 0)
            {
                foreach (TextAsset file in _files) _pages.AddRange(LicenseText.Split(file.text));
            }

            gameObject.SetActive(true);
            Show(0);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnBackClicked() => Left?.Invoke();

        private void OnPreviousClicked() => Show(Page - 1);

        private void OnNextClicked() => Show(Page + 1);

        private void Show(int page)
        {
            Page = page;
            _number.text = page + 1 + " / " + PageCount;
            _previous.gameObject.SetActive(page > 0);
            _next.gameObject.SetActive(page < _pages.Count);
            _credits.SetActive(page == 0);
            _reader.SetActive(page > 0);
            if (page == 0) return;
            _text.text = _pages[page - 1];
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
        }
    }
}
