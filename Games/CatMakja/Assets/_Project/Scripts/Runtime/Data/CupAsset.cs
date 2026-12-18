using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>판들의 묶음: 제1회 골목대장배(`SO_Cup_Main`)와 매운맛 리그(`SO_Cup_League`). 에셋은 빌더가 만든다.</summary>
    public sealed class CupAsset : ScriptableObject
    {
        [SerializeField] private CupRoundAsset[] _rounds = Array.Empty<CupRoundAsset>();

        // 같은 판에서 이만큼 지면 "순한 맛으로 다시" 가 함께 뜬다. 0 이면 뜨지 않는다 (매운맛 리그).
        [SerializeField] private int _lossesBeforeGentle = 2;

        // 앞의 판을 이기지 않아도 어느 판이나 할 수 있는가 (매운맛 리그)
        [SerializeField] private bool _isFreeOrder;

        // 마지막 판을 처음 이기면 시상식이 열리는가 (골목대장배)
        [SerializeField] private bool _hasCeremony = true;

        public int RoundCount => _rounds.Length;
        public int LossesBeforeGentle => _lossesBeforeGentle;
        public bool IsFreeOrder => _isFreeOrder;
        public bool HasCeremony => _hasCeremony;

        public CupRoundAsset GetRound(int index)
        {
            return _rounds[index];
        }
    }
}
