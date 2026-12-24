using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;

namespace CatGames.CatGolf.UI
{
    /// <summary>새로 얻은 것을 한 줄씩 차례로 보이는 딱지: 새 기록, 공, 부칙, 오늘의 홀. 누름을 받지 않고 저절로 사라져 다음으로 가는 손을 막지 않는다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class NewsTag : MonoBehaviour
    {
        private const float ShowTime = 1.7f;
        private const float FadeTime = 0.15f;

        [SerializeField] private Image _icon;
        [SerializeField] private LocalizeStringEvent _line;
        [SerializeField] private Sprite _best;
        [SerializeField] private Sprite _rule;
        [SerializeField] private Sprite _daily;
        [Tooltip("In the order of BallKind.")]
        [SerializeField] private Sprite[] _balls = System.Array.Empty<Sprite>();

        private readonly Queue<Line> _waiting = new Queue<Line>();
        private CanvasGroup _group;
        private float _delay;
        private float _left;

        /// <summary>보이는 정도 (0–1).</summary>
        public float Alpha => _group.alpha;

        /// <summary>보이는 중이거나 보일 것이 남았다.</summary>
        public bool IsBusy => _left > 0f || _waiting.Count > 0;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
        }

        private void Update()
        {
            float seconds = Time.unscaledDeltaTime;
            if (_delay > 0f)
            {
                _delay -= seconds;
                return;
            }

            _left -= seconds;
            float target = _left > FadeTime ? 1f : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, seconds / FadeTime);
            if (_left > 0f || _waiting.Count == 0) return;
            Line next = _waiting.Dequeue();
            _icon.sprite = next.Icon;
            LabelText.Show(_line, next.Key, next.Value);
            _left = ShowTime;
        }

        /// <summary>그 판에서 새로 얻은 것을 줄 세운다. 하나도 없으면 아무것도 보이지 않는다.</summary>
        /// <param name="strokes">그 판의 타수.</param>
        /// <param name="delay">첫 줄까지 기다리는 시간 (초).</param>
        public void Show(HoleNews news, int strokes, float delay)
        {
            Clear();
            _delay = delay;
            if (news.IsNewBest && !news.IsFirstTime) _waiting.Enqueue(new Line(_best, GameText.NewsBest, strokes));
            foreach (BallKind ball in news.Balls)
            {
                string name = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, GameText.Ball(ball));
                _waiting.Enqueue(new Line(_balls[(int)ball], GameText.NewsBall, name));
            }

            if (news.Extras.Count > 0) _waiting.Enqueue(new Line(_rule, GameText.NewsRule, null));
            if (news.OpensDaily) _waiting.Enqueue(new Line(_daily, GameText.NewsDaily, null));
        }

        /// <summary>남은 것까지 바로 치운다.</summary>
        public void Clear()
        {
            _waiting.Clear();
            _left = 0f;
            _delay = 0f;
            if (_group != null) _group.alpha = 0f;
        }

        private readonly struct Line
        {
            public Line(Sprite icon, string key, object value)
            {
                Icon = icon;
                Key = key;
                Value = value;
            }

            public Sprite Icon { get; }
            public string Key { get; }
            public object Value { get; }
        }
    }
}
