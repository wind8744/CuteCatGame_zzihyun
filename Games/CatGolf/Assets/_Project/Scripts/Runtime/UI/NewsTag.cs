using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 새로 얻은 것을 차례로 말하는 딱지: 새 기록, 공, 부칙, 오늘의 홀. 앞의 것이 아직 보이면 옆자리에 뜬다. 공과 부칙은 소리가 나고 그동안 곡이 물러난다.
    /// 누름을 받지 않고 저절로 사라져 다음으로 가는 손을 막지 않는다.
    /// </summary>
    public sealed class NewsTag : MonoBehaviour
    {
        // 딱지 사이의 때. 소리 둘이 겹치지 않는다.
        private const float RowGap = 0.9f;

        // 한 프레임이 보탤 수 있는 시간 (초). 앱이 뒤에 있던 시간은 기다린 시간이 아니다.
        private const float MostStep = 0.1f;

        [Tooltip("Used in turn, so the last one may still be up when the next comes.")]
        [SerializeField] private NewsRow[] _rows = Array.Empty<NewsRow>();
        [SerializeField] private Sprite _best;
        [SerializeField] private Sprite _rule;
        [SerializeField] private Sprite _daily;
        [Tooltip("In the order of BallKind.")]
        [SerializeField] private Sprite[] _balls = Array.Empty<Sprite>();
        [SerializeField] private SoundSetAsset _sounds;

        private readonly Queue<Line> _waiting = new Queue<Line>();
        private float _delay;
        private int _next;

        /// <summary>가장 잘 보이는 딱지의 보이는 정도 (0–1).</summary>
        public float Alpha
        {
            get
            {
                float most = 0f;
                foreach (NewsRow row in _rows) most = Mathf.Max(most, row.Alpha);
                return most;
            }
        }

        /// <summary>보이는 중이거나 보일 것이 남았다.</summary>
        public bool IsBusy => _waiting.Count > 0 || Alpha > 0f;

        private void Update()
        {
            if (_waiting.Count == 0) return;
            _delay -= Mathf.Min(Time.unscaledDeltaTime, MostStep);
            NewsRow row = _rows[_next];
            if (_delay > 0f || row.IsBusy) return;
            Line line = _waiting.Dequeue();
            row.Show(line.Icon, line.Key, line.Value, line.IsBall && !Services.Get<DeviceSettings>().IsReduceShakeOn);
            _next = (_next + 1) % _rows.Length;
            _delay = RowGap;
            if (!line.HasSound) return;
            var player = Services.Get<SoundPlayer>();
            player.Play(_sounds.Get(line.IsBall ? GolfSoundId.NewsBall : GolfSoundId.NewsRule));
            player.DipMusic(_sounds.NewsDip, _sounds.NewsDipHold, _sounds.NewsDipReturn);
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
                _waiting.Enqueue(new Line(_balls[(int)ball], GameText.NewsBall, name, true, true));
            }

            if (news.Extras.Count > 0) _waiting.Enqueue(new Line(_rule, GameText.NewsRule, null, true));

            // 오늘의 홀의 소리는 타이틀에 그 단추가 나타날 때 난다
            if (news.OpensDaily) _waiting.Enqueue(new Line(_daily, GameText.NewsDaily, null));
        }

        /// <summary>남은 것까지 바로 치운다.</summary>
        public void Clear()
        {
            _waiting.Clear();
            _delay = 0f;
            _next = 0;
            foreach (NewsRow row in _rows) row.Clear();
        }

        private readonly struct Line
        {
            public Line(Sprite icon, string key, object value, bool hasSound = false, bool isBall = false)
            {
                Icon = icon;
                Key = key;
                Value = value;
                HasSound = hasSound;
                IsBall = isBall;
            }

            public Sprite Icon { get; }
            public string Key { get; }
            public object Value { get; }
            public bool HasSound { get; }
            public bool IsBall { get; }
        }
    }
}
