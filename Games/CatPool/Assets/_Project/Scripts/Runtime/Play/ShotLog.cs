using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.Core.Save;

namespace CatGames.CatPool.Play
{
    /// <summary>저장 섹션 `shots`: 사람이 친 샷의 기록. 게임 저장이 아니라 제 폴더에 둔다 (GameServices). 오래된 것부터 버린다.</summary>
    public sealed class ShotLog : ISaveable
    {
        public const string SectionId = "shots";
        public const int Version = 1;
        public const int Most = 600;

        private readonly SaveSystem _store;
        private readonly List<ShotNote> _notes = new List<ShotNote>(Most);

        /// <summary>store 에 자신을 등록한다. 등록이 저장된 기록을 되찾는다.</summary>
        public ShotLog(SaveSystem store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            store.Register(this);
        }

        public string SaveId => SectionId;
        public int SaveVersion => Version;
        public IReadOnlyList<ShotNote> Notes => _notes;

        public void Add(ShotNote note)
        {
            if (_notes.Count >= Most) _notes.RemoveAt(0);
            _notes.Add(note);
        }

        /// <summary>마지막 샷 뒤에 고른 자리를 적는다.</summary>
        public void AddSeat(int pocket)
        {
            if (_notes.Count > 0) _notes[_notes.Count - 1] = _notes[_notes.Count - 1].SeatedAt(pocket);
        }

        public void Save()
        {
            _store.Save();
        }

        public string CaptureState()
        {
            return _notes.Count == 0 ? null : JsonUtility.ToJson(new Data(_notes));
        }

        public void RestoreState(int version, string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data?.Notes == null) throw new FormatException("shots 섹션에 기록의 목록이 없다");
            _notes.Clear();
            _notes.AddRange(data.Notes);
        }

        [Serializable]
        private sealed class Data
        {
            [SerializeField] private List<ShotNote> notes;

            public Data(List<ShotNote> notes)
            {
                this.notes = notes;
            }

            public List<ShotNote> Notes => notes;
        }
    }
}
