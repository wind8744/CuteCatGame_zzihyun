using System;
using UnityEngine;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 화면이 큰 기기(iPad)에서 조작의 그림과 스틱의 거리를 엄지에 맞게 줄인다 (ControlSize, 허브 §6.1). 폰에서는 아무것도 바꾸지 않는다.
    /// 구석에 붙은 그림은 그 구석 쪽으로 자리와 크기를 함께 줄이고, 스틱은 끝까지 미는 거리를 줄인다. 누르는 구역은 그대로다.
    /// 손에 드는 기기에서만 스스로 맞춘다 (화면의 크기가 바뀔 때마다). 에디터와 테스트는 Apply 에 DPI 를 넣어 본다.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class ControlSizer : MonoBehaviour
    {
        [SerializeField] private SafeAreaFitter _fitter;

        // 화면 아래의 구석에 붙은 그림들 (SafeAreaFitter 의 목록에 든 것): 자리와 크기를 줄인다
        [SerializeField] private RectTransform[] _cornerArt = Array.Empty<RectTransform>();

        // 손가락이 닿은 자리에 서는 그림들 (스틱의 받침과 손잡이): 크기만 줄인다
        [SerializeField] private RectTransform[] _sized = Array.Empty<RectTransform>();

        // 없어도 된다 (연습의 손가락만 있는 캔버스)
        [SerializeField] private TouchStick _stick;

        // 스틱을 끝까지 미는 거리 (캔버스 단위). 스틱이 없는 캔버스도 같은 값으로 잰다.
        [SerializeField] private float _radius = 150f;

        // 그 거리의 상한 (mm). 폰은 8–9 mm 다.
        [SerializeField] private float _maxTravelMm = 12f;
        [SerializeField] private float _minScale = 0.5f;

        private Canvas _canvas;
        private Action _onRebasing;
        private float _ratio = 1f;
        private bool _isReady;

        /// <summary>지금 곱해 둔 배율. 폰은 1 이다.</summary>
        public float AppliedScale { get; private set; } = 1f;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _onRebasing = OnRebasing;
        }

        private void Start()
        {
            _isReady = true;
            FitDevice();
        }

        // 화면의 크기나 캔버스의 배율이 바뀌었다 (iPad 의 창 나누기)
        private void OnRectTransformDimensionsChange()
        {
            if (_isReady) FitDevice();
        }

        /// <summary>기기가 알려 준 DPI 로 맞춘다. 0 이거나 터무니없는 값이면 화면비로 짐작한다 (ControlSize.TrustedDpi).</summary>
        public void Apply(float dpi)
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            Vector2 pixels = ((RectTransform)transform).rect.size * _canvas.scaleFactor;
            float scale = ControlSize.Scale(_radius, _canvas.scaleFactor, pixels, dpi, _maxTravelMm, _minScale);
            if (Mathf.Approximately(scale, AppliedScale)) return;

            _ratio = scale / AppliedScale;
            AppliedScale = scale;
            _fitter.Rebase(_onRebasing ??= OnRebasing);
            for (int i = 0; i < _sized.Length; i++) _sized[i].localScale = Vector3.one * scale;
            if (_stick != null) _stick.SetRadius(_radius * scale);
        }

        // 마우스와 키보드의 화면에는 엄지가 없다
        private void FitDevice()
        {
            if (SystemInfo.deviceType == DeviceType.Handheld) Apply(Screen.dpi);
        }

        // 여백 0 의 자리에서 구석 쪽으로 당긴다. 왼손 배치로 뒤집힌 뒤에도 구석은 구석이다.
        private void OnRebasing()
        {
            for (int i = 0; i < _cornerArt.Length; i++)
            {
                _cornerArt[i].anchoredPosition *= _ratio;
                _cornerArt[i].localScale = Vector3.one * AppliedScale;
            }
        }
    }
}
