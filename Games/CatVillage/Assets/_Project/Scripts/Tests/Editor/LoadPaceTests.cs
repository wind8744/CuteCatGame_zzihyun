using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 공방의 설비에 넣기의 박자 (M11b S18, ux5): 넣기로 시작한 누름을 쥐고 있으면 같은 설비에 일정한 간격으로 이어 넣고,
    /// 설비에서 꺼낸 누름은 넣기로 이어지지 않는다 (손을 뗀 뒤 정해진 시간이 지나야 그 설비의 넣기가 풀린다).
    /// </summary>
    public sealed class LoadPaceTests
    {
        private const float Repeat = 0.5f;
        private const float Guard = 0.25f;

        // 2 의 거듭제곱이라 더해도 오차가 없다.
        private const float Step = 0.125f;
        private const int StepsToRepeat = 4;
        private const int StepsToUnblock = 2;

        private readonly object _vat = new object();
        private readonly object _jar = new object();

        [Test]
        public void Held_OnTheSameStation_LoadsOncePerInterval()
        {
            var pace = new LoadPace();
            Assert.IsFalse(pace.IsRepeating);
            pace.BeginRepeat(_vat);
            Assert.IsTrue(pace.IsRepeating);

            // 누른 프레임 (시작한 뒤의 첫 호출) 은 간격에 들지 않는다. 그다음 프레임부터 잰다.
            Assert.IsFalse(pace.Advance(true, _vat, Step, Repeat, Guard), "누른 프레임에 넣었다");

            int loads = 0;
            for (int i = 0; i < StepsToRepeat * 3; i++)
            {
                bool due = pace.Advance(true, _vat, Step, Repeat, Guard);
                Assert.AreEqual((i + 1) % StepsToRepeat == 0, due, "넣는 프레임이 간격과 어긋났다: " + i);
                loads += due ? 1 : 0;
            }

            Assert.AreEqual(3, loads, "간격마다 하나씩이다");
            Assert.IsTrue(pace.IsRepeating);
        }

        [Test]
        public void Held_PressFrameLongerThanTheInterval_DoesNotLoadInThatFrame()
        {
            // S18 재리뷰: 누른 프레임의 시간은 누르기 전에 흐른 것이다. 그 프레임이 간격보다 길어도 (씬 로드, 끊김) 누른 순간의 하나에 더해
            // 같은 프레임에 하나가 더 들어가지 않는다. 간격은 그다음 프레임부터 온전히 다시 잰다 (긴 프레임의 시간이 남아 있지 않다).
            var pace = new LoadPace();
            pace.BeginRepeat(_vat);
            Assert.IsFalse(pace.Advance(true, _vat, Repeat * 8f, Repeat, Guard), "긴 누른 프레임에 하나가 더 들어갔다");
            Assert.IsTrue(pace.IsRepeating, "누른 프레임에 이어 넣기가 그쳤다");
            Assert.AreEqual(0, Advance(pace, true, _vat, StepsToRepeat - 1), "누른 프레임의 시간이 간격에 남았다");
            Assert.IsTrue(pace.Advance(true, _vat, Step, Repeat, Guard), "간격이 찼는데 넣지 않았다");

            // 다시 시작해도 같다 (넣은 뒤의 프레임들은 그대로 센다).
            pace.BeginRepeat(_vat);
            Assert.IsFalse(pace.Advance(true, _vat, Repeat, Repeat, Guard));
            Assert.IsTrue(pace.Advance(true, _vat, Repeat, Repeat, Guard));
            Assert.IsTrue(pace.Advance(true, _vat, Repeat, Repeat, Guard));

            // 누른 프레임에 뗐거나 제안이 바뀌었으면 그대로 그친다.
            pace.BeginRepeat(_vat);
            Assert.IsFalse(pace.Advance(false, _vat, Step, Repeat, Guard));
            Assert.IsFalse(pace.IsRepeating);
        }

        [Test]
        public void Released_OrOfferGone_StopsAndDoesNotResume()
        {
            // 손을 떼면 그친다. 다시 눌러도 (새 누름이 넣어 BeginRepeat 를 부르기 전에는) 이어지지 않는다.
            var pace = new LoadPace();
            pace.BeginRepeat(_vat);
            Advance(pace, true, _vat, StepsToRepeat - 1);
            Assert.IsFalse(pace.Advance(false, _vat, Step, Repeat, Guard), "뗀 프레임에 넣었다");
            Assert.IsFalse(pace.IsRepeating, "뗐는데 이어 넣는 중이다");
            Assert.AreEqual(0, Advance(pace, true, _vat, StepsToRepeat * 2), "다시 눌렀더니 이어 넣었다");

            // 그 설비의 넣기가 더는 제안이 아니면 (가득 찼다, 돌아섰다, 다른 설비를 본다) 그친다.
            pace.BeginRepeat(_vat);
            Assert.IsFalse(pace.Advance(true, null, Step, Repeat, Guard));
            Assert.IsFalse(pace.IsRepeating, "제안이 사라졌는데 이어 넣는 중이다");
            pace.BeginRepeat(_vat);
            Assert.AreEqual(0, Advance(pace, true, _jar, StepsToRepeat * 2), "다른 설비에 이어 넣었다");
            Assert.IsFalse(pace.IsRepeating);

            // 부르는 쪽이 그칠 수도 있다 (넣을 수 없었다).
            pace.BeginRepeat(_vat);
            pace.StopRepeat();
            Assert.AreEqual(0, Advance(pace, true, _vat, StepsToRepeat * 2));

            // 대상이 없는 시작은 아무 일도 없다.
            pace.BeginRepeat(null);
            Assert.IsFalse(pace.IsRepeating);
        }

        [Test]
        public void Collected_BlocksLoadingThereUntilReleasedAndTheGuardPasses()
        {
            var pace = new LoadPace();
            Assert.IsFalse(pace.Blocks(_vat), "꺼낸 적이 없는데 막혔다");
            Assert.IsFalse(pace.Blocks(null));

            pace.NoteCollected(_vat);
            Assert.IsTrue(pace.Blocks(_vat), "방금 꺼낸 설비의 넣기가 막히지 않았다");
            Assert.IsFalse(pace.Blocks(_jar), "다른 설비의 넣기가 막혔다");

            // 꺼낸 누름을 쥐고 있는 동안에는 얼마가 지나도 풀리지 않는다.
            Advance(pace, true, null, StepsToUnblock * 8);
            Assert.IsTrue(pace.Blocks(_vat), "쥐고 있는데 풀렸다");

            // 뗀 프레임부터가 아니라 그다음부터 잰다. 틈이 다 차야 풀린다.
            Advance(pace, false, null, 1);
            Advance(pace, false, null, StepsToUnblock - 1);
            Assert.IsTrue(pace.Blocks(_vat), "틈이 다 차기 전에 풀렸다");
            Advance(pace, false, null, 1);
            Assert.IsFalse(pace.Blocks(_vat), "틈이 지났는데 막혀 있다");
        }

        [Test]
        public void Collected_ReleasedThenPressedAgainEarly_StillBlocksUntilTheGuardPasses()
        {
            // 연달아 누르는 손: 떼고 틈이 차기 전에 다시 눌러도 막혀 있고, 그 누름을 쥔 채로도 시간은 흐른다 (뗀 적이 있으면 된다).
            var pace = new LoadPace();
            pace.NoteCollected(_vat);
            Advance(pace, false, null, 1);
            Advance(pace, true, null, StepsToUnblock - 1);
            Assert.IsTrue(pace.Blocks(_vat));
            Advance(pace, true, null, 1);
            Assert.IsFalse(pace.Blocks(_vat));
        }

        [Test]
        public void Collected_EndsAnyRepeat_AndCancelDropsEverything()
        {
            var pace = new LoadPace();
            pace.BeginRepeat(_vat);
            pace.NoteCollected(_jar);
            Assert.IsFalse(pace.IsRepeating, "꺼냈는데 이어 넣는 중이다");
            Assert.IsTrue(pace.Blocks(_jar));

            // null 은 아무 일도 없다 (산출물처럼 대상이 사라진 줍기).
            pace.NoteCollected(null);
            Assert.IsTrue(pace.Blocks(_jar));

            pace.BeginRepeat(_vat);
            pace.Cancel();
            Assert.IsFalse(pace.IsRepeating);
            Assert.IsFalse(pace.Blocks(_jar), "조작이 잠겼는데 막힘이 남았다");
        }

        [Test]
        public void Advance_AnyState_DoesNotAllocate()
        {
            var pace = new LoadPace();
            object vat = _vat;
            TestDelegate run = () =>
            {
                pace.NoteCollected(vat);
                pace.Advance(false, null, Step, Repeat, Guard);
                pace.BeginRepeat(vat);
                pace.Advance(true, vat, Step, Repeat, Guard);
                pace.Blocks(vat);
            };
            run();
            Assert.That(run, Is.Not.AllocatingGCMemory());
        }

        // 그 수만큼 프레임을 흘리고 넣을 때가 된 수를 돌려준다.
        private static int Advance(LoadPace pace, bool isHeld, object offered, int steps)
        {
            int due = 0;
            for (int i = 0; i < steps; i++)
            {
                due += pace.Advance(isHeld, offered, Step, Repeat, Guard) ? 1 : 0;
            }

            return due;
        }
    }
}
