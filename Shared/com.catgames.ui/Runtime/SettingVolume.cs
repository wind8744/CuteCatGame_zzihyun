using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.UI
{
    /// <summary>
    /// 음량 한 줄: 작게, 크게 단추와 칸. 칸의 수가 단계의 수다. 켠 칸은 색과 키 둘로 보인다: 금색과 베이지는 밝기가 같아 색만으로는 갈리지 않는다.
    /// 칸을 바로 누르거나 끌어도 된다. 누르면 그 칸까지 켜지고, 0 은 칸들의 왼쪽 밖으로 끌거나 작게 단추로 간다.
    /// 끝에 닿은 쪽의 단추는 꺼지고 옅어진다. 끄는 동안에도 단계가 바뀔 때마다 알린다 (고른 크기가 곧바로 들려야 고를 수 있다).
    /// </summary>
    public sealed class SettingVolume : MonoBehaviour
    {
        [SerializeField] private Button _lessButton;
        [SerializeField] private Button _moreButton;
        [SerializeField] private Image[] _pips = Array.Empty<Image>();
        [SerializeField] private Color _onColor = Color.green;
        [SerializeField] private Color _offColor = Color.gray;

        // 끈 칸의 키 (켠 칸이 1)
        [SerializeField] private float _offHeight = 0.36f;

        // 끝에 닿아 꺼진 단추의 그림의 비침
        [SerializeField, Range(0f, 1f)] private float _endAlpha = 0.35f;

        private EndButton _less;
        private EndButton _more;
        private int _level;

        /// <summary>눌리거나 끌려서 음량이 바뀌었다 (0..1). 단계가 바뀔 때마다 한 번이다.</summary>
        public event Action<float> Changed;

        private void Awake()
        {
            _less = new EndButton(_lessButton);
            _more = new EndButton(_moreButton);
            ShowEnds();
            PipTouchArea.Create(_pips, ((RectTransform)transform).rect.height, Pick);
        }

        private void OnEnable()
        {
            _lessButton.onClick.AddListener(OnLessButtonClicked);
            _moreButton.onClick.AddListener(OnMoreButtonClicked);
        }

        private void OnDisable()
        {
            _lessButton.onClick.RemoveListener(OnLessButtonClicked);
            _moreButton.onClick.RemoveListener(OnMoreButtonClicked);
        }

        /// <summary>음량을 보인다 (0..1). Changed 는 나지 않는다.</summary>
        public void Show(float volume)
        {
            _level = Mathf.RoundToInt(volume * _pips.Length);
            for (int i = 0; i < _pips.Length; i++)
            {
                bool isOn = i < _level;
                _pips[i].color = isOn ? _onColor : _offColor;
                _pips[i].rectTransform.localScale = new Vector3(1f, isOn ? 1f : _offHeight, 1f);
            }

            ShowEnds();
        }

        // 아직 깨어나지 않았으면 Awake 가 한다
        private void ShowEnds()
        {
            _less?.Show(_level > 0, _endAlpha);
            _more?.Show(_level < _pips.Length, _endAlpha);
        }

        private void Pick(int level)
        {
            if (!isActiveAndEnabled) return;
            int next = Mathf.Clamp(level, 0, _pips.Length);
            if (next == _level) return;
            float volume = (float)next / _pips.Length;
            Show(volume);
            Changed?.Invoke(volume);
        }

        private void OnLessButtonClicked()
        {
            Pick(_level - 1);
        }

        private void OnMoreButtonClicked()
        {
            Pick(_level + 1);
        }

        // 끝에 닿으면 꺼지는 단추. 꺼진 그림이 따로 있는 단추(그림 바꾸기)는 그 바탕을 두고 위의 그림만 옅게 한다
        private sealed class EndButton
        {
            private readonly Button _button;
            private readonly Graphic[] _graphics;
            private readonly float[] _alphas;

            public EndButton(Button button)
            {
                _button = button;
                _graphics = button.GetComponentsInChildren<Graphic>(true);
                _alphas = new float[_graphics.Length];
                for (int i = 0; i < _graphics.Length; i++) _alphas[i] = _graphics[i].color.a;
            }

            public void Show(bool isUsable, float endAlpha)
            {
                _button.interactable = isUsable;
                for (int i = 0; i < _graphics.Length; i++)
                {
                    if (_graphics[i] == _button.targetGraphic && _button.transition != Selectable.Transition.None) continue;
                    Color color = _graphics[i].color;
                    color.a = isUsable ? _alphas[i] : _alphas[i] * endAlpha;
                    _graphics[i].color = color;
                }
            }
        }
    }
}
