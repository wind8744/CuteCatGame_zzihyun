using System;
using System.IO;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>Editor/Data/Carom 의 글을 읽는다. 겨눔과 세기의 오차는 포켓볼의 손을 그대로 빌린다. 빌더, 시험, Unity 밖의 실행기가 같은 파일을 본다.</summary>
    internal sealed class CaromData
    {
        public const string Folder = "Carom";
        public const string Hands = "Hands";
        public const string Rivals = "Rivals";
        public const string Lessons = "Lessons";
        private const string Extension = ".txt";

        private readonly string _folder;
        private readonly PoolData _pool;

        public CaromData(PoolData pool, string folder)
        {
            _pool = pool;
            _folder = Path.Combine(folder, Folder);
            TuningText = File.ReadAllText(PathOf("CaromTuning"));
            TableText = File.ReadAllText(PathOf("CaromTable"));
            Tuning = CaromTuningText.Parse(TuningText);
            Table = CaromTableText.Parse(TableText);
        }

        public string TuningText { get; }
        public string TableText { get; }
        public CaromTuning Tuning { get; }
        public CaromTable Table { get; }

        /// <summary>사람 대역의 보통 손. 상대들의 배율은 이것에 곱한다.</summary>
        public CaromHand Normal => Hand(PoolData.NormalHand);

        /// <summary>그 폴더 바로 아래의 파일.</summary>
        public string PathOf(string name) => Path.Combine(_folder, name + Extension);

        /// <summary>그 폴더 (Hands, Rivals, Lessons) 의 이름들. 이름 순서다.</summary>
        public string[] NamesOf(string kind)
        {
            string[] files = Directory.GetFiles(Path.Combine(_folder, kind), "*" + Extension);
            for (int i = 0; i < files.Length; i++) files[i] = Path.GetFileNameWithoutExtension(files[i]);
            Array.Sort(files, StringComparer.Ordinal);
            return files;
        }

        public string TextOf(string kind, string name) => File.ReadAllText(Path.Combine(_folder, kind, name + Extension));

        public CaromHand Hand(string name) => CaromHandText.Parse(TextOf(Hands, name), _pool.Hand(name));

        public CaromRival Rival(string name) => CaromRivalText.Parse(TextOf(Rivals, name));

        public CaromLesson Lesson(string name) => CaromLessonText.Parse(TextOf(Lessons, name));

        public CaromSetup Setup(CaromRival rival, CaromGame game, int step) => rival.ToSetup(Tuning, Table, game, step);

        /// <summary>이 데이터의 지문: 수치, 당구대, 손 (포켓볼의 것까지), 상대, 연습. 주석은 세지 않는다.</summary>
        public ulong Fingerprint()
        {
            var hash = new StateHash();
            hash.AddText(TuningText);
            hash.AddText(TableText);
            foreach (string name in NamesOf(Hands)) hash.AddText(_pool.TextOf(PoolDataKind.Hands, name));
            foreach (string kind in new[] { Hands, Rivals, Lessons })
            {
                foreach (string name in NamesOf(kind))
                {
                    hash.AddText(name);
                    hash.AddText(TextOf(kind, name));
                }
            }

            return hash.Value;
        }
    }
}
