using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>누른 채 반복의 잠금 (M10d S3) 표 시험: 반복되는 종류, 종류 잠금, 씨앗 수 상한, 갈고 심기의 때, 떼기와 그치기, 지나간 칸 잇기, 할당 0.</summary>
    public sealed class RepeatLockTests
    {
        private const float Task = 0.2f;
        private static readonly Vector2Int First = new Vector2Int(5, 11);
        private static readonly Vector2Int Front = new Vector2Int(5, 11);
        private static readonly Vector2Int Own = new Vector2Int(4, 11);

        [Test]
        public void IsRepeatable_FarmForageAndCollectOnly()
        {
            ActionKind[] repeatable =
            {
                ActionKind.Till, ActionKind.Plant, ActionKind.Water, ActionKind.Harvest, ActionKind.Forage, ActionKind.Collect,
            };
            foreach (ActionKind kind in Enum.GetValues(typeof(ActionKind)))
            {
                Assert.AreEqual(Array.IndexOf(repeatable, kind) >= 0, RepeatLock.IsRepeatable(kind), kind.ToString());
            }
        }

        [Test]
        public void Accepts_LockedKindOnly()
        {
            var repeat = new RepeatLock(4);
            repeat.Begin(ActionKind.Water, First, Front, Own, false, 0, 0f, Task);
            Assert.IsTrue(repeat.Accepts(ActionKind.Water));
            Assert.IsFalse(repeat.Accepts(ActionKind.Harvest), "물로 시작하면 거두지 않는다");
            Assert.IsFalse(repeat.Accepts(ActionKind.Talk));
            Assert.IsFalse(repeat.Accepts(ActionKind.None));
            Assert.AreEqual(1, repeat.DoneCount);
        }

        [Test]
        public void TillAndPlant_TillsUpToSeedsAndPlantsEachAfterTask()
        {
            var repeat = new RepeatLock(4);
            repeat.Begin(ActionKind.Till, First, Front, Own, true, 3, 0f, Task);
            Assert.IsTrue(repeat.PlantsAfterTill);
            Assert.IsFalse(repeat.TryTakeDuePlant(0.1f, out _), "심기는 갈고 나서 한 박자 뒤");

            repeat.MarkDone(First + Vector2Int.right, 0.1f, Task);
            Assert.IsTrue(repeat.Accepts(ActionKind.Till));
            repeat.MarkDone(First + Vector2Int.right * 2, 0.15f, Task);
            Assert.IsFalse(repeat.Accepts(ActionKind.Till), "씨앗 셋이면 세 칸까지만 간다");

            Assert.IsTrue(repeat.TryTakeDuePlant(0.2f, out Vector2Int cell));
            Assert.AreEqual(First, cell, "간 순서대로 심는다");
            Assert.IsFalse(repeat.TryTakeDuePlant(0.2f, out _));
            Assert.IsTrue(repeat.TryTakeDuePlant(1f, out cell));
            Assert.AreEqual(First + Vector2Int.right, cell);
            Assert.IsTrue(repeat.TryTakeDuePlant(1f, out _));
            Assert.AreEqual(0, repeat.PendingPlantCount);
        }

        [Test]
        public void TillWithoutSeed_HasNoLimitAndNoPlant()
        {
            var repeat = new RepeatLock(4);
            repeat.Begin(ActionKind.Till, First, Front, Own, false, 3, 0f, Task);
            for (int i = 1; i < 10; i++)
            {
                Assert.IsTrue(repeat.Accepts(ActionKind.Till));
                repeat.MarkDone(First + Vector2Int.right * i, 0f, Task);
            }

            Assert.AreEqual(0, repeat.PendingPlantCount);
        }

        [Test]
        public void Release_ShortPress_DropsPlantButRepeatedPressKeepsIt()
        {
            var shortPress = new RepeatLock(4);
            shortPress.Begin(ActionKind.Till, First, Front, Own, true, 3, 0f, Task);
            shortPress.Release();
            Assert.IsFalse(shortPress.IsBusy, "짧게 누르면 갈기만 (M10c 의 탭)");
            Assert.IsFalse(shortPress.Accepts(ActionKind.Till), "뗀 뒤에는 받지 않는다");

            var held = new RepeatLock(4);
            held.Begin(ActionKind.Till, First, Front, Own, true, 3, 0f, Task);
            held.MarkDone(First + Vector2Int.right, 0.1f, Task);
            held.Release();
            Assert.IsTrue(held.IsBusy, "반복이 된 누름은 남은 심기를 끝까지 한다");
            Assert.AreEqual(2, held.PendingPlantCount);
            Assert.IsFalse(held.Accepts(ActionKind.Till));
        }

        [Test]
        public void Cancel_DropsEverything()
        {
            var repeat = new RepeatLock(4);
            repeat.Begin(ActionKind.Till, First, Front, Own, true, 3, 0f, Task);
            repeat.Cancel();
            Assert.IsFalse(repeat.IsBusy);
            Assert.AreEqual(ActionKind.None, repeat.Kind);
            Assert.IsFalse(repeat.TryTakeDuePlant(10f, out _));
        }

        [Test]
        public void StepAlong_JumpOfSeveralCells_VisitsEveryCellOnce()
        {
            var from = new Vector2Int(4, 11);
            var to = new Vector2Int(8, 11);
            Assert.AreEqual(4, RepeatLock.StepCount(from, to));
            for (int step = 1; step <= 4; step++)
            {
                Assert.AreEqual(new Vector2Int(4 + step, 11), RepeatLock.StepAlong(from, to, step));
            }

            Assert.AreEqual(0, RepeatLock.StepCount(from, from));
        }

        [Test]
        public void Frame_DoesNotAllocate()
        {
            var repeat = new RepeatLock(4);
            TestDelegate frame = () =>
            {
                repeat.Begin(ActionKind.Till, First, Front, Own, true, 3, 0f, Task);
                repeat.MarkDone(First + Vector2Int.right, 0f, Task);
                repeat.Advance(Front, Own);
                repeat.TryTakeDuePlant(1f, out _);
                RepeatLock.StepAlong(First, Front + Vector2Int.right * 3, 2);
                repeat.Release();
            };
            frame();
            Assert.That(frame, Is.Not.AllocatingGCMemory());
        }
    }
}
