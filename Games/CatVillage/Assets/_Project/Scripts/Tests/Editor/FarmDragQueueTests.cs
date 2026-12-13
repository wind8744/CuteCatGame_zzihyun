using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>밭 끌기의 예약(FarmDragQueue): 첫 동작 고정, 지나간 순서, 같은 칸 한 번, 상한, 손 뗌과 비우기.</summary>
    public sealed class FarmDragQueueTests
    {
        private const int Capacity = 8;

        private static readonly Vector2Int First = new Vector2Int(5, 10);

        [Test]
        public void Begin_NewQueue_AcceptsWithNothingPending()
        {
            var queue = new FarmDragQueue(Capacity);
            Assert.IsFalse(queue.IsActive, "시작 전에는 끌기가 없다");

            queue.Begin(FarmAction.Till, First, Capacity);

            Assert.IsTrue(queue.IsAccepting);
            Assert.IsTrue(queue.IsActive);
            Assert.AreEqual(FarmAction.Till, queue.Action);
            Assert.AreEqual(0, queue.PendingCount, "첫 칸은 탭이 맡으므로 예약에 들지 않는다");
        }

        [Test]
        public void Begin_NoAction_DoesNotStart()
        {
            var queue = new FarmDragQueue(Capacity);

            queue.Begin(FarmAction.None, First, Capacity);

            Assert.IsFalse(queue.IsActive);
            Assert.IsFalse(queue.TryAdd(First + Vector2Int.right, FarmAction.None));
        }

        [Test]
        public void TryAdd_SameActionCells_DequeuesInDraggedOrder()
        {
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Till, First, Capacity);
            Vector2Int[] dragged = { new Vector2Int(6, 10), new Vector2Int(6, 11), new Vector2Int(5, 11) };

            foreach (Vector2Int cell in dragged)
            {
                Assert.IsTrue(queue.TryAdd(cell, FarmAction.Till), "같은 동작의 칸: " + cell);
            }

            Assert.AreEqual(dragged.Length, queue.PendingCount);
            foreach (Vector2Int expected in dragged)
            {
                Assert.IsTrue(queue.TryDequeue(out Vector2Int cell));
                Assert.AreEqual(expected, cell);
            }

            Assert.IsFalse(queue.TryDequeue(out _));
        }

        [Test]
        public void TryAdd_DifferentAction_IsSkipped()
        {
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Water, First, Capacity);

            Assert.IsFalse(queue.TryAdd(new Vector2Int(6, 10), FarmAction.Harvest), "첫 칸의 동작으로 고정된다");
            Assert.IsFalse(queue.TryAdd(new Vector2Int(7, 10), FarmAction.None));
            Assert.IsTrue(queue.TryAdd(new Vector2Int(8, 10), FarmAction.Water));

            Assert.AreEqual(1, queue.PendingCount);
            Assert.AreEqual(new Vector2Int(8, 10), queue.GetPending(0));
        }

        [Test]
        public void TryAdd_SameCellTwiceOrFirstCell_IsAddedOnce()
        {
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Till, First, Capacity);
            var next = new Vector2Int(6, 10);

            Assert.IsFalse(queue.TryAdd(First, FarmAction.Till), "첫 칸은 다시 받지 않는다");
            Assert.IsTrue(queue.TryAdd(next, FarmAction.Till));
            Assert.IsFalse(queue.TryAdd(next, FarmAction.Till), "같은 칸은 한 번만");

            // 이미 한 칸도 다시 받지 않는다 (손가락이 되돌아와 지나가도).
            Assert.IsTrue(queue.TryDequeue(out _));
            Assert.IsFalse(queue.TryAdd(next, FarmAction.Till));
            Assert.AreEqual(0, queue.PendingCount);
        }

        [Test]
        public void TryAdd_MaxCells_CountsTheFirstCell()
        {
            // 씨앗 3개: 첫 칸을 넣어 3칸이다. 예약은 2칸까지.
            const int seeds = 3;
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Plant, First, seeds);

            int added = 0;
            for (int x = 6; x <= 9; x++)
            {
                if (queue.TryAdd(new Vector2Int(x, 10), FarmAction.Plant))
                {
                    added++;
                }
            }

            Assert.AreEqual(seeds - 1, added);
            Assert.AreEqual(seeds - 1, queue.PendingCount);
        }

        [Test]
        public void Begin_MaxCellsOverCapacity_IsCutToCapacity()
        {
            const int capacity = 3;
            var queue = new FarmDragQueue(capacity);
            queue.Begin(FarmAction.Till, First, capacity * 10);

            for (int x = 6; x <= 12; x++)
            {
                queue.TryAdd(new Vector2Int(x, 10), FarmAction.Till);
            }

            Assert.AreEqual(capacity - 1, queue.PendingCount);
        }

        [Test]
        public void StopAccepting_KeepsPendingButAddsNothing()
        {
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Till, First, Capacity);
            queue.TryAdd(new Vector2Int(6, 10), FarmAction.Till);

            queue.StopAccepting();

            Assert.IsFalse(queue.TryAdd(new Vector2Int(7, 10), FarmAction.Till), "손을 뗀 뒤에는 더하지 않는다");
            Assert.AreEqual(1, queue.PendingCount, "손을 떼도 예약은 끝까지 돈다");
            Assert.IsTrue(queue.IsActive);
            Assert.IsTrue(queue.TryDequeue(out _));
            Assert.IsFalse(queue.IsActive);
        }

        [Test]
        public void Clear_DropsEverything_AndBumpsVersion()
        {
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Till, First, Capacity);
            queue.TryAdd(new Vector2Int(6, 10), FarmAction.Till);
            int version = queue.Version;

            queue.Clear();

            Assert.IsFalse(queue.IsActive);
            Assert.AreEqual(0, queue.PendingCount);
            Assert.AreEqual(FarmAction.None, queue.Action);
            Assert.AreNotEqual(version, queue.Version, "표시가 지워지게 판이 바뀐다");
            Assert.IsFalse(queue.TryAdd(new Vector2Int(7, 10), FarmAction.Till), "비운 뒤의 끌기는 더하지 않는다");
        }

        [Test]
        public void GetPendingPrevious_FirstPending_IsTheCellDraggedFrom()
        {
            var queue = new FarmDragQueue(Capacity);
            queue.Begin(FarmAction.Till, First, Capacity);
            var a = new Vector2Int(6, 10);
            var b = new Vector2Int(7, 10);
            queue.TryAdd(a, FarmAction.Till);
            queue.TryAdd(b, FarmAction.Till);

            Assert.AreEqual(First, queue.GetPendingPrevious(0));
            Assert.AreEqual(a, queue.GetPendingPrevious(1));

            queue.TryDequeue(out _);
            Assert.AreEqual(a, queue.GetPendingPrevious(0), "앞서 한 칸에서 끌려 왔다");
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.GetPending(1));
        }

        [Test]
        public void StepAlong_FastDragSkippingCells_VisitsEveryCellBetween()
        {
            var from = new Vector2Int(5, 10);
            var to = new Vector2Int(9, 12);

            int steps = FarmDragQueue.StepCount(from, to);

            Assert.AreEqual(4, steps);
            Vector2Int previous = from;
            for (int step = 1; step <= steps; step++)
            {
                Vector2Int cell = FarmDragQueue.StepAlong(from, to, step);
                Assert.AreEqual(1, FarmDragQueue.StepCount(previous, cell), "한 걸음에 한 칸씩: " + cell);
                previous = cell;
            }

            Assert.AreEqual(to, previous);
        }

        [Test]
        public void TryAddAndDequeue_FullCapacity_DoesNotAllocate()
        {
            var queue = new FarmDragQueue(Capacity);
            TestDelegate measured = () =>
            {
                queue.Begin(FarmAction.Till, First, Capacity);
                for (int x = 6; x < 6 + Capacity; x++)
                {
                    queue.TryAdd(FarmDragQueue.StepAlong(First, new Vector2Int(x, 10), 1), FarmAction.Till);
                    queue.TryAdd(new Vector2Int(x, 10), FarmAction.Till);
                }

                while (queue.TryDequeue(out _))
                {
                }

                queue.Clear();
            };
            measured();

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Constructor_ZeroCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FarmDragQueue(0));
        }
    }
}
