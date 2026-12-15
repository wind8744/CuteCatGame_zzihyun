using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>제1회 골목대장배: 판들의 차례. 에셋 `SO_Cup_Main` 은 빌더가 만든다.</summary>
    public sealed class CupAsset : ScriptableObject
    {
        [SerializeField] private CupRoundAsset[] _rounds = Array.Empty<CupRoundAsset>();

        // 같은 판에서 이만큼 지면 "순한 맛으로 다시" 가 함께 뜬다
        [SerializeField] private int _lossesBeforeGentle = 2;

        public int RoundCount => _rounds.Length;
        public int LossesBeforeGentle => _lossesBeforeGentle;

        public CupRoundAsset GetRound(int index)
        {
            return _rounds[index];
        }
    }
}
