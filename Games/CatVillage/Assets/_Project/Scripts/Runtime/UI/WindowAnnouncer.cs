using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 창이 떴다·닫혔다를 버스에 알린다 (M10e S3, WindowToggled). 모든 창이 뜨는 곳과 닫히는 곳 한 곳씩에서 부른다.
    /// 버스가 없으면 (창만 따로 만든 테스트) 아무것도 하지 않는다. 할당이 없다.
    /// </summary>
    internal static class WindowAnnouncer
    {
        /// <summary>창이 떴다.</summary>
        public static void Opened()
        {
            Announce(true);
        }

        /// <summary>창이 닫혔다.</summary>
        public static void Closed()
        {
            Announce(false);
        }

        private static void Announce(bool isOpen)
        {
            if (Services.TryGet(out EventBus bus))
            {
                bus.Publish(new WindowToggled(isOpen));
            }
        }
    }
}
