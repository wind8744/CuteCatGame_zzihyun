using System.Collections.Generic;

namespace CatGames.CatPool.Core
{
    /// <summary>앱을 켠 동안만 아는 것. 저장하지 않는다.</summary>
    public sealed class SessionNotes
    {
        /// <summary>저장을 읽다 생긴 일을 이미 말했다. 켠 뒤 한 번만 말한다.</summary>
        public bool IsLoadProblemTold { get; set; }

        /// <summary>하던 판이 지금의 데이터와 맞지 않아 접었고, 아직 말하지 않았다.</summary>
        public bool IsMatchLost { get; set; }

        /// <summary>넘긴 수업의 시각. 이번에 켠 동안에는 다시 묻지 않는다.</summary>
        public ISet<int> PassedLessons { get; } = new HashSet<int>();
    }
}
