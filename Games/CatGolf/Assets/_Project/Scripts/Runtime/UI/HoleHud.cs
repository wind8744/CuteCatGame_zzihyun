using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Play;
using CatGames.Core;
using CatGames.Core.Settings;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 홀 화면의 띠 (허브 §11): 위에는 홀 번호와 이름, 타수, 파, 일시정지. 아래에는 다시 하기, 오래 막히면 반대쪽에 "이 홀은 나중에". 왼손 배치면 둘이 자리를 바꾼다.
    /// 덮칠 수 있는지는 여기서 말하지 않는다: 공을 두른 고리가 말한다.
    /// </summary>
    public sealed class HoleHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _hole;
        [SerializeField] private TMP_Text _strokes;
        [SerializeField] private TMP_Text _par;
        [Tooltip("Shows the hole's name from the text table.")]
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private Button _pause;
        [SerializeField] private Button _restart;
        [Tooltip("Leave this hole for later. Comes after many strokes.")]
        [SerializeField] private Button _later;
        [SerializeField] private GameObject _suspended;

        private DeviceSettings _settings;
        private bool _isMirrored;
        private int _shownStrokes = -1;
        private int _shownPar = -1;
        private bool _isBottomShown = true;

        public event Action RestartPressed;
        public event Action PausePressed;
        public event Action LaterPressed;

        private void OnEnable()
        {
            _restart.onClick.AddListener(OnRestartClicked);
            _pause.onClick.AddListener(OnPauseClicked);
            _later.onClick.AddListener(OnLaterClicked);
        }

        private void Start()
        {
            _settings = Services.Get<DeviceSettings>();
        }

        // 누르는 것만 뒤집는다. 위의 띠는 읽는 것이라 그대로다.
        private void Update()
        {
            if (_settings.IsLeftHanded == _isMirrored) return;
            _isMirrored = _settings.IsLeftHanded;
            Mirror((RectTransform)_restart.transform);
            Mirror((RectTransform)_later.transform);
        }

        private void OnDisable()
        {
            _restart.onClick.RemoveListener(OnRestartClicked);
            _pause.onClick.RemoveListener(OnPauseClicked);
            _later.onClick.RemoveListener(OnLaterClicked);
        }

        /// <summary>열린 홀의 번호와 이름. 이름은 표가 지금 언어로 채운다.</summary>
        public void ShowHole(int number)
        {
            _hole.text = number.ToString();
            _name.SetEntry(GameText.HoleName(number));
        }

        /// <summary>프레임마다 부른다. 바뀐 것만 고친다.</summary>
        public void Show(HolePlay play)
        {
            int strokes = play.Session.Strokes;
            int par = play.Field.Hole.Par;
            if (strokes != _shownStrokes)
            {
                _shownStrokes = strokes;
                _strokes.text = strokes.ToString();
            }

            if (par != _shownPar)
            {
                _shownPar = par;
                _par.text = par.ToString();
            }

            if (_suspended.activeSelf != play.IsSuspended) _suspended.SetActive(play.IsSuspended);
        }

        /// <summary>"이 홀은 나중에" 를 보인다.</summary>
        public void ShowLater(bool isShown)
        {
            if (_later.gameObject.activeSelf != isShown) _later.gameObject.SetActive(isShown);
        }

        /// <summary>결과 띠가 올라오면 아래의 것을 치운다: 띠의 빈 곳을 눌러 다시 하기가 되면 안 된다.</summary>
        public void ShowBottom(bool isShown)
        {
            if (_isBottomShown == isShown) return;
            _isBottomShown = isShown;
            _restart.gameObject.SetActive(isShown);
        }

        /// <summary>부모의 세로 가운데를 축으로 자리를 뒤집는다.</summary>
        internal static void Mirror(RectTransform rect)
        {
            Vector2 min = rect.anchorMin;
            Vector2 max = rect.anchorMax;
            Vector2 position = rect.anchoredPosition;
            rect.anchorMin = new Vector2(1f - max.x, min.y);
            rect.anchorMax = new Vector2(1f - min.x, max.y);
            rect.anchoredPosition = new Vector2(-position.x, position.y);
        }

        private void OnRestartClicked()
        {
            RestartPressed?.Invoke();
        }

        private void OnPauseClicked()
        {
            PausePressed?.Invoke();
        }

        private void OnLaterClicked()
        {
            LaterPressed?.Invoke();
        }
    }
}
