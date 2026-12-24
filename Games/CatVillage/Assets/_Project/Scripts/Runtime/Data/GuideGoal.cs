using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>안내의 목표 표의 한 줄 (M10f §3.3). 표의 순서가 곧 보이는 차례다.</summary>
    [Serializable]
    public sealed class GuideGoal
    {
        /// <summary>끝의 인사를 보였다고 저장에 적는 id. 표의 줄이 쓸 수 없다.</summary>
        public const string FarewellId = "farewell";

        /// <summary>안내가 생기기 전부터 지내던 사람이라 의뢰를 아는 것으로 친다고 "끝낸 목표" 목록에 적는 id. 표의 줄이 쓸 수 없고, 저장에 남으므로 바꾸지 않는다.</summary>
        public const string QuestKnownId = "questKnown";

        /// <summary>
        /// 게시판을 봤다고 "끝낸 목표" 목록에 적는 id. 게시판을 여는 순간 적으므로 표에서 게시판의 목표를 빼도 남는다 (출하 상자의 규칙이 읽는다).
        /// 표에 게시판의 목표가 있으면 그 줄의 id 도 이것이다. 저장에 남으므로 바꾸지 않는다.
        /// </summary>
        public const string BoardSeenId = "seeBoard";

        /// <summary>동작 버튼을 한 번 눌러 봤다고 저장의 "본 한 줄" 목록에 적는 id. 첫 만남의 한 줄이 쓸 수 없고, 저장에 남으므로 바꾸지 않는다.</summary>
        public const string PressedLineId = "press";

        /// <summary>한 번 걸어 봤다고 저장의 "본 한 줄" 목록에 적는 id. PressedLineId 와 같은 조건이다.</summary>
        public const string WalkedLineId = "walk";

        [Tooltip("Written to the save when the goal is finished. Never change it once released.")]
        [SerializeField] private string _id;
        [SerializeField] private GuideGoalKind _kind;
        [Tooltip("Only Plant uses this: how many cells to plant.")]
        [SerializeField, Min(0)] private int _count;
        [Tooltip("Once reached it is saved and never shown again. Off: judged from the current state every time.")]
        [SerializeField] private bool _isOneTime;
        [Tooltip("Skipped when the guide is first turned on after the first day of an existing save.")]
        [SerializeField] private bool _isOpening;
        [Tooltip("Picture on the goal plate: the action button's picture for this job.")]
        [SerializeField] private ActionKind _picture;
        [Tooltip("Not asked before this day. Doing it earlier still counts.")]
        [SerializeField, Min(0)] private int _fromDay;
        [Tooltip("Not asked after this day: the row passes as if finished. 0: no last day.")]
        [SerializeField, Min(0)] private int _toDay;

        public GuideGoal()
        {
        }

        public GuideGoal(string id, GuideGoalKind kind, int count, bool isOneTime, bool isOpening, ActionKind picture, int fromDay = 0, int toDay = 0)
        {
            _id = id;
            _kind = kind;
            _count = count;
            _isOneTime = isOneTime;
            _isOpening = isOpening;
            _picture = picture;
            _fromDay = fromDay;
            _toDay = toDay;
        }

        /// <summary>저장에 남는 문자열 id. 표 안에서 겹치지 않는다.</summary>
        public string Id => _id;

        /// <summary>무엇을 보고 판정하는지.</summary>
        public GuideGoalKind Kind => _kind;

        /// <summary>채울 수. 지금은 심기만 쓴다 (다른 목표의 수는 밭과 의뢰에서 온다).</summary>
        public int Count => _count;

        /// <summary>한 번 이루면 저장해 다시 나오지 않는 줄이면 true. 아니면 늘 다시 판정한다.</summary>
        public bool IsOneTime => _isOneTime;

        /// <summary>처음 며칠의 줄이면 true. 지내던 저장에서 안내를 처음 켜면 끝난 것으로 친다.</summary>
        public bool IsOpening => _isOpening;

        /// <summary>목표 판의 그림.</summary>
        public ActionKind Picture => _picture;

        /// <summary>이 날부터 시킨다. 먼저 한 사람의 것은 그대로 이룬 것으로 친다.</summary>
        public int FromDay => _fromDay;

        /// <summary>이 날까지만 시킨다. 못 했으면 도장 없이 지나간다. 0 이면 끝나는 날이 없다.</summary>
        public int ToDay => _toDay;
    }
}
