using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatVillage.Core
{
    /// <summary>이 게임이 쓰는 서비스를 등록한다.</summary>
    public static class GameServices
    {
        /// <summary>
        /// 아직 등록되지 않은 서비스만 등록한다. Boot 씬을 거치지 않고 에디터에서 씬을 바로 재생해도
        /// 동작하도록 각 씬의 진입점이 Awake 에서 호출한다.
        /// </summary>
        public static void EnsureRegistered()
        {
            if (!Services.IsRegistered<ISceneFlow>())
            {
                Services.Register<ISceneFlow>(new SceneFlow());
            }
        }
    }
}
