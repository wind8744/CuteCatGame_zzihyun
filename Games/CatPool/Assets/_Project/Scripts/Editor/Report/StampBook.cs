using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 오래 걸리는 통계의 도장: 어느 데이터와 어느 코드로 잰 숫자인가. EditMode 는 다시 재지 않고 지문이 지금 것과 같은지,
    /// 숫자가 기준 안인지만 본다. 지문이 다르면 `Tools/PoolRunner/run.sh stamp` 를 돌린다.
    /// </summary>
    internal sealed class StampBook
    {
        public const string DataKey = "data";
        public const string RulesKey = "rules";
        public const string BotsKey = "bots";
        private const string HexFormat = "x16";

        private readonly Dictionary<string, string> _prints = new Dictionary<string, string>();
        private readonly List<KeyValuePair<string, double>> _numbers = new List<KeyValuePair<string, double>>();

        /// <summary>잰 숫자들. 적은 차례대로다.</summary>
        public IReadOnlyList<KeyValuePair<string, double>> Numbers => _numbers;

        /// <summary>적힌 지문. 없으면 빈 글이다.</summary>
        public string PrintOf(string key) => _prints.TryGetValue(key, out string print) ? print : string.Empty;

        public static string ToText(ulong print) => print.ToString(HexFormat, CultureInfo.InvariantCulture);

        /// <summary>수치, 당구대, 그림, 손, 상대의 글 모두의 지문. 주석은 세지 않는다.</summary>
        public static ulong OfData(PoolData data)
        {
            var hash = new StateHash();
            hash.AddText(data.TuningText);
            foreach (string kind in PoolDataKind.All)
            {
                foreach (string name in data.NamesOf(kind))
                {
                    hash.AddText(name);
                    hash.AddText(data.TextOf(kind, name));
                }
            }

            return hash.Value;
        }

        public static StampBook Read(string path)
        {
            var book = new StampBook();
            foreach (string line in DataLines.Read(File.ReadAllText(path)))
            {
                string[] words = DataLines.Words(line, 1);
                if (words[0] == DataKey || words[0] == RulesKey || words[0] == BotsKey) book._prints.Add(words[0], words[1]);
                else book._numbers.Add(new KeyValuePair<string, double>(words[0], DataLines.Number(words[1])));
            }

            return book;
        }

        public void SetPrints(PoolData data)
        {
            _prints[DataKey] = ToText(OfData(data));
            _prints[RulesKey] = ToText(PoolFingerprint.OfRules(data));
            _prints[BotsKey] = ToText(PoolFingerprint.OfBots(data));
        }

        public void Add(string name, double value)
        {
            _numbers.Add(new KeyValuePair<string, double>(name, value));
        }

        public void Write(string path)
        {
            var text = new StringBuilder();
            text.Append("# 봇이 잰 숫자의 도장. 손으로 고치지 않는다: Games/CatPool/Tools/PoolRunner/run.sh stamp\n");
            text.Append("# data 는 이 폴더의 글, rules 와 bots 는 코드가 하는 일의 지문이다. 기준은 PoolGoals.txt 에 있다.\n");
            foreach (string key in new[] { DataKey, RulesKey, BotsKey }) text.Append(key).Append(' ').Append(PrintOf(key)).Append('\n');
            foreach (KeyValuePair<string, double> number in _numbers) text.Append(number.Key).Append(' ').Append(number.Value.ToString("0.##", CultureInfo.InvariantCulture)).Append('\n');
            File.WriteAllText(path, text.ToString());
        }
    }
}
