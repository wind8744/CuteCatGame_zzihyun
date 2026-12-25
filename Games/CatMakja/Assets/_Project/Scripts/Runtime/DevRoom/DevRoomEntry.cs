using UnityEngine;
using CatGames.Core;
using CatGames.Net;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.DevRoom
{
    /// <summary>
    /// 개발용 방을 올리는 입구 (M2 S6b). 이 어셈블리는 에디터와 Development 빌드에만 있다: 배포 빌드에는 컴파일되지 않는다.
    /// 첫 씬보다 먼저 개발용 루프백 방 서비스 (LoopbackRoomService: 코드 = 포트, 같은 기기의 앱끼리만 만난다) 를 IRoomService 로 올린다.
    /// 게임은 IRoomService 만 안다: 서비스가 올라와 있고 쓸 수 있다고 하면 타이틀에 "친구와 온라인" 이 보인다. 이미 다른 것이 올라와 있으면 (시험의 가짜) 건드리지 않는다.
    /// 진짜 서비스 (S8) 가 생기면 그쪽의 조립이 이 자리를 대신하고, 이 어셈블리는 개발용으로 남는다.
    /// </summary>
    public static class DevRoomEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (Services.IsRegistered<IRoomService>()) return;
            var service = new LoopbackRoomService();

            // 어셈블리의 조건과 같은 말을 서비스에게 한 번 더 묻는다: 배포 빌드에서는 거짓이다
            if (service.IsAvailable) Services.Register<IRoomService>(service);
        }
    }
}
