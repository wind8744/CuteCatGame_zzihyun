using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 도장 (Editor/Data/Carom/CaromStamps.txt). 읽기와 기준은 포켓볼의 StampBook 과 PoolGoals 를 그대로 쓰고, 지문과 쓰기만 여기서 한다.</summary>
    internal static class CaromStamp
    {
        public const string FileName = "CaromStamps";
        public const string GoalsName = "CaromGoals";

        /// <summary>지금의 지문: 데이터, 규칙, 봇.</summary>
        public static string PrintOf(CaromData data, string key)
        {
            ulong print = key == StampBook.DataKey ? data.Fingerprint() : key == StampBook.RulesKey ? CaromFingerprint.OfRules(data) : CaromFingerprint.OfBots(data);
            return StampBook.ToText(print);
        }

        public static void Write(CaromData data, StampBook book)
        {
            var text = new StringBuilder();
            text.Append("# 옆 당구대에서 봇이 잰 숫자의 도장. 손으로 고치지 않는다: Games/CatPool/Tools/PoolRunner/run.sh carom stamp\n");
            text.Append("# data 는 이 폴더의 글과 포켓볼의 손, rules 와 bots 는 코드가 하는 일의 지문이다. 기준은 CaromGoals.txt 에 있다.\n");
            foreach (string key in new[] { StampBook.DataKey, StampBook.RulesKey, StampBook.BotsKey }) text.Append(key).Append(' ').Append(PrintOf(data, key)).Append('\n');
            foreach (KeyValuePair<string, double> number in book.Numbers) text.Append(number.Key).Append(' ').Append(number.Value.ToString("0.##", CultureInfo.InvariantCulture)).Append('\n');
            File.WriteAllText(data.PathOf(FileName), text.ToString());
        }
    }
}
