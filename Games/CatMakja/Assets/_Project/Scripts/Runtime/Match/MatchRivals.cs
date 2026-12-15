using System;
using UnityEngine;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Match
{
    /// <summary>내 짝꿍과 상대 둘. 상대의 첫째가 달린다 (허브 §11.1).</summary>
    [Serializable]
    public struct MatchRivals
    {
        [SerializeField] private PersonaAsset _partner;
        [SerializeField] private PersonaAsset _enemyRunner;
        [SerializeField] private PersonaAsset _enemyMate;

        public PersonaAsset Partner => _partner;
        public PersonaAsset EnemyRunner => _enemyRunner;
        public PersonaAsset EnemyMate => _enemyMate;
    }
}
