using System;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using TMPro;

namespace CatGames.CatPool.Proto
{
    /// <summary>시제품의 판 고르기: 시각 다섯, 공 소리 셋. 판이 끝나면 다시 뜬다. 진 쪽이 다음 판을 먼저 친다. 벽시계(S5b)가 오면 버린다.</summary>
    public sealed class HourPanel : MonoBehaviour
    {
        private const float AfterEnd = 1.8f;

        [SerializeField] private GameTable _table;
        [SerializeField] private TableSounds _sounds;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _menu;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private RivalAsset[] _rivals;
        [SerializeField] private string[] _lines;
        [SerializeField] private Button[] _hours;
        [SerializeField] private Button[] _ballSounds;

        private int _first = MatchPlay.Me;
        private string _habitLine;
        private float _untilPanel = float.PositiveInfinity;

        /// <summary>고를 수 있는 판의 수.</summary>
        internal int Count => _rivals.Length;

        private void Awake()
        {
            for (int i = 0; i < _hours.Length; i++)
            {
                int hour = i;
                _hours[i].onClick.AddListener(() => Open(hour, (ulong)DateTime.UtcNow.Ticks));
            }

            for (int i = 0; i < _ballSounds.Length; i++)
            {
                var sound = (BallSound)i;
                _ballSounds[i].onClick.AddListener(() => Choose(sound));
            }

            _menu.onClick.AddListener(ShowPanel);
            ShowPanel();
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        private void Update()
        {
            _untilPanel -= Time.deltaTime;
            if (_untilPanel > 0f) return;
            ShowPanel();
        }

        /// <summary>그 시각의 판을 연다.</summary>
        internal void Open(int hour, ulong seed)
        {
            _untilPanel = float.PositiveInfinity;
            _panel.SetActive(false);
            _menu.gameObject.SetActive(true);

            // 상대가 먼저 치면 그 까닭부터 말하고, 첫 샷이 나가면 버릇을 적는다
            _habitLine = TextOf(_lines[hour]);
            _line.text = _first == MatchPlay.Rival ? TextOf(GameText.BoardRivalFirst) : _habitLine;
            _table.Open(_rivals[hour], seed, _first);
        }

        private void ShowPanel()
        {
            _untilPanel = float.PositiveInfinity;
            _table.Close();
            _line.text = string.Empty;
            _menu.gameObject.SetActive(false);
            _panel.SetActive(true);
            Mark();
        }

        private void Choose(BallSound sound)
        {
            _sounds.Choose(sound);
            Mark();
        }

        // 고른 소리만 또렷하다
        private void Mark()
        {
            const float Resting = 0.45f;
            for (int i = 0; i < _ballSounds.Length; i++) _ballSounds[i].image.color = new Color(1f, 1f, 1f, i == (int)_sounds.Ball ? 1f : Resting);
        }

        private void OnHappened(PlayMoment moment)
        {
            if (moment.Kind == PlayMomentKind.Struck) _line.text = _habitLine;
            if (moment.Kind != PlayMomentKind.Won) return;
            _first = PoolMatch.Sides - 1 - moment.Side;
            _line.text = TextOf(moment.Side == MatchPlay.Me ? GameText.GameWon : GameText.GameLost);
            _untilPanel = AfterEnd;
        }

        private static string TextOf(string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);
        }
    }
}
