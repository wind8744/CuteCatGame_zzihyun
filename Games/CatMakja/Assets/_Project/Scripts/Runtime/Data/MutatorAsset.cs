using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Data
{
    /// <summary>변형 규칙 하나 (허브 §11.2). 에셋 `SO_Mutator_<이름>`. 뜻은 `MutatorData` 에 적혀 있다.</summary>
    [CreateAssetMenu(menuName = "CatMakja/Mutator", fileName = "SO_Mutator_New")]
    public sealed class MutatorAsset : ScriptableObject
    {
        [SerializeField] private string _mutatorName;
        [SerializeField] private float _launchScale;
        [SerializeField] private int _cucumbersPerSection;
        [SerializeField] private float _cucumberAside;
        [SerializeField] private float _itemRefillSeconds;
        [SerializeField] private float _yarnEverySeconds;
        [SerializeField] private float _yarnRadius;
        [SerializeField] private float _yarnSpeed;
        [SerializeField] private float _yarnPower;
        [SerializeField] private float _yarnLane;

        /// <summary>변형 규칙의 코드 이름. 글의 키에 쓴다.</summary>
        public string MutatorName => _mutatorName;

        /// <summary>맞으면 더 멀리 나는 날인가 (풍선 날).</summary>
        public bool IsBouncy => _launchScale > 1f;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public MutatorData ToSim()
        {
            return new MutatorData
            {
                Name = _mutatorName,
                LaunchScale = _launchScale,
                CucumbersPerSection = _cucumbersPerSection,
                CucumberAside = _cucumberAside,
                ItemRefillSeconds = _itemRefillSeconds,
                YarnEverySeconds = _yarnEverySeconds,
                YarnRadius = _yarnRadius,
                YarnSpeed = _yarnSpeed,
                YarnPower = _yarnPower,
                YarnLane = _yarnLane,
            };
        }
    }
}
