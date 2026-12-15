using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatMakja.Core;
using CatGames.Core;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// GameText 표의 키와 시작 글. 빌더는 표에 없는 키만 더한다: 표에 이미 있는 글은 사람이 다듬은 것일 수 있어 덮어쓰지 않고 다르다고만 알린다.
    /// 표를 지우거나 다시 만들지 않는다 (키의 id 가 달라진다).
    /// </summary>
    internal static class MakjaStrings
    {
        public const string KoreanCode = "ko";
        public const string EnglishCode = "en";

        public const string TitleName = "title.name";
        public const string TitleStart = "title.start";
        public const string ResultRematch = "result.rematch";
        public const string ResultToTitle = "result.toTitle";

        // 언어 단추의 글. 어느 언어에서나 그 언어 자신의 이름이고 글꼴도 그 언어의 것이다.
        public const string LanguagePrefix = "language.";

        /// <summary>표를 가질 언어. 순서가 언어 단추의 순서다.</summary>
        public static string[] LocaleCodes()
        {
            return new[] { KoreanCode, EnglishCode };
        }

        public static MakjaLine[] Lines()
        {
            return new[]
            {
                // 영어 이름은 아직 가제다 (허브 §15)
                new MakjaLine(TitleName, "뚫냥막냥", "Makja Cats"),
                new MakjaLine(TitleStart, "시작", "Start"),
                new MakjaLine(LanguagePrefix + KoreanCode, "한국어", "한국어"),
                new MakjaLine(LanguagePrefix + EnglishCode, "English", "English"),
                new MakjaLine(ResultRematch, "다시 하기", "Play Again"),
                new MakjaLine(ResultToTitle, "타이틀로", "Back to Title"),
            };
        }

        /// <summary>그 키의 영어 시작 글 (씬 라벨의 견본). 없는 키면 던진다.</summary>
        public static string English(string key)
        {
            MakjaLine line = Array.Find(Lines(), l => l.Key == key);
            return line.Key != null ? line.English : throw new ArgumentException("없는 문구의 키다: " + key, nameof(key));
        }

        /// <summary>표에 없는 키(와 빈 글)만 채운다. 하나라도 더했으면 true.</summary>
        public static bool AddMissing()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            if (collection == null)
            {
                throw new InvalidOperationException("문구의 표가 없다: " + GameText.TableName + ". MakjaLocalization.EnsureSettings 를 먼저 부른다");
            }

            bool changed = false;
            var kept = new List<string>();
            foreach (string code in LocaleCodes())
            {
                var table = (StringTable)collection.GetTable(new LocaleIdentifier(code));
                bool tableChanged = false;
                foreach (MakjaLine line in Lines())
                {
                    StringTableEntry entry = table.GetEntry(line.Key);
                    if (entry == null || string.IsNullOrEmpty(entry.Value))
                    {
                        table.AddEntry(line.Key, line.Get(code));
                        tableChanged = true;
                    }
                    else if (entry.Value != line.Get(code))
                    {
                        kept.Add(code + "/" + line.Key);
                    }
                }

                if (tableChanged) EditorUtility.SetDirty(table);
                changed |= tableChanged;
            }

            if (kept.Count > 0)
            {
                CatLog.Warn("[MakjaStrings] KeptTableText: 표의 글이 시작 글과 달라 표의 것을 둔다: " + string.Join(", ", kept));
            }

            if (changed)
            {
                EditorUtility.SetDirty(collection);
                EditorUtility.SetDirty(collection.SharedData);
                LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
                AssetDatabase.SaveAssets();
            }

            return changed;
        }
    }
}
