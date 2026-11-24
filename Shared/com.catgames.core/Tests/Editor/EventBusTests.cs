using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.Core.Editor.Tests
{
    public sealed class EventBusTests
    {
        private readonly struct Meowed
        {
            public Meowed(int count)
            {
                Count = count;
            }

            public int Count { get; }
        }

        private readonly struct Purred
        {
        }

        private int _methodGroupCalls;

        [Test]
        public void Publish_WithSubscriber_DeliversPayload()
        {
            var bus = new EventBus();
            int calls = 0;
            int received = 0;
            bus.Subscribe<Meowed>(message =>
            {
                calls++;
                received = message.Count;
            });

            bus.Publish(new Meowed(3));

            Assert.AreEqual(1, calls);
            Assert.AreEqual(3, received);
        }

        [Test]
        public void Publish_WithoutSubscribers_DoesNothing()
        {
            var bus = new EventBus();

            Assert.DoesNotThrow(() => bus.Publish(new Meowed(1)));

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Publish_MultipleSubscribers_CallsInSubscriptionOrder()
        {
            var bus = new EventBus();
            var calls = new List<string>();
            bus.Subscribe<Meowed>(message => calls.Add("first"));
            bus.Subscribe<Meowed>(message => calls.Add("second"));
            bus.Subscribe<Meowed>(message => calls.Add("third"));

            bus.Publish(new Meowed(1));

            CollectionAssert.AreEqual(new[] { "first", "second", "third" }, calls);
        }

        [Test]
        public void Publish_OtherEventType_DoesNotCallHandler()
        {
            var bus = new EventBus();
            int meowedCalls = 0;
            int purredCalls = 0;
            bus.Subscribe<Meowed>(message => meowedCalls++);
            bus.Subscribe<Purred>(message => purredCalls++);

            bus.Publish(new Purred());

            Assert.AreEqual(0, meowedCalls);
            Assert.AreEqual(1, purredCalls);
        }

        [Test]
        public void Subscribe_Null_Throws()
        {
            var bus = new EventBus();

            Assert.Throws<ArgumentNullException>(() => bus.Subscribe<Meowed>(null));
        }

        [Test]
        public void Subscribe_SameHandlerTwice_KeepsOneSubscriptionAndWarns()
        {
            var bus = new EventBus();
            int calls = 0;
            Action<Meowed> handler = message => calls++;
            LogAssert.Expect(LogType.Warning, new Regex("DuplicateSubscribe"));

            bus.Subscribe(handler);
            bus.Subscribe(handler);
            bus.Publish(new Meowed(1));

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Unsubscribe_RemovesOnlyThatHandler()
        {
            var bus = new EventBus();
            int removedCalls = 0;
            int keptCalls = 0;
            Action<Meowed> removed = message => removedCalls++;
            Action<Meowed> kept = message => keptCalls++;
            bus.Subscribe(removed);
            bus.Subscribe(kept);

            bus.Unsubscribe(removed);
            bus.Publish(new Meowed(1));

            Assert.AreEqual(0, removedCalls);
            Assert.AreEqual(1, keptCalls);
        }

        [Test]
        public void Unsubscribe_UnknownHandlerOrNull_DoesNothing()
        {
            var bus = new EventBus();
            int subscribedCalls = 0;
            int unknownCalls = 0;
            Action<Meowed> unknown = message => unknownCalls++;
            bus.Subscribe<Meowed>(message => subscribedCalls++);

            // 구독한 적 없는 핸들러, null, 구독자가 한 번도 없던 타입의 차례다.
            Assert.DoesNotThrow(() => bus.Unsubscribe(unknown));
            Assert.DoesNotThrow(() => bus.Unsubscribe<Meowed>(null));
            Assert.DoesNotThrow(() => bus.Unsubscribe<Purred>(message => unknownCalls++));
            Assert.DoesNotThrow(() => bus.Unsubscribe<Purred>(null));
            bus.Publish(new Meowed(1));

            Assert.AreEqual(1, subscribedCalls);
            Assert.AreEqual(0, unknownCalls);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Publish_HandlerUnsubscribesItself_OthersStillRun()
        {
            var bus = new EventBus();
            int firstCalls = 0;
            int secondCalls = 0;
            Action<Meowed> first = null;
            first = message =>
            {
                firstCalls++;
                bus.Unsubscribe(first);
            };
            bus.Subscribe(first);
            bus.Subscribe<Meowed>(message => secondCalls++);

            bus.Publish(new Meowed(1));

            Assert.AreEqual(1, firstCalls);
            Assert.AreEqual(1, secondCalls);

            bus.Publish(new Meowed(2));

            Assert.AreEqual(1, firstCalls);
            Assert.AreEqual(2, secondCalls);
        }

        [Test]
        public void Publish_HandlerUnsubscribesLaterHandler_LaterHandlerIsSkipped()
        {
            var bus = new EventBus();
            var calls = new List<string>();
            Action<Meowed> third = message => calls.Add("third");
            bus.Subscribe<Meowed>(message => calls.Add("first"));
            bus.Subscribe<Meowed>(message =>
            {
                calls.Add("second");
                bus.Unsubscribe(third);
            });
            bus.Subscribe(third);

            bus.Publish(new Meowed(1));

            CollectionAssert.AreEqual(new[] { "first", "second" }, calls);
        }

        [Test]
        public void Publish_HandlerSubscribesNewHandler_NewOneRunsFromNextPublish()
        {
            var bus = new EventBus();
            int addedCalls = 0;
            bool hasAdded = false;
            Action<Meowed> added = message => addedCalls++;
            bus.Subscribe<Meowed>(message =>
            {
                // 둘째 발행에서 같은 핸들러를 다시 구독해 중복 구독 경고를 내지 않게 한 번만 구독한다.
                if (hasAdded) return;
                hasAdded = true;
                bus.Subscribe(added);
            });

            bus.Publish(new Meowed(1));

            Assert.IsTrue(hasAdded);
            Assert.AreEqual(0, addedCalls);

            bus.Publish(new Meowed(2));

            Assert.AreEqual(1, addedCalls);
        }

        [Test]
        public void Publish_HandlerThrows_LogsAndCallsRemainingHandlers()
        {
            var bus = new EventBus();
            int laterCalls = 0;
            bus.Subscribe<Meowed>(message => throw new InvalidOperationException("boom"));
            bus.Subscribe<Meowed>(message => laterCalls++);
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: boom"));

            Assert.DoesNotThrow(() => bus.Publish(new Meowed(1)));

            Assert.AreEqual(1, laterCalls);
        }

        [Test]
        public void Publish_FromInsideHandler_DeliversNestedEventFirst()
        {
            var bus = new EventBus();
            var calls = new List<string>();
            bus.Subscribe<Meowed>(message =>
            {
                calls.Add("meowed-first");
                bus.Publish(new Purred());
            });
            bus.Subscribe<Meowed>(message => calls.Add("meowed-second"));
            bus.Subscribe<Purred>(message => calls.Add("purred"));

            bus.Publish(new Meowed(1));

            CollectionAssert.AreEqual(new[] { "meowed-first", "purred", "meowed-second" }, calls);
        }

        [Test]
        public void Publish_AfterUnsubscribeDuringNestedPublish_KeepsRemainingOrder()
        {
            var bus = new EventBus();
            var calls = new List<string>();
            bool hasNested = false;
            Action<Meowed> third = message => calls.Add("third");
            bus.Subscribe<Meowed>(message =>
            {
                calls.Add("first");
                if (hasNested) return;
                hasNested = true;
                bus.Publish(new Meowed(2));
            });
            bus.Subscribe<Meowed>(message =>
            {
                calls.Add("second");
                bus.Unsubscribe(third);
            });
            bus.Subscribe(third);
            bus.Subscribe<Meowed>(message => calls.Add("fourth"));

            // 안쪽 발행(깊이 2)에서 셋째가 해제된다. 빈 자리는 바깥 발행이 끝난 뒤에야 걷힌다.
            bus.Publish(new Meowed(1));

            CollectionAssert.AreEqual(new[] { "first", "first", "second", "fourth", "second", "fourth" }, calls);

            calls.Clear();
            bus.Publish(new Meowed(3));

            CollectionAssert.AreEqual(new[] { "first", "second", "fourth" }, calls);
        }

        [Test]
        public void Publish_AfterWarmUp_DoesNotAllocate()
        {
            var bus = new EventBus();
            int total = 0;
            var message = new Meowed(1);
            bus.Subscribe<Meowed>(received => total += received.Count);
            bus.Publish(message);

            Assert.That(() => bus.Publish(message), Is.Not.AllocatingGCMemory());

            Assert.AreEqual(2, total);
        }

        [Test]
        public void Unsubscribe_SameMethodGroup_RemovesHandler()
        {
            // 컴포넌트는 OnEnable/OnDisable 에서 메서드 그룹을 넘긴다. 호출마다 새 델리게이트가 만들어져도 같은 구독으로 본다.
            var bus = new EventBus();
            _methodGroupCalls = 0;
            bus.Subscribe<Meowed>(OnMeowed);
            bus.Publish(new Meowed(1));

            bus.Unsubscribe<Meowed>(OnMeowed);
            bus.Publish(new Meowed(1));

            Assert.AreEqual(1, _methodGroupCalls);
        }

        private void OnMeowed(Meowed message)
        {
            _methodGroupCalls += message.Count;
        }
    }
}
