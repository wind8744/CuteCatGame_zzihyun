using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Play;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 홀 화면의 숫자, 이름, 단추 (허브 §11): 위에는 홀 번호와 이름, "타수/파", 아래에는 앞뒤 홀, 남은 덮치기, 저절로 느려지기, 다시 하기.
    /// 단추 위의 그림은 S3 까지 ShapeHudArt 가 도형으로 그린다.
    /// </summary>
    public sealed class HoleHud : MonoBehaviour
    {
        private const float DimAlpha = 0.35f;
        private const float PulseSpeed = 6f;
        private const float PulseSize = 0.18f;

        [SerializeField] private TMP_Text _hole;
        [SerializeField] private TMP_Text _strokes;
        [Tooltip("Shows the hole's name from the text table.")]
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private Button _slow;
        [SerializeField] private Button _restart;
        [SerializeField] private CanvasGroup _slowGroup;
        [SerializeField] private CanvasGroup _pounceLeft;
        [SerializeField] private GameObject _suspended;

        private Transform _nextPlate;
        private int _shownStrokes = -1;
        private int _shownPar = -1;

        public event Action RestartPressed;
        public event Action NextPressed;
        public event Action PreviousPressed;
        public event Action SlowPressed;

        private void Awake()
        {
            _nextPlate = _next.transform;
        }

        private void OnEnable()
        {
            _previous.onClick.AddListener(OnPreviousClicked);
            _next.onClick.AddListener(OnNextClicked);
            _slow.onClick.AddListener(OnSlowClicked);
            _restart.onClick.AddListener(OnRestartClicked);
        }

        private void OnDisable()
        {
            _previous.onClick.RemoveListener(OnPreviousClicked);
            _next.onClick.RemoveListener(OnNextClicked);
            _slow.onClick.RemoveListener(OnSlowClicked);
            _restart.onClick.RemoveListener(OnRestartClicked);
        }

        /// <summary>열린 홀의 번호와 이름. 이름은 표가 지금 언어로 채운다.</summary>
        public void ShowHole(int number)
        {
            _hole.text = number.ToString();
            _name.SetEntry(GameText.HoleName(number));
        }

        /// <summary>프레임마다 부른다. 바뀐 것만 고친다.</summary>
        public void Show(HolePlay play, bool canGoOn)
        {
            int strokes = play.Session.Strokes;
            int par = play.Field.Hole.Par;
            if (strokes != _shownStrokes || par != _shownPar)
            {
                _shownStrokes = strokes;
                _shownPar = par;
                _strokes.text = strokes + "/" + par;
            }

            bool isPounceLeft = !play.Session.IsRolling || !play.Session.Stroke.HasPounced;
            SetAlpha(_pounceLeft, isPounceLeft ? 1f : DimAlpha);
            SetAlpha(_slowGroup, play.IsAutoSlowOn ? 1f : DimAlpha);
            float pulse = canGoOn ? 1f + PulseSize * (1f + Mathf.Sin(Time.unscaledTime * PulseSpeed)) : 1f;
            _nextPlate.localScale = new Vector3(pulse, pulse, 1f);
            if (_suspended.activeSelf != play.IsSuspended) _suspended.SetActive(play.IsSuspended);
        }

        private static void SetAlpha(CanvasGroup group, float alpha)
        {
            if (group.alpha != alpha) group.alpha = alpha;
        }

        private void OnPreviousClicked()
        {
            PreviousPressed?.Invoke();
        }

        private void OnNextClicked()
        {
            NextPressed?.Invoke();
        }

        private void OnSlowClicked()
        {
            SlowPressed?.Invoke();
        }

        private void OnRestartClicked()
        {
            RestartPressed?.Invoke();
        }
    }
}
