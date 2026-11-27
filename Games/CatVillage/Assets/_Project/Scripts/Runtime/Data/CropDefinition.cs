using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>작물 하나의 정의. id 는 저장 파일에 들어가므로 한번 정하면 바꾸지 않는다.</summary>
    [CreateAssetMenu(fileName = "SO_Crop_New", menuName = "CatGames/CatVillage/Crop Definition")]
    public sealed class CropDefinition : ScriptableObject
    {
        // 물을 준 첫 밤에 닿는 성장일. 이날의 그림은 언제나 새싹이다 (다 자란 것이 아니라면).
        private const int SproutGrowthDays = 1;

        [SerializeField] private string _id;
        [SerializeField, Min(1)] private int _daysToGrow = 1;
        [SerializeField] private ItemDefinition _produce;
        [SerializeField, Min(1)] private int _harvestCount = 1;
        [Tooltip("One tile per CropStage, in order: Seed, Sprout, Growing, Mature.")]
        [SerializeField] private TileBase[] _stageTiles;
        [Tooltip("Seasons in which this crop can be planted, indexed by Season (Spring, Summer, Autumn, Winter).")]
        [SerializeField] private bool[] _growsInSeason = { true, true, true, true };

        public string Id => _id;

        /// <summary>다 자라는 데 걸리는 물 준 날의 수.</summary>
        public int DaysToGrow => _daysToGrow;

        /// <summary>수확하면 가방에 들어오는 아이템.</summary>
        public ItemDefinition Produce => _produce;

        /// <summary>한 번 수확할 때 들어오는 수확물의 수.</summary>
        public int HarvestCount => _harvestCount;

        /// <summary>그 단계의 타일. 배열의 범위 밖이거나 그 자리가 비어 있으면 null.</summary>
        public TileBase GetTileForStage(CropStage stage)
        {
            int index = (int)stage;
            if (_stageTiles == null || index < 0 || index >= _stageTiles.Length)
            {
                return null;
            }

            return _stageTiles[index];
        }

        /// <summary>성장일에 맞는 단계의 타일. GetTileForStage(GetStage(growthDays, DaysToGrow)) 와 같다.</summary>
        public TileBase GetStageTile(int growthDays)
        {
            return GetTileForStage(GetStage(growthDays, _daysToGrow));
        }

        /// <summary>그 계절에 심을 수 있으면 true. 계절이 바뀔 때 덜 자란 채로 남을 수 있는가도 이것이 정한다. 배열에 그 자리가 없으면 false.</summary>
        public bool CanGrowIn(Season season)
        {
            int index = (int)season;
            return _growsInSeason != null && index >= 0 && index < _growsInSeason.Length && _growsInSeason[index];
        }

        /// <summary>성장일과 일수로 그림 단계를 고른다. 순수 함수다.</summary>
        public static CropStage GetStage(int growthDays, int daysToGrow)
        {
            if (growthDays <= 0)
            {
                return CropStage.Seed;
            }

            if (growthDays >= daysToGrow)
            {
                return CropStage.Mature;
            }

            // 일수가 2 인 작물은 여기서 끝나 Growing 을 거치지 않는다.
            if (growthDays == SproutGrowthDays)
            {
                return CropStage.Sprout;
            }

            return CropStage.Growing;
        }
    }
}
