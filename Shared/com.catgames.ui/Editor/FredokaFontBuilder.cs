using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using TMPro;

namespace CatGames.UI.Editor
{
    /// <summary>
    /// 공통 영어 글꼴 Fredoka One (OFL, Runtime/Fonts) 의 TMP 에셋을 만들고, 글자가 구워져 있는지 본다. 있으면 아무것도 하지 않는다.
    /// 쓰는 글자가 백 개 남짓이라 고정 아틀라스에 다 구워 둔다: TTF 가 앱에 실리지 않고, 놀이 중에 새 글자를 그리느라 멈칫하지 않는다.
    /// 게임은 이 에셋을 언어별 글꼴 표(Asset Table)에 넣어 쓴다 (.claude/rules/localization.md).
    /// </summary>
    public static class FredokaFontBuilder
    {
        /// <summary>원본 TTF.</summary>
        public const string SourceFontPath = JuaFontBuilder.FontsFolder + "/FNT_FredokaOne.ttf";

        /// <summary>TMP 고정 아틀라스 에셋.</summary>
        public const string AssetPath = JuaFontBuilder.FontsFolder + "/FNT_FredokaOne_SDF.asset";

        private const string AssetName = "FNT_FredokaOne_SDF";
        private const int SamplingPointSize = 72;
        private const int AtlasPadding = 7;
        private const int AtlasSize = 1024;
        private const char FirstAscii = ' ';
        private const char LastAscii = '~';

        // 둥근 따옴표, 줄표, 줄임표와 저작권 글에 나오는 것. 글꼴에 있는 것만 굽는다.
        private const string Punctuation = "‘’“”–—…·•©®™×éñü";

        /// <summary>에셋이 없으면 만든다 (있으면 그대로). 씬을 열기 전에 부른다.</summary>
        public static void Ensure()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) != null) return;
            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (source == null) throw new InvalidOperationException("[FredokaFontBuilder] 글꼴 원본이 없다: " + SourceFontPath);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(Ascii(), out string missing))
            {
                throw new InvalidOperationException("[FredokaFontBuilder] 글꼴에 없거나 아틀라스에 들어가지 않는 글자가 있다: " + missing);
            }

            font.TryAddCharacters(Punctuation, out _);

            // 고정으로 바꾸면 TTF 를 놓는다
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = AssetName;

            // Jua 와 같은 줄 높이라 두 언어의 줄 사이가 같다
            FaceInfo face = font.faceInfo;
            face.lineHeight = face.pointSize * JuaFontBuilder.LineHeightEm;
            font.faceInfo = face;
            font.fallbackFontAssetTable?.Clear();

            // 아틀라스와 머티리얼을 같은 파일에 넣는다. 빠지면 파일에 남지 않는다.
            AssetDatabase.CreateAsset(font, AssetPath);
            font.atlasTexture.name = AssetName + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.material.name = AssetName + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 에셋에 구워지지 않은 글자의 목록 (글자마다 한 번, 처음 나온 순서). 줄바꿈은 세지 않는다. 고정 아틀라스라 여기 없는 글자는 화면에 나오지 않는다.
        /// </summary>
        public static List<char> FindMissingGlyphs(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (font == null) throw new InvalidOperationException("[FredokaFontBuilder] 에셋이 없다. Ensure 를 먼저 부른다: " + AssetPath);
            var missing = new List<char>();
            foreach (char c in text)
            {
                if (!char.IsControl(c) && !missing.Contains(c) && !font.characterLookupTable.ContainsKey(c)) missing.Add(c);
            }

            return missing;
        }

        private static string Ascii()
        {
            var letters = new char[LastAscii - FirstAscii + 1];
            for (int i = 0; i < letters.Length; i++) letters[i] = (char)(FirstAscii + i);
            return new string(letters);
        }
    }
}
