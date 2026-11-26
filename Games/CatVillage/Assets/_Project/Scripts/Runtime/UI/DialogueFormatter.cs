using System;
using System.Globalization;

namespace CatGames.CatVillage.UI
{
    /// <summary>대사 창의 문장을 만드는 순수 함수.</summary>
    public static class DialogueFormatter
    {
        private const string FriendshipFormat = "Friendship {0} / {1}";
        private const char LineBreak = '\n';

        /// <summary>"대사\nFriendship N / M". line 이 null 이면 ArgumentNullException.</summary>
        public static string FormatBody(string line, int level, int maxLevel)
        {
            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            return line + LineBreak + string.Format(CultureInfo.InvariantCulture, FriendshipFormat, level, maxLevel);
        }
    }
}
