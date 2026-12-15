using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatMakja.Editor;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>ProjectSetup 이 맞춰 둔 값이 그대로인지 본다. 틀리면 설정이 아니라 ProjectSetup 을 고치고 다시 돌린다.</summary>
    public sealed class ProjectSetupTests
    {
        private const string SimAsmdef = MakjaPaths.ProjectRoot + "/Scripts/Runtime/Sim/CatGames.CatMakja.Sim.asmdef";

        [Test]
        public void BuildScenes_Order_IsBootTitleGameThenProto()
        {
            string[] expected = ProjectSetup.GameScenes().Append(MakjaPaths.ProtoScene).ToArray();

            CollectionAssert.AreEqual(expected, EditorBuildSettings.scenes.Select(scene => scene.path));
            Assert.AreEqual(MakjaPaths.BootScene, EditorBuildSettings.scenes[0].path);
            Assert.IsTrue(EditorBuildSettings.scenes.All(scene => scene.enabled));
        }

        [Test]
        public void IosScenes_DoNotContainTheProtoScene()
        {
            CollectionAssert.DoesNotContain(ProjectSetup.GameScenes(), MakjaPaths.ProtoScene);
        }

        [Test]
        public void PlayerSettings_ForIos_ArePortraitAndNamed()
        {
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.AreEqual("15.0", PlayerSettings.iOS.targetOSVersionString);
            Assert.AreEqual(iOSTargetDevice.iPhoneAndiPad, PlayerSettings.iOS.targetDevice);
            Assert.AreEqual("com.catgames.catmakja", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS));
            Assert.AreEqual("뚫냥막냥", PlayerSettings.productName);
        }

        [Test]
        public void TemplateFolders_AreMovedIntoProject()
        {
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Settings"));
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Scenes"));
            Assert.IsTrue(File.Exists(MakjaPaths.TemplateScene), "새 씬의 바탕이 없다: " + MakjaPaths.TemplateScene);
        }

        [Test]
        public void UiActions_InEveryScene_AreOursWithoutKeyboard()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(MakjaPaths.UiActions);
            CollectionAssert.AreEquivalent(new[] { "Point", "Click", "ScrollWheel" }, asset.Select(action => action.name));
            Assert.IsFalse(
                asset.bindings.Any(binding => !binding.path.StartsWith("<Mouse>") && !binding.path.StartsWith("<Pen>") && !binding.path.StartsWith("<Touchscreen>")),
                "포인터가 아닌 바인딩이 있다. 키보드가 들면 한/영 전환에 쥔 손가락이 풀린다");

            foreach (string scene in new[] { MakjaPaths.TitleScene, MakjaPaths.GameScene, MakjaPaths.ProtoScene })
            {
                string[] actions = AssetDatabase.GetDependencies(scene, false).Where(path => path.EndsWith(".inputactions")).ToArray();
                CollectionAssert.AreEqual(new[] { MakjaPaths.UiActions }, actions, scene);
            }
        }

        [Test]
        public void Renderer_PostProcessing_IsNotLoaded()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(MakjaPaths.Renderer2D));
            Assert.IsNull(renderer.FindProperty("m_PostProcessData").objectReferenceValue, "안 쓰는 후처리가 실리면 맥·iOS 로그에 Bloom 경고가 프레임마다 찍힌다");
        }

        [Test]
        public void SimAssembly_HasNoEngineOrAssemblyReferences()
        {
            var asmdef = JsonUtility.FromJson<Asmdef>(File.ReadAllText(SimAsmdef));

            Assert.IsTrue(asmdef.noEngineReferences);
            Assert.IsEmpty(asmdef.references);
        }

        // JsonUtility 가 읽는 이름이라 asmdef 의 키와 같다
        [System.Serializable]
        private sealed class Asmdef
        {
#pragma warning disable 0649
            public bool noEngineReferences;
            public string[] references;
#pragma warning restore 0649
        }
    }
}
