using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Proto;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>ProjectSetup 과 GolfDataBuilder 가 맞춰 둔 값이 그대로인지 본다. 틀리면 설정이 아니라 빌더를 고치고 다시 돌린다.</summary>
    public sealed class ProjectSetupTests
    {
        [Test]
        public void BuildScenes_AreOnlyBoot()
        {
            CollectionAssert.AreEqual(new[] { GolfPaths.BootScene }, EditorBuildSettings.scenes.Select(scene => scene.path));
            Assert.IsTrue(File.Exists(GolfPaths.BootScene));
        }

        [Test]
        public void PlayerSettings_ForIos_ArePortraitAndNamed()
        {
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.AreEqual("15.0", PlayerSettings.iOS.targetOSVersionString);
            Assert.AreEqual(iOSTargetDevice.iPhoneAndiPad, PlayerSettings.iOS.targetDevice);
            Assert.AreEqual("com.catgames.catgolf", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS));
            Assert.AreEqual("고양이 골프", PlayerSettings.productName);
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
            Assert.IsFalse(ProjectSetup.OpenPlayerSettings().FindProperty(ProjectSetup.StatisticsSetting).boolValue);
        }

        [Test]
        public void TemplateFolders_AreMovedIntoProject()
        {
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Settings"));
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Scenes"));
            Assert.IsTrue(File.Exists(GolfPaths.TemplateScene), "새 씬의 바탕이 없다: " + GolfPaths.TemplateScene);
        }

        [Test]
        public void Renderer_PostProcessing_IsNotLoaded()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(GolfPaths.Renderer2D));
            Assert.IsNull(renderer.FindProperty("m_PostProcessData").objectReferenceValue);
        }

        [Test]
        public void ShotTuningAsset_HasTheValuesOfTheText()
        {
            ShotTuning expected = ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText));
            ShotTuning actual = AssetDatabase.LoadAssetAtPath<ShotTuningAsset>(GolfPaths.ShotTuning).ToTuning();

            foreach (PropertyInfo property in typeof(ShotTuning).GetProperties())
            {
                Assert.AreEqual(property.GetValue(expected), property.GetValue(actual), property.Name + ". 글을 고쳤으면 Build Golf Data 를 다시 돌린다");
            }
        }

        [Test]
        public void ProtoHoles_HaveTheTextsOfTheFiles()
        {
            var holes = AssetDatabase.LoadAssetAtPath<ProtoHolesAsset>(GolfPaths.ProtoHoles);

            Assert.AreEqual(9, holes.Count);
            for (int i = 0; i < holes.Count; i++)
            {
                string file = Directory.GetFiles(GolfPaths.HolesFolder, holes[i].Number.ToString("00") + "_*.txt").Single();
                Assert.AreEqual(File.ReadAllText(file), holes[i].Text, "CatGames > Setup > Rebuild Proto Hole Scene 을 다시 돌린다: " + file);
            }
        }
    }
}
