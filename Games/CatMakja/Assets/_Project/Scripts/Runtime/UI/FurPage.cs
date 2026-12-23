using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.UI
{
    /// <summary>털 고르기 (허브 §11.1). 고른 고양이가 앞으로 나서고, 정하면 저장한다. 나중에 설정에서 다시 온다.</summary>
    public sealed class FurPage : MonoBehaviour
    {
        [SerializeField] private HeroFursAsset _furs;

        // 털의 순서는 _furs 와 같다
        [SerializeField] private Button[] _buttons = Array.Empty<Button>();
        [SerializeField] private Image[] _plates = Array.Empty<Image>();
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Color _plainColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.yellow;
        [SerializeField] private float _pickedScale = 1.08f;

        // 고른 고양이가 대답한다 (주인공의 목소리)
        [SerializeField] private CatVoice _voice;

        private PlayerProfile _profile;
        private UnityAction[] _picks;
        private int _picked;

        /// <summary>털을 정했다 (이미 저장했다).</summary>
        public event Action Chosen;

        private void Awake()
        {
            _profile = Services.Get<PlayerProfile>();
            _picks = new UnityAction[_buttons.Length];
            for (int i = 0; i < _picks.Length; i++)
            {
                int index = i;
                _picks[i] = () => OnFurPicked(index);
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.AddListener(_picks[i]);
            _confirmButton.onClick.AddListener(OnConfirmButtonClicked);
            Pick(_furs.IndexOf(_profile.Fur));
        }

        private void OnDisable()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.RemoveListener(_picks[i]);
            _confirmButton.onClick.RemoveListener(OnConfirmButtonClicked);
        }

        private void Pick(int index)
        {
            _picked = index;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _plates[i].color = i == index ? _pickedColor : _plainColor;
                _buttons[i].transform.localScale = Vector3.one * (i == index ? _pickedScale : 1f);
            }
        }

        private void OnFurPicked(int index)
        {
            Pick(index);
            if (Services.TryGet(out SoundPlayer player)) player.Play(_voice.Get(CatVoiceId.Meow));
        }

        private void OnConfirmButtonClicked()
        {
            _profile.ChooseFur(_furs.GetId(_picked));
            Chosen?.Invoke();
        }
    }
}
