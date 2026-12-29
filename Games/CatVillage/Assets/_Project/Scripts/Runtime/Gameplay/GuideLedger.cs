using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 장부: 켜짐, 끝낸 목표, 본 한 줄 (M10f §6.3). 이 빌드의 표를 모른다: 모르는 id 도 버리지 않고 순서대로 갖고 있다가 그대로 다시 쓴다.
    /// 한 번도 켜지 않은 장부(HasStarted 가 false)는 저장할 것이 없다.
    /// </summary>
    public sealed class GuideLedger
    {
        private readonly List<string> _goalIds = new List<string>();
        private readonly List<string> _lineIds = new List<string>();

        private bool _hasStarted;
        private bool _isOn;

        /// <summary>한 번이라도 켰으면 true. 이때부터 저장에 섹션이 생기고, 꺼 둔 동안에도 이룬 목표를 적는다.</summary>
        public bool HasStarted => _hasStarted;

        /// <summary>지금 켜져 있으면 true.</summary>
        public bool IsOn => _isOn;

        /// <summary>끝낸 목표의 수.</summary>
        public int GoalCount => _goalIds.Count;

        /// <summary>본 한 줄의 수.</summary>
        public int LineCount => _lineIds.Count;

        /// <summary>켜거나 끈다. 켜면 장부가 시작된다. 시작하지 않은 장부를 끄는 것은 아무 일도 아니다.</summary>
        public void SetOn(bool isOn)
        {
            _hasStarted |= isOn;
            _isOn = isOn;
        }

        /// <summary>꺼진 채로 시작한다 (복원용).</summary>
        public void Start()
        {
            _hasStarted = true;
        }

        /// <summary>끝낸 순서로 index 번째 목표의 id.</summary>
        public string GetGoalId(int index)
        {
            return _goalIds[index];
        }

        /// <summary>본 순서로 index 번째 한 줄의 id.</summary>
        public string GetLineId(int index)
        {
            return _lineIds[index];
        }

        /// <summary>그 목표를 끝냈으면 true. 할당이 없다.</summary>
        public bool HasGoal(string goalId)
        {
            return Contains(_goalIds, goalId);
        }

        /// <summary>그 한 줄을 봤으면 true. 할당이 없다.</summary>
        public bool HasLine(string lineId)
        {
            return Contains(_lineIds, lineId);
        }

        /// <summary>그 목표를 끝낸 것으로 적는다. 새로 적었으면 true. 빈 id 면 ArgumentException.</summary>
        public bool MarkGoal(string goalId)
        {
            return Mark(_goalIds, goalId);
        }

        /// <summary>그 한 줄을 본 것으로 적는다. 새로 적었으면 true. 빈 id 면 ArgumentException.</summary>
        public bool MarkLine(string lineId)
        {
            return Mark(_lineIds, lineId);
        }

        /// <summary>본 한 줄을 전부 잊는다 (껐다 켜면 처음처럼 다시 보인다). 끝낸 목표는 그대로다.</summary>
        public void ForgetLines()
        {
            _lineIds.Clear();
        }

        private static bool Contains(List<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Mark(List<string> ids, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("id 가 비어 있다", nameof(id));
            }

            if (Contains(ids, id))
            {
                return false;
            }

            ids.Add(id);
            return true;
        }
    }
}
