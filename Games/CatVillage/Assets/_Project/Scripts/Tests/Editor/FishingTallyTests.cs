using System;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 그날 잡은 물고기의 수와 "fishing" 섹션의 글자를 Unity 오브젝트 없이 확인한다.
    /// 날이 바뀌어도 지우지 않는다: 다른 날을 물으면 0 이다.
    /// </summary>
    public sealed class FishingTallyTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        private const string GoldenFishingText = "{\"_day\":3,\"_count\":2}";

        private const int ThirdDay = 3;
        private const int FourthDay = 4;

        [Test]
        public void New_Tally_HasNoDayAndZeroCount()
        {
            var tally = new FishingTally();

            Assert.AreEqual(FishingTally.NoDay, tally.Day);
            Assert.AreEqual(0, tally.Count);
        }

        [Test]
        public void Record_SameDayTwice_CountsTwo()
        {
            var tally = new FishingTally();

            tally.Record(ThirdDay);
            tally.Record(ThirdDay);

            Assert.AreEqual(ThirdDay, tally.Day);
            Assert.AreEqual(2, tally.Count);
            Assert.AreEqual(2, tally.CountOn(ThirdDay));
        }

        [Test]
        public void Record_NextDay_StartsFromOne()
        {
            var tally = new FishingTally();
            tally.Record(ThirdDay);
            tally.Record(ThirdDay);

            tally.Record(FourthDay);

            Assert.AreEqual(FourthDay, tally.Day);
            Assert.AreEqual(1, tally.Count);
            Assert.AreEqual(0, tally.CountOn(ThirdDay), "지난 날의 수가 남아 있다");
        }

        [Test]
        public void CountOn_OtherDayOrNoDay_ReturnsZero()
        {
            var tally = new FishingTally();
            Assert.AreEqual(0, tally.CountOn(FishingTally.NoDay), "아직 잡지 않았는데 없는 날의 수가 있다");
            Assert.AreEqual(0, tally.CountOn(ThirdDay));

            tally.Record(ThirdDay);

            Assert.AreEqual(1, tally.CountOn(ThirdDay));
            Assert.AreEqual(0, tally.CountOn(FourthDay));
            Assert.AreEqual(0, tally.CountOn(FishingTally.NoDay));
        }

        [Test]
        public void Record_DayBelowOne_Throws()
        {
            var tally = new FishingTally();

            Assert.Throws<ArgumentOutOfRangeException>(() => tally.Record(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => tally.Record(-1));

            Assert.AreEqual(FishingTally.NoDay, tally.Day);
            Assert.AreEqual(0, tally.Count);
        }

        [TestCase(-1, 0)]
        [TestCase(3, -1)]
        [TestCase(0, 2)]
        public void Set_InconsistentValues_Throws(int day, int count)
        {
            var tally = new FishingTally();
            tally.Set(ThirdDay, 2);

            Assert.Throws<ArgumentException>(() => tally.Set(day, count));

            // 던졌으면 그대로다.
            Assert.AreEqual(ThirdDay, tally.Day);
            Assert.AreEqual(2, tally.Count);
        }

        [Test]
        public void SaveData_ToJson_WritesGoldenText()
        {
            var tally = new FishingTally();
            tally.Record(ThirdDay);
            tally.Record(ThirdDay);

            string json = JsonUtility.ToJson(new FishingSaveData(tally.Day, tally.Count));

            Assert.AreEqual(GoldenFishingText, json);

            // 읽은 값을 그대로 넣으면 같은 수다. 새 게임의 값(날짜도 수도 0)도 받는다.
            FishingSaveData loaded = JsonUtility.FromJson<FishingSaveData>(json);
            var restored = new FishingTally();
            restored.Set(loaded.Day, loaded.Count);
            Assert.AreEqual(2, restored.CountOn(ThirdDay));
            Assert.DoesNotThrow(() => restored.Set(FishingTally.NoDay, 0));
            Assert.AreEqual(0, restored.Count);
        }
    }
}
