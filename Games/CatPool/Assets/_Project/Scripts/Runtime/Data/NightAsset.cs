using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatPool.Data
{
    /// <summary>하룻밤의 열 판 (허브 §8.2). 에셋 `SO_Night_Main` 하나뿐이고 빌더가 상대의 글에서 만든다. 9시부터 밤이 가는 차례다.</summary>
    [CreateAssetMenu(menuName = "CatPool/Night", fileName = "SO_Night_New")]
    public sealed class NightAsset : ScriptableObject
    {
        [SerializeField] private RivalAsset[] _rivals = Array.Empty<RivalAsset>();

        public IReadOnlyList<RivalAsset> Rivals => _rivals;

        /// <summary>그 시각의 판. 없으면 false 다.</summary>
        public bool TryGet(int hour, out RivalAsset rival)
        {
            rival = Array.Find(_rivals, candidate => candidate.Hour == hour);
            return rival != null;
        }
    }
}
