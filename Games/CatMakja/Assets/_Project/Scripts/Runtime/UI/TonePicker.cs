using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>중계 말투의 단추들. 자리는 CommentaryTone 의 번호다. 누르면 바로 저장하고, 경기 중이면 이어 한 뒤의 자막부터 바뀐다 (MatchCommentary).</summary>
    public sealed class TonePicker : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons;
        [SerializeField] private Color _idleColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.white;

        private CommentarySettings _settings;
        private UnityAction[] _actions;

        private void Awake()
        {
            _settings = Services.Get<CommentarySettings>();
            _actions = new UnityAction[_buttons.Length];
            for (int i = 0; i < _actions.Length; i++)
            {
                var tone = (CommentaryTone)i;
                _actions[i] = () => OnToneButtonClicked(tone);
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.AddListener(_actions[i]);
            Refresh();
        }

        private void OnDisable()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].onClick.RemoveListener(_actions[i]);
        }

        private void Refresh()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].targetGraphic.color = i == (int)_settings.Tone ? _pickedColor : _idleColor;
        }

        private void OnToneButtonClicked(CommentaryTone tone)
        {
            _settings.Choose(tone);
            Refresh();
        }
    }
}
