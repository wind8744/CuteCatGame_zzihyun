using System;
using UnityEngine;
using CatGames.CatPool.Progress;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.Core
{
    /// <summary>Boot 씬의 진입점. 서비스와 언어를 준비하고 타이틀로 넘어간다. 처음 켠 앱이면 타이틀 없이 고양이가 창으로 들어온다.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        // 씬의 다른 컴포넌트(순서 0)보다 먼저 깨어나 서비스와 언어를 올린다
        private const int ExecutionOrder = -100;
        private const int TargetFrameRate = 60;

        private ISceneFlow _sceneFlow;

        private void Awake()
        {
            // iOS 의 기본은 30 이다
            Application.targetFrameRate = TargetFrameRate;
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private async void Start()
        {
            try
            {
                await _sceneFlow.LoadAsync(FirstRun.IsPending ? SceneNames.Game : SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
