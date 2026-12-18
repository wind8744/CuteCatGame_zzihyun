using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using NUnit.Framework;

namespace CatGames.UI.Editor.Tests
{
    /// <summary>공통 한글 글꼴 Jua 의 파일들(TTF, TMP 동적 에셋, OFL 글)과 글자 검사.</summary>
    public sealed class JuaFontTests
    {
        private const string LicensePath = JuaFontBuilder.FontsFolder + "/FNT_Jua_OFL.txt";
        private const string LicenseMarker = "SIL OPEN FONT LICENSE";
        private const char MiddleDot = '·';
        private const char Multiplication = '×';

        [Test]
        public void Files_SourceAssetAndLicense_ArePresent()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>(JuaFontBuilder.SourceFontPath), JuaFontBuilder.SourceFontPath);
            var license = AssetDatabase.LoadAssetAtPath<TextAsset>(LicensePath);
            Assert.IsNotNull(license, "OFL 글이 글꼴과 함께 있어야 한다: " + LicensePath);
            StringAssert.Contains(LicenseMarker, license.text.ToUpperInvariant());
        }

        [Test]
        public void Asset_IsDynamicWithoutFallbackAndCarriesItsAtlasAndMaterial()
        {
            var jua = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JuaFontBuilder.AssetPath);
            Assert.IsNotNull(jua, "에셋이 없다: " + JuaFontBuilder.AssetPath);
            Assert.AreEqual(AtlasPopulationMode.Dynamic, jua.atlasPopulationMode);
            Assert.IsTrue(jua.isMultiAtlasTexturesEnabled, "한글은 동적 다중 아틀라스다");
            Assert.IsTrue(jua.fallbackFontAssetTable == null || jua.fallbackFontAssetTable.Count == 0, "fallback 으로 다른 글꼴을 끼우지 않는다");
            Assert.AreEqual(jua.faceInfo.pointSize * JuaFontBuilder.LineHeightEm, jua.faceInfo.lineHeight, 0.01f, "줄 높이 보정");
            Assert.IsFalse(new SerializedObject(jua).FindProperty("m_GetFontFeatures").boolValue, "켜 두면 실행할 때마다 git 잡음이 생긴다");

            int materials = 0;
            int textures = 0;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(JuaFontBuilder.AssetPath))
            {
                materials += asset is Material ? 1 : 0;
                textures += asset is Texture2D ? 1 : 0;
            }

            Assert.Greater(materials, 0, "머티리얼이 파일에 없다");
            Assert.Greater(textures, 0, "아틀라스가 파일에 없다");
        }

        [Test]
        public void FindMissingGlyphs_KoreanAndLatin_AreAllPresent()
        {
            CollectionAssert.IsEmpty(JuaFontBuilder.FindMissingGlyphs("고양이 마을 Cat Village 0123456789!?"));
        }

        [Test]
        public void FindMissingGlyphs_SymbolsNotInJua_AreReportedOnceInOrder()
        {
            // 가운뎃점과 곱하기표는 Jua 의 cmap 에 없다 (첫 게임 M11 R1 에서 확인).
            List<char> missing = JuaFontBuilder.FindMissingGlyphs("가" + MiddleDot + Multiplication + MiddleDot);

            CollectionAssert.AreEqual(new[] { MiddleDot, Multiplication }, missing);
            StringAssert.Contains("U+00B7", JuaFontBuilder.Describe(missing));
        }
    }
}
