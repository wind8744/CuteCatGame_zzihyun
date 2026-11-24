using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace CatGames.Core
{
    /// <summary>
    /// 전역 서비스 로케이터. 게임 코드가 쓰는 유일한 전역 접근 지점이다.
    /// 각 매니저는 자기 Instance 를 두지 않고 여기에 등록한다. 구현을 바꿔 끼울 서비스는 인터페이스로(ISceneFlow),
    /// 구현이 하나뿐인 순수 C# 서비스는 구체 타입으로(EventBus, SaveSystem) 등록한다.
    /// </summary>
    public static partial class Services
    {
        // 도메인 리로드 없이 플레이 모드에 다시 들어가도 이전 플레이의 서비스가 남지 않아야 한다.
        // readonly 컬렉션이므로 인스턴스는 유지되고 Clear() 만 호출된다.
        [AutoStaticsCleanup]
        private static readonly Dictionary<Type, object> Registry = new();

        /// <summary>서비스를 등록한다. 같은 타입이 이미 있으면 예외를 던진다.</summary>
        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Type key = typeof(T);
            if (Registry.ContainsKey(key))
            {
                throw new InvalidOperationException("서비스가 이미 등록되어 있다: " + key.Name);
            }

            Registry.Add(key, service);
        }

        /// <summary>등록된 서비스를 돌려준다. 없으면 예외를 던진다.</summary>
        public static T Get<T>() where T : class
        {
            if (Registry.TryGetValue(typeof(T), out object service))
            {
                return (T)service;
            }

            throw new InvalidOperationException("등록되지 않은 서비스다: " + typeof(T).Name);
        }

        /// <summary>등록된 서비스가 있으면 true 와 함께 돌려준다.</summary>
        public static bool TryGet<T>(out T service) where T : class
        {
            if (Registry.TryGetValue(typeof(T), out object found))
            {
                service = (T)found;
                return true;
            }

            service = null;
            return false;
        }

        /// <summary>해당 타입의 서비스가 등록되어 있는지 확인한다.</summary>
        public static bool IsRegistered<T>() where T : class
        {
            return Registry.ContainsKey(typeof(T));
        }

        /// <summary>서비스 등록을 해제한다. 등록되어 있었으면 true.</summary>
        public static bool Unregister<T>() where T : class
        {
            return Registry.Remove(typeof(T));
        }

        /// <summary>모든 서비스 등록을 해제한다. 테스트와 앱 종료 정리에 쓴다.</summary>
        public static void Clear()
        {
            Registry.Clear();
        }
    }
}
