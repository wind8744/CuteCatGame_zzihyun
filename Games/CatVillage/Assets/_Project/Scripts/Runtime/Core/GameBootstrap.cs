using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatVillage.Core
{
    /// <summary>Boot 씬의 진입점. 서비스를 준비하고 타이틀로 넘어간다.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int TargetFrameRate = 60;

        private ISceneFlow _sceneFlow;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            GameServices.EnsureRegistered();
            _sceneFlow = Services.Get<ISceneFlow>();
        }

        private async void Start()
        {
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
