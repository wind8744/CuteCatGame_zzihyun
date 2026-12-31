using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 저장 섹션 `match`: 하던 판 하나 (허브 §17). 언제나 판 전체를 새로 적어서 앞의 판이 섞일 데가 없다. 공의 자리는 비트 그대로 적는다:
    /// 되살린 판의 지문이 같아야 상대가 똑같이 생각한다. 저장은 부르는 쪽이 한다.
    /// </summary>
    public sealed class MatchBook : ISaveable
    {
        public const string SectionId = "match";
        public const int Version = 1;

        private readonly List<Footprint> _prints = new List<Footprint>();

        /// <summary>saves 에 자신을 등록한다. 등록이 저장된 판을 되찾는다.</summary>
        public MatchBook(SaveSystem saves)
        {
            if (saves == null) throw new ArgumentNullException(nameof(saves));
            saves.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;

        /// <summary>하던 판이 있다. 끝났지만 아직 결과를 다 보지 않은 판도 그렇다.</summary>
        public bool HasMatch => State != null;

        /// <summary>하던 판의 시각. 없으면 NightHours.None 이다.</summary>
        public int Hour { get; private set; }

        /// <summary>하던 판. 없으면 null 이다. 고치지 않는다.</summary>
        public MatchState State { get; private set; }

        /// <summary>이 판에서 내가 흰 공까지 뛰어나가며 남긴 발자국. 남긴 차례다.</summary>
        public IReadOnlyList<Footprint> Prints => _prints;

        /// <summary>상대가 진심인 판이다 (허브 §8.3).</summary>
        public bool IsHard { get; private set; }

        /// <summary>이 판에서 내가 한 샷이라도 쳤다.</summary>
        public bool HasShot { get; private set; }

        /// <summary>이 판을 이겨 밤이 다음 시각으로 갔다. 이미 지난 시각을 다시 이긴 판은 아니다.</summary>
        public bool HasMoved { get; private set; }

        /// <summary>아직 끝나지 않은 판을 하고 있다.</summary>
        public bool IsUnfinished => HasMatch && State.Phase != MatchPhase.Over;

        /// <summary>새 판을 적는다. 앞의 판은 남지 않는다.</summary>
        public void Begin(int hour, PoolMatch match, bool isHard = false)
        {
            if (NightHours.IndexOf(hour) < 0) throw new ArgumentOutOfRangeException(nameof(hour), hour, "이 밤에 없는 시각이다");
            Clear();
            Hour = hour;
            IsHard = isHard;
            State = new MatchState(match.Balls.Count);
            match.WriteTo(State);
        }

        /// <summary>적고 있는 판이 나아갔다.</summary>
        public void Write(PoolMatch match)
        {
            if (State == null) throw new InvalidOperationException("적고 있는 판이 없다");
            match.WriteTo(State);
        }

        /// <summary>내가 한 번 쳤다. 그때 뛰어나간 길을 보탠다.</summary>
        public void AddPrints(IReadOnlyList<Footprint> prints)
        {
            HasShot = true;
            _prints.AddRange(prints);
            if (_prints.Count > FootprintCode.Most) _prints.RemoveRange(0, _prints.Count - FootprintCode.Most);
        }

        /// <summary>끝난 이 판으로 밤이 나아갔다고 적는다. 껐다 켜서 결과를 다시 볼 때에도 안다.</summary>
        public void MarkMoved()
        {
            HasMoved = true;
        }

        public void Clear()
        {
            Hour = NightHours.None;
            State = null;
            IsHard = false;
            HasShot = false;
            HasMoved = false;
            _prints.Clear();
        }

        // null 을 주면 앞의 섹션이 그대로 남는다. 판이 없는 것도 적는다.
        public string CaptureState()
        {
            return JsonUtility.ToJson(new MatchData(Hour, State, IsHard, HasShot, HasMoved, _prints));
        }

        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<MatchData>(json);
            if (data == null) throw new FormatException("match 섹션이 비었다");
            int hour = data.ReadHour();
            MatchState state = hour == NightHours.None ? null : data.ReadState();
            List<Footprint> prints = data.ReadPrints();
            bool isHard = data.ReadHard();
            bool hasShot = data.ReadShot(prints.Count > 0);
            bool hasMoved = data.ReadMoved();
            Hour = hour;
            State = state;
            IsHard = isHard;
            HasShot = hasShot;
            HasMoved = hasMoved;
            _prints.Clear();
            _prints.AddRange(prints);
        }
    }
}
