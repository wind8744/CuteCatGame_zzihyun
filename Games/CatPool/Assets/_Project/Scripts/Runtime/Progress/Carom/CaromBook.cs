using System;
using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `carom`: 옆 당구대의 모든 것 (M2 §7). 놀이마다 얻은 구슬과 기록, 둘이서의 마지막 설정, 하던 판 둘 (혼자 하나, 둘이서 하나).
    /// 밤의 진행과 포켓볼의 판은 여기서 건드리지 않고, 거기서도 여기를 건드리지 않는다. 이 섹션이 없는 옛 저장은 옆 당구대에 간 적이 없는 저장이다. 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class CaromBook : ISaveable
    {
        public const string SectionId = "carom";
        public const int Version = 1;
        private const int Games = 2;

        private readonly GameMarks[] _games = { new GameMarks(), new GameMarks() };
        private readonly int[] _duoTargets = { CaromDeal.UsualTarget, CaromDeal.UsualTarget };
        private int _duoCushions = CaromDeal.LeastCushions;
        private bool _hasLostMatch;

        // 둘이서 치던 중이었다: 떠난 적 없이 앱이 꺼졌다 (DuoBook.IsOpen 과 같다)
        private bool _isDuoOpen;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 되찾는다.</summary>
        public CaromBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>혼자 하던 판. 끝났지만 아직 결과를 다 보지 않은 판도 그렇다. 없으면 null 이다.</summary>
        public CaromGoing Solo { get; private set; }

        /// <summary>둘이서 하던 판. 없으면 null 이다.</summary>
        public CaromGoing Duo { get; private set; }

        /// <summary>옆 당구대에 들어가면 바로 이어질 판. 없으면 null 이다. 둘이서는 치던 중에 앱이 꺼졌을 때만이고, 스스로 떠난 둘이서는 구슬판에서 고른다.</summary>
        public CaromGoing Latest => _isDuoOpen && Duo != null ? Duo : Solo;

        /// <summary>둘이서 다음 판을 먼저 칠 편: 지난 판을 진 쪽. 첫 판은 주황 점이다.</summary>
        public int DuoFirst { get; private set; }

        /// <summary>삼구가 쿠션 셋인 판이 있다는 말을 이미 들었다 (M2 §5.8).</summary>
        public bool IsThreeTold { get; private set; }

        /// <summary>그 칸의 구슬을 얻었다.</summary>
        public bool HasBead(CaromCell cell) => _games[(int)cell.Game].Beads[cell.Index];

        /// <summary>칠 수 있는 칸인가. 상대마다 첫 칸은 처음부터 열려 있고, 이기면 다음 칸이 열린다.</summary>
        public bool IsOpen(CaromCell cell) => cell.Step == 0 || HasBead(new CaromCell(cell.Game, cell.Rival, cell.Step - 1));

        /// <summary>그 놀이에서 혼자 칠 때 가장 길게 이어 낸 점수.</summary>
        public int LongestIn(CaromGame game) => _games[(int)game].Longest;

        /// <summary>그 놀이에서 혼자 칠 다음 판을 먼저 칠 편: 지난 판을 진 쪽. 첫 판은 나다.</summary>
        public int FirstIn(CaromGame game) => _games[(int)game].First;

        /// <summary>그 놀이의 연습을 끝까지 지났다 (넘긴 것도 지난 것이다).</summary>
        public bool IsTaught(CaromGame game) => _games[(int)game].IsTaught;

        /// <summary>그 놀이에서 둘이서 마지막으로 고른 것.</summary>
        public CaromDeal DuoDealIn(CaromGame game) => new CaromDeal(game, _duoTargets[0], _duoTargets[1], _duoCushions);

        /// <summary>아직 못 얻은 칸 가운데 지금 칠 수 있는 첫 칸. from 의 다음부터 차례로 보고, 끝까지 가면 처음부터 본다. 다 얻었으면 false 다.</summary>
        public bool TryFindNext(CaromCell from, out CaromCell next)
        {
            for (int i = 1; i <= CaromCell.Count; i++)
            {
                next = CaromCell.At(from.Game, (from.Index + i) % CaromCell.Count);
                if (!HasBead(next) && IsOpen(next)) return true;
            }

            next = from;
            return false;
        }

        /// <summary>그 놀이의 구슬판에 들어왔을 때 골라져 있을 칸: 아직 못 얻은 첫 칸. 다 얻었으면 마지막 칸이다.</summary>
        public CaromCell FirstUnwonIn(CaromGame game)
        {
            CaromCell last = CaromCell.At(game, CaromCell.Count - 1);
            return TryFindNext(last, out CaromCell next) ? next : last;
        }

        public void Teach(CaromGame game) => _games[(int)game].IsTaught = true;

        /// <summary>둘이서 고른 것을 적는다.</summary>
        public void Choose(CaromDeal deal)
        {
            _duoTargets[0] = deal.Target0;
            _duoTargets[1] = deal.Target1;
            _duoCushions = deal.Cushions;
        }

        /// <summary>새 판을 적는다. 같은 쪽 (혼자, 둘이서) 의 앞의 판은 남지 않는다.</summary>
        public void Begin(CaromGoing going)
        {
            if (going.IsDuo) Duo = going;
            else Solo = going;
            _isDuoOpen = going.IsDuo;
        }

        /// <summary>적어 둔 판을 다시 화면에 띄웠다.</summary>
        public void Reopen(CaromGoing going) => _isDuoOpen = going.IsDuo;

        /// <summary>판을 떠난다. 끝난 판이면 치우고, 하던 판이면 이어 할 수 있게 둔다.</summary>
        public void Leave(CaromGoing going)
        {
            if (going.IsDuo) _isDuoOpen = false;
            if (!going.IsUnfinished) Clear(going);
        }

        /// <summary>저장에 있던 판의 글이 깨져 그 판만 버렸나. 한 번만 말하게 묻고 나면 잊는다.</summary>
        public bool TakeLoss()
        {
            bool hasLost = _hasLostMatch;
            _hasLostMatch = false;
            return hasLost;
        }

        /// <summary>적고 있는 판에서 누가 앉았다.</summary>
        public void Write(CaromGoing going, CaromMatch match)
        {
            if (going != Solo && going != Duo) throw new InvalidOperationException("적고 있는 판이 아니다");
            match.WriteTo(going.State);
        }

        /// <summary>적고 있는 판에서 누가 쳤다. 그 샷으로 바뀌는 기록 (가장 긴 이어 치기, 끝났으면 구슬과 다음에 먼저 칠 쪽) 까지 함께 바꾼다: 부르는 쪽이 한 번에 쓴다.</summary>
        public void WriteShot(CaromGoing going, CaromMatch match)
        {
            Write(going, match);
            bool isOver = match.Phase == CaromPhase.Over;
            if (going.IsDuo)
            {
                if (isOver) DuoFirst = 1 - match.Winner;
                return;
            }

            GameMarks marks = _games[(int)going.Deal.Game];
            if (match.LastShot.Shooter == CaromPlay.Me)
            {
                marks.Longest = Math.Max(marks.Longest, match.LastShot.Run);
                if (match.Setup.Cushions == CaromDeal.MostCushions) IsThreeTold = true;
            }

            if (!isOver) return;
            marks.First = 1 - match.Winner;
            if (match.Winner != CaromPlay.Me || marks.Beads[going.Cell.Index]) return;
            marks.Beads[going.Cell.Index] = true;
            going.IsBeadNew = true;
        }

        /// <summary>그 판을 치운다. 얻은 것은 그대로다.</summary>
        public void Clear(CaromGoing going)
        {
            if (going == Solo) Solo = null;
            if (going != Duo) return;
            Duo = null;
            _isDuoOpen = false;
        }

        // null 을 주면 앞의 섹션이 그대로 남는다. 판이 없는 것도 적는다.
        public string CaptureState() => JsonUtility.ToJson(new Data(this));

        // 구슬을 못 읽으면 던져서 원본이 남게 한다. 나머지는 구슬만 한 값이 아니다: 못 쓸 것만 처음 값으로 두고 구슬은 남긴다.
        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data?.Games?.Length != Games) throw new FormatException("carom 섹션이 비었다");
            bool[][] beads = Array.ConvertAll(data.Games, game => game.ReadBeads());
            for (int i = 0; i < Games; i++) data.Games[i].ReadTo(_games[i], beads[i]);
            data.ReadTo(this);
        }

        // 놀이 하나의 기록
        private sealed class GameMarks
        {
            public bool[] Beads { get; set; } = new bool[CaromCell.Count];
            public int Longest { get; set; }
            public int First { get; set; }
            public bool IsTaught { get; set; }
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다.
        [Serializable]
        private sealed class Data
        {
            private const int MissingNumber = int.MinValue;

            [SerializeField] private GameData[] _games = Array.Empty<GameData>();
            [SerializeField] private int _threeTold = SaveFlag.Missing;
            [SerializeField] private int[] _duoTargets = Array.Empty<int>();
            [SerializeField] private int _duoCushions = MissingNumber;
            [SerializeField] private int _duoFirst = MissingNumber;
            [SerializeField] private int _duoOpen = SaveFlag.Missing;
            [SerializeField] private CaromMatchData _solo = new CaromMatchData();
            [SerializeField] private CaromMatchData _duo = new CaromMatchData();

            public Data()
            {
            }

            public Data(CaromBook book)
            {
                _games = Array.ConvertAll(book._games, marks => new GameData(marks));
                _threeTold = SaveFlag.Write(book.IsThreeTold);
                _duoTargets = book._duoTargets;
                _duoCushions = book._duoCushions;
                _duoFirst = book.DuoFirst;
                _duoOpen = SaveFlag.Write(book._isDuoOpen);
                _solo = new CaromMatchData(book.Solo);
                _duo = new CaromMatchData(book.Duo);
            }

            public GameData[] Games => _games;

            // 하나가 깨졌다고 나머지를 버리지 않는다
            public void ReadTo(CaromBook book)
            {
                book.IsThreeTold = ReadFlag(_threeTold, nameof(_threeTold));
                bool hasTargets = _duoTargets?.Length == CaromMatch.Sides && CaromDeal.IsTarget(_duoTargets[0]) && CaromDeal.IsTarget(_duoTargets[1]);
                if (!hasTargets) Warn(nameof(_duoTargets));
                for (int side = 0; side < CaromMatch.Sides; side++) book._duoTargets[side] = hasTargets ? _duoTargets[side] : CaromDeal.UsualTarget;
                book._duoCushions = ReadNumber(_duoCushions, CaromDeal.LeastCushions, CaromDeal.MostCushions, CaromDeal.LeastCushions, nameof(_duoCushions));
                book.DuoFirst = ReadNumber(_duoFirst, 0, CaromMatch.Sides - 1, 0, nameof(_duoFirst));
                book._isDuoOpen = ReadFlag(_duoOpen, nameof(_duoOpen));
                book._hasLostMatch = false;
                book.Solo = ReadMatch(book, _solo, false);
                book.Duo = ReadMatch(book, _duo, true);
            }

            private static CaromGoing ReadMatch(CaromBook book, CaromMatchData data, bool isDuo)
            {
                try
                {
                    return data.Read(isDuo);
                }
                catch (FormatException exception)
                {
                    CatLog.Warn("옆 당구대에서 하던 판을 읽지 못해 그 판만 버린다: " + exception.Message);
                    book._hasLostMatch = true;
                    return null;
                }
            }

            internal static int ReadNumber(int value, int least, int most, int usual, string name)
            {
                if (value >= least && value <= most) return value;
                Warn(name);
                return usual;
            }

            internal static bool ReadFlag(int value, string name) => ReadNumber(value, 0, 1, 0, name) == 1;

            private static void Warn(string name) => CatLog.Warn("carom 섹션에서 쓸 수 없는 값을 처음 값으로 둔다: " + name);
        }

        [Serializable]
        private sealed class GameData
        {
            private const int MissingNumber = int.MinValue;

            [SerializeField] private int[] _beads = Array.Empty<int>();
            [SerializeField] private int _longest = MissingNumber;
            [SerializeField] private int _first = MissingNumber;
            [SerializeField] private int _taught = SaveFlag.Missing;

            public GameData()
            {
            }

            public GameData(GameMarks marks)
            {
                _beads = Array.ConvertAll(marks.Beads, SaveFlag.Write);
                _longest = marks.Longest;
                _first = marks.First;
                _taught = SaveFlag.Write(marks.IsTaught);
            }

            public bool[] ReadBeads()
            {
                if (_beads?.Length != CaromCell.Count) throw new FormatException("구슬의 수가 맞지 않는다");
                return Array.ConvertAll(_beads, bead => SaveFlag.Read(bead, nameof(_beads)));
            }

            public void ReadTo(GameMarks marks, bool[] beads)
            {
                marks.Beads = beads;
                marks.Longest = Data.ReadNumber(_longest, 0, CaromDeal.MostTarget, 0, nameof(_longest));
                marks.First = Data.ReadNumber(_first, 0, CaromMatch.Sides - 1, 0, nameof(_first));
                marks.IsTaught = Data.ReadFlag(_taught, nameof(_taught));
            }
        }
    }
}
