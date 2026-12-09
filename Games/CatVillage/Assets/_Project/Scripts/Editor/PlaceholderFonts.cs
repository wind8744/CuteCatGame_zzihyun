using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 언어별 TMP 글꼴 에셋을 만든다: 영어는 TMP 기본 글꼴(LiberationSans SDF)의 사본, 한국어는 Jua 동적 다중 아틀라스 에셋.
    /// 있으면 아무것도 하지 않는다 (하위 에셋의 fileID 가 만들 때마다 달라지고, 동적 에셋은 플레이한 뒤의 상태를 커밋한다).
    /// 언어 표(GameAssets)에 넣는 일은 PlaceholderLocalization.EnsureFontTable 이 한다. 테스트는 이 클래스의 멤버를 부르지 않는다 (internal).
    /// </summary>
    internal static class PlaceholderFonts
    {
        internal const string FontsFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Fonts";
        internal const string SourceFontPath = FontsFolder + "/FNT_Jua.ttf";
        internal const string JuaAssetPath = FontsFolder + "/FNT_Jua_SDF.asset";
        internal const string EnglishAssetPath = FontsFolder + "/FNT_LiberationSans_SDF.asset";
        internal const int SamplingPointSize = 50;
        internal const int AtlasPadding = 5;
        internal const int AtlasSize = 1024;

        // Jua 의 원래 줄 높이는 1.25 em 라 정산 본문 13줄이 상자를 넘는다. 1.15 em 로 맞춘다 (S0 실측: 592.01 / 610).
        internal const float LineHeightEm = 1.15f;

        private const string GetFontFeaturesField = "m_GetFontFeatures";
        private const string JuaAssetName = "FNT_Jua_SDF";
        private const string MissingGlyphSeparator = ", ";

        /// <summary>영어 사본과 Jua 동적 에셋을 만든다 (있으면 그대로). 씬을 열기 전에 부른다.</summary>
        internal static void EnsureFonts()
        {
            EnsureFolder(FontsFolder);
            EnsureEnglishCopy();
            EnsureJua();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Jua 의 TTF 에 없는 글자의 목록 (글자마다 한 번, 처음 나온 순서). Font.HasCharacter 는 OS 글꼴로 넘어가 전부 true 를 돌려주므로 쓰지 않고
        /// 글꼴 엔진이 TTF 의 cmap 으로 답하게 한다 (S0·P2 실측).
        /// </summary>
        internal static List<char> FindMissingGlyphs(string text)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font == null)
            {
                throw new InvalidOperationException("[PlaceholderFonts] 글꼴 원본이 없다: " + SourceFontPath);
            }

            FontEngineError error = FontEngine.LoadFontFace(font, SamplingPointSize);
            if (error != FontEngineError.Success)
            {
                throw new InvalidOperationException("[PlaceholderFonts] 글꼴 원본을 읽지 못했다: " + SourceFontPath + " (" + error + ")");
            }

            var missing = new List<char>();
            var seen = new HashSet<char>();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!seen.Add(c))
                {
                    continue;
                }

                if (!FontEngine.TryGetGlyphIndex(c, out uint index) || index == 0)
                {
                    missing.Add(c);
                }
            }

            return missing;
        }

        /// <summary>FindMissingGlyphs 의 결과를 글자와 16진 코드로 적는다 (오류 메시지용).</summary>
        internal static string Describe(List<char> glyphs)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < glyphs.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(MissingGlyphSeparator);
                }

                builder.Append(glyphs[i]).Append(" (U+").Append(((int)glyphs[i]).ToString("X4")).Append(')');
            }

            return builder.ToString();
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

        // ------------------------------------------------------------------ 한국어

        private static void EnsureJua()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JuaAssetPath) != null)
            {
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font == null)
            {
                throw new InvalidOperationException("[PlaceholderFonts] 글꼴 원본이 없다: " + SourceFontPath);
            }

            TMP_FontAsset jua = TMP_FontAsset.CreateFontAsset(
                font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
            if (jua == null)
            {
                throw new InvalidOperationException("[PlaceholderFonts] Jua 글꼴 에셋을 만들지 못했다: " + SourceFontPath);
            }

            jua.name = JuaAssetName;

            // 줄 높이 보정. 다른 글꼴로 덮는 fallback 은 두지 않는다 (CLAUDE.md §5.5).
            FaceInfo face = jua.faceInfo;
            face.lineHeight = face.pointSize * LineHeightEm;
            jua.faceInfo = face;
            jua.fallbackFontAssetTable?.Clear();

            AssetDatabase.CreateAsset(jua, JuaAssetPath);

            // 아틀라스 전부와 머티리얼을 같은 파일에 넣는다. 머티리얼이 빠지면 파일에 남지 않는다 (cjk-fonts 문서, S0 실측).
            foreach (Texture2D atlas in jua.atlasTextures)
            {
                atlas.name = JuaAssetName + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, jua);
            }

            jua.material.name = JuaAssetName + " Material";
            AssetDatabase.AddObjectToAsset(jua.material, jua);
            jua.material.mainTexture = jua.atlasTexture;

            // 켜 두면 실행할 때마다 커닝 기록이 에셋에 쌓여 git 잡음이 생긴다 (S0 실측). m_ClearDynamicDataOnBuild 는 기본값 그대로 둔다.
            var serialized = new SerializedObject(jua);
            SerializedProperty features = serialized.FindProperty(GetFontFeaturesField);
            if (features == null)
            {
                throw new InvalidOperationException("[PlaceholderFonts] TMP 글꼴 에셋에 직렬화 필드가 없다: " + GetFontFeaturesField);
            }

            features.boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(jua);
            EditorUtility.SetDirty(jua.material);
            foreach (Texture2D atlas in jua.atlasTextures)
            {
                EditorUtility.SetDirty(atlas);
            }

            AssetDatabase.SaveAssets();
            VerifyJuaFile();
        }

        // 객체가 아니라 파일을 본다: 머티리얼과 텍스처가 파일에 실제로 들어갔는지.
        private static void VerifyJuaFile()
        {
            int materials = 0;
            int textures = 0;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(JuaAssetPath))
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

            if (materials == 0 || textures == 0)
            {
                throw new InvalidOperationException(
                    "[PlaceholderFonts] Jua 에셋 파일에 머티리얼 " + materials + ", 텍스처 " + textures + " 개가 들어 있다 (각각 1 이상이어야 한다): " + JuaAssetPath);
            }
        }
    }
}
