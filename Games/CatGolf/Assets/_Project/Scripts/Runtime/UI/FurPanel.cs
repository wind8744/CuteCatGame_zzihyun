using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;

namespace CatGames.CatGolf.UI
{
    /// <summary>털 고르기: 아래에서 올라오는 낮은 창. 고르면 위에 앉은 타이틀의 고양이가 그 자리에서 바뀐다.</summary>
    public sealed class FurPanel : MonoBehaviour
    {
        [SerializeField] private WindowMotion _window;
        [SerializeField] private Button _close;
        [Tooltip("The empty part above the sheet. Touching it closes the window.")]
        [SerializeField] private Button _outside;
        [Tooltip("In the order of HeroFurs.All.")]
        [SerializeField] private ChoiceButton[] _furs = Array.Empty<ChoiceButton>();

        private BallChoice _choice;

        /// <summary>털을 골라 적었다.</summary>
        public event Action Chosen;
        public event Action Closed;

        public WindowMotion Window => _window;

        private void OnEnable()
        {
            _choice = Services.Get<BallChoice>();
            foreach (ChoiceButton fur in _furs) fur.Pressed += OnFurPressed;
            _close.onClick.AddListener(OnCloseClicked);
            _outside.onClick.AddListener(OnCloseClicked);
            ShowChosen();
        }

        private void OnDisable()
        {
            foreach (ChoiceButton fur in _furs) fur.Pressed -= OnFurPressed;
            _close.onClick.RemoveListener(OnCloseClicked);
            _outside.onClick.RemoveListener(OnCloseClicked);
        }

        private void ShowChosen()
        {
            int chosen = Array.IndexOf(HeroFurs.All, HeroFurs.Known(_choice.Fur));
            for (int i = 0; i < _furs.Length; i++) _furs[i].SetChosen(i == chosen);
        }

        private void OnFurPressed(ChoiceButton button)
        {
            _choice.ChooseFur(HeroFurs.All[Array.IndexOf(_furs, button)]);
            ShowChosen();
            Chosen?.Invoke();
        }

        private void OnCloseClicked()
        {
            Closed?.Invoke();
        }
    }
}
