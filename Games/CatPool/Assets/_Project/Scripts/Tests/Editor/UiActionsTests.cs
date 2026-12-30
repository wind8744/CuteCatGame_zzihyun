using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>화면의 손가락을 듣는 액션에 키보드가 없다. 섞이면 한/영 전환에 쥔 손가락이 풀린다.</summary>
    public sealed class UiActionsTests
    {
        [Test]
        public void Actions_HearOnlyPointers()
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(PoolPaths.UiActions);

            CollectionAssert.AreEquivalent(new[] { "Point", "Click", "ScrollWheel" }, actions.Select(action => action.name));
            Assert.IsTrue(actions.bindings.All(binding => binding.path.StartsWith("<Mouse>") || binding.path.StartsWith("<Pen>") || binding.path.StartsWith("<Touchscreen>")));
        }

        [Test]
        public void Scenes_UseOnlyThoseActions([Values(PoolPaths.TitleScene, PoolPaths.GameScene)] string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                InputSystemUIInputModule module = scene.GetRootGameObjects().Select(root => root.GetComponent<InputSystemUIInputModule>()).Single(found => found != null);
                Assert.AreEqual(PoolPaths.UiActions, AssetDatabase.GetAssetPath(module.actionsAsset));
                foreach (InputActionReference reference in new[] { module.point, module.leftClick, module.scrollWheel })
                {
                    Assert.AreEqual(PoolPaths.UiActions, AssetDatabase.GetAssetPath(reference));
                }

                Assert.IsNull(module.submit);
                Assert.IsNull(module.move);
                Assert.IsNull(module.cancel);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
