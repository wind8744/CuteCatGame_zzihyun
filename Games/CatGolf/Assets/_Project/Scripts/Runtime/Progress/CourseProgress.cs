using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.Core.Save;

namespace CatGames.CatGolf.Progress
{
    /// <summary>
    /// 저장 섹션 `course`: 홀마다 가장 적은 타수와 도장과 넘어갔는지, 마지막 홀, 엔딩을 봤는지 (허브 §16.4).
    /// 열린 홀과 얻은 공은 저장하지 않는다: ProgressRules 와 BallRewards 가 Marks 에서 셈한다. 저장은 부르는 쪽(GolfLedger)이 한다.
    /// </summary>
    public sealed class CourseProgress : ISaveable
    {
        public const string SectionId = "course";
        public const int Version = 1;

        /// <summary>아직 아무 홀도 열지 않았다.</summary>
        public const int NoHole = 0;

        private readonly HoleMark[] _marks = new HoleMark[ProgressRules.HoleCount];

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 값을 복원한다.</summary>
        public CourseProgress(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        /// <summary>홀 서른여섯의 기록. 0 번이 홀 1 이다.</summary>
        public IReadOnlyList<HoleMark> Marks => _marks;

        /// <summary>마지막에 연 홀. 없으면 NoHole 이다.</summary>
        public int LastHole { get; private set; }

        public bool IsEndingSeen { get; private set; }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        public HoleMark MarkOf(int number)
        {
            return _marks[IndexOf(number)];
        }

        /// <summary>그 공을 얻었는가.</summary>
        public bool Owns(BallKind ball)
        {
            return BallRewards.Owns(ball, _marks, IsEndingSeen);
        }

        public void SetMark(int number, HoleMark mark)
        {
            _marks[IndexOf(number)] = mark;
        }

        public void SetLastHole(int number)
        {
            LastHole = IndexOf(number) + HoleNumbers.First;
        }

        public void SeeEnding()
        {
            IsEndingSeen = true;
        }

        public string CaptureState()
        {
            var holes = new List<Hole>();
            for (int i = 0; i < _marks.Length; i++)
            {
                if (_marks[i].IsPassed) holes.Add(new Hole(HoleNumbers.First + i, _marks[i]));
            }

            return JsonUtility.ToJson(new Data(holes, LastHole, SaveFlag.Write(IsEndingSeen)));
        }

        // 다 읽고 확인한 뒤에만 옮긴다
        public void RestoreState(int version, string json)
        {
            Data data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.Holes == null) throw new FormatException("course 섹션에 홀의 목록이 없다");
            var marks = new HoleMark[_marks.Length];
            int before = NoHole;
            foreach (Hole hole in data.Holes)
            {
                if (!ProgressRules.IsValid(hole.Number) || hole.Number <= before) throw new FormatException("홀의 번호가 없거나 차례가 어긋났다: " + hole.Number);
                before = hole.Number;
                marks[IndexOf(hole.Number)] = hole.ToMark();
            }

            if (data.Last != NoHole && !ProgressRules.IsValid(data.Last)) throw new FormatException("마지막 홀의 번호가 없는 홀이다: " + data.Last);
            bool isEndingSeen = SaveFlag.Read(data.Ending, "_ending");
            Array.Copy(marks, _marks, marks.Length);
            LastHole = data.Last;
            IsEndingSeen = isEndingSeen;
        }

        private static int IndexOf(int number)
        {
            if (!ProgressRules.IsValid(number)) throw new ArgumentOutOfRangeException(nameof(number), number, "없는 홀이다");
            return number - HoleNumbers.First;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 키가 빠진 글을 알아보게 한다.
        // JsonUtility 는 빠진 목록을 빈 목록으로 채운다. 쓸 수 없는 항목 하나를 처음 값으로 두면 키가 빠졌을 때 그것이 남아 걸린다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<Hole> _holes = new List<Hole> { new Hole() };
            [SerializeField] private int _last = SaveFlag.Missing;
            [SerializeField] private int _ending = SaveFlag.Missing;

            public Data()
            {
            }

            public Data(List<Hole> holes, int last, int ending)
            {
                _holes = holes;
                _last = last;
                _ending = ending;
            }

            public List<Hole> Holes => _holes;
            public int Last => _last;
            public int Ending => _ending;
        }

        [Serializable]
        private sealed class Hole
        {
            [SerializeField] private int _hole = SaveFlag.Missing;
            [SerializeField] private int _best = SaveFlag.Missing;
            [SerializeField] private int _skipped = SaveFlag.Missing;
            [SerializeField] private int _par = SaveFlag.Missing;
            [SerializeField] private int _trick = SaveFlag.Missing;

            public Hole()
            {
            }

            public Hole(int number, HoleMark mark)
            {
                _hole = number;
                _best = mark.BestStrokes;
                _skipped = SaveFlag.Write(mark.IsSkipped);
                _par = SaveFlag.Write(mark.HasPar);
                _trick = SaveFlag.Write(mark.HasTrick);
            }

            public int Number => _hole;

            public HoleMark ToMark()
            {
                if (_best < 0 || _best > HoleMark.MaxStrokes) throw new FormatException("쓸 수 없는 타수다: 홀 " + _hole + " = " + _best);
                var mark = new HoleMark(_best, SaveFlag.Read(_skipped, "_skipped"), SaveFlag.Read(_par, "_par"), SaveFlag.Read(_trick, "_trick"));

                // 넣은 홀은 넘어간 홀이 아니고, 못 넣은 홀에는 도장이 없다
                if (mark.IsHoled == mark.IsSkipped || (!mark.IsHoled && mark.StampCount > 0)) throw new FormatException("맞지 않는 기록이다: 홀 " + _hole);
                return mark;
            }
        }
    }
}
