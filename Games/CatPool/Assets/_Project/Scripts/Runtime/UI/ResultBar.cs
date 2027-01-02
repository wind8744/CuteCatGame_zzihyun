using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using TMPro;

namespace CatGames.CatPool.UI
{
    /// <summary>판이 끝난 뒤 아래에 서는 띠: 누가 이겼고, 다음에 무엇을 할까. 이야기는 위의 칠판이 한다.</summary>
    public sealed class ResultBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text _verdict;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private Button _next;
        [SerializeField] private Button _again;
        [SerializeField] private Button _skip;
        [SerializeField] private Button _clock;

        /// <summary>밤이 한 시각 갔다: 시계로 가서 바늘이 도는 것을 본다.</summary>
        public event Action Moved;
        public event Action Repeated;
        public event Action Skipped;
        public event Action ClockAsked;

        private void OnEnable()
        {
            _next.onClick.AddListener(OnNextClicked);
            _again.onClick.AddListener(OnAgainClicked);
            _skip.onClick.AddListener(OnSkipClicked);
            _clock.onClick.AddListener(OnClockClicked);
        }

        private void OnDisable()
        {
            _next.onClick.RemoveListener(OnNextClicked);
            _again.onClick.RemoveListener(OnAgainClicked);
            _skip.onClick.RemoveListener(OnSkipClicked);
            _clock.onClick.RemoveListener(OnClockClicked);
        }

        /// <param name="hasMoved">이 판으로 밤이 다음 시각으로 갔다. 다음으로 가는 단추만 선다.</param>
        public void Show(bool isWon, int mine, int theirs, bool hasMoved, bool canSkip)
        {
            _verdict.text = GameText.Find(isWon ? GameText.GameWon : GameText.GameLost);
            _score.text = mine + " : " + theirs;
            _next.gameObject.SetActive(hasMoved);
            _again.gameObject.SetActive(!hasMoved);
            _clock.gameObject.SetActive(!hasMoved);
            _skip.gameObject.SetActive(canSkip);
            gameObject.SetActive(true);
        }

        /// <summary>옆 당구대의 판이 끝났다. 구슬판으로 가는 단추는 늘 서고, 이겼고 칠 칸이 남았으면 다시 대신 다음 구슬이다 (M2 §5.2).</summary>
        public void ShowBeads(bool isWon, int mine, int theirs, bool hasNext)
        {
            Show(isWon, mine, theirs, isWon && hasNext, false);
            _clock.gameObject.SetActive(true);
        }

        /// <summary>둘이서 친 판이 끝났다. 점수는 칠판과 같은 차례로 주황 점이 왼쪽이다.</summary>
        public void ShowDuo(int winner, int first, int second)
        {
            Show(true, first, second, false, false);
            _verdict.text = GameText.Find(GameText.DuoWonOf(winner));
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void OnNextClicked() => Moved?.Invoke();

        private void OnAgainClicked() => Repeated?.Invoke();

        private void OnSkipClicked() => Skipped?.Invoke();

        private void OnClockClicked() => ClockAsked?.Invoke();
    }
}
