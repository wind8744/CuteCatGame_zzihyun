using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 중계 말투의 단추들. 자리는 CommentaryTone 의 번호다. 누르면 바로 저장하고, 경기 중이면 이어 한 뒤의 자막부터 바뀐다 (MatchCommentary).
    /// 고른 단추는 색과 그 곁의 화살 둘로 보인다.
    /// </summary>
    public sealed class TonePicker : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons;
        [SerializeField] private Color _idleColor = Color.white;
        [SerializeField] private Color _pickedColor = Color.white;

        // 고른 단추의 글 왼쪽에 서는 화살
        [SerializeField] private RectTransform _mark;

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
            for (int i = 0; i < _buttons.Length; i++)
            {
                bool isPicked = i == (int)_settings.Tone;
                _buttons[i].targetGraphic.color = isPicked ? _pickedColor : _idleColor;
                if (isPicked) _mark.SetParent(_buttons[i].targetGraphic.transform, false);
            }
        }

        private void OnToneButtonClicked(CommentaryTone tone)
        {
            _settings.Choose(tone);
            Refresh();
        }
    }
}
