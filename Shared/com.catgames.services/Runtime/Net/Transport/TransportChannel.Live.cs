using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatGames.Net.Transport
{
    /// <summary>
    /// 살아 있는 채널의 명단. 드라이버는 네이티브 메모리와 소켓을 쥐어, 주인이 닫지 않고 사라지면 샌다 (포트도 묶인 채 남는다).
    /// 플레이 모드를 드나들 때와 스크립트를 다시 읽기 직전에 남은 것을 닫는다.
    /// </summary>
    public sealed partial class TransportChannel
    {
        // 스스로 닫아야 하는 것이라 자동 정리 (목록만 비운다) 에 맡기지 않는다
        [NoAutoStaticsCleanup] private static readonly List<TransportChannel> Live = new List<TransportChannel>();
        [NoAutoStaticsCleanup] private static int s_openedCount;
#if UNITY_EDITOR
        [NoAutoStaticsCleanup] private static bool s_isHooked;
#endif

        /// <summary>지금 드라이버를 쥐고 있는 채널의 수.</summary>
        public static int LiveCount => Live.Count;

        /// <summary>이 프로세스가 (스크립트를 마지막으로 읽은 뒤) 지금까지 연 채널의 수. 오프라인 길이 전송을 만들지 않는지 시험이 본다.</summary>
        public static int OpenedCount => s_openedCount;

        /// <summary>남은 채널을 모두 닫는다.</summary>
        [OnEnteringPlayMode]
        [OnExitingPlayMode]
        public static void CloseAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                // Close 가 명단에서 스스로 뺀다
                if (i < Live.Count) Live[i].Close();
            }

            Live.Clear();
        }

        private static void Register(TransportChannel channel)
        {
            Live.Add(channel);
            s_openedCount++;
#if UNITY_EDITOR
            if (s_isHooked) return;
            s_isHooked = true;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += CloseAll;
#endif
        }

        private static void Unregister(TransportChannel channel)
        {
            Live.Remove(channel);
        }
    }
}
