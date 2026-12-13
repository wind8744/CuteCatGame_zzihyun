using UnityEngine;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.Cats.Editor.Tests
{
    /// <summary>CatPoseSet 의 얼굴 사각형: 정하지 않으면 그림 전체이고, 정한 값을 그대로 돌려준다.</summary>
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
    }
}
