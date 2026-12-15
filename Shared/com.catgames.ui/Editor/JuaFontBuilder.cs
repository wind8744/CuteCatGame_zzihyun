using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.UI.Editor
{
    /// <summary>
    /// 공통 한글 글꼴 Jua (OFL, Runtime/Fonts) 의 TMP 동적 다중 아틀라스 에셋을 만들고, 글자가 TTF 에 있는지 본다.
    /// 있으면 아무것도 하지 않는다 (하위 에셋의 fileID 가 만들 때마다 달라지고, 동적 에셋은 플레이한 뒤의 상태를 커밋한다).
    /// 게임은 이 에셋을 언어별 글꼴 표(Asset Table)에 넣어 쓴다 (.claude/rules/localization.md).
    /// </summary>
    public static class JuaFontBuilder
    {
        /// <summary>글꼴 파일이 있는 폴더.</summary>
        public const string FontsFolder = "Packages/com.catgames.ui/Runtime/Fonts";

        /// <summary>원본 TTF.</summary>
        public const string SourceFontPath = FontsFolder + "/FNT_Jua.ttf";

        /// <summary>TMP 동적 다중 아틀라스 에셋.</summary>
        public const string AssetPath = FontsFolder + "/FNT_Jua_SDF.asset";

        /// <summary>TMP 에셋의 샘플링 크기 (pt).</summary>
        public const int SamplingPointSize = 50;

        /// <summary>아틀라스의 글리프 사이 여백 (px).</summary>
        public const int AtlasPadding = 5;

        /// <summary>아틀라스 한 장의 한 변 (px).</summary>
        public const int AtlasSize = 1024;

        /// <summary>줄 높이 (em). Jua 의 원래 줄 높이는 1.25 em 라 긴 본문이 상자를 넘는다 (첫 게임 S0 실측: 592.01 / 610).</summary>
        public const float LineHeightEm = 1.15f;

        private const string GetFontFeaturesField = "m_GetFontFeatures";
        private const string AssetName = "FNT_Jua_SDF";
        private const string MissingGlyphSeparator = ", ";

        /// <summary>Jua 동적 에셋이 없으면 만든다 (있으면 그대로). 씬을 열기 전에 부른다.</summary>
        public static void Ensure()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) != null)
            {
                return;
            }

            Font font = LoadSourceFont();
            TMP_FontAsset jua = TMP_FontAsset.CreateFontAsset(
                font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
            if (jua == null)
            {
                throw new InvalidOperationException("[JuaFontBuilder] Jua 글꼴 에셋을 만들지 못했다: " + SourceFontPath);
            }

            jua.name = AssetName;

            // 줄 높이 보정. 다른 글꼴로 덮는 fallback 은 두지 않는다 (.claude/rules/localization.md).
            FaceInfo face = jua.faceInfo;
            face.lineHeight = face.pointSize * LineHeightEm;
            jua.faceInfo = face;
            jua.fallbackFontAssetTable?.Clear();

            AssetDatabase.CreateAsset(jua, AssetPath);

            // 아틀라스 전부와 머티리얼을 같은 파일에 넣는다. 머티리얼이 빠지면 파일에 남지 않는다 (cjk-fonts 문서, 첫 게임 S0 실측).
            foreach (Texture2D atlas in jua.atlasTextures)
            {
                atlas.name = AssetName + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, jua);
            }

            jua.material.name = AssetName + " Material";
            AssetDatabase.AddObjectToAsset(jua.material, jua);
            jua.material.mainTexture = jua.atlasTexture;

            // 켜 두면 실행할 때마다 커닝 기록이 에셋에 쌓여 git 잡음이 생긴다 (첫 게임 S0 실측). m_ClearDynamicDataOnBuild 는 기본값 그대로 둔다.
            var serialized = new SerializedObject(jua);
            SerializedProperty features = serialized.FindProperty(GetFontFeaturesField);
            if (features == null)
            {
                throw new InvalidOperationException("[JuaFontBuilder] TMP 글꼴 에셋에 직렬화 필드가 없다: " + GetFontFeaturesField);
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
            VerifyFile();
        }

        /// <summary>
        /// Jua 의 TTF 에 없는 글자의 목록 (글자마다 한 번, 처음 나온 순서). Font.HasCharacter 는 OS 글꼴로 넘어가 전부 true 를 돌려주므로 쓰지 않고
        /// 글꼴 엔진이 TTF 의 cmap 으로 답하게 한다 (첫 게임 S0·P2 실측).
        /// </summary>
        public static List<char> FindMissingGlyphs(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            Font font = LoadSourceFont();
            FontEngineError error = FontEngine.LoadFontFace(font, SamplingPointSize);
            if (error != FontEngineError.Success)
            {
                throw new InvalidOperationException("[JuaFontBuilder] 글꼴 원본을 읽지 못했다: " + SourceFontPath + " (" + error + ")");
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
        public static string Describe(List<char> glyphs)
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

        private static Font LoadSourceFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font == null)
            {
                throw new InvalidOperationException("[JuaFontBuilder] 글꼴 원본이 없다: " + SourceFontPath);
            }

            return font;
        }

        // 객체가 아니라 파일을 본다: 머티리얼과 텍스처가 파일에 실제로 들어갔는지.
        private static void VerifyFile()
        {
            int materials = 0;
            int textures = 0;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetPath))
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
                    "[JuaFontBuilder] Jua 에셋 파일에 머티리얼 " + materials + ", 텍스처 " + textures + " 개가 들어 있다 (각각 1 이상이어야 한다): " + AssetPath);
            }
        }
    }
}
