using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.UI
{
    /// <summary>크레딧의 한 장. 규칙서의 마지막 장들이고, 엔딩에서는 공을 칠 때마다 한 장씩 넘어간다. 그림이 있는 장은 글이 그 아래로 내려간다.</summary>
    public sealed class CreditsSheet : MonoBehaviour
    {
        /// <summary>크레딧의 장 수: 겉장, 그림, 소리와 글꼴, 마지막 장.</summary>
        public const int PageCount = 4;

        /// <summary>글꼴의 장. 규칙서에서는 여기서 라이선스 전문을 연다.</summary>
        public const int FontPage = 2;

        [SerializeField] private LocalizeStringEvent _title;
        [SerializeField] private LocalizeStringEvent _body;
        [SerializeField] private RectTransform _bodyRect;
        [SerializeField] private Image _picture;
        [Tooltip("The bottom of the picture, from the top of the sheet. The text starts below it.")]
        [SerializeField] private float _pictureBottom = 270f;
        [SerializeField] private float _titleBottom = 72f;

        private readonly PictureShelf _shelf = new PictureShelf();

        /// <summary>보이는 장 (0 부터).</summary>
        public int Page { get; private set; }

        private void OnDisable()
        {
            _picture.sprite = null;
            _shelf.Release();
        }

        public void Show(int page)
        {
            if (page < 0 || page >= PageCount) throw new ArgumentOutOfRangeException(nameof(page), page, "없는 장이다");
            Page = page;
            string address = page == 0 ? PictureShelf.Cover : page == PageCount - 1 ? PictureShelf.Shoes : null;
            _picture.enabled = address != null;
            _picture.sprite = address != null ? _shelf.Take(address) : null;
            Vector2 top = _bodyRect.offsetMax;
            top.y = -(address != null ? _pictureBottom : _titleBottom);
            _bodyRect.offsetMax = top;
            LabelText.Show(_title, GameText.Credit(page, true));
            LabelText.Show(_body, GameText.Credit(page, false));
        }
    }
}
