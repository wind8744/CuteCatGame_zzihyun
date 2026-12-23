using NUnit.Framework;
using UnityEngine;
using CatGames.CatGolf.View;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>공이 얼굴을 가리면 그림을 얼마나 비키는가.</summary>
    public sealed class FaceGuardTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void ShiftFor_BallAway_IsZero()
        {
            Assert.AreEqual(Vector2.zero, FaceGuard.ShiftFor(Vector2.zero, new Vector2(2f, 0f), FaceGuard.BallRadius, 1f));
        }

        [Test]
        public void ShiftFor_BallOnTheCheek_ClearsTheFace()
        {
            var ball = new Vector2(0.3f, -0.2f);
            Vector2 shift = FaceGuard.ShiftFor(Vector2.zero, ball, FaceGuard.BallRadius, 1f);
            Assert.AreEqual(FaceGuard.FaceRadius + FaceGuard.BallRadius, Vector2.Distance(shift, ball), Tolerance);
        }

        [Test]
        public void ShiftFor_WideRing_NeverGoesBeyondTheMost()
        {
            Vector2 shift = FaceGuard.ShiftFor(Vector2.zero, Vector2.zero, 5f, 1f);
            Assert.AreEqual(FaceGuard.MostShift, shift.magnitude, Tolerance);
        }

        [TestCase(0.1f)]
        [TestCase(-0.1f)]
        public void HopOver_BallInTheFace_MovesOnlyUpOrDown(float height)
        {
            var face = new Vector2(0.2f, height);
            Vector2 hop = FaceGuard.HopOver(face, Vector2.zero, 1f);
            Assert.AreEqual(0f, hop.x);
            Assert.AreEqual(Mathf.Sign(height), Mathf.Sign(hop.y));
            Assert.AreEqual(FaceGuard.FaceRadius + FaceGuard.BallRadius, (face + hop).magnitude, Tolerance);
        }
    }
}
