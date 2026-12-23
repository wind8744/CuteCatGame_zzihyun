using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using CatGames.CatGolf.Editor;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>화면의 손가락을 듣는 액션에 키보드가 없다. 섞이면 한/영 전환에 쥔 손가락이 풀린다 (실제 동작은 HoleInputTests).</summary>
    public sealed class UiActionsTests
    {
        [Test]
        public void Actions_HearOnlyPointers()
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(GolfPaths.UiActions);

            CollectionAssert.AreEquivalent(new[] { "Point", "Click", "ScrollWheel" }, actions.Select(action => action.name));
            Assert.IsTrue(actions.bindings.All(binding => binding.path.StartsWith("<Mouse>") || binding.path.StartsWith("<Pen>") || binding.path.StartsWith("<Touchscreen>")));
        }

        [Test]
        public void Scenes_UseOnlyThoseActions([Values(GolfPaths.TitleScene, GolfPaths.GameScene)] string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                InputSystemUIInputModule module = scene.GetRootGameObjects().Select(root => root.GetComponent<InputSystemUIInputModule>()).Single(found => found != null);
                Assert.AreEqual(GolfPaths.UiActions, AssetDatabase.GetAssetPath(module.actionsAsset));
                foreach (InputActionReference reference in new[] { module.point, module.leftClick, module.scrollWheel })
                {
                    Assert.AreEqual(GolfPaths.UiActions, AssetDatabase.GetAssetPath(reference));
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
