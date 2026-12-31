using System.Collections.Generic;
using System.IO;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>Editor/Data 의 글을 읽는다. 빌더, 시험, Unity 밖의 실행기가 같은 파일을 본다.</summary>
    internal sealed class PoolData
    {
        public const string PlainTable = "Plain";
        public const string NormalHand = "Normal";
        private const string Extension = ".txt";

        private readonly string _folder;

        public PoolData(string folder)
        {
            _folder = folder;
            TuningText = File.ReadAllText(Path.Combine(folder, "PoolTuning.txt"));
            Tuning = PoolTuningText.Parse(TuningText);
        }

        public string TuningText { get; }
        public PoolTuning Tuning { get; }

        /// <summary>그 폴더 (Tables, Racks, Hands, Rivals) 의 이름들. 이름 순서다.</summary>
        public string[] NamesOf(string kind)
        {
            string[] files = Directory.GetFiles(Path.Combine(_folder, kind), "*" + Extension);
            for (int i = 0; i < files.Length; i++) files[i] = Path.GetFileNameWithoutExtension(files[i]);
            System.Array.Sort(files, System.StringComparer.Ordinal);
            return files;
        }

        public string TextOf(string kind, string name)
        {
            return File.ReadAllText(Path.Combine(_folder, kind, name + Extension));
        }

        public PoolTable Table(string name) => PoolTableText.Parse(TextOf(PoolDataKind.Tables, name));

        public Rack Rack(string name) => RackText.Parse(TextOf(PoolDataKind.Racks, name));

        public Hand Hand(string name) => HandText.Parse(TextOf(PoolDataKind.Hands, name));

        public Rival Rival(string name) => RivalText.Parse(TextOf(PoolDataKind.Rivals, name));

        public OneShot OneShot(string name) => OneShotText.Parse(TextOf(PoolDataKind.OneShots, name));

        /// <summary>오늘의 한 수의 줄들. 월요일부터 하루에 하나다.</summary>
        public string[] DayLines => DataLines.Read(File.ReadAllText(Path.Combine(_folder, "OneShotDays.txt"))).ToArray();

        /// <summary>서른여섯 (번호 순서) 과 그 뒤에 오늘의 한 수.</summary>
        public List<OneShot> AllOneShots()
        {
            var problems = new List<OneShot>();
            foreach (string name in NamesOf(PoolDataKind.OneShots)) problems.Add(OneShot(name));
            string[] days = DayLines;
            for (int i = 0; i < days.Length; i++) problems.Add(OneShotText.ParseLine(days[i], OneShotDays.NumberOf(i)));
            return problems;
        }

        /// <summary>진심인 상대의 손의 배율 (허브 §8.3). 열 판이 같은 값을 쓴다.</summary>
        public double HardHandScale
        {
            get
            {
                string line = DataLines.Read(File.ReadAllText(Path.Combine(_folder, "Hard.txt")))[0];
                if (DataLines.Key(line) != "hand") throw new System.FormatException("Hard.txt 의 줄은 `hand 배율` 이다: " + line);
                return DataLines.Number(DataLines.Words(line, 1)[1]);
            }
        }

        /// <summary>두 편의 앞발이 같은 판.</summary>
        public MatchSetup Setup(string table, string rack, bool hasCats = true)
        {
            return new MatchSetup(Tuning, Table(table), Rack(rack), Tuning.PawReach, Tuning.PawReach, hasCats);
        }

        /// <summary>그 상대와 겨루는 판. 상대가 1번 편이다.</summary>
        public MatchSetup Setup(Rival rival)
        {
            return new MatchSetup(Tuning, Table(rival.Table), Rack(rival.Rack), Tuning.PawReach, rival.Reach);
        }
    }
}
