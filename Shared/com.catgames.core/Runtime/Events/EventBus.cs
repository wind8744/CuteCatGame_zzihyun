using System;
using System.Collections.Generic;

namespace CatGames.Core.Events
{
    /// <summary>
    /// 타입 안전 이벤트 버스. 이벤트는 struct 이고 타입마다 구독자 목록이 따로 있다.
    /// Services 에 인스턴스로 등록해 쓴다. 메인 스레드 전용이다.
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, object> _channels = new Dictionary<Type, object>();

        /// <summary>핸들러를 구독한다. 같은 핸들러를 다시 구독하면 무시하고 경고를 남긴다.</summary>
        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Channel<TEvent> channel;
            if (_channels.TryGetValue(typeof(TEvent), out object found))
            {
                channel = (Channel<TEvent>)found;
            }
            else
            {
                channel = new Channel<TEvent>();
                _channels.Add(typeof(TEvent), channel);
            }

            channel.Add(handler);
        }

        /// <summary>핸들러의 구독을 해제한다. 구독한 적 없는 핸들러와 null 은 조용히 무시한다.</summary>
        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : struct
        {
            if (handler == null)
            {
                return;
            }

            if (_channels.TryGetValue(typeof(TEvent), out object found))
            {
                ((Channel<TEvent>)found).Remove(handler);
            }
        }

        /// <summary>구독한 순서대로 핸들러를 부른다. 돌아왔을 때는 모든 핸들러가 끝나 있다.</summary>
        public void Publish<TEvent>(TEvent message) where TEvent : struct
        {
            if (_channels.TryGetValue(typeof(TEvent), out object found))
            {
                ((Channel<TEvent>)found).Publish(message);
            }
        }

        private sealed class Channel<TEvent> where TEvent : struct
        {
            private readonly List<Action<TEvent>> _handlers = new List<Action<TEvent>>();
            private int _publishDepth;
            private bool _hasRemovedSlots;

            public void Add(Action<TEvent> handler)
            {
                if (_handlers.IndexOf(handler) >= 0)
                {
                    CatLog.Warn("[EventBus] DuplicateSubscribe: 이미 구독한 핸들러다: " + typeof(TEvent).Name);
                    return;
                }

                _handlers.Add(handler);
            }

            public void Remove(Action<TEvent> handler)
            {
                int index = _handlers.IndexOf(handler);
                if (index < 0)
                {
                    return;
                }

                if (_publishDepth > 0)
                {
                    // 발행 중인 목록의 길이와 순서를 바꾸지 않는다. 자리만 비우고 발행이 끝난 뒤에 걷어 낸다.
                    _handlers[index] = null;
                    _hasRemovedSlots = true;
                }
                else
                {
                    _handlers.RemoveAt(index);
                }
            }

            public void Publish(TEvent message)
            {
                // 발행 도중 구독한 핸들러는 목록 끝에 붙으므로 이번 발행에는 끼지 않는다.
                int count = _handlers.Count;
                _publishDepth++;
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        Action<TEvent> handler = _handlers[i];
                        if (handler == null)
                        {
                            continue;
                        }

                        try
                        {
                            handler(message);
                        }
                        catch (Exception exception)
                        {
                            // 핸들러 하나의 버그가 발행자의 다음 줄(예: 하루를 넘긴 뒤의 저장)을 끊지 못하게
                            // 모든 예외를 여기서 잡아 기록하고 다음 핸들러로 넘어간다. 발행자에게는 올리지 않는다.
                            CatLog.Exception(exception);
                        }
                    }
                }
                finally
                {
                    _publishDepth--;
                    if (_publishDepth == 0 && _hasRemovedSlots)
                    {
                        for (int i = _handlers.Count - 1; i >= 0; i--)
                        {
                            if (_handlers[i] == null)
                            {
                                _handlers.RemoveAt(i);
                            }
                        }

                        _hasRemovedSlots = false;
                    }
                }
            }
        }
    }
}
