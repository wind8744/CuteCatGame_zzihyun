using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>함께 실린 글꼴과 코드의 라이선스 전문. 규칙서의 글꼴 장 위에 덮인다. 법의 글이라 옮기지 않고 받은 파일 그대로 보이므로 문구 표에 없다.</summary>
    public sealed class LicensePages : MonoBehaviour
    {
        [Tooltip("The files that came with the fonts and packages.")]
        [SerializeField] private TextAsset[] _files = Array.Empty<TextAsset>();
        [SerializeField] private LocalizeStringEvent _title;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private Button _close;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private SoundSetAsset _sounds;

        private readonly List<string> _pages = new List<string>();

        /// <summary>전문의 장 수. 처음 열 때 센다.</summary>
        public int PageCount => _pages.Count;

        /// <summary>보이는 장 (0 부터).</summary>
        public int Page { get; private set; }

        private void OnEnable()
        {
            _close.onClick.AddListener(Close);
            _previous.onClick.AddListener(OnPreviousClicked);
            _next.onClick.AddListener(OnNextClicked);
        }

        private void OnDisable()
        {
            _close.onClick.RemoveListener(Close);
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

        private void Show(int page)
        {
            Page = page;
            _text.text = _pages[page];
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
            _previous.interactable = page > 0;
            _next.interactable = page < _pages.Count - 1;
            LabelText.Show(_title, GameText.BookLicensePage, page + 1, _pages.Count);
        }

        private void Turn(int page)
        {
            Show(page);
            Services.Get<SoundPlayer>().Play(_sounds.Get(GolfSoundId.PageTurn));
        }

        private void OnPreviousClicked()
        {
            Turn(Page - 1);
        }

        private void OnNextClicked()
        {
            Turn(Page + 1);
        }
    }
}
