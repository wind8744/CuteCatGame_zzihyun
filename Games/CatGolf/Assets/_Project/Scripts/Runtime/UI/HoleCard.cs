using UnityEngine;
using UnityEngine.Localization.Components;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.UI
{
    /// <summary>홀이 열릴 때 위의 이름 바로 밑에 잠깐 뜨는 규칙서 한 조와 고양이의 한 수의 타수 (허브 §4.1, §6.5). 누름을 받지 않고, 당기기 시작하면 바로 물러난다. 일시정지 판이 같은 조문을 보이면 숨는다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class HoleCard : MonoBehaviour
    {
        private const float ShowTime = 3f;
        private const float FadeInTime = 0.15f;
        private const float FadeOutTime = 0.2f;

        [SerializeField] private LocalizeStringEvent _rule;
        [Tooltip("The cat's best. Shows how many strokes it takes until it is earned.")]
        [SerializeField] private StampSlot _trick;

        private CanvasGroup _group;
        private HolePlay _play;
        private float _left;

        /// <summary>보이는 정도 (0–1).</summary>
        public float Alpha => _group.alpha;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_play == null) return;
            bool isTouched = _play.IsHeld || _play.Session.IsRolling;
            _left = isTouched ? 0f : _left - Time.deltaTime;
            float target = _left > 0f ? 1f : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.deltaTime / (target > 0f ? FadeInTime : FadeOutTime));
            if (_left <= 0f && _group.alpha <= 0f) _play = null;
        }

        /// <param name="ruleKey">보일 조문의 키 (GameFlow.RuleKeyOf).</param>
        /// <param name="hasTrick">고양이의 한 수를 이미 해냈다.</param>
        public void Show(int number, string ruleKey, bool hasTrick, HolePlay play)
        {
            _play = play;
            _left = ShowTime;
            _rule.SetEntry(ruleKey);
            _trick.SetTarget(HoleNumbers.BestStrokesOf(number));
            _trick.Show(hasTrick);
        }

        /// <summary>바로 치운다. 다시 뜨지 않는다.</summary>
        public void Hide()
        {
            _play = null;
            _group.alpha = 0f;
        }
    }
}
