using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Proto;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// Game 씬의 진입점. 서비스를 준비하고, 경기의 시작과 끝을 EventBus 로 옮기고, 화면의 청(다시 하기, 타이틀로)을 받는다.
    /// 화면은 경기를 직접 참조하지 않는다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GameSession : MonoBehaviour
    {
        // 화면과 경기(순서 0)보다 먼저 깨어나 서비스와 언어를 올리고, 첫 경기의 시작을 놓치지 않게 먼저 구독한다.
        private const int ExecutionOrder = -100;

        [SerializeField] private ProtoMatch _match;

        private EventBus _bus;
        private ISceneFlow _sceneFlow;
        private bool _isLeaving;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _bus = Services.Get<EventBus>();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private void OnEnable()
        {
            _match.MatchBegan += OnMatchBegan;
            _match.MatchEnded += OnMatchEnded;
            _bus.Subscribe<RematchRequested>(OnRematchRequested);
            _bus.Subscribe<LeaveMatchRequested>(OnLeaveMatchRequested);
        }

        private void OnDisable()
        {
            _match.MatchBegan -= OnMatchBegan;
            _match.MatchEnded -= OnMatchEnded;
            _bus.Unsubscribe<RematchRequested>(OnRematchRequested);
            _bus.Unsubscribe<LeaveMatchRequested>(OnLeaveMatchRequested);
        }

        private void OnMatchBegan()
        {
            _bus.Publish(new MatchBegan());
        }

        private void OnMatchEnded()
        {
            _bus.Publish(new MatchEnded(_match.Director.PlayerWon));
        }

        private void OnRematchRequested(RematchRequested request)
        {
            if (_isLeaving) return;
            _match.Restart();
        }

        private async void OnLeaveMatchRequested(LeaveMatchRequested request)
        {
            if (_isLeaving) return;
            _isLeaving = true;
            try
            {
                await _sceneFlow.LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                _isLeaving = false;
                CatLog.Exception(exception);
            }
        }
    }
}
