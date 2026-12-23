using System;
using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 오늘의 홀의 목록 (`SO_DailySet_Main`). 놓인 차례가 곧 도는 차례다. 원천은 저장소의 글(Editor/Data/DailyHoles.txt)이고 빌더가 옮겨 담는다: 여기서 고치지 않는다.
    /// </summary>
    public sealed class DailySetAsset : ScriptableObject
    {
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public int Count => _entries.Length;

        /// <summary>그날(DailyCalendar.DayOf)의 변형. 바탕 홀은 HoleShelf 에서 꺼내 Apply 에 넣는다.</summary>
        public HoleVariant VariantOf(int day)
        {
            return GetVariant(DailyCalendar.IndexOf(day, Count));
        }

        public HoleVariant GetVariant(int index)
        {
            Entry entry = _entries[index];
            return new HoleVariant(entry.Number, entry.IsFlipped, entry.TeeX, entry.TeeY, entry.CupX, entry.CupY, entry.Par);
        }

        [Serializable]
        private struct Entry
        {
            [SerializeField] private int _number;
            [SerializeField] private bool _isFlipped;
            [SerializeField] private double _teeX;
            [SerializeField] private double _teeY;
            [SerializeField] private double _cupX;
            [SerializeField] private double _cupY;
            [SerializeField] private int _par;

            public int Number => _number;
            public bool IsFlipped => _isFlipped;
            public double TeeX => _teeX;
            public double TeeY => _teeY;
            public double CupX => _cupX;
            public double CupY => _cupY;
            public int Par => _par;
        }
    }
}
