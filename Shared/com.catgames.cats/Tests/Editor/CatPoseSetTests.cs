using UnityEngine;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>CatPoseSet 의 얼굴 사각형과 자세마다 보는 쪽: 정하지 않으면 그림 전체·오른쪽이고, 정한 값을 그대로 돌려준다.</summary>
    public sealed class CatPoseSetTests
    {
        [Test]
        public void Face_WhenNotSet_IsWholeSprite()
        {
            var poses = ScriptableObject.CreateInstance<CatPoseSet>();
            try
            {
                Assert.AreEqual(new Rect(0f, 0f, 1f, 1f), poses.Face);
            }
            finally
            {
                Object.DestroyImmediate(poses);
            }
        }

        [Test]
        public void Face_WhenSet_ReturnsTheSameRect()
        {
            var face = new Rect(0.25f, 0.3f, 0.5f, 0.5f);
            var poses = ScriptableObject.CreateInstance<CatPoseSet>();
            try
            {
                poses.SetFace(face);

                Assert.AreEqual(face, poses.Face);
            }
            finally
            {
                Object.DestroyImmediate(poses);
            }
        }
    
        [Test]
        public void GetFacing_WhenNotSet_IsRightForEveryPose()
        {
            var poses = ScriptableObject.CreateInstance<CatPoseSet>();
            try
            {
                foreach (CatPose pose in System.Enum.GetValues(typeof(CatPose)))
                {
                    Assert.AreEqual(CatFacing.Right, poses.GetFacing(pose), pose.ToString());
                }
            }
            finally
            {
                Object.DestroyImmediate(poses);
            }
        }

        [Test]
        public void GetFacing_WhenSetForOnePose_ChangesOnlyThatPose()
        {
            var poses = ScriptableObject.CreateInstance<CatPoseSet>();
            try
            {
                poses.SetFacing(CatPose.Stand, CatFacing.Left);

                foreach (CatPose pose in System.Enum.GetValues(typeof(CatPose)))
                {
                    CatFacing expected = pose == CatPose.Stand ? CatFacing.Left : CatFacing.Right;
                    Assert.AreEqual(expected, poses.GetFacing(pose), pose.ToString());
                }
            }
            finally
            {
                Object.DestroyImmediate(poses);
            }
        }

        [Test]
        public void GetFacing_UnknownPose_Throws()
        {
            var poses = ScriptableObject.CreateInstance<CatPoseSet>();
            try
            {
                Assert.Throws<System.ArgumentOutOfRangeException>(() => poses.GetFacing((CatPose)99));
            }
            finally
            {
                Object.DestroyImmediate(poses);
            }
        }
    }
}
