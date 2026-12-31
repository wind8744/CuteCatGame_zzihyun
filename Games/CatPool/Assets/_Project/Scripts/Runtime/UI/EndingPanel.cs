using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>엔딩의 글: 사장님의 두 줄이 초크를 따라 칠판에 적히고, 볕이 다 들면 크레딧이 선다.</summary>
    public sealed class EndingPanel : MonoBehaviour
    {
        [SerializeField] private GameTable _table;
        [SerializeField] private TMP_Text _first;
        [SerializeField] private TMP_Text _second;
        [SerializeField] private Image _chalk;
        [SerializeField] private TableArtAsset _art;
        [SerializeField] private GameObject _credits;
        [SerializeField] private Button _done;

        /// <summary>크레딧을 덮었다.</summary>
        public event Action Finished;

        private void Awake()
        {
            _done.onClick.AddListener(() => Finished?.Invoke());
        }

        public void Open()
        {
            gameObject.SetActive(true);
            _credits.SetActive(false);
            _chalk.sprite = _art.Chalk(WornLooks.Now().Chalk);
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

        private void Write()
        {
            float time = _table.HasScene ? _table.SceneTime : 0f;
            _chalk.gameObject.SetActive(false);
            Write(_first, time, EndingBeats.First, EndingBeats.FirstDone);
            Write(_second, time, EndingBeats.Second, EndingBeats.SecondDone);
        }

        // 적힌 마지막 글자의 끝에 초크가 있다
        private void Write(TMP_Text text, float time, float from, float to)
        {
            int count = text.textInfo.characterCount;
            int shown = Mathf.Clamp(Mathf.CeilToInt(count * (time - from) / (to - from)), 0, count);
            text.maxVisibleCharacters = shown;
            if (time <= from || time >= to || shown == 0) return;
            TMP_CharacterInfo last = text.textInfo.characterInfo[shown - 1];
            _chalk.gameObject.SetActive(true);
            _chalk.rectTransform.position = text.transform.TransformPoint(new Vector3(last.xAdvance, last.baseLine, 0f));
        }
    }
}
