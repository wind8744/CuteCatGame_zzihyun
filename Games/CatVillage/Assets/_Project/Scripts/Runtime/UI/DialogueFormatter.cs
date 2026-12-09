using System;
using System.Globalization;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.UI
{
    /// <summary>대사 창의 문장을 만드는 순수 함수.</summary>
    public static class DialogueFormatter
    {
        private const char LineBreak = '\n';

        /// <summary>"대사\nFriendship N / M" (둘째 줄은 표의 글자). line 이 null 이면 ArgumentNullException.</summary>
        public static string FormatBody(StringTable table, string line, int level, int maxLevel)
        {
            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            return line + LineBreak + GameText.Format(
                table,
                TextKeys.DialogueFriendship,
                level.ToString(CultureInfo.InvariantCulture),
                maxLevel.ToString(CultureInfo.InvariantCulture));
        }
    }
}
