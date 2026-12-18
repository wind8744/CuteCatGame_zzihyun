using System;
using UnityEditor;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Editor
{
    /// <summary>중계의 규칙 `SO_CommentarySet_Main` 을 만든다. 글의 수는 문구(CommentaryLines)에서 세어 넣고, 우선순위와 쉬는 시간은 사람이 고친 값을 지킨다 (사건이 늘면 새 것만 채운다).</summary>
    internal static class CommentarySetBuilder
    {
        public static void Build()
        {
            var set = new SerializedObject(MakjaDataBuilder.LoadOrCreate<CommentarySetAsset>(MakjaPaths.CommentarySet));
            SerializedProperty rules = SceneKit.Find(set, "_rules");
            var kinds = (CommentaryKind[])Enum.GetValues(typeof(CommentaryKind));
            int known = rules.arraySize;
            rules.arraySize = kinds.Length;
            for (int i = 0; i < kinds.Length; i++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(i);
                SerializedProperty kind = rule.FindPropertyRelative("_kind");
                if (i >= known || kind.intValue != (int)kinds[i])
                {
                    (int priority, float cooldown, float patience) = Start(kinds[i]);
                    kind.intValue = (int)kinds[i];
                    rule.FindPropertyRelative("_priority").intValue = priority;
                    rule.FindPropertyRelative("_cooldown").floatValue = cooldown;
                    rule.FindPropertyRelative("_patience").floatValue = patience;
                }

                rule.FindPropertyRelative("_lineCount").intValue = CommentaryLines.Count(kinds[i]);
            }

            set.ApplyModifiedPropertiesWithoutUndo();
        }

        // 시작값: 우선순위, 다시 말하기까지 (초), 자리가 날 때까지 기다리기 (초)
        private static (int Priority, float Cooldown, float Patience) Start(CommentaryKind kind)
        {
            switch (kind)
            {
                case CommentaryKind.Quiet:
                    return (0, 6f, 0f);
                case CommentaryKind.Whiff:
                    return (1, 24f, 0f);
                case CommentaryKind.Opening:
                case CommentaryKind.SecondHalf:
                    return (2, 0f, 1f);
                case CommentaryKind.Block:
                case CommentaryKind.Shove:
                case CommentaryKind.Clash:
                    return (2, 14f, 0.5f);
                case CommentaryKind.Charged:
                case CommentaryKind.Spring:
                case CommentaryKind.Vacuum:
                case CommentaryKind.Yarn:
                case CommentaryKind.Nap:
                    return (3, 10f, 0.8f);
                // 생각보다 자주 일어난다: 귀해야 웃긴다
                case CommentaryKind.OwnGoal:
                    return (5, 25f, 1.2f);
                case CommentaryKind.Bowl:
                case CommentaryKind.BoxCollapse:
                case CommentaryKind.Grit:
                case CommentaryKind.Hazard:
                    return (4, 14f, 1f);
                case CommentaryKind.Cucumber:
                case CommentaryKind.Fall:
                    return (5, 14f, 1.2f);
                case CommentaryKind.Rush:
                    return (5, 0f, 1.5f);
                case CommentaryKind.OwnCucumber:
                    return (6, 8f, 1.5f);

                // 턴과 경기의 끝은 무엇이든 밀어내고, 앞 줄이 막 떴으면 그 줄을 읽을 만큼만 기다린다
                default:
                    return (9, 0f, 3f);
            }
        }
    }
}
