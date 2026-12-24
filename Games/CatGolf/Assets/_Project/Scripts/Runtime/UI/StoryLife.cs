using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 이야기의 그림 위에서 살짝 움직이는 것: 바람에 흔들리는 깃털과 풀, 떠오르는 볕의 먼지(밤에는 반짝이는 별), 일렁이는 등불. 그림마다 하나씩 있다.
    /// 자리와 때는 차례로 정해져 있어 무작위가 없다. 흔들림 줄이기를 켜면 놓인 대로 서 있다.
    /// </summary>
    public sealed class StoryLife : MonoBehaviour
    {
        private const float SwaySpeed = 1.5f;
        private const float GustSpeed = 0.37f;
        private const float GustShare = 0.6f;
        private const float MoteTime = 4.5f;
        private const float MostMoteAlpha = 0.9f;
        private const float FlickerSpeed = 2.3f;
        private const float FlickerShare = 0.3f;

        // 이웃끼리 때가 어긋나게 하는 비율 (황금비의 역수)
        private const float PhaseStep = 0.618034f;

        [Tooltip("Turned around their pivots.")]
        [SerializeField] private RectTransform[] _swaying = Array.Empty<RectTransform>();
        [SerializeField] private float _swayDegrees = 4f;
        [Tooltip("Fade in and out where they stand.")]
        [SerializeField] private Image[] _motes = Array.Empty<Image>();
        [Tooltip("How far a mote floats up in one life, in points. 0 for the stars.")]
        [SerializeField] private float _moteRise;
        [Tooltip("The lamp. May be empty.")]
        [SerializeField] private Image _glow;

        private DeviceSettings _settings;
        private Vector2[] _homes;
        private float _glowAlpha;
        private float _time;

        private void Awake()
        {
            _settings = Services.Get<DeviceSettings>();
            _homes = Array.ConvertAll(_motes, mote => mote.rectTransform.anchoredPosition);
            if (_glow != null) _glowAlpha = _glow.color.a;
        }

        private void Update()
        {
            bool isCalm = _settings.IsReduceShakeOn;
            if (!isCalm) _time += Time.unscaledDeltaTime;
            for (int i = 0; i < _swaying.Length; i++) _swaying[i].localRotation = Quaternion.Euler(0f, 0f, isCalm ? 0f : SwayOf(i));
            for (int i = 0; i < _motes.Length; i++) Float(i);
            if (_glow != null) Fade(_glow, _glowAlpha * (1f - FlickerShare * Mathf.PerlinNoise1D(_time * FlickerSpeed)));
        }

        // 천천히 흔들리다가 이따금 바람이 세진다
        private float SwayOf(int index)
        {
            float gust = 1f - GustShare + GustShare * Mathf.Sin((_time * GustSpeed + index * 0.1f) * 2f * Mathf.PI);
            return _swayDegrees * gust * Mathf.Sin(_time * SwaySpeed + index * PhaseStep);
        }

        private void Float(int index)
        {
            float part = (_time / MoteTime + index * PhaseStep) % 1f;
            _motes[index].rectTransform.anchoredPosition = _homes[index] + new Vector2(0f, _moteRise * (part - 0.5f));
            Fade(_motes[index], MostMoteAlpha * Mathf.Sin(part * Mathf.PI));
        }

        private static void Fade(Image image, float alpha)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }
    }
}
