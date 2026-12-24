using System;
using System.Collections.Generic;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 버스의 사건 하나를 받은 순서대로 모은다 (M10e S3 의 "그 순간에 한 번" 시험). 만들 때 듣기 시작하고 Dispose 로 그친다.
    /// 버스가 아직 없으면 (씬보다 먼저 듣는 시험) 하나 올린다. 씬의 진입점은 있는 버스를 그대로 쓰고, 버스는 씬을 다시 불러와도 남는다.
    /// </summary>
    internal sealed class EventLog<TEvent> : IDisposable where TEvent : struct
    {
        private readonly EventBus _bus;
        private readonly List<TEvent> _events = new List<TEvent>();

        public EventLog()
        {
            if (!Services.IsRegistered<EventBus>())
            {
                Services.Register(new EventBus());
            }

            _bus = Services.Get<EventBus>();
            _bus.Subscribe<TEvent>(OnEvent);
        }

        /// <summary>받은 수.</summary>
        public int Count => _events.Count;

        /// <summary>마지막에 받은 것. 받은 것이 없으면 InvalidOperationException.</summary>
        public TEvent Last
        {
            get
            {
                if (_events.Count == 0)
                {
                    throw new InvalidOperationException("받은 사건이 없다: " + typeof(TEvent).Name);
                }

                return _events[_events.Count - 1];
            }
        }

        /// <summary>받은 순서대로의 목록.</summary>
        public IReadOnlyList<TEvent> Events => _events;

        /// <summary>받은 것을 비운다 (듣기는 그대로다).</summary>
        public void Clear()
        {
            _events.Clear();
        }

        public void Dispose()
        {
            _bus.Unsubscribe<TEvent>(OnEvent);
        }

        private void OnEvent(TEvent message)
        {
            _events.Add(message);
        }
    }
}
