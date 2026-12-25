using System.Collections.Generic;
using CatGames.CatMakja.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>방 하나가 낸 알림을 적는다.</summary>
    internal sealed class RoomLog
    {
        public RoomLog(Room room)
        {
            room.Changed += () => Changes++;
            room.Answered += Answers.Add;
            room.MatchStarted += m => Starts.Add(new Start(m));
            room.MatchCanceled += () => Cancels++;
            room.TurnedAway += (reason, build) =>
            {
                Aways.Add(reason);
                AwayBuilds.Add(build);
            };
            room.Closed += Ends.Add;
        }

        public int Changes { get; set; }
        public List<RoomAnswer> Answers { get; } = new List<RoomAnswer>();
        public List<Start> Starts { get; } = new List<Start>();

        /// <summary>열지 못해 거둔 경기의 수.</summary>
        public int Cancels { get; set; }

        public List<RoomEnd> Aways { get; } = new List<RoomEnd>();
        public List<int> AwayBuilds { get; } = new List<int>();
        public List<RoomEnd> Ends { get; } = new List<RoomEnd>();

        /// <summary>시작한 경기의 조건을 그때의 값으로 떠 둔 것 (방의 객체는 그 자리에서 바뀐다).</summary>
        internal readonly struct Start
        {
            public Start(RoomMatch m)
            {
                Number = m.Number;
                Seed = m.Seed;
                Course = m.Course;
                Level = m.Level;
                FirstTeam = m.FirstTeam;
                FirstTurn = m.FirstTurn;
                Delay = m.Delay;
                Series = m.Game + "/" + m.Games + " " + m.Wins(0) + ":" + m.Wins(1) + " 달림 " + m.Runner(0) + "," + m.Runner(1);
                Seats = string.Empty;
                for (int seat = 0; seat < RoomState.SeatCount; seat++)
                {
                    Seats += m.Peer(seat) + "/" + m.Fur(seat) + "/" + m.Mate(seat) + "/" + m.Item(seat) + " ";
                }
            }

            public int Number { get; }
            public uint Seed { get; }
            public int Course { get; }
            public int Level { get; }
            public int FirstTeam { get; }
            public int FirstTurn { get; }
            public int Delay { get; }
            public string Seats { get; }

            /// <summary>시리즈의 자리 (M2 S7a): 몇째 판 / 길이, 승수, 팀마다 달리는 자리.</summary>
            public string Series { get; }

            public override string ToString()
            {
                return "#" + Number + " 씨앗 " + Seed + " 코스 " + Course + " 수준 " + Level + " 먼저 " + FirstTeam + " 턴 " + FirstTurn + " D " + Delay + " 자리 " + Seats + "판 " + Series;
            }
        }
    }
}
