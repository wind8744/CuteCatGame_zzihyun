using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatGames.Core.Scenes
{
    /// <summary>SceneManager 기반의 기본 씬 전환 구현.</summary>
    public sealed class SceneFlow : ISceneFlow
    {
        private bool _isLoading;

        public string CurrentScene => SceneManager.GetActiveScene().name;

        public bool IsLoading => _isLoading;

        public event Action<string> SceneLoaded;

        // 호출한 오브젝트는 씬이 내려가며 파괴되므로 취소 토큰을 받지 않는다. 시작된 씬 로드는 끝까지 간다.
        public async Awaitable LoadAsync(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                throw new ArgumentException("씬 이름이 비어 있다", nameof(sceneName));
            }

            if (_isLoading)
            {
                throw new InvalidOperationException("이미 씬을 불러오는 중이다: " + sceneName);
            }

            _isLoading = true;
            try
            {
                AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (operation == null)
                {
                    throw new InvalidOperationException("씬을 불러올 수 없다. 빌드 설정에 등록됐는지 확인한다: " + sceneName);
                }

                await Awaitable.FromAsyncOperation(operation);
            }
            finally
            {
                _isLoading = false;
            }

            SceneLoaded?.Invoke(sceneName);
        }
    }
}
