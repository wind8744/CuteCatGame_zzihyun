using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.CatPool.UI
{
    /// <summary>여럿 가운데 하나를 고르는 단추. 고른 것은 바탕의 색과 발자국 표시 둘로, 아직 못 얻은 것은 흐린 그림과 자물쇠로 보인다. 못 얻은 것도 눌린다: 얻는 법을 말해야 한다.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ChoiceButton : MonoBehaviour
    {
        private const float LockedAlpha = 0.55f;

        [SerializeField] private Image _plate;
        [SerializeField] private Image _mark;
        [SerializeField] private Color _chosenColor = Color.white;

        [Header("Only for things that are earned")]
        [SerializeField] private Image _picture;
        [SerializeField] private Image _lock;

        private Button _button;

        /// <summary>눌렸다. 눌린 단추를 함께 준다.</summary>
        public event Action<ChoiceButton> Pressed;

        public bool IsChosen { get; private set; }
        public bool IsLocked { get; private set; }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        public void Show(bool isChosen, bool isLocked = false)
        {
            IsChosen = isChosen;
            IsLocked = isLocked;
            _plate.color = isChosen ? _chosenColor : Color.white;
            _mark.enabled = isChosen;
            if (_lock != null) _lock.enabled = isLocked;
            if (_picture == null) return;
            Color picture = _picture.color;
            picture.a = isLocked ? LockedAlpha : 1f;
            _picture.color = picture;
        }

        private void OnClicked() => Pressed?.Invoke(this);
    }
}
