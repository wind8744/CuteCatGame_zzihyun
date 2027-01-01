using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 정산 때의 밤을 곱하는 셰이더와 머티리얼 (M10h S8c): 빌더가 만든 에셋이 그 셰이더를 쓰고, Game 씬이 그 머티리얼을 가리켜 빌드에 실리며,
    /// 에셋에는 달빛이 꺼져 있고 (자리는 실행 중에만 안다), 수치는 밤으로 읽히고 침대 곁이 덜 어두운 쪽이다.
    /// </summary>
    public sealed class NightBackdropAssetTests
    {
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string SettingsAssetPath = "Assets/_Project/Data/SO_DaySettings_Main.asset";
        private const string ShaderName = "CatVillage/UI/NightBackdrop";

        private static readonly string[] s_properties = { "_MainTex", "_NightColor", "_MoonColor", "_Moon", "_MoonRadii", "_MoonLight", "_Stencil", "_ColorMask" };

        [Test]
        public void Shader_Compiles_AndMultipliesWithoutWritingDepth()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(PlaceholderScenes.NightShaderPath);
            Assert.IsTrue(shader != null, "셰이더가 없다: " + PlaceholderScenes.NightShaderPath);
            Assert.AreEqual(ShaderName, shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "셰이더에 컴파일 오류가 있다");
            Assert.IsTrue(shader.isSupported, "이 기기에서 쓸 수 없는 셰이더다");
            Assert.AreEqual(1, shader.passCount, "드로우콜 하나에 패스 하나");
            foreach (string property in s_properties)
            {
                Assert.GreaterOrEqual(shader.FindPropertyIndex(property), 0, "셰이더에 값이 없다: " + property);
            }

            // 텍스처를 읽지 않는다: 텍스처 값은 UGUI 가 넣는 _MainTex 하나뿐이다.
            int textures = 0;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                textures += shader.GetPropertyType(i) == ShaderPropertyType.Texture ? 1 : 0;
            }

            Assert.AreEqual(1, textures, "텍스처 값의 수");

            // 섞는 법은 셰이더의 글에 있다 (색 = 원본 × 아래의 색). 덮는 알파 섞기로 돌아가면 안개가 낀다. 그려진 색은 NightMoonlightTests 가 픽셀로 본다.
            string source = File.ReadAllText(PlaceholderScenes.NightShaderPath);
            StringAssert.Contains("Blend DstColor Zero", source, "곱하기가 아니다");
            StringAssert.Contains("ZWrite Off", source);
        }

        [Test]
        public void Material_UsesShader_HoldsDaySettingsAndHasNoMoonlight()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(PlaceholderScenes.NightMaterialPath);
            Assert.IsTrue(material != null, "머티리얼이 없다: " + PlaceholderScenes.NightMaterialPath);
            Assert.AreEqual(PlaceholderScenes.NightShaderPath, AssetDatabase.GetAssetPath(material.shader));

            var settings = AssetDatabase.LoadAssetAtPath<DaySettings>(SettingsAssetPath);
            Assert.AreEqual((Color32)settings.NightColor, (Color32)material.GetColor("_NightColor"), "밤의 색");
            Assert.AreEqual((Color32)settings.MoonColor, (Color32)material.GetColor("_MoonColor"), "달빛의 색");
            Vector4 radii = material.GetVector("_MoonRadii");
            Assert.AreEqual(settings.MoonInnerCells, radii.x, "달빛이 다 비치는 반지름");
            Assert.AreEqual(settings.MoonOuterCells, radii.y, "달빛이 다 번지는 반지름");

            // 달빛의 자리는 침대와 카메라로 실행 중에 센다. 에셋에 켜져 있으면 침대가 없는 정산에 엉뚱한 자리가 밝다.
            Assert.AreEqual(0f, material.GetFloat("_MoonLight"), "에셋에 달빛이 켜져 있다");
        }

        [Test]
        public void GameScene_ReferencesMaterial_SoShaderShipsInBuilds()
        {
            // 셰이더는 Always Included 도 Resources 도 아니다. 씬 → 머티리얼 → 셰이더의 참조로만 빌드에 실린다.
            CollectionAssert.Contains(
                AssetDatabase.GetDependencies(GameScenePath, false), PlaceholderScenes.NightMaterialPath, "Game 씬이 밤의 머티리얼을 쓰지 않는다");
            CollectionAssert.Contains(
                AssetDatabase.GetDependencies(PlaceholderScenes.NightMaterialPath, false), PlaceholderScenes.NightShaderPath, "머티리얼이 밤의 셰이더를 쓰지 않는다");
        }

        [Test]
        public void DaySettings_Night_IsBlueAndMoonlightIsLighter()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DaySettings>(SettingsAssetPath);
            Color night = settings.NightColor;
            Color moon = settings.MoonColor;

            // 밤으로 읽히려면 붉은 쪽이 가장 많이 줄고 푸른 쪽이 가장 덜 준다 (따뜻한 나무가 잿빛으로, 흰 것이 푸르게 간다).
            Assert.Less(night.r, night.g, "밤의 색이 푸르지 않다");
            Assert.Less(night.g, night.b, "밤의 색이 푸르지 않다");
            Assert.Less(night.b, 1f, "밤이 방을 어둡게 하지 않는다");

            // 침대 곁은 채널마다 덜 어둡다: 자는 고양이의 털과 겉선이 갈린다.
            Assert.Greater(moon.r, night.r);
            Assert.Greater(moon.g, night.g);
            Assert.Greater(moon.b, night.b);
            Assert.LessOrEqual(moon.b, 1f);

            // 달빛은 침대 칸 (반 칸) 을 다 덮고, 방 하나를 넘지 않는 데서 다 번진다.
            Assert.GreaterOrEqual(settings.MoonInnerCells, 0.5f, "달빛이 침대 칸을 다 비추지 않는다");
            Assert.Greater(settings.MoonOuterCells, settings.MoonInnerCells, "달빛이 번지지 않고 끊긴다");
        }
    }
}
