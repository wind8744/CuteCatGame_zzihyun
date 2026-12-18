using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using TMPro;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 영어 글꼴 Fredoka One (OFL, Art/Fonts) 의 TMP 에셋을 만든다. 있으면 그대로 둔다.
    /// 쓰는 글자가 백여 개라 고정 아틀라스에 다 구워 둔다: TTF 가 앱에 실리지 않고, 경기 중에 새 글자를 그리느라 멈칫하지 않는다.
    /// 새 글자를 쓰게 되면 에셋을 지우고 빌더를 다시 돌린다 (LocalizationTests 가 빠진 글자를 알린다).
    /// </summary>
    internal static class EnglishFontBuilder
    {
        private const string AssetName = "FNT_FredokaOne_SDF";
        private const int SamplingPointSize = 72;
        private const int AtlasPadding = 7;
        private const int AtlasSize = 1024;
        private const char FirstAscii = ' ';
        private const char LastAscii = '~';

        // 자막과 카드의 두 줄이 상자에 들어가는 줄 높이 (em). Jua 와 같게 두어 두 언어의 줄 사이가 같다.
        private const float LineHeightEm = 1.15f;

        public static void Ensure()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MakjaPaths.EnglishFont) != null) return;
            var source = MakjaDataBuilder.LoadRequired<Font>(MakjaPaths.EnglishFontSource);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(Letters(), out string missing))
            {
                throw new InvalidOperationException("영어 글꼴에 없거나 아틀라스에 들어가지 않는 글자가 있다: " + missing);
            }

            // 고정으로 바꾸면 TTF 를 놓는다
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = AssetName;
            FaceInfo face = font.faceInfo;
            face.lineHeight = face.pointSize * LineHeightEm;
            font.faceInfo = face;
            font.fallbackFontAssetTable?.Clear();

            // 아틀라스와 머티리얼을 같은 파일에 넣는다. 빠지면 파일에 남지 않는다.
            AssetDatabase.CreateAsset(font, MakjaPaths.EnglishFont);
            font.atlasTexture.name = AssetName + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.material.name = AssetName + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        // 자판의 글자 전부와, 영어로 보이는 글(표의 시작 글, 라이선스 전문)에 나오는 글자
        private static string Letters()
        {
            var letters = new SortedSet<char>();
            for (char c = FirstAscii; c <= LastAscii; c++) letters.Add(c);
            foreach (MakjaLine line in MakjaStrings.Lines())
            {
                // 한국어 단추의 글은 언제나 한국어 글꼴이다
                if (line.Key != MakjaStrings.LanguagePrefix + MakjaStrings.KoreanCode) letters.UnionWith(line.English);
            }

            foreach (string path in MakjaPaths.FontLicenses) letters.UnionWith(MakjaDataBuilder.LoadRequired<TextAsset>(path).text);
            letters.RemoveWhere(char.IsControl);
            var all = new StringBuilder();
            foreach (char c in letters) all.Append(c);
            return all.ToString();
        }
    }
}
