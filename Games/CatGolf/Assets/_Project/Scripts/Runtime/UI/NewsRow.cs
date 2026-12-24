using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace CatGames.CatGolf.UI
{
    /// <summary>새 소식의 딱지 한 장. 새 공은 딱지에서 톡 튀어나왔다 앉는다. 시간이 지나면 저절로 옅어진다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NewsRow : MonoBehaviour
    {
        private const float ShowTime = 1.7f;
        private const float FadeTime = 0.15f;
        private const float PopTime = 0.42f;
        private const float PopGrow = 0.45f;
        private const float PopHeight = 26f;

        // 한 프레임이 보탤 수 있는 시간 (초). 앱이 뒤에 있던 시간은 본 시간이 아니다.
        private const float MostStep = 0.1f;

        // 튀어 오르는 동안 커졌다가 앉으며 제 크기가 되는 때 (0–1)
        private const float PopPeak = 0.4f;

        [SerializeField] private Image _icon;
        [SerializeField] private LocalizeStringEvent _line;

        private CanvasGroup _group;
        private Vector2 _iconHome;
        private float _left;
        private float _popTime;
        private bool _isPopping;

        /// <summary>보이는 정도 (0–1).</summary>
        public float Alpha => _group.alpha;

        /// <summary>아직 보이는 중이다.</summary>
        public bool IsBusy => _left > 0f || _group.alpha > 0f;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _iconHome = _icon.rectTransform.anchoredPosition;
        }

        private void Update()
        {
            if (!IsBusy) return;
            float seconds = Mathf.Min(Time.unscaledDeltaTime, MostStep);
            _left -= seconds;
            _group.alpha = Mathf.MoveTowards(_group.alpha, _left > FadeTime ? 1f : 0f, seconds / FadeTime);
            if (_isPopping) Pop(seconds);
        }

        /// <param name="pops">그림이 톡 튀어나온다.</param>
        public void Show(Sprite icon, string key, object value, bool pops)
        {
            _icon.sprite = icon;
            LabelText.Show(_line, key, value);
            _left = ShowTime;
            _isPopping = pops;
            _popTime = 0f;
            PlaceIcon(0f, pops ? 0f : 1f);
        }

        public void Clear()
        {
            _left = 0f;
            if (_group != null) _group.alpha = 0f;
        }

        private void Pop(float seconds)
        {
            _popTime += seconds;
            float part = Mathf.Clamp01(_popTime / PopTime);
            float size = part < PopPeak
                ? Mathf.SmoothStep(0f, 1f + PopGrow, part / PopPeak)
                : Mathf.SmoothStep(1f + PopGrow, 1f, (part - PopPeak) / (1f - PopPeak));
            PlaceIcon(PopHeight * 4f * part * (1f - part), size);
            _isPopping = part < 1f;
        }

        private void PlaceIcon(float lift, float size)
        {
            _icon.rectTransform.anchoredPosition = _iconHome + new Vector2(0f, lift);
            _icon.rectTransform.localScale = new Vector3(size, size, 1f);
        }
    }
}
