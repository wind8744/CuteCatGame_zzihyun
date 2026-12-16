using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.UI;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 연습의 안내 (허브 §11.1): 낱말 넷 이하의 글, 누를 자리를 짚는 손가락, 장면의 점 다섯, 건너뛰기.
    /// 터치스크린이 없으면 누를 키도 적는다. 조작을 가리지 않게 누름은 건너뛰기만 받는다.
    /// </summary>
    public sealed class PracticePanel : MonoBehaviour
    {
        // 손가락이 한 번 하는 일의 모습
        private const float PressedScale = 0.86f;

        [SerializeField] private GameObject _content;
        [SerializeField] private SafeAreaFitter _fitter;

        // PracticeGoal 의 순서
        [SerializeField] private CanvasGroup[] _lines = Array.Empty<CanvasGroup>();
        [SerializeField] private CanvasGroup[] _keys = Array.Empty<CanvasGroup>();
        [SerializeField] private CanvasGroup _armoredLine;
        [SerializeField] private CanvasGroup _praise;

        // 놓친 뒤에 때를 짚어 주는 두 말과, 해내지 못하고 넘어갈 때의 말
        [SerializeField] private CanvasGroup _waitLine;
        [SerializeField] private CanvasGroup _nowLine;
        [SerializeField] private CanvasGroup _passedLine;
        [SerializeField] private Image[] _dots = Array.Empty<Image>();
        [SerializeField] private Button _skipButton;

        // 건너뛰는 키의 이름 (터치스크린이 없을 때)
        [SerializeField] private CanvasGroup _skipKey;

        // 스틱과 밀치기 단추의 자리에 선 손가락. 왼손 조작이면 서로 자리를 바꾼다.
        [SerializeField] private RectTransform _stickHand;
        [SerializeField] private RectTransform _shoveHand;
        [SerializeField] private CanvasGroup _stickGroup;
        [SerializeField] private CanvasGroup _shoveGroup;

        [Header("Feel")]
        [SerializeField] private Color _dotOn = Color.yellow;
        [SerializeField] private Color _dotOff = Color.gray;
        [SerializeField] private float _slide = 110f;
        [SerializeField] private float _slideSeconds = 1.4f;
        [SerializeField] private float _tapSeconds = 0.8f;
        [SerializeField] private float _holdSeconds = 1.9f;

        // 한 번의 동작에서 누르고 있는 몫
        [SerializeField] private float _tapShare = 0.35f;
        [SerializeField] private float _holdShare = 0.75f;

        private EventBus _bus;
        private PracticeStep _step;
        private bool _isLeftHanded;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<PracticeStep>(OnPracticeStep);
            _bus.Subscribe<PauseChanged>(OnPauseChanged);
            _skipButton.onClick.AddListener(OnSkipButtonClicked);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<PracticeStep>(OnPracticeStep);
            _bus.Unsubscribe<PauseChanged>(OnPauseChanged);
            _skipButton.onClick.RemoveListener(OnSkipButtonClicked);
        }

        private void Update()
        {
            if (!_content.activeSelf) return;
            float time = Time.unscaledTime;
            switch (_step.Goal)
            {
                case PracticeGoal.Move:
                    // 스틱의 가운데를 짚고 위로 민다
                    float k = Mathf.Clamp01(time % _slideSeconds / _slideSeconds * 1.5f);
                    _stickHand.localPosition = new Vector3(0f, Mathf.SmoothStep(0f, _slide, k), 0f);
                    break;
                case PracticeGoal.Charge:
                case PracticeGoal.Break:
                    Press(time, _holdSeconds, _holdShare);
                    break;
                default:
                    // 때를 짚어 주는 동안에는 손가락도 그 순간에만 누른다
                    if (_step.Help == PracticeHelp.None) Press(time, _tapSeconds, _tapShare);
                    else _shoveHand.localScale = Vector3.one * (_step.Help == PracticeHelp.Now ? PressedScale : 1f);
                    break;
            }
        }

        private void Press(float time, float seconds, float share)
        {
            bool isDown = time % seconds < seconds * share;
            _shoveHand.localScale = Vector3.one * (isDown ? PressedScale : 1f);
        }

        // 손가락은 조작과 같은 자리에 선다: 왼손 조작이면 좌우를 바꾼다
        private void FollowHand()
        {
            bool isLeftHanded = Services.Get<DeviceSettings>().IsLeftHanded;
            if (isLeftHanded == _isLeftHanded) return;
            _isLeftHanded = isLeftHanded;
            _fitter.Rebase(OnRebasing);
        }

        private void OnRebasing()
        {
            MatchControls.Mirror((RectTransform)_stickHand.parent);
            MatchControls.Mirror((RectTransform)_shoveHand.parent);
        }

        private static void Show(CanvasGroup group, bool isShown)
        {
            group.alpha = isShown ? 1f : 0f;
        }

        private void OnPracticeStep(PracticeStep step)
        {
            _step = step;
            _content.SetActive(true);
            FollowHand();
            int goal = (int)step.Goal;
            bool isTeaching = !step.IsDone && !step.IsPassed;
            bool isHelped = step.Help != PracticeHelp.None;
            bool hasTouch = Touchscreen.current != null;
            for (int i = 0; i < _lines.Length; i++) Show(_lines[i], isTeaching && i == goal && !step.IsArmored && !isHelped);
            for (int i = 0; i < _keys.Length; i++) Show(_keys[i], isTeaching && i == goal && !hasTouch);
            Show(_skipKey, !hasTouch);
            Show(_armoredLine, isTeaching && step.IsArmored);
            Show(_praise, step.IsDone);
            Show(_waitLine, isTeaching && !step.IsArmored && step.Help == PracticeHelp.Wait);
            Show(_nowLine, isTeaching && !step.IsArmored && step.Help == PracticeHelp.Now);
            Show(_passedLine, step.IsPassed);
            Show(_stickGroup, isTeaching && hasTouch && step.Goal == PracticeGoal.Move);
            Show(_shoveGroup, isTeaching && hasTouch && step.Goal != PracticeGoal.Move && !step.IsArmored);
            for (int i = 0; i < _dots.Length; i++) _dots[i].color = i < step.Index || (i == step.Index && step.IsDone) ? _dotOn : _dotOff;
        }

        // 멈춘 동안에는 감춘다: 건너뛰기의 Enter 가 일시정지 창의 것과 겹치지 않게. 돌아올 때 바뀐 손에 맞춘다.
        private void OnPauseChanged(PauseChanged change)
        {
            if (_step.Count == 0) return;
            _content.SetActive(!change.IsPaused);
            if (!change.IsPaused) FollowHand();
        }

        private void OnSkipButtonClicked()
        {
            _bus.Publish(new PracticeSkipRequested());
        }
    }
}
