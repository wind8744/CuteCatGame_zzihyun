using System;
using UnityEngine;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>꾸미기의 한 줄: 고를 것 몇 개와, 고른 것의 이름이나 못 얻은 것을 얻는 법을 말하는 한 줄.</summary>
    public sealed class LooksRow : MonoBehaviour
    {
        [SerializeField] private ChoiceButton[] _choices;
        [SerializeField] private TMP_Text _line;

        /// <summary>그 번째 것을 눌렀다.</summary>
        public event Action<int> Pressed;

        public int Count => _choices.Length;

        private void OnEnable()
        {
            foreach (ChoiceButton choice in _choices) choice.Pressed += OnChoicePressed;
        }

        private void OnDisable()
        {
            foreach (ChoiceButton choice in _choices) choice.Pressed -= OnChoicePressed;
        }

        public void Show(int index, bool isChosen, bool isLocked) => _choices[index].Show(isChosen, isLocked);

        public void Say(string line)
        {
            _line.text = line;
        }

        private void OnChoicePressed(ChoiceButton choice) => Pressed?.Invoke(Array.IndexOf(_choices, choice));
    }
}
