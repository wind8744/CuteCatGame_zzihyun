using System;
using UnityEngine;

namespace CatGames.Core.Scenes
{
    /// <summary>씬 전환 서비스. 게임 코드는 SceneManager 를 직접 부르지 않고 이 인터페이스를 쓴다.</summary>
    public interface ISceneFlow
    {
        /// <summary>현재 활성 씬의 이름.</summary>
        string CurrentScene { get; }

        /// <summary>씬을 불러오는 중이면 true.</summary>
        bool IsLoading { get; }

        /// <summary>씬 로드가 끝나면 씬 이름과 함께 호출된다.</summary>
        event Action<string> SceneLoaded;

        /// <summary>현재 씬을 내리고 지정한 씬을 불러온다. 이미 불러오는 중이면 예외를 던진다.</summary>
        Awaitable LoadAsync(string sceneName);
    }
}
