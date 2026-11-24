using System;
using CatGames.Core;
using CatGames.Core.Scenes;
using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>Boot 씬의 진입점. 서비스를 준비하고 타이틀로 넘어간다.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const int TargetFrameRate = 60;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            GameServices.EnsureRegistered();
        }

        private async void Start()
        {
            try
            {
                await Services.Get<ISceneFlow>().LoadAsync(SceneNames.Title);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }
    }
}
