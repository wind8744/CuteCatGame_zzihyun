using System;
using System.Collections.Generic;
using UnityEditor;
using TMPro;
using CatGames.UI.Editor;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 언어별 TMP 글꼴 에셋을 만든다: 영어는 TMP 기본 글꼴(LiberationSans SDF)의 사본(이 게임의 Art/Fonts), 한국어는 공통 패키지(com.catgames.ui)의 Jua 동적 다중 아틀라스 에셋.
    /// 있으면 아무것도 하지 않는다 (하위 에셋의 fileID 가 만들 때마다 달라지고, 동적 에셋은 플레이한 뒤의 상태를 커밋한다).
    /// 언어 표(GameAssets)에 넣는 일은 PlaceholderLocalization.EnsureFontTable 이 한다. 테스트는 이 클래스의 멤버를 부르지 않는다 (internal).
    /// </summary>
    internal static class PlaceholderFonts
    {
        internal const string FontsFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Fonts";
        internal const string SourceFontPath = JuaFontBuilder.SourceFontPath;
        internal const string JuaAssetPath = JuaFontBuilder.AssetPath;
        internal const string EnglishAssetPath = FontsFolder + "/FNT_LiberationSans_SDF.asset";

        /// <summary>영어 사본과 Jua 동적 에셋을 만든다 (있으면 그대로). 씬을 열기 전에 부른다.</summary>
        internal static void EnsureFonts()
        {
            EnsureFolder(FontsFolder);
            EnsureEnglishCopy();
            JuaFontBuilder.Ensure();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Jua 의 TTF 에 없는 글자의 목록 (JuaFontBuilder.FindMissingGlyphs).</summary>
        internal static List<char> FindMissingGlyphs(string text)
        {
            return JuaFontBuilder.FindMissingGlyphs(text);
        }

        /// <summary>FindMissingGlyphs 의 결과를 글자와 16진 코드로 적는다 (오류 메시지용).</summary>
        internal static string Describe(List<char> glyphs)
        {
            return JuaFontBuilder.Describe(glyphs);
        }

        // ------------------------------------------------------------------ 영어

        private static void EnsureEnglishCopy()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(EnglishAssetPath) != null)
            {
                return;
            }

            // Asset Table 은 Resources 안의 에셋을 가리킬 수 없어서 (Addressables 가 하위 에셋을 못 읽는다) 밖에 사본을 둔다.
            TMP_FontAsset original = TMP_Settings.defaultFontAsset;
            if (original == null)
            {
                throw new InvalidOperationException("[PlaceholderFonts] TMP 기본 글꼴이 없다. TMP Essential Resources 를 먼저 가져온다.");
            }

            string originalPath = AssetDatabase.GetAssetPath(original);
            if (!AssetDatabase.CopyAsset(originalPath, EnglishAssetPath))
            {
                throw new InvalidOperationException("[PlaceholderFonts] 글꼴 사본을 만들지 못했다: " + originalPath + " -> " + EnglishAssetPath);
            }

            AssetDatabase.ImportAsset(EnglishAssetPath);
        }
    }
}
