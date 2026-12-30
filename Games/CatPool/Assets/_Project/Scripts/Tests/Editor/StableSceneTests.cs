using System.IO;
using NUnit.Framework;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>번호만 바뀐 씬을 알아보고, 진짜 바뀐 씬은 놓치지 않는다.</summary>
    public sealed class StableSceneTests
    {
        private const string Scene =
            "%YAML 1.1\n--- !u!1 &11\nGameObject:\n  m_Component:\n  - component: {fileID: 12}\n  m_Name: A\n"
            + "--- !u!4 &12\nTransform:\n  m_GameObject: {fileID: 11}\n  m_Father: {fileID: 0}\n"
            + "--- !u!1 &21\nGameObject:\n  m_Component:\n  - component: {fileID: 22}\n  m_Name: B\n"
            + "--- !u!4 &22\nTransform:\n  m_GameObject: {fileID: 21}\n  m_Father: {fileID: 12}\n";

        [Test]
        public void IsSame_OnlyNumbersAndOrderChanged_IsTrue()
        {
            const string Renumbered =
                "%YAML 1.1\n--- !u!4 &5\nTransform:\n  m_GameObject: {fileID: 9}\n  m_Father: {fileID: 7}\n"
                + "--- !u!1 &6\nGameObject:\n  m_Component:\n  - component: {fileID: 7}\n  m_Name: A\n"
                + "--- !u!4 &7\nTransform:\n  m_GameObject: {fileID: 6}\n  m_Father: {fileID: 0}\n"
                + "--- !u!1 &9\nGameObject:\n  m_Component:\n  - component: {fileID: 5}\n  m_Name: B\n";

            Assert.IsTrue(StableScene.IsSame(Scene, Renumbered));
        }

        [Test]
        public void IsSame_ValueOrLinkChanged_IsFalse()
        {
            Assert.IsFalse(StableScene.IsSame(Scene, Scene.Replace("m_Name: B", "m_Name: C")));
            Assert.IsFalse(StableScene.IsSame(Scene, Scene.Replace("m_Father: {fileID: 12}", "m_Father: {fileID: 22}")));
            Assert.IsFalse(StableScene.IsSame(File.ReadAllText(PoolPaths.TitleScene), File.ReadAllText(PoolPaths.GameScene)));
        }
    }
}
