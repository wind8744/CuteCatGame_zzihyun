using System;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// Carom 씬의 진입점. 지금은 들어오면 모찌와 사구 3 : 3 을 바로 연다 (M2 S2). 상대와 놀이를 고르는 구슬판은 S4 가 이 앞에 놓는다.
    /// 타이틀에는 아직 오는 길이 없다.
    /// </summary>
    public sealed class CaromScreen : MonoBehaviour
    {
        private const int Mochi = 0;
        private const int EvenStep = 1;

        // 이긴 샷의 고리와 얼굴을 본 뒤에 결과가 선다 (초)
        private const double ResultAfter = 0.9;

        [SerializeField] private CaromScene _table;
        [SerializeField] private CaromLines _lines;
        [SerializeField] private ResultBar _result;
        [SerializeField] private Button _menu;

        private ISceneFlow _sceneFlow;
        private bool _isResultShown;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void OnEnable()
        {
            _menu.onClick.AddListener(OnLeft);
            _result.Repeated += OnRepeated;
            _result.ClockAsked += OnLeft;
        }

        private void OnDisable()
        {
            _menu.onClick.RemoveListener(OnLeft);
            _result.Repeated -= OnRepeated;
            _result.ClockAsked -= OnLeft;
        }

        private void Start()
        {
            // 첫 판은 내가 먼저 친다
            Open(NewSeed(), CaromPlay.Me);
        }

        private void Update()
        {
            CaromPlay play = _table.Play;
            if (_isResultShown || play == null || play.Stage != CaromStage.Over || play.StageTime < ResultAfter) return;
            _isResultShown = true;
            _result.Show(play.Match.Winner == CaromPlay.Me, play.ScoreOf(CaromPlay.Me), play.ScoreOf(CaromPlay.Rival), false, false);
        }

        // iOS 는 뒤로 물러난 앱을 알리지 않고 끝낸다. 물러날 때 저장한다.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Services.Get<SaveSystem>().Save();
        }

        /// <summary>모찌와의 판을 그 씨앗으로 새로 연다.</summary>
        internal void Open(ulong seed, int first)
        {
            _isResultShown = false;
            _result.Hide();
            _lines.Begin();
            _table.Open(Mochi, CaromGame.Four, EvenStep, seed, first);
        }

        private static ulong NewSeed() => (ulong)DateTime.UtcNow.Ticks;

        // 진 쪽이 먼저 친다
        private void OnRepeated() => Open(NewSeed(), 1 - _table.Play.Match.Winner);

        private async void OnLeft()
        {
            // 두 손가락으로 두드려도 한 번이다
            if (_sceneFlow.IsLoading) return;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
