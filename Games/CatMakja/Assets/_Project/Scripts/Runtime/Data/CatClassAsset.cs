using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>체급 하나: 몸무게와 걷는 속도 (허브 §7.2). 에셋 `SO_CatClass_<이름>`.</summary>
    [CreateAssetMenu(menuName = "CatMakja/CatClass", fileName = "SO_CatClass_New")]
    public sealed class CatClassAsset : ScriptableObject
    {
        [SerializeField] private string _className;
        [SerializeField] private float _weight = 1f;
        [SerializeField] private float _speedScale = 1f;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public CatSpec ToSim()
        {
            return new CatSpec { Name = _className, Weight = _weight, SpeedScale = _speedScale };
        }
    }
}
