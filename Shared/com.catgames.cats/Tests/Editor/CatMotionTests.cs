using System;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>CatMotion 의 검사와, 패키지의 표준 표(SO_CatMotion_Standard)가 빌더의 표·상태→자세 규격과 같은지 본다.</summary>
    public sealed class CatMotionTests
    {
        [Test]
        public void IsValid_StandardTable_IsTrue()
        {
            CatMotion motion = Create(CatMotionBuilder.CreateStandardStates());
            try
            {
                Assert.IsTrue(motion.IsValid(out string error), error);
            }
            finally
            {
                Object.DestroyImmediate(motion);
            }
        }

        [Test]
        public void IsValid_MissingRow_IsFalse()
        {
            CatStateMotion[] states = CatMotionBuilder.CreateStandardStates();
            Array.Resize(ref states, states.Length - 1);
            CatMotion motion = Create(states);
            try
            {
                Assert.IsFalse(motion.IsValid(out string error));
                StringAssert.Contains("줄 수", error);
            }
            finally
            {
                Object.DestroyImmediate(motion);
            }
        }

        [Test]
        public void IsValid_RowsOutOfOrder_IsFalse()
        {
            CatStateMotion[] states = CatMotionBuilder.CreateStandardStates();
            (states[0], states[1]) = (states[1], states[0]);
            CatMotion motion = Create(states);
            try
            {
                Assert.IsFalse(motion.IsValid(out _));
            }
            finally
            {
                Object.DestroyImmediate(motion);
            }
        }

        [Test]
        public void IsValid_NegativeRate_IsFalse()
        {
            CatStateMotion[] states = CatMotionBuilder.CreateStandardStates();
            states[1] = new CatStateMotion(CatAnimState.Walk, CatPose.Walk, hopHeight: 0.1f, hopsPerSecond: -1f);
            CatMotion motion = Create(states);
            try
            {
                Assert.IsFalse(motion.IsValid(out _));
            }
            finally
            {
                Object.DestroyImmediate(motion);
            }
        }

        [Test]
        public void StandardAsset_MatchesBuilderTable()
        {
            var asset = AssetDatabase.LoadAssetAtPath<CatMotion>(CatMotionBuilder.StandardMotionPath);
            Assert.IsNotNull(asset, "표준 표가 없다: " + CatMotionBuilder.StandardMotionPath + " (CatGames/Cats/Rebuild Standard Motion)");
            Assert.IsTrue(asset.IsValid(out string error), error);

            CatStateMotion[] expected = CatMotionBuilder.CreateStandardStates();
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], asset.Get((CatAnimState)i), "에셋이 빌더의 표와 다르다 (빌더를 다시 돌린다): " + (CatAnimState)i);
            }
        }

        // 상태 → 자세의 규격 (M10b S3 명세): Jump/Fall 은 Happy, Land 는 Stand, Hurt 는 Sad.
        [TestCase(CatAnimState.Idle, CatPose.Stand)]
        [TestCase(CatAnimState.Walk, CatPose.Walk)]
        [TestCase(CatAnimState.Run, CatPose.Walk)]
        [TestCase(CatAnimState.Jump, CatPose.Happy)]
        [TestCase(CatAnimState.Fall, CatPose.Happy)]
        [TestCase(CatAnimState.Land, CatPose.Stand)]
        [TestCase(CatAnimState.Happy, CatPose.Happy)]
        [TestCase(CatAnimState.Sad, CatPose.Sad)]
        [TestCase(CatAnimState.Sleep, CatPose.Sleep)]
        [TestCase(CatAnimState.Hurt, CatPose.Sad)]
        public void StandardTable_State_UsesSpecifiedPose(CatAnimState state, CatPose pose)
        {
            Assert.AreEqual(pose, CatMotionBuilder.CreateStandardStates()[(int)state].Pose);
        }

        [Test]
        public void StandardTable_OneShotStates_HaveLength()
        {
            CatStateMotion[] states = CatMotionBuilder.CreateStandardStates();
            Assert.Greater(states[(int)CatAnimState.Happy].OnceSeconds, 0f, "기쁨은 대화에서 한 번만 그린다");
            Assert.Greater(states[(int)CatAnimState.Land].OnceSeconds, 0f);
            Assert.Greater(states[(int)CatAnimState.Hurt].OnceSeconds, 0f);
        }

        [Test]
        public void StandardTable_Movers_HaveTween()
        {
            CatStateMotion[] states = CatMotionBuilder.CreateStandardStates();
            Assert.Greater(states[(int)CatAnimState.Idle].Breath, 0f, "가만히 있을 때 숨을 쉰다");
            Assert.Greater(states[(int)CatAnimState.Sleep].Breath, 0f, "잘 때 숨을 쉰다");
            Assert.Less(
                states[(int)CatAnimState.Sleep].BreathsPerSecond, states[(int)CatAnimState.Idle].BreathsPerSecond, "잘 때가 더 느리다");
            Assert.Greater(states[(int)CatAnimState.Walk].HopHeight, 0f, "걸을 때 통통 튄다");
            Assert.Greater(
                states[(int)CatAnimState.Run].HopsPerSecond, states[(int)CatAnimState.Walk].HopsPerSecond, "달리기가 더 빠르게 튄다");
        }

        private static CatMotion Create(CatStateMotion[] states)
        {
            var motion = ScriptableObject.CreateInstance<CatMotion>();
            motion.SetStates(states);
            return motion;
        }
    }
}
