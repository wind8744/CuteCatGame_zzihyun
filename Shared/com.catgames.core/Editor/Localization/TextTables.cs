using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace CatGames.Core.Localization.Editor
{
    /// <summary>
    /// 문구 표를 채운다. 표가 원천인 글(화면 문구)은 AddMissing: 없는 키만 더하고, 이미 있는 글은 사람이 다듬은 것일 수 있어 다르다고만 알린다.
    /// 원천이 표 밖에 있는 글(게임의 이름, 데이터 파일의 이름)은 Write: 표를 원천에 맞춘다. 어느 쪽도 표를 지우거나 다시 만들지 않는다 (키의 id 가 달라진다).
    /// </summary>
    public static class TextTables
    {
        /// <summary>그 이름의 컬렉션에 든 모든 언어의 표에 빠진 키를 더한다. 무엇이든 더했으면 true.</summary>
        public static bool AddMissing(string tableName, IReadOnlyList<TextLine> lines)
        {
            var kept = new List<string>();
            bool changed = Change(tableName, table => Fill(table, lines, kept));
            if (kept.Count > 0) CatLog.Warn("[TextTables] KeptTableText: 표의 글이 시작 글과 달라 표의 것을 둔다: " + string.Join(", ", kept));
            return changed;
        }

        /// <summary>그 이름의 컬렉션에 든 모든 언어의 표를 글에 맞춘다 (덮어쓴다). 무엇이든 바꿨으면 true.</summary>
        public static bool Write(string tableName, IReadOnlyList<TextLine> lines)
        {
            return Change(tableName, table => Overwrite(table, lines));
        }

        /// <summary>표 하나에 빠진 키를 더한다. 글이 시작 글과 다른 키는 두고 kept 에 `언어/키` 로 적는다. 더했으면 true.</summary>
        public static bool Fill(StringTable table, IReadOnlyList<TextLine> lines, ICollection<string> kept)
        {
            string code = table.LocaleIdentifier.Code;
            bool changed = false;
            foreach (TextLine line in lines)
            {
                StringTableEntry entry = table.GetEntry(line.Key);
                if (entry == null || string.IsNullOrEmpty(entry.Value))
                {
                    table.AddEntry(line.Key, line.Get(code));
                    changed = true;
                }
                else if (entry.Value != line.Get(code))
                {
                    kept.Add(code + "/" + line.Key);
                }
            }

            return changed;
        }

        /// <summary>표 하나를 글에 맞춘다. 바꿨으면 true.</summary>
        public static bool Overwrite(StringTable table, IReadOnlyList<TextLine> lines)
        {
            string code = table.LocaleIdentifier.Code;
            bool changed = false;
            foreach (TextLine line in lines)
            {
                if (table.GetEntry(line.Key)?.Value == line.Get(code)) continue;
                table.AddEntry(line.Key, line.Get(code));
                changed = true;
            }

            return changed;
        }

        private static bool Change(string tableName, Func<StringTable, bool> change)
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            if (collection == null) throw new InvalidOperationException("문구의 표가 없다: " + tableName + ". LocalizationProject.Ensure 를 먼저 부른다");
            bool changed = false;
            foreach (StringTable table in collection.StringTables)
            {
                if (!change(table)) continue;
                EditorUtility.SetDirty(table);
                changed = true;
            }

            if (!changed) return false;
            EditorUtility.SetDirty(collection);
            EditorUtility.SetDirty(collection.SharedData);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
