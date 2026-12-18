using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.Core;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 스티커북 (허브 §11.2): 스물네 장과, 고른 한 장의 이름과 얻는 법. 못 얻은 것도 이름과 얻는 법이 보인다.
    /// 열면 아직 없는 첫 장이 골라져 있다: 다음에 해 볼 것이 바로 보인다.
    /// </summary>
    public sealed class StickerPage : MonoBehaviour
    {
        [SerializeField] private StickerAlbumAsset _album;

        // StickerId 의 순서
        [SerializeField] private Button[] _buttons = Array.Empty<Button>();
        [SerializeField] private StickerPicture[] _pictures = Array.Empty<StickerPicture>();
        [SerializeField] private RectTransform _pointer;

        // StickerKind 의 순서: 갈래마다 모은 수
        [SerializeField] private TMP_Text[] _counts = Array.Empty<TMP_Text>();

        [Header("The picked one")]
        [SerializeField] private StickerPicture _pickedPicture;
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private LocalizeStringEvent _how;
        [SerializeField] private string _namePrefix;
        [SerializeField] private string _howPrefix;
        [SerializeField] private Button _backButton;

        private StickerBook _book;
        private UnityAction[] _picks;

        public event Action Closed;

        private void Awake()
        {
            _book = Services.Get<StickerBook>();
            _picks = new UnityAction[_buttons.Length];
            for (int i = 0; i < _picks.Length; i++)
            {
                int index = i;
                _picks[i] = () => Pick((StickerId)index);
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.AddListener(_picks[i]);
            _backButton.onClick.AddListener(OnBackButtonClicked);
            Show();
        }

        private void OnDisable()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.RemoveListener(_picks[i]);
            _backButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        private void Show()
        {
            StickerSet owned = _book.Owned;
            var got = new int[_counts.Length];
            var all = new int[_counts.Length];
            int first = -1;
            for (int i = 0; i < _pictures.Length; i++)
            {
                var id = (StickerId)i;
                bool isOwned = owned.Has(id);
                int kind = (int)StickerAlbumAsset.KindOf(id);
                all[kind]++;
                if (isOwned) got[kind]++;
                else if (first < 0) first = i;
                _pictures[i].Show(_album, id, isOwned);
            }

            for (int i = 0; i < _counts.Length; i++) _counts[i].text = NumberText.Whole(got[i]) + "/" + NumberText.Whole(all[i]);
            Pick((StickerId)Mathf.Max(first, 0));
        }

        private void Pick(StickerId id)
        {
            _pickedPicture.Show(_album, id, _book.Owned.Has(id));
            LineText.Write(_name, _namePrefix + id);
            LineText.Write(_how, _howPrefix + id);
            _pointer.SetParent(_buttons[(int)id].transform, false);
            _pointer.SetAsFirstSibling();
        }

        private void OnBackButtonClicked()
        {
            Closed?.Invoke();
        }
    }
}
