using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace CatGames.UI.Editor.Tests
{
    /// <summary>공통 영어 글꼴 Fredoka One 의 파일들(TTF, TMP 고정 에셋, OFL 글)과 글자 검사.</summary>
    public sealed class FredokaFontTests
    {
        private const string LicensePath = JuaFontBuilder.FontsFolder + "/FNT_FredokaOne_OFL.txt";

        [Test]
        public void Files_SourceAssetAndLicense_ArePresent()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>(FredokaFontBuilder.SourceFontPath), FredokaFontBuilder.SourceFontPath);
            var license = AssetDatabase.LoadAssetAtPath<TextAsset>(LicensePath);
            Assert.IsNotNull(license, "OFL 글이 글꼴과 함께 있어야 한다: " + LicensePath);
            StringAssert.Contains("SIL OPEN FONT LICENSE", license.text.ToUpperInvariant());
        }

        [Test]
        public void Asset_IsStaticWithoutTheSourceFontAndCarriesItsAtlasAndMaterial()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FredokaFontBuilder.AssetPath);
            Assert.IsNotNull(font, "에셋이 없다: " + FredokaFontBuilder.AssetPath);
            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode);
            Assert.IsNull(font.sourceFontFile, "TTF 가 앱에 실린다");
            Assert.IsTrue(font.fallbackFontAssetTable == null || font.fallbackFontAssetTable.Count == 0, "fallback 으로 다른 글꼴을 끼우지 않는다");
            Assert.AreEqual(font.faceInfo.pointSize * JuaFontBuilder.LineHeightEm, font.faceInfo.lineHeight, 0.01f, "두 언어의 줄 사이가 같다");
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(FredokaFontBuilder.AssetPath);
            Assert.IsTrue(assets.Any(asset => asset is Material), "머티리얼이 파일에 없다");
            Assert.IsTrue(assets.Any(asset => asset is Texture2D), "아틀라스가 파일에 없다");
        }

        [Test]
        public void FindMissingGlyphs_EnglishTextWithPunctuation_IsAllPresent()
        {
            CollectionAssert.IsEmpty(FredokaFontBuilder.FindMissingGlyphs("Mochi's Hallway, 0123456789!?\nIt’s “fine” – go…"));
        }

        [Test]
        public void FindMissingGlyphs_LettersNotBaked_AreReportedOnceInOrder()
        {
            CollectionAssert.AreEqual(new[] { '냥', '막' }, FredokaFontBuilder.FindMissingGlyphs("A냥막냥"));
        }
    }
}
