using System;
using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 공방의 표: 설비의 목록. 설비의 순서가 번호다 (저장은 번호가 아니라 설비의 id 로 가리킨다).
    /// 공방의 끝 단계와 단계마다의 값은 ExpansionSettings 에 있다. 읽기만 하고 아무것도 바꾸지 않는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_AtelierSettings_New", menuName = "CatGames/CatVillage/Atelier Settings")]
    public sealed class AtelierSettings : ScriptableObject
    {
        [Tooltip("Stations of the workshop. The order is the station index.")]
        [SerializeField] private StationDefinition[] _stations = new StationDefinition[0];

        /// <summary>설비의 수.</summary>
        public int StationCount => _stations.Length;

        /// <summary>index 번째 설비. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public StationDefinition GetStation(int index)
        {
            if (index < 0 || index >= _stations.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _stations[index];
        }
    }
}
