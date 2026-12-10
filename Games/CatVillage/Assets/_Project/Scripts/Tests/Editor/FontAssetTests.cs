using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.TextCore.LowLevel;
using NUnit.Framework;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>언어별 글꼴 에셋과 글꼴 표(GameAssets)가 빌더의 명세와 맞는지 본다. 틀리면 빌더(PlaceholderFonts)를 고치고 다시 돌린다.</summary>
    public sealed class FontAssetTests
    {
        private const string AssetTableName = "GameAssets";
        private const string ResourcesFolderSegment = "/Resources/";
        private const string GetFontFeaturesField = "m_GetFontFeatures";
        private const int SamplingPointSize = 50;
        private const float LineHeightTolerance = 0.01f;
        private const string AlwaysUsedCharacters = "0123456789/:+.,!?%()- ";

        [Test]
        public void FontTable_ForEveryLocale_PointsOutsideResources()
        {
            foreach (string code in TestStrings.LocaleCodes())
            {
                string path = FontPathOf(code);

                Assert.IsFalse(path.Contains(ResourcesFolderSegment), code + " 의 글꼴이 Resources 안에 있다: " + path);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path), code + " 의 글꼴 에셋이 없다: " + path);
            }
        }

        // 씬이나 프리팹이 글꼴 에셋을 직접 가리키면 그 글꼴이 플레이어 빌드와 Addressables 묶음에 두 번 실린다.
        [Test]
        public void ScenesAndPrefabs_DoNotReferenceLocalizedFontAssets()
        {
            var fontPaths = new HashSet<string>();
            foreach (string code in TestStrings.LocaleCodes())
            {
                fontPaths.Add(FontPathOf(code));
            }

            string[] guids = AssetDatabase.FindAssets("t:Scene t:Prefab", new[] { "Assets/_Project" });
            Assert.Greater(guids.Length, 0, "씬과 프리팹을 하나도 찾지 못했다");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (string dependency in AssetDatabase.GetDependencies(path, false))
                {
                    Assert.IsFalse(fontPaths.Contains(dependency), path + " 이 글꼴 에셋을 직접 가리킨다: " + dependency);
                }
            }
        }

        [Test]
        public void FontTable_ForKorean_IsJua()
        {
            Assert.AreEqual(TestStrings.JuaAssetPath, FontPathOf(TestStrings.KoreanCode));
        }

        [Test]
        public void FontTable_ForEnglish_IsLiberationCopy()
        {
            Assert.AreEqual(TestStrings.EnglishFontAssetPath, FontPathOf(TestStrings.EnglishCode));
        }

        [Test]
        public void JuaAsset_Settings_AreDynamicMultiAtlas()
        {
            TMP_FontAsset jua = LoadJua();

            Assert.AreEqual(AtlasPopulationMode.Dynamic, jua.atlasPopulationMode);
            Assert.IsTrue(jua.isMultiAtlasTexturesEnabled, "다중 아틀라스가 꺼져 있다");
            Assert.AreEqual(GlyphRenderMode.SDFAA, jua.atlasRenderMode);
        }

        [Test]
        public void JuaAsset_FontFeatures_AreOff()
        {
            var serialized = new SerializedObject(LoadJua());
            SerializedProperty features = serialized.FindProperty(GetFontFeaturesField);

            Assert.IsNotNull(features, "직렬화 필드가 없다: " + GetFontFeaturesField);
            Assert.IsFalse(features.boolValue, "커닝 기록이 에셋에 쌓인다");
        }

        [Test]
        public void JuaAsset_HasNoFallbacks()
        {
            TMP_FontAsset jua = LoadJua();

            Assert.IsTrue(jua.fallbackFontAssetTable == null || jua.fallbackFontAssetTable.Count == 0, "Jua 에 fallback 이 있다");
        }

        [Test]
        public void JuaAsset_File_HasMaterialAndTexture()
        {
            int materials = 0;
            int textures = 0;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(TestStrings.JuaAssetPath))
            {
                if (asset is Material)
                {
                    materials++;
                }
                else if (asset is Texture2D)
                {
                    textures++;
                }
            }

            Assert.GreaterOrEqual(materials, 1, "에셋 파일에 머티리얼이 없다");
            Assert.GreaterOrEqual(textures, 1, "에셋 파일에 아틀라스 텍스처가 없다");
        }

        [Test]
        public void JuaAsset_LineHeight_IsConfiguredRatio()
        {
            TMP_FontAsset jua = LoadJua();

            Assert.AreEqual(jua.faceInfo.pointSize * TestStrings.JuaLineHeightEm, jua.faceInfo.lineHeight, jua.faceInfo.pointSize * LineHeightTolerance);
        }

        [Test]
        public void Glyphs_ForKoreanTexts_AreInJuaFontFile()
        {
            // Font.HasCharacter 는 OS 글꼴로 넘어가 전부 있다고 답한다. 글꼴 엔진이 TTF 의 cmap 으로 답하게 한다.
            var font = AssetDatabase.LoadAssetAtPath<Font>(TestStrings.JuaFontFilePath);
            Assert.IsNotNull(font, "글꼴 원본이 없다: " + TestStrings.JuaFontFilePath);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(font, SamplingPointSize));

            var all = new StringBuilder(AlwaysUsedCharacters);
            foreach (string text in TestStrings.Texts(TestStrings.KoreanCode).Values)
            {
                all.Append(text);
            }

            var missing = new HashSet<char>();
            string chars = all.ToString();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!FontEngine.TryGetGlyphIndex(chars[i], out uint index) || index == 0)
                {
                    missing.Add(chars[i]);
                }
            }

            Assert.IsEmpty(missing, "Jua 에 없는 글자: " + string.Join(" ", missing));
        }

        private static TMP_FontAsset LoadJua()
        {
            var jua = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TestStrings.JuaAssetPath);
            Assert.IsNotNull(jua, "Jua 에셋이 없다: " + TestStrings.JuaAssetPath);
            return jua;
        }

        // 글꼴 표의 font.ui 가 가리키는 에셋의 경로.
        private static string FontPathOf(string code)
        {
            AssetTableCollection collection = LocalizationEditorSettings.GetAssetTableCollection(AssetTableName);
            Assert.IsNotNull(collection, "글꼴 표가 없다: " + AssetTableName);
            var table = collection.GetTable(new LocaleIdentifier(code)) as AssetTable;
            Assert.IsNotNull(table, code + " 의 글꼴 표가 없다");
            AssetTableEntry entry = table.GetEntry(TestStrings.FontKey);
            Assert.IsNotNull(entry, code + " 의 표에 " + TestStrings.FontKey + " 가 없다");
            string path = AssetDatabase.GUIDToAssetPath(entry.Guid);
            Assert.IsFalse(string.IsNullOrEmpty(path), code + " 의 글꼴의 guid 가 에셋을 가리키지 않는다");
            return path;
        }
    }
}
