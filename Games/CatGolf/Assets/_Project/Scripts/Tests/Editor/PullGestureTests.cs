using NUnit.Framework;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>당김의 거리와 떼는 순간의 미끄러짐 (허브 §5).</summary>
    public sealed class PullGestureTests
    {
        private FeelSettingsAsset _feel;
        private PullGesture _gesture;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            _gesture = new PullGesture(_feel);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_feel);
        }

        [Test]
        public void Strength_FromCancelToFull_GoesFromZeroToOne()
        {
            Assert.IsFalse(_gesture.IsPulled(new Vector2(0f, 2.9f)));
            Assert.IsTrue(_gesture.IsPulled(new Vector2(0f, 3.1f)));
            Assert.AreEqual(0f, _gesture.StrengthOf(new Vector2(3f, 0f)), 1e-5f);
            Assert.AreEqual(1f, _gesture.StrengthOf(new Vector2(24f, 0f)), 1e-5f);
            Assert.AreEqual(1f, _gesture.StrengthOf(new Vector2(60f, 0f)), 1e-5f);
        }

        [Test]
        public void Release_WithASmallSlip_UsesThePlaceBefore()
        {
            _gesture.Press(Vector2.zero, 0.0);
            _gesture.Move(new Vector2(0f, -10f), 0.3);
            _gesture.Move(new Vector2(0.3f, -10f), 0.98);

            Assert.AreEqual(new Vector2(0f, -10f), _gesture.Release(new Vector2(0.5f, -10.1f), 1.0));
        }

        [Test]
        public void Release_WithAMeantMove_UsesTheLastPlace()
        {
            _gesture.Press(Vector2.zero, 0.0);
            _gesture.Move(new Vector2(0f, -10f), 0.3);

            Assert.AreEqual(new Vector2(2f, -10f), _gesture.Release(new Vector2(2f, -10f), 1.0));
        }

        [Test]
        public void Release_RightAfterPress_IsNoPull()
        {
            _gesture.Press(new Vector2(5f, 5f), 0.0);

            Assert.AreEqual(Vector2.zero, _gesture.Release(new Vector2(5.2f, 5f), 0.03));
        }

        [Test]
        public void Release_AfterMoreMovesThanKept_StillFindsAPlace()
        {
            _gesture.Press(Vector2.zero, 0.0);
            for (int i = 1; i <= 500; i++) _gesture.Move(new Vector2(0f, -0.02f * i), i / 1000.0);

            Assert.AreEqual(-10f, _gesture.Release(new Vector2(0f, -10f), 0.5).y, 1.4f);
        }
    }
}
