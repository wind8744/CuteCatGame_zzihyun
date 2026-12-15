using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>음량 한 줄: 작게, 크게 단추와 칸. 칸의 수가 단계의 수다.</summary>
    public sealed class SettingVolume : MonoBehaviour
    {
        [SerializeField] private Button _lessButton;
        [SerializeField] private Button _moreButton;
        [SerializeField] private Image[] _pips = Array.Empty<Image>();
        [SerializeField] private Color _onColor = Color.green;
        [SerializeField] private Color _offColor = Color.gray;

        private int _level;

        /// <summary>눌려서 음량이 바뀌었다 (0..1).</summary>
        public event Action<float> Changed;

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
            for (int i = 0; i < _pips.Length; i++) _pips[i].color = i < _level ? _onColor : _offColor;
        }

        private void Step(int by)
        {
            int level = Mathf.Clamp(_level + by, 0, _pips.Length);
            if (level == _level) return;
            float volume = (float)level / _pips.Length;
            Show(volume);
            Changed?.Invoke(volume);
        }

        private void OnLessButtonClicked()
        {
            Step(-1);
        }

        private void OnMoreButtonClicked()
        {
            Step(1);
        }
    }
}
