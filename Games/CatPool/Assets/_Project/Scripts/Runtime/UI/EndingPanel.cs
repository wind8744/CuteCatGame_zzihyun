using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>엔딩의 글: 사장님의 두 줄이 손에 쥔 초크를 따라 그 초크의 색으로 칠판에 적히고, 볕이 다 들면 크레딧이 선다.</summary>
    public sealed class EndingPanel : MonoBehaviour
    {
        [SerializeField] private GameTable _table;
        [SerializeField] private TMP_Text _first;
        [SerializeField] private TMP_Text _second;
        [SerializeField] private OwnerHand _hand;
        [SerializeField] private TableArtAsset _art;
        [SerializeField] private GameObject _credits;
        [SerializeField] private Button _done;

        /// <summary>크레딧을 덮었다.</summary>
        public event Action Finished;

        private void OnEnable()
        {
            _done.onClick.AddListener(OnDoneClicked);
        }

        private void OnDisable()
        {
            _done.onClick.RemoveListener(OnDoneClicked);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            _credits.SetActive(false);
            ChalkChoice chalk = WornLooks.Now().Chalk;
            _hand.Open(_art.Chalk(chalk));
            foreach (TMP_Text line in new[] { _first, _second }) line.color = PoolPalette.ChalkOf(chalk);
            Write();
        }

        public void ShowCredits()
        {
            _credits.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            Write();
        }

        private void OnDoneClicked() => Finished?.Invoke();

        private void Write()
        {
            float time = _table.HasScene ? _table.SceneTime : 0f;
            Vector2 first = Write(_first, time, EndingBeats.First, EndingBeats.FirstDone);
            Vector2 second = Write(_second, time, EndingBeats.Second, EndingBeats.SecondDone);
            _hand.Draw(time, _table.Layout, _table.HasScene ? _table.SillChalk : Vector2.zero, first, second);
        }

        // 때만큼 적고, 초크가 닿은 자리(적힌 마지막 글자의 끝, 쓰기 전에는 첫 글자의 앞)를 준다
        private Vector2 Write(TMP_Text text, float time, float from, float to)
        {
            int count = text.textInfo.characterCount;
            float share = Mathf.Clamp01((time - from) / (to - from));
            int shown = Mathf.Clamp(Mathf.CeilToInt(count * share), 0, count);
            text.maxVisibleCharacters = shown;
            if (count == 0) return Vector2.zero;
            TMP_CharacterInfo last = text.textInfo.characterInfo[Mathf.Max(0, shown - 1)];

            // 글자의 폭 안에서도 이어서 간다: 한 자씩 건너뛰면 손이 튄다
            float within = shown == 0 ? 0f : count * share - (shown - 1);
            float x = Mathf.Lerp(last.origin, last.xAdvance, within);
            return transform.InverseTransformPoint(text.transform.TransformPoint(new Vector3(x, last.baseLine, 0f)));
        }
    }
}
