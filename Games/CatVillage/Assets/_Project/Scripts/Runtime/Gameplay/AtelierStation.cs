using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 설비 하나의 규칙: id, 만드는 아이템의 id, 걸리는 밤의 수, 공방의 단계마다의 칸의 수. 만든 뒤에는 바뀌지 않는다.
    /// 엔진과 에셋을 모른다 (주인이 에셋의 값을 베껴 만든다). 설비 하나는 한 가지만 만든다.
    /// </summary>
    public sealed class AtelierStation
    {
        // 공방을 짓지 않은 단계. 어느 설비도 칸이 없다.
        private const int BaseLevel = 0;

        private const int MinNights = 1;

        // 단계마다의 칸의 수. 0 번이 1 단계다. 생성자가 베껴 둔다.
        private readonly int[] _slotCounts;

        /// <summary>
        /// slotCounts: 공방이 1 단계, 2 단계, ... 일 때의 칸의 수 (그 단계에 아직 없는 설비는 0).
        /// id 나 productId 가 비었으면 ArgumentException, slotCounts 가 null 이면 ArgumentNullException,
        /// nights 가 1 보다 작거나 음수인 칸의 수가 있으면 ArgumentOutOfRangeException.
        /// </summary>
        public AtelierStation(string id, string productId, int nights, int[] slotCounts)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("설비의 id 가 비어 있다", nameof(id));
            }

            if (string.IsNullOrEmpty(productId))
            {
                throw new ArgumentException("설비가 만드는 아이템의 id 가 비어 있다", nameof(productId));
            }

            if (nights < MinNights)
            {
                throw new ArgumentOutOfRangeException(nameof(nights));
            }

            if (slotCounts == null)
            {
                throw new ArgumentNullException(nameof(slotCounts));
            }

            for (int i = 0; i < slotCounts.Length; i++)
            {
                if (slotCounts[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(slotCounts));
                }
            }

            Id = id;
            ProductId = productId;
            Nights = nights;
            _slotCounts = (int[])slotCounts.Clone();
        }

        /// <summary>설비의 id. 저장 파일에 들어간다.</summary>
        public string Id { get; }

        /// <summary>이 설비가 만드는 아이템의 id.</summary>
        public string ProductId { get; }

        /// <summary>넣은 날부터 다 되는 날까지의 밤의 수 (1 이상).</summary>
        public int Nights { get; }

        /// <summary>
        /// 공방이 그 단계일 때의 칸의 수. 0 단계 이하는 0 이고 (공방이 없다), 적힌 단계를 넘으면 마지막으로 적힌 수다.
        /// </summary>
        public int GetSlotCount(int level)
        {
            if (level <= BaseLevel || _slotCounts.Length == 0)
            {
                return 0;
            }

            return _slotCounts[Math.Min(level, _slotCounts.Length) - 1];
        }
    }
}
