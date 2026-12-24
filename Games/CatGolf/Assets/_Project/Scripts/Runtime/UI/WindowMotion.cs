using UnityEngine;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 창 하나를 여닫는 짧은 움직임: 아래에서 조금 올라오며 짙어진다. 흔들림 줄이기를 켜면 짙어지기만 한다. 멈춘 시간에도 움직인다.
    /// 다 열리기 전에는 창 안이 눌리지 않고, 다 닫힐 때까지 창이 뒤를 막는다: 두 번 두드린 손가락이 엉뚱한 것을 누르지 않는다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class WindowMotion : MonoBehaviour
    {
        private const float OpenTime = 0.2f;
        private const float CloseTime = 0.15f;
        private const float Rise = 26f;

        [Tooltip("Fills the window and carries everything that moves. Its place at rest is zero.")]
        [SerializeField] private RectTransform _body;

        private CanvasGroup _group;
        private DeviceSettings _settings;
        private float _shown;

        /// <summary>열려 있거나 열리는 중이다.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>다 열려서 창 안이 눌린다.</summary>
        public bool IsReady => IsOpen && _shown >= 1f;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _settings = Services.Get<DeviceSettings>();
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / (IsOpen ? OpenTime : CloseTime));
            Draw();
            if (!IsOpen && _shown <= 0f) gameObject.SetActive(false);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            gameObject.SetActive(true);
            Draw();
        }

        public void Close()
        {
            IsOpen = false;
            if (isActiveAndEnabled) Draw();
        }

        /// <summary>움직임 없이 바로 치운다.</summary>
        public void CloseNow()
        {
            IsOpen = false;
            _shown = 0f;
            gameObject.SetActive(false);
        }

        private void Draw()
        {
            float left = 1f - _shown;
            _group.alpha = 1f - left * left;
            _group.interactable = IsReady;
            _body.anchoredPosition = new Vector2(0f, _settings.IsReduceShakeOn ? 0f : -Rise * left * left);
        }
    }
}
