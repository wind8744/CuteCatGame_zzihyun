using System;
using System.Collections.Generic;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Progress
{
    /// <summary>한 홀을 끝내고 (넣거나, 넘어가거나, 엔딩을 보고) 새로 얻은 것 전부. 화면은 이것 하나만 물어보면 된다. 새로 얻은 것이 없으면 목록이 비어 있다.</summary>
    public sealed class HoleNews
    {
        /// <summary>코스를 끝내지 않았다.</summary>
        public const int NoCourse = -1;

        /// <summary>처음 넣었다 (오늘의 홀이면 그날 처음).</summary>
        public bool IsFirstTime { get; internal set; }

        /// <summary>가장 적은 타수를 새로 썼다. 처음 넣은 것도 든다.</summary>
        public bool IsNewBest { get; internal set; }

        /// <summary>새로 찍힌 도장. 전에 받은 것은 들지 않는다. 오늘의 홀에는 없다.</summary>
        public IReadOnlyList<StampKind> Stamps { get; internal set; } = Array.Empty<StampKind>();

        /// <summary>새로 얻은 조문의 번호 (홀의 번호와 같다). 없으면 0 이다.</summary>
        public int Article { get; internal set; }

        /// <summary>앞의 소식 뒤로 새로 얻은 부칙. 물에 빠지거나 8타를 친 것은 그 홀을 끝낼 때 함께 나온다.</summary>
        public IReadOnlyList<RuleExtra> Extras { get; internal set; } = Array.Empty<RuleExtra>();

        /// <summary>새로 얻은 공.</summary>
        public IReadOnlyList<BallKind> Balls { get; internal set; } = Array.Empty<BallKind>();

        /// <summary>방금 끝낸 코스 (0 거실 … 3 골프장). 없으면 NoCourse 다.</summary>
        public int FinishedCourse { get; internal set; } = NoCourse;

        /// <summary>오늘의 홀이 막 열렸다.</summary>
        public bool OpensDaily { get; internal set; }
    }
}
