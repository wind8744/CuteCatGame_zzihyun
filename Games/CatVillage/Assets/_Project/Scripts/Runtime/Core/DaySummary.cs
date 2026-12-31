using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>끝난 하루의 정산 값. 문장이 아니라 값만 담는다. 앱을 꺼 둔 사이의 여러 날을 한데 모을 수도 있다.</summary>
    public sealed class DaySummary
    {
        /// <summary>AddLine 의 줄과 농사의 수 줄이 쓰는 순서.</summary>
        public const int DefaultLineOrder = 0;

        /// <summary>출하와 수입의 줄이 쓰는 순서. 기본 순서의 줄 아래에 온다.</summary>
        public const int EconomyLineOrder = 10;

        // _lineCounts 에서 AddLine 으로 만든 글자 줄의 표시. 수 줄의 수는 언제나 1 이상이다.
        private const int NotCounted = 0;

        // 세 목록은 같은 번호의 줄을 가리킨다: 보이는 줄, 그 줄의 순서, 그 줄의 수.
        private readonly List<DaySummaryLine> _lines = new List<DaySummaryLine>();
        private readonly List<int> _lineOrders = new List<int>();
        private readonly List<int> _lineCounts = new List<int>();

        public DaySummary(int endedDay, int sleptAtMinute, bool wasForced)
            : this(endedDay, sleptAtMinute, wasForced, 0)
        {
        }

        private DaySummary(int endedDay, int sleptAtMinute, bool wasForced, int awayDays)
        {
            EndedDay = endedDay;
            SleptAtMinute = sleptAtMinute;
            WasForced = wasForced;
            AwayDays = awayDays;
        }

        /// <summary>끝난 날짜.</summary>
        public int EndedDay { get; }

        /// <summary>잠든 시각 (자정부터 센 분).</summary>
        public int SleptAtMinute { get; }

        /// <summary>하루의 끝에 닿아 강제로 잠들었으면 true.</summary>
        public bool WasForced { get; }

        /// <summary>앱을 꺼 둔 사이에 넘어간 날의 수. 평소의 하루 정산은 0.</summary>
        public int AwayDays { get; }

        /// <summary>앱을 꺼 둔 사이의 날들을 모은 정산이면 true.</summary>
        public bool IsAway => AwayDays > 0;

        /// <summary>다른 시스템이 더한 줄. 순서 값이 작은 줄이 위에 오고, 같은 순서 값끼리는 더한 순서대로다.</summary>
        public IReadOnlyList<DaySummaryLine> Lines => _lines;

        /// <summary>이 정산에 실린 날들의 끝에 출하로 실제로 는 재화의 합 (M10e S3: 정산 징글은 번 것이 있을 때만). 없으면 0.</summary>
        public int CoinsEarned { get; private set; }

        /// <summary>일꾼이 받는 상자에 새로 가져온 것의 수 (0 이상). 여러 날의 정산이면 모두 합친 것이다.</summary>
        public int ItemsBrought { get; private set; }

        /// <summary>밤사이 받은 선물의 한 줄 (M10h S8). 이미 표에서 꺼낸 글자다. 선물이 없으면 빈 문자열.</summary>
        public string GiftLabel { get; private set; } = string.Empty;

        /// <summary>그 선물의 그림. 선물이 없거나 그림이 없으면 null.</summary>
        public Sprite GiftIcon { get; private set; }

        /// <summary>밤사이 받은 선물이 있으면 true. 줄들 (Lines) 에는 들지 않고, 정산 판이 그림과 함께 제 줄로 보인다.</summary>
        public bool HasGift => GiftLabel.Length > 0;

        /// <summary>
        /// 앱을 꺼 둔 사이에 넘어간 날들을 한데 모으는 정산. endedDay 는 그 가운데 첫날, leftAtMinute 는 자리를 비운 때의 분이다.
        /// WasForced 는 true 다 (집에서 깨어난다). awayDays 가 1 보다 작으면 ArgumentOutOfRangeException.
        /// </summary>
        public static DaySummary CreateAway(int endedDay, int leftAtMinute, int awayDays)
        {
            if (awayDays < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(awayDays));
            }

            return new DaySummary(endedDay, leftAtMinute, true, awayDays);
        }

        /// <summary>번 재화를 더한다 (여러 날을 한 정산에 모을 때 합쳐진다). 줄은 더하지 않는다. 1 보다 작으면 ArgumentOutOfRangeException. 합은 int 의 끝에서 멈춘다.</summary>
        public void AddCoinsEarned(int coins)
        {
            if (coins < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(coins));
            }

            CoinsEarned = (int)Math.Min((long)CoinsEarned + coins, int.MaxValue);
        }

        /// <summary>일꾼이 새로 가져온 것의 수를 적는다. 더하지 않고 바꾼다 (SetCount 처럼 마지막 날의 것이 여러 날의 합이다). 상자가 줄었으면 0 이다.</summary>
        public void SetItemsBrought(int count)
        {
            ItemsBrought = Math.Max(0, count);
        }

        /// <summary>
        /// 밤사이 받은 선물을 적는다: 정산 판이 수 줄들과 떼어 그림 옆의 한 줄로 보인다. 선물은 한 정산에 하나라 다시 부르면 바뀐다.
        /// icon 은 null 이어도 된다 (글만 보인다). label 이 비면 ArgumentException.
        /// </summary>
        public void SetGift(string label, Sprite icon)
        {
            if (string.IsNullOrEmpty(label))
            {
                throw new ArgumentException("label 이 비어 있다", nameof(label));
            }

            GiftLabel = label;
            GiftIcon = icon;
        }

        /// <summary>정산 화면에 보일 글자 줄을 더한다. 순서는 DefaultLineOrder 다. label 과 value 는 영어와 숫자만 쓴다.</summary>
        public void AddLine(string label, string value)
        {
            AddLine(label, value, DefaultLineOrder);
        }

        /// <summary>정산 화면에 보일 글자 줄을 order 의 자리에 더한다. 글자 줄은 합쳐지지 않는다. label 이 비면 ArgumentException.</summary>
        public void AddLine(string label, string value, int order)
        {
            if (string.IsNullOrEmpty(label))
            {
                throw new ArgumentException("label 이 비어 있다", nameof(label));
            }

            // 글자 줄은 합쳐지지 않는다. 같은 라벨로 두 번 부르면 두 줄이다.
            InsertLine(new DaySummaryLine(label, value ?? string.Empty), order, NotCounted);
        }

        /// <summary>
        /// 수를 세는 줄을 더한다. 같은 label 의 수 줄이 이미 있으면 그 줄의 수에 더한다 (여러 날을 한 정산에 모을 때).
        /// order 가 작은 줄이 위에 오고, 같은 order 끼리는 처음 더해진 순서다. label 과 숫자는 영어와 숫자만 쓴다.
        /// </summary>
        public void AddCount(string label, int count, int order)
        {
            if (string.IsNullOrEmpty(label))
            {
                throw new ArgumentException("label 이 비어 있다", nameof(label));
            }

            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lineCounts[i] == NotCounted || !string.Equals(_lines[i].Label, label, StringComparison.Ordinal))
                {
                    continue;
                }

                // 줄의 자리와 순서는 처음 그대로다. 합은 int 의 끝에서 멈춘다.
                int total = (int)Math.Min((long)_lineCounts[i] + count, int.MaxValue);
                _lineCounts[i] = total;
                _lines[i] = new DaySummaryLine(label, CountText(total));
                return;
            }

            InsertLine(new DaySummaryLine(label, CountText(count)), order, count);
        }

        /// <summary>
        /// 지금의 수를 적는 줄을 놓는다. 같은 label 의 수 줄이 이미 있으면 더하지 않고 그 수로 바꾼다 (여러 날을 한 정산에 모을 때 마지막 날의 것이 남는다).
        /// count 가 1 보다 작으면 그 줄을 지운다 (없으면 아무 일도 없다). 쌓이는 수가 아니라 그 아침의 상태를 적을 때 쓴다. label 이 비면 ArgumentException.
        /// </summary>
        public void SetCount(string label, int count, int order)
        {
            if (string.IsNullOrEmpty(label))
            {
                throw new ArgumentException("label 이 비어 있다", nameof(label));
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lineCounts[i] == NotCounted || !string.Equals(_lines[i].Label, label, StringComparison.Ordinal))
                {
                    continue;
                }

                if (count < 1)
                {
                    _lines.RemoveAt(i);
                    _lineOrders.RemoveAt(i);
                    _lineCounts.RemoveAt(i);
                }
                else
                {
                    // 줄의 자리와 순서는 처음 그대로다.
                    _lineCounts[i] = count;
                    _lines[i] = new DaySummaryLine(label, CountText(count));
                }

                return;
            }

            if (count >= 1)
            {
                InsertLine(new DaySummaryLine(label, CountText(count)), order, count);
            }
        }

        // "자기보다 순서가 큰 첫 줄"의 앞에 놓는다. 그래서 목록은 언제나 순서 오름차순이고 같은 순서 안에서는 더한 순서다.
        private void InsertLine(DaySummaryLine line, int order, int count)
        {
            int index = _lines.Count;
            for (int i = 0; i < _lineOrders.Count; i++)
            {
                if (_lineOrders[i] > order)
                {
                    index = i;
                    break;
                }
            }

            _lines.Insert(index, line);
            _lineOrders.Insert(index, order);
            _lineCounts.Insert(index, count);
        }

        private static string CountText(int count)
        {
            return count.ToString(CultureInfo.InvariantCulture);
        }
    }
}
