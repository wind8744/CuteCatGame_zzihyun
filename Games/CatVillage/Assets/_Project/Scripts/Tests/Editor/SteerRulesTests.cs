using UnityEngine;
using UnityEngine.InputSystem.Processors;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>조이스틱 값의 모양(데드존·다시 늘림·따라오기, 가상 스틱 데드존의 역), 여덟 방향과 그 히스테리시스, 바라보는 방향의 히스테리시스 (M10d S0, R1).</summary>
    public sealed class SteerRulesTests
    {
        private const float Radius = 100f;
        private const float DeadZone = 0.12f;
        private const float Hysteresis = 10f;
        private const float Tolerance = 0.0001f;

        // 걷는 여덟 방향의 히스테리시스 (도, ControlSettings 의 값과 같다).
        private const float HeadingHysteresis = 6f;

        // 게임패드 스틱의 장치 데드존 (InputSettings 의 기본값과 같은 꼴).
        private const float DeviceDeadzoneMin = 0.125f;
        private const float DeviceDeadzoneMax = 0.925f;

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

        [Test]
        public void ToStickControl_ThroughDeviceDeadzone_ReadsBackShapedValue()
        {
            // 화면 조이스틱의 값은 가상 게임패드 스틱의 장치 데드존을 한 번 더 지난다. 역을 씌워 쓰면 Move 가 모양 계산의 값을 그대로 읽는다 (데드존은 하나만).
            var device = new StickDeadzoneProcessor { min = DeviceDeadzoneMin, max = DeviceDeadzoneMax };
            float[] lengths = { 0.01f, 0.05f, 0.2f, 0.5f, 0.99f, 1f };
            var direction = new Vector2(0.6f, -0.8f);
            foreach (float length in lengths)
            {
                Vector2 shaped = direction * length;
                Vector2 read = device.Process(StickShape.ToStickControl(shaped, DeviceDeadzoneMin, DeviceDeadzoneMax));
                Assert.AreEqual(shaped.x, read.x, Tolerance, "길이 " + length + " 의 x");
                Assert.AreEqual(shaped.y, read.y, Tolerance, "길이 " + length + " 의 y");
            }

            Assert.AreEqual(Vector2.zero, StickShape.ToStickControl(Vector2.zero, DeviceDeadzoneMin, DeviceDeadzoneMax));
        }

        [Test]
        public void ShapeThenDevice_JustOutsideOwnDeadZone_IsNotZero()
        {
            // 실효 데드존이 StickShape 의 값(반지름의 12%)과 같다: 13% 를 끌면 0 이 아니다 (전에는 장치 데드존이 겹쳐 약 23% 까지 0 이었다).
            var device = new StickDeadzoneProcessor { min = DeviceDeadzoneMin, max = DeviceDeadzoneMax };
            Vector2 shaped = StickShape.Shape(new Vector2(Radius * (DeadZone + 0.01f), 0f), Radius, DeadZone);
            Vector2 read = device.Process(StickShape.ToStickControl(shaped, DeviceDeadzoneMin, DeviceDeadzoneMax));
            Assert.Greater(read.x, 0f, "자기 데드존 바로 밖의 끌기가 장치 데드존에 먹혔다");

            Vector2 inside = StickShape.Shape(new Vector2(Radius * (DeadZone - 0.01f), 0f), Radius, DeadZone);
            Assert.AreEqual(Vector2.zero, device.Process(StickShape.ToStickControl(inside, DeviceDeadzoneMin, DeviceDeadzoneMax)));
        }

        [Test]
        public void NextEightWay_NearBoundaryWithinHysteresis_KeepsCurrent()
        {
            // 오른쪽(0°)과 오른쪽 위(45°)의 경계는 22.5°. 오른쪽으로 걷는 중에는 22.5° + 6° 까지 오른쪽, 그 너머는 오른쪽 위다.
            Vector2 right = Vector2.right;
            Assert.AreEqual(right, SteerRules.NextEightWay(right, AtDegrees(24f), HeadingHysteresis));
            Assert.AreEqual(right, SteerRules.NextEightWay(right, AtDegrees(28f), HeadingHysteresis));
            Vector2 diagonal = SteerRules.NextEightWay(right, AtDegrees(30f), HeadingHysteresis);
            Assert.AreEqual(Mathf.Sqrt(0.5f), diagonal.x, Tolerance);
            Assert.AreEqual(Mathf.Sqrt(0.5f), diagonal.y, Tolerance);

            // 오른쪽 위로 걷는 중이면 같은 경계의 반대쪽도 붙든다 (21° 는 오른쪽 위).
            Assert.AreEqual(diagonal, SteerRules.NextEightWay(diagonal, AtDegrees(21f), HeadingHysteresis));
            Assert.AreEqual(right, SteerRules.NextEightWay(diagonal, AtDegrees(15f), HeadingHysteresis));
        }

        [Test]
        public void NextEightWay_JitterAcrossBoundary_DoesNotZigzag()
        {
            // 경계(22.5°) 양쪽을 ±4° 로 떨면 처음 고른 방향 그대로다. 히스테리시스가 0 이면 매번 바뀐다.
            Vector2 heading = SteerRules.NextEightWay(Vector2.zero, AtDegrees(20f), HeadingHysteresis);
            int changes = 0;
            int changesWithout = 0;
            Vector2 without = SteerRules.NextEightWay(Vector2.zero, AtDegrees(20f), 0f);
            for (int i = 0; i < 20; i++)
            {
                Vector2 input = AtDegrees(i % 2 == 0 ? 26.5f : 18.5f);
                Vector2 next = SteerRules.NextEightWay(heading, input, HeadingHysteresis);
                changes += next != heading ? 1 : 0;
                heading = next;
                Vector2 nextWithout = SteerRules.NextEightWay(without, input, 0f);
                changesWithout += nextWithout != without ? 1 : 0;
                without = nextWithout;
            }

            Assert.AreEqual(0, changes, "히스테리시스 안의 떨림에 걷는 방향이 바뀌었다");
            Assert.Greater(changesWithout, 0, "전제: 히스테리시스가 없으면 바뀐다");
        }

        [Test]
        public void NextEightWay_ZeroInputOrNoCurrent_IsPlainSnap()
        {
            Assert.AreEqual(Vector2.zero, SteerRules.NextEightWay(Vector2.right, Vector2.zero, HeadingHysteresis));
            Assert.AreEqual(Vector2.up, SteerRules.NextEightWay(Vector2.zero, AtDegrees(80f), HeadingHysteresis));
        }

        private static Vector2 AtDegrees(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
