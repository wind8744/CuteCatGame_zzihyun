using UnityEngine;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>조이스틱 값의 모양(데드존·다시 늘림·따라오기), 여덟 방향, 바라보는 방향의 히스테리시스 (M10d S0).</summary>
    public sealed class SteerRulesTests
    {
        private const float Radius = 100f;
        private const float DeadZone = 0.12f;
        private const float Hysteresis = 10f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void Shape_InsideDeadZone_IsZero()
        {
            Assert.AreEqual(Vector2.zero, StickShape.Shape(new Vector2(11f, 0f), Radius, DeadZone));
        }

        [Test]
        public void Shape_AtRadius_IsFullLength()
        {
            Vector2 value = StickShape.Shape(new Vector2(0f, -Radius), Radius, DeadZone);

            Assert.AreEqual(1f, value.magnitude, Tolerance);
            Assert.AreEqual(-1f, value.y, Tolerance);
        }

        [Test]
        public void Shape_JustOutsideDeadZone_StartsNearZero()
        {
            Vector2 value = StickShape.Shape(new Vector2(13f, 0f), Radius, DeadZone);

            Assert.That(value.x, Is.GreaterThan(0f).And.LessThan(0.02f), "데드존 밖은 0 부터 다시 늘린다");
        }

        [Test]
        public void FollowCenter_FingerBeyondRadius_CenterTrailsAtRadius()
        {
            Vector2 center = StickShape.FollowCenter(Vector2.zero, new Vector2(250f, 0f), Radius);

            Assert.AreEqual(150f, center.x, Tolerance);
            Assert.AreEqual(Vector2.zero, StickShape.FollowCenter(Vector2.zero, new Vector2(60f, 0f), Radius), "원 안이면 그대로");
        }

        [Test]
        public void ToEightWay_NearDiagonal_SnapsToUnitDiagonal()
        {
            Vector2 value = SteerRules.ToEightWay(new Vector2(0.5f, 0.4f));

            Assert.AreEqual(Mathf.Sqrt(0.5f), value.x, Tolerance);
            Assert.AreEqual(Mathf.Sqrt(0.5f), value.y, Tolerance);
        }

        [Test]
        public void ToEightWay_NearAxis_IsExactAxis()
        {
            Vector2 value = SteerRules.ToEightWay(new Vector2(0.9f, 0.1f));

            Assert.AreEqual(1f, value.x, Tolerance);
            Assert.AreEqual(0f, value.y, "축 방향의 다른 성분은 정확히 0 이다 (줄 맞춤이 곧게 걷기를 알아본다)");
        }

        [Test]
        public void NextFacing_SlightlyPastDiagonal_KeepsCurrent()
        {
            // 오른쪽을 보다가 위로 50° 를 민다 (45° + 히스테리시스 10° 안).
            float radians = 50f * Mathf.Deg2Rad;
            var input = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

            Assert.AreEqual(Vector2Int.right, SteerRules.NextFacing(Vector2Int.right, input, Hysteresis));
        }

        [Test]
        public void NextFacing_WellPastDiagonal_TurnsToNearestAxis()
        {
            float radians = 60f * Mathf.Deg2Rad;
            var input = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

            Assert.AreEqual(Vector2Int.up, SteerRules.NextFacing(Vector2Int.right, input, Hysteresis));
        }

        [Test]
        public void NextFacing_ZeroInput_KeepsCurrent()
        {
            Assert.AreEqual(Vector2Int.down, SteerRules.NextFacing(Vector2Int.down, Vector2.zero, Hysteresis));
        }
    }
}
