using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using TMPro;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 홀 화면의 띠 (허브 §11): 위에는 홀 번호와 이름, 타수, 파, 일시정지. 아래에는 덮치기가 남았는지 보이는 앞발과 다시 하기.
    /// 앞발은 단추가 아니다: 누름을 받지 않으므로 거기서 당기기를 시작해도 된다.
    /// </summary>
    public sealed class HoleHud : MonoBehaviour
    {
        // 화면의 그림은 3 px 이 1 pt 다
        private const float PixelsPerPoint = 3f;

        [SerializeField] private TMP_Text _hole;
        [SerializeField] private TMP_Text _strokes;
        [SerializeField] private TMP_Text _par;
        [Tooltip("Shows the hole's name from the text table.")]
        [SerializeField] private LocalizeStringEvent _name;
        [SerializeField] private Button _pause;
        [SerializeField] private Button _restart;
        [Tooltip("The paw at the bottom: it reaches in while the pounce is left.")]
        [SerializeField] private Image _arm;
        [SerializeField] private GameObject _suspended;
        [SerializeField] private HeroLookAsset _look;

        private int _shownStrokes = -1;
        private int _shownPar = -1;
        private bool _isArmReady;
        private bool _isBottomShown = true;

        public event Action RestartPressed;
        public event Action PausePressed;

        private void Awake()
        {
            ShowArm(true);
        }

        private void OnEnable()
        {
            _restart.onClick.AddListener(OnRestartClicked);
            _pause.onClick.AddListener(OnPauseClicked);
        }

        private void OnDisable()
        {
            _restart.onClick.RemoveListener(OnRestartClicked);
            _pause.onClick.RemoveListener(OnPauseClicked);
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

            bool isPounceLeft = !play.Session.IsRolling || !play.Session.Stroke.HasPounced;
            if (_isArmReady != isPounceLeft) ShowArm(isPounceLeft);
            if (_suspended.activeSelf != play.IsSuspended) _suspended.SetActive(play.IsSuspended);
        }

        /// <summary>결과 띠가 올라오면 아래의 것을 치운다: 띠의 빈 곳을 눌러 다시 하기가 되면 안 된다.</summary>
        public void ShowBottom(bool isShown)
        {
            if (_isBottomShown == isShown) return;
            _isBottomShown = isShown;
            _restart.gameObject.SetActive(isShown);
            _arm.enabled = isShown;
        }

        private void ShowArm(bool isReady)
        {
            _isArmReady = isReady;
            _arm.sprite = isReady ? _look.ArmReady : _look.ArmUsed;
            _arm.rectTransform.sizeDelta = _arm.sprite.rect.size / PixelsPerPoint;
        }

        private void OnRestartClicked()
        {
            RestartPressed?.Invoke();
        }

        private void OnPauseClicked()
        {
            PausePressed?.Invoke();
        }
    }
}
