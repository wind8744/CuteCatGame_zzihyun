using System;
using System.Collections.Generic;

namespace CatGames.CatVillage.Core
{
    /// <summary>끝난 하루의 정산 값. 문장이 아니라 값만 담는다.</summary>
    public sealed class DaySummary
    {
        private readonly List<DaySummaryLine> _lines = new List<DaySummaryLine>();

        public DaySummary(int endedDay, int sleptAtMinute, bool wasForced)
        {
            EndedDay = endedDay;
            SleptAtMinute = sleptAtMinute;
            WasForced = wasForced;
        }

        /// <summary>끝난 날짜.</summary>
        public int EndedDay { get; }

        /// <summary>잠든 시각 (자정부터 센 분).</summary>
        public int SleptAtMinute { get; }

        /// <summary>하루의 끝에 닿아 강제로 잠들었으면 true.</summary>
        public bool WasForced { get; }

        /// <summary>다른 시스템이 더한 줄. 더한 순서대로다.</summary>
        public IReadOnlyList<DaySummaryLine> Lines => _lines;

        /// <summary>정산 화면에 보일 줄을 더한다. label 과 value 는 영어와 숫자만 쓴다.</summary>
        public void AddLine(string label, string value)
        {
            if (string.IsNullOrEmpty(label))
            {
                throw new ArgumentException("label 이 비어 있다", nameof(label));
            }

            _lines.Add(new DaySummaryLine(label, value ?? string.Empty));
        }
    }
}
