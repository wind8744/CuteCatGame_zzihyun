using UnityEngine;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Data
{
    /// <summary>난이도 하나: 성격 수치에 얹는 값 (허브 §10.2). 에셋 `SO_AiLevel_<이름>`.</summary>
    [CreateAssetMenu(menuName = "CatMakja/AiLevel", fileName = "SO_AiLevel_New")]
    public sealed class AiLevelAsset : ScriptableObject
    {
        [SerializeField] private string _levelName;
        [SerializeField] private float _reactAdd;
        [SerializeField] private float _aimScale = 1f;
        [SerializeField] private float _mistakeScale = 1f;
        [SerializeField] private float _eagerScale = 1f;
        [SerializeField] private float _chargeAdd;

        // 소품과 버릇
        [SerializeField] private float _itemScale;
        [SerializeField] private float _habitScale;
        [SerializeField] private bool _dozes;

        /// <summary>난이도의 코드 이름.</summary>
        public string LevelName => _levelName;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public AiLevel ToSim()
        {
            return new AiLevel
            {
                Name = _levelName,
                ReactAdd = _reactAdd,
                AimScale = _aimScale,
                MistakeScale = _mistakeScale,
                EagerScale = _eagerScale,
                ChargeAdd = _chargeAdd,
                ItemScale = _itemScale,
                HabitScale = _habitScale,
                Dozes = _dozes,
            };
        }
    }
}
