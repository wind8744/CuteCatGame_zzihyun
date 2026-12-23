using System;
using UnityEngine;

namespace CatGames.CatGolf.Proto
{
    /// <summary>임시 판의 아홉 홀 (S1b). 홀의 글은 `ProtoSceneBuilder` 가 저장소의 글에서 옮겨 담는다. 정식 홀 에셋은 S2b 에서 만든다.</summary>
    public sealed class ProtoHolesAsset : ScriptableObject
    {
        [SerializeField] private Entry[] _holes = Array.Empty<Entry>();

        public int Count => _holes.Length;

        public Entry this[int index] => _holes[index];

        /// <summary>홀 하나: 번호, 글, 흰 점을 끝까지 보이는가 (가르치는 홀).</summary>
        [Serializable]
        public struct Entry
        {
            [SerializeField] private int _number;
            [SerializeField] private bool _showsWholePath;
            [TextArea(3, 20)]
            [SerializeField] private string _text;

            public int Number => _number;
            public bool ShowsWholePath => _showsWholePath;
            public string Text => _text;
        }
    }
}
