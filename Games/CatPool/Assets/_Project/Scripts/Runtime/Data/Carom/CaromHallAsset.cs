using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Data
{
    /// <summary>옆 당구대에 드는 데이터 모두. 에셋 `SO_CaromHall_Main` 하나뿐이고 빌더가 잇는다. 화면은 이것 하나만 안다.</summary>
    [CreateAssetMenu(menuName = "CatPool/CaromHall", fileName = "SO_CaromHall_Main")]
    public sealed class CaromHallAsset : ScriptableObject
    {
        [SerializeField] private CaromTuningAsset _tuning;
        [SerializeField] private CaromTableAsset _table;

        [Tooltip("The normal hand. Every rival's hand is this one, scaled.")]
        [SerializeField] private CaromHandAsset _normalHand;

        [Tooltip("From the easiest to the hardest.")]
        [SerializeField] private CaromRivalAsset[] _rivals = Array.Empty<CaromRivalAsset>();

        [Tooltip("The three of Four, then the three of Three, in the order they are taught.")]
        [SerializeField] private CaromLessonAsset[] _lessons = Array.Empty<CaromLessonAsset>();

        [Tooltip("The seed of the first match right after the lessons: Four, then Three. Measured (M2 5.8), so a new hand finds a shot.")]
        [SerializeField] private int[] _firstSeeds = Array.Empty<int>();

        public CaromTuningAsset Tuning => _tuning;
        public CaromTableAsset Table => _table;

        /// <summary>보통 손. 상대의 배율은 이것에 곱한다.</summary>
        public CaromHandAsset NormalHand => _normalHand;

        /// <summary>쉬운 상대부터다.</summary>
        public IReadOnlyList<CaromRivalAsset> Rivals => _rivals;

        /// <summary>사구 셋, 삼구 셋. 가르치는 차례다.</summary>
        public IReadOnlyList<CaromLessonAsset> Lessons => _lessons;

        /// <summary>그 놀이의 연습에서 바로 이어지는 첫 판의 씨앗.</summary>
        public ulong FirstSeedIn(CaromGame game) => (ulong)_firstSeeds[(int)game];
    }
}
