using System;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `duo`: 둘이서 하던 판 하나와, 다음에 먼저 칠 편 (허브 §10.3, §17). 밤의 진행과 하던 밤 판 (NightBook, MatchBook) 은 여기서 건드리지 않고, 거기서도 여기를 건드리지 않는다.
    /// 이 섹션이 없는 옛 저장은 둘이서 친 적이 없는 저장이다. 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class DuoBook : ISaveable
    {
        public const string SectionId = "duo";
        public const int Version = 1;

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 판을 되찾는다.</summary>
        public DuoBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>하던 판이 있다. 끝났지만 아직 결과를 다 보지 않은 판도 그렇다.</summary>
        public bool HasMatch => State != null;

        /// <summary>아직 끝나지 않은 판을 하고 있다.</summary>
        public bool IsUnfinished => HasMatch && State.Phase != MatchPhase.Over;

        /// <summary>하던 판의 시각. 없으면 NightHours.None 이다.</summary>
        public int Hour { get; private set; }

        /// <summary>하던 판. 없으면 null 이다. 고치지 않는다.</summary>
        public MatchState State { get; private set; }

        /// <summary>다음 판을 먼저 칠 편: 지난 판을 진 쪽 (허브 §6). 첫 판은 주황 점이다.</summary>
        public int First { get; private set; }

        /// <summary>그 판이 화면에 떠 있다. 이대로 앱이 꺼지면 다음에 켤 때 밤의 판이 아니라 이 판부터 잇는다.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>새 판을 적는다. 앞의 판은 남지 않는다.</summary>
        public void Begin(int hour, PoolMatch match)
        {
            if (NightHours.IndexOf(hour) < 0) throw new ArgumentOutOfRangeException(nameof(hour), hour, "이 밤에 없는 시각이다");
            Hour = hour;
            State = new MatchState(match.Balls.Count);
            match.WriteTo(State);
            IsOpen = true;
        }

        /// <summary>적고 있는 판이 나아갔다.</summary>
        public void Write(PoolMatch match)
        {
            if (State == null) throw new InvalidOperationException("적고 있는 판이 없다");
            match.WriteTo(State);
            if (match.Phase == MatchPhase.Over) First = 1 - match.Winner;
        }

        /// <summary>적어 둔 판을 다시 화면에 띄웠다.</summary>
        public void Reopen()
        {
            IsOpen = HasMatch;
        }

        /// <summary>판을 떠난다. 끝난 판이면 치우고, 하던 판이면 이어 할 수 있게 둔다.</summary>
        public void Leave()
        {
            IsOpen = false;
            if (HasMatch && !IsUnfinished) Clear();
        }

        public void Clear()
        {
            Hour = NightHours.None;
            State = null;
            IsOpen = false;
        }

        // null 을 주면 앞의 섹션이 그대로 남는다. 판이 없는 것도 적는다.
        public string CaptureState()
        {
            return JsonUtility.ToJson(new Data(First, IsOpen, new MatchData(Hour, State, false, State != null && State.ShotCount > 0, false, Array.Empty<Footprint>())));
        }

        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null) throw new FormatException("duo 섹션이 비었다");
            int first = data.ReadFirst();
            bool isOpen = data.ReadOpen();
            int hour = data.Match.ReadHour();
            MatchState state = hour == NightHours.None ? null : data.Match.ReadState();
            First = first;
            Hour = hour;
            State = state;
            IsOpen = isOpen && state != null;
        }

        // 필드 이름이 저장 파일의 키다. 바꾸지 않는다. 처음 값은 빠진 키를 알아보게 한다.
        [Serializable]
        private sealed class Data
        {
            [SerializeField] private int _first = int.MinValue;
            [SerializeField] private int _open = SaveFlag.Missing;
            [SerializeField] private MatchData _match = new MatchData();

            public Data()
            {
            }

            public Data(int first, bool isOpen, MatchData match)
            {
                _first = first;
                _open = SaveFlag.Write(isOpen);
                _match = match;
            }

            public MatchData Match => _match;

            public int ReadFirst()
            {
                return _first >= 0 && _first < PoolMatch.Sides ? _first : throw new FormatException("먼저 칠 편이 아니다: " + _first);
            }

            public bool ReadOpen() => SaveFlag.Read(_open, nameof(_open));
        }
    }
}
