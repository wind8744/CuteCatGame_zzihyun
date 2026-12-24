using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 넣은 뒤 아래에서 올라오는 결과 띠 (허브 §11): 타수의 이름, 도장 셋, 다시, 다음. 도장은 하나씩 쿵 찍힌다.
    /// 띠의 바탕은 누름을 받지 않는다: 아무 데나 눌러 다음 홀로 간다. 왼손 배치면 단추가 왼쪽, 도장이 오른쪽이다.
    /// </summary>
    public sealed class ResultBand : MonoBehaviour
    {
        private const float RiseTime = 0.25f;
        private const float FirstStamp = 0.3f;
        private const float StampGap = 0.2f;
        private const float StampTime = 0.14f;
        private const float StampFrom = 1.9f;
        private const float EmptyAlpha = 0.18f;
        private const float PulseSpeed = 5f;
        private const float PulseSize = 0.05f;
        private const float NotYet = -1f;

        [SerializeField] private RectTransform _plate;
        [SerializeField] private LocalizeStringEvent _score;
        [Tooltip("In the cup, par, the cat's best: in this order.")]
        [SerializeField] private CanvasGroup[] _stamps = Array.Empty<CanvasGroup>();
        [SerializeField] private Button _restart;
        [SerializeField] private Button _next;
        [SerializeField] private SoundSetAsset _sounds;

        private readonly bool[] _isEarned = new bool[3];
        private readonly bool[] _isStamped = new bool[3];
        private SoundPlayer _player;
        private DeviceSettings _settings;
        private bool _isMirrored;
        private float _time;
        private float _jingleAt = NotYet;
        private bool _canGoOn;

        public event Action RestartPressed;
        public event Action NextPressed;

        /// <summary>띠가 올라와 있다.</summary>
        public bool IsShown => _plate.gameObject.activeSelf;

        private static GolfSoundId SoundOf(int stamp)
        {
            return stamp == 0 ? GolfSoundId.StampIn : stamp == 1 ? GolfSoundId.StampPar : GolfSoundId.StampBest;
        }

        private void Awake()
        {
            _plate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _restart.onClick.AddListener(OnRestartClicked);
            _next.onClick.AddListener(OnNextClicked);
        }

        private void Start()
        {
            _player = Services.Get<SoundPlayer>();
            _settings = Services.Get<DeviceSettings>();
        }

        private void Update()
        {
            if (!IsShown) return;
            FollowHand();
            _time += Time.deltaTime;
            Rise();
            for (int i = 0; i < _stamps.Length; i++) Stamp(i);
            if (_jingleAt >= 0f && _time >= _jingleAt)
            {
                _jingleAt = NotYet;
                _player.Play(_sounds.Get(GolfSoundId.JingleAce));
                _player.DipMusic(_sounds.JingleDip, _sounds.JingleDipHold, _sounds.JingleDipReturn);
            }

            float pulse = _canGoOn ? 1f + PulseSize * (1f + Mathf.Sin(Time.unscaledTime * PulseSpeed)) : 1f;
            _next.transform.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void OnDisable()
        {
            _restart.onClick.RemoveListener(OnRestartClicked);
            _next.onClick.RemoveListener(OnNextClicked);
        }

        /// <summary>띠를 올린다.</summary>
        public void Show(HoleResult result)
        {
            _time = 0f;
            _isEarned[0] = true;
            _isEarned[1] = result.IsPar;
            _isEarned[2] = result.IsBest;
            _jingleAt = result.Strokes == 1 ? FirstStamp + 2f * StampGap + StampTime + _sounds.JingleDelay : NotYet;
            for (int i = 0; i < _stamps.Length; i++)
            {
                _isStamped[i] = false;
                _stamps[i].alpha = EmptyAlpha;
                _stamps[i].transform.localScale = Vector3.one;
            }

            _score.SetEntry(GameText.Score(result.Name));
            _plate.gameObject.SetActive(true);
            Rise();
        }

        public void Hide()
        {
            if (IsShown) _plate.gameObject.SetActive(false);
        }

        /// <summary>누르면 넘어갈 수 있게 되면 다음 단추가 숨쉰다.</summary>
        public void SetCanGoOn(bool canGoOn)
        {
            _canGoOn = canGoOn;
        }

        private void FollowHand()
        {
            if (_settings.IsLeftHanded == _isMirrored) return;
            _isMirrored = _settings.IsLeftHanded;
            HoleHud.Mirror((RectTransform)_restart.transform);
            HoleHud.Mirror((RectTransform)_next.transform);
            HoleHud.Mirror((RectTransform)_score.transform);
            foreach (CanvasGroup stamp in _stamps) HoleHud.Mirror((RectTransform)stamp.transform);

            // 도장은 자리만 옮기고 차례는 왼쪽부터 그대로다
            var first = (RectTransform)_stamps[0].transform;
            var last = (RectTransform)_stamps[_stamps.Length - 1].transform;
            (first.anchoredPosition, last.anchoredPosition) = (last.anchoredPosition, first.anchoredPosition);
        }

        private void Rise()
        {
            float left = 1f - Mathf.Clamp01(_time / RiseTime);
            _plate.anchoredPosition = new Vector2(0f, -_plate.rect.height * left * left);
        }

        private void Stamp(int index)
        {
            if (!_isEarned[index]) return;
            float part = (_time - FirstStamp - index * StampGap) / StampTime;
            if (part < 0f) return;
            float size = Mathf.Lerp(StampFrom, 1f, part * part);
            _stamps[index].transform.localScale = new Vector3(size, size, 1f);
            _stamps[index].alpha = 1f;
            if (_isStamped[index] || part < 1f) return;
            _isStamped[index] = true;
            _player.Play(_sounds.Get(SoundOf(index)));
        }

        private void OnRestartClicked()
        {
            RestartPressed?.Invoke();
        }

        private void OnNextClicked()
        {
            NextPressed?.Invoke();
        }
    }
}
