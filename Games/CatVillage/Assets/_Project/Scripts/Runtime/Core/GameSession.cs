using UnityEngine;
using CatGames.CatVillage.Audio;
using CatGames.Core;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// Game 씬의 진입점. 같은 씬의 다른 컴포넌트보다 먼저 깨어나 서비스를 준비하고, 모두 깨어난 뒤 새 게임의 고르기(NewGameChoice)를 내린다.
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

        // 씬의 모든 Awake 가 첫 Start 보다 먼저 끝난다. 새 게임의 고르기를 읽는 쪽은 전부 Awake 에서 읽었으므로 여기서 한 번 내린다.
        // 남으면 다음에 이어하기로 연 게임이 그것을 새 게임으로 읽는다.
        private void Start()
        {
            Services.Unregister<NewGameChoice>();
        }
    }
}
