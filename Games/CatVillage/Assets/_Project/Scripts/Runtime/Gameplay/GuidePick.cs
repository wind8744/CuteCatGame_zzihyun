using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>판정의 답 하나: 지금 보일 목표, 센 수, 가리킬 대상 (M10f §3.3).</summary>
    public readonly struct GuidePick
    {
        /// <summary>표의 줄이나 의뢰의 줄이 아니라는 번호.</summary>
        public const int NoIndex = -1;

        public GuidePick(GuideGoalKind goal, int row, int entry, int count, int total, GuideTarget target)
        {
            Goal = goal;
            Row = row;
            Entry = entry;
            Count = count;
            Total = total;
            Target = target;
        }

        /// <summary>보일 것이 없다.</summary>
        public static GuidePick None => new GuidePick(GuideGoalKind.None, NoIndex, NoIndex, 0, 0, GuideTarget.None);

        /// <summary>보일 목표.</summary>
        public GuideGoalKind Goal { get; }

        /// <summary>목표 표의 줄 번호. 표의 줄이 아닌 상태면 NoIndex.</summary>
        public int Row { get; }

        /// <summary>줍고 낚고 씨앗을 살 의뢰의 줄 번호. 그런 목표가 아니거나 가장 싼 씨앗을 살 때면 NoIndex.</summary>
        public int Entry { get; }

        /// <summary>지금까지의 수.</summary>
        public int Count { get; }

        /// <summary>채울 수. 0 이면 세지 않는다.</summary>
        public int Total { get; }

        /// <summary>가리킬 대상.</summary>
        public GuideTarget Target { get; }

        /// <summary>수만 바꾼 같은 답.</summary>
        public GuidePick WithCount(int count, int total)
        {
            return new GuidePick(Goal, Row, Entry, count, total, Target);
        }

        /// <summary>같은 목표면 true. 수와 가리킬 대상은 보지 않는다 (같은 목표 안에서 바뀐다).</summary>
        public bool IsSameGoal(GuidePick other)
        {
            return Goal == other.Goal && Row == other.Row && Entry == other.Entry;
        }
    }
}
