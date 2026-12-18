using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 공방의 설비 하나: 넣는 재료, 나오는 가공품, 걸리는 밤의 수, 공방의 단계마다의 칸의 수, 일꾼이 맡는가.
    /// 설비 하나에 레시피 하나다 (고르는 창이 없다). id 는 저장 파일에 들어가므로 한번 정하면 바꾸지 않는다. 자리는 여기에 없다 (AtelierSettings).
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Station_New", menuName = "CatGames/CatVillage/Station Definition")]
    public sealed class StationDefinition : ScriptableObject
    {
        // 공방을 짓지 않은 단계. 어느 설비도 칸이 없다.
        private const int BaseLevel = 0;

        [SerializeField] private string _id;
        [Tooltip("Picture of the station standing in the world. Its feet are the pivot.")]
        [SerializeField] private Sprite _sprite;
        [Tooltip("Item put into this station. One per slot.")]
        [SerializeField] private ItemDefinition _ingredient;
        [Tooltip("Item this station turns the ingredient into. One per slot.")]
        [SerializeField] private ItemDefinition _product;
        [Tooltip("Nights from loading until the product is ready.")]
        [SerializeField, Min(1)] private int _nights = 1;
        [Tooltip("Slots at workshop level 1, 2, ... in this order. 0 means the station is not there yet at that level.")]
        [SerializeField] private int[] _slotCounts = new int[0];
        [Tooltip("Whether the workshop worker tends this station (takes out and loads). Stations left to the player are never touched by the worker.")]
        [SerializeField] private bool _workerLoads;

        public string Id => _id;

        /// <summary>월드에 선 설비의 그림 (피벗이 발이다).</summary>
        public Sprite Sprite => _sprite;

        /// <summary>넣는 재료. 칸 하나에 하나다.</summary>
        public ItemDefinition Ingredient => _ingredient;

        /// <summary>나오는 가공품. 칸 하나에 하나다.</summary>
        public ItemDefinition Product => _product;

        /// <summary>넣은 날부터 다 되는 날까지의 밤의 수 (1 이상).</summary>
        public int Nights => _nights;

        /// <summary>칸의 수가 적힌 단계의 수 (공방의 끝 단계와 같아야 한다. 빌더가 본다).</summary>
        public int SlotLevelCount => _slotCounts.Length;

        /// <summary>공방 일꾼이 맡는 설비면 true (꺼내고 바로 넣는다). false 면 손으로만 쓴다: 일꾼은 넣지도 꺼내지도 않는다.</summary>
        public bool WorkerLoads => _workerLoads;

        /// <summary>공방이 그 단계일 때의 칸의 수. 0 단계 이하는 0 이고, 적힌 단계를 넘으면 마지막으로 적힌 수다.</summary>
        public int GetSlotCount(int level)
        {
            if (level <= BaseLevel || _slotCounts.Length == 0)
            {
                return 0;
            }

            return _slotCounts[Mathf.Min(level, _slotCounts.Length) - 1];
        }
    }
}
