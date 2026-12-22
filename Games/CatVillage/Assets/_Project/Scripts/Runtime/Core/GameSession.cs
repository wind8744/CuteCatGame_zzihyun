using UnityEngine;
using CatGames.CatVillage.Audio;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// Game 씬의 진입점. 같은 씬의 다른 컴포넌트보다 먼저 깨어나 서비스를 준비한다.
    /// 실행 순서는 서비스 등록에만 쓴다. 게임 규칙은 이 순서에 기대지 않는다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GameSession : MonoBehaviour
    {
        private const int ExecutionOrder = -100;

        private void Awake()
        {
            GameServices.EnsureRegistered();
            GameServices.EnsureLanguage();
            GameAudio.EnsureStarted();
        }
    }
}
