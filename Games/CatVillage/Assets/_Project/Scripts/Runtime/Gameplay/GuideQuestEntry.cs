namespace CatGames.CatVillage.Gameplay
{
    /// <summary>의뢰의 아이템 한 줄에 대해 안내가 아는 사실. GuideController 가 채우고 GuideRules 가 읽는다. 판정할 때마다 새로 만들지 않고 값만 갈아 끼운다.</summary>
    public sealed class GuideQuestEntry
    {
        private readonly int[] _ripening = new int[GuideFacts.PlanDays];

        /// <summary>필요한 수.</summary>
        public int Required { get; set; }

        /// <summary>게시판에 이미 낸 수.</summary>
        public int Delivered { get; set; }

        /// <summary>가방에 든 수.</summary>
        public int InBag { get; set; }

        /// <summary>들에서 얻는 것이면 어디를 가리킬지 (ForageSpot, FishingWater). 작물이면 None 이다.</summary>
        public GuideTarget WildTarget { get; set; }

        /// <summary>들에서 얻는 것을 지금 얻을 수 있으면 true: 채집물은 오늘 나 있고 아직 줍지 않은 자리가 있다, 물고기는 제철이고 낚싯대가 있다.</summary>
        public bool IsFoundNow { get; set; }

        /// <summary>거둘 수 있는 그 작물의 수 (거두면 들어올 아이템의 수).</summary>
        public int Ripe { get; set; }

        /// <summary>자라는 중이고 철이 가기 전에 다 자랄 그 작물의 수 (거두면 들어올 아이템의 수).</summary>
        public int Growing { get; set; }

        /// <summary>오늘 심어 날마다 물을 주면 철이 가기 전에 다 자라면 true.</summary>
        public bool CanRipen { get; set; }

        /// <summary>오늘 심어 날마다 물을 주면 거두기까지의 날의 수. 작물이 아니면 0.</summary>
        public int DaysToGrow { get; set; }

        /// <summary>가방에 든 그 작물의 씨앗.</summary>
        public int Seeds { get; set; }

        /// <summary>지금 가게가 파는 그 씨앗의 값. 팔지 않으면 0.</summary>
        public int SeedPrice { get; set; }

        /// <summary>그 씨앗의 값. 지금 팔지 않아도 (철이 아니어도) 있다. 작물이 아니면 0.</summary>
        public int SeedCost { get; set; }

        /// <summary>가방에 그 아이템이 더 들어가면 true.</summary>
        public bool HasRoom { get; set; }

        /// <summary>가방에 그 씨앗이 더 들어가면 true.</summary>
        public bool HasSeedRoom { get; set; }

        /// <summary>오늘부터 이 아이템을 얻기 시작할 수 있는 날의 수. 적은 것부터 모은다.</summary>
        public int DaysLeft { get; set; }

        /// <summary>아직 내지 않은 수.</summary>
        public int Remaining => Required > Delivered ? Required - Delivered : 0;

        /// <summary>날마다 물을 주면 오늘부터 days 일 뒤에 거둘 그 작물의 수 (0 이면 지금 거둘 것).</summary>
        public int GetRipening(int days)
        {
            return _ripening[days];
        }

        /// <summary>days 일 뒤에 거둘 것을 더한다. 그보다 먼 날은 Growing 에만 든다.</summary>
        public void AddRipening(int days, int count)
        {
            if (days < _ripening.Length)
            {
                _ripening[days] += count;
            }
        }

        /// <summary>날마다 거둘 것을 비운다. 다시 읽기 전에 부른다.</summary>
        public void ClearRipening()
        {
            System.Array.Clear(_ripening, 0, _ripening.Length);
        }
    }
}
