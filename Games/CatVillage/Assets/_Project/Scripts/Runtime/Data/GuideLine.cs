using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>첫 만남의 한 줄 하나 (M10f §3.4). 여럿이 함께 기다리면 표에서 위의 것이 먼저 뜬다.</summary>
    [Serializable]
    public sealed class GuideLine
    {
        [Tooltip("Written to the save once read, and the last part of the text key. Never change it once released.")]
        [SerializeField] private string _id;
        [SerializeField] private GuideLineKind _kind;

        public GuideLine()
        {
        }

        public GuideLine(string id, GuideLineKind kind)
        {
            _id = id;
            _kind = kind;
        }

        /// <summary>저장에 남는 문자열 id. 글자 키의 끝이기도 하다 (TextKeys.GuideLine).</summary>
        public string Id => _id;

        /// <summary>언제 뜨는가.</summary>
        public GuideLineKind Kind => _kind;
    }
}
