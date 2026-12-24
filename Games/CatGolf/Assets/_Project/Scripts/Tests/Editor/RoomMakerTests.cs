using System;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>뒤 스레드에서 미리 만든 방: 그 자리에서 만든 것과 비트까지 같고, 버리거나 실패해도 남는 것이 없다.</summary>
    public sealed class RoomMakerTests
    {
        private const double Quarter = Math.PI / 2.0;

        private readonly ShotTuning _tuning = GolfArtBuilder.Load<ShotTuningAsset>(GolfPaths.ShotTuning).ToTuning();
        private RoomMaker _maker;

        [SetUp]
        public void SetUp()
        {
            _maker = new RoomMaker();
        }

        [Test]
        public void Take_OnEveryHole_IsTheSameToTheBitAsMadeOnTheSpot()
        {
            FieldInfo[] tables = typeof(WalkMap).GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
            int compared = 0;
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                string text = TextOf(number);
                _maker.Prepare(text, _tuning);
                Assert.IsTrue(_maker.TryTake(text, out HoleRoom made));
                var onTheSpot = new HoleRoom(HoleText.Parse(text), _tuning);
                foreach (FieldInfo table in tables)
                {
                    if (!table.FieldType.IsArray) continue;
                    compared++;
                    Assert.IsTrue(IsSame(table.GetValue(onTheSpot.Map), table.GetValue(made.Map)), "홀 " + number + " " + table.Name);
                }

                Assert.AreEqual(HashOf(onTheSpot), HashOf(made), "홀 " + number);
            }

            Assert.GreaterOrEqual(compared, HoleNumbers.Last, "전제: 견준 표가 있다");
        }

        [Test]
        public void Take_AnotherHole_GivesNothingAndForgetsTheOneMade()
        {
            _maker.Prepare(TextOf(1), _tuning);
            Assert.IsTrue(_maker.HasRoom);
            Assert.IsFalse(_maker.TryTake(TextOf(2), out HoleRoom room));
            Assert.IsNull(room);
            Assert.IsFalse(_maker.HasRoom);
            Assert.IsFalse(_maker.TryTake(TextOf(1), out _), "한 번 버린 것은 없다");
        }

        [Test]
        public void Prepare_AnotherHole_TakesThePlaceOfTheFirst()
        {
            _maker.Prepare(TextOf(1), _tuning);
            _maker.Prepare(TextOf(3), _tuning);
            Assert.IsTrue(_maker.TryTake(TextOf(3), out HoleRoom room));
            Assert.AreEqual(HoleText.Parse(TextOf(3)).CupX, room.Field.Hole.CupX);
        }

        /// <summary>뒤 스레드의 예외는 앞 스레드의 로그로 나오고, 그 방은 없던 것이 된다. 꺼내지 않고 버렸어도 로그는 나온다.</summary>
        [UnityTest]
        public IEnumerator Prepare_WhatCannotBeRead_IsLoggedAndGivesNothing([Values(false, true)] bool isTaken)
        {
            const string Broken = "size 이것은 홀이 아니다";
            LogAssert.Expect(LogType.Exception, new Regex(".+"));
            _maker.Prepare(Broken, _tuning);
            if (isTaken) Assert.IsFalse(_maker.TryTake(Broken, out _));
            else _maker.Forget();
            Assert.IsFalse(_maker.HasRoom);

            // 예외는 다음 프레임에 앞 스레드로 돌아온다
            double deadline = UnityEditor.EditorApplication.timeSinceStartup + 1.0;
            while (UnityEditor.EditorApplication.timeSinceStartup < deadline) yield return null;
        }

        private static string TextOf(int number)
        {
            return HoleSource.ReadAll()[number - HoleNumbers.First].Text;
        }

        // 길 표 하나에 백만 칸이 넘어 칸마다 단언하지 않는다
        private static bool IsSame(object one, object other)
        {
            switch (one)
            {
                case ushort[] shorts: return shorts.AsSpan().SequenceEqual((ushort[])other);
                case int[] numbers: return numbers.AsSpan().SequenceEqual((int[])other);
                case double[] places: return places.AsSpan().SequenceEqual((double[])other);
                default: throw new ArgumentException("모르는 표다: " + one.GetType());
            }
        }

        // 네 쪽으로 세게 쳐 끝까지 굴린다
        private static ulong HashOf(HoleRoom room)
        {
            var session = new HoleSession(room.Field, room.Map);
            for (int i = 0; i < 4 && !session.IsHoled; i++)
            {
                HoleReplay.Run(session, new[] { new StrokeRecord(ShotInput.FromAngle(i * Quarter, 9.0, room.Field.Tuning), 0, default) });
            }

            return session.Hash;
        }
    }
}
