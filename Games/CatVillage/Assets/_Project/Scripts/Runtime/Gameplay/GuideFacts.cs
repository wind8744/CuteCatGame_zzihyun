using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 판정이 보는 사실의 묶음 (M10f §3.3). 전부 지금 상태에서 읽은 값이라 어떤 순서로 해도, 꺼 둔 사이에 바뀌어도 같은 답이 나온다.
    /// GuideController 가 채우고 GuideRules 가 읽는다. 하나를 만들어 값만 갈아 끼우므로 판정에 할당이 없다.
    /// </summary>
    public sealed class GuideFacts
    {
        private readonly GuideQuestEntry[] _entries;

        /// <summary>entryCount: 의뢰의 아이템 줄의 수. 음수면 ArgumentOutOfRangeException.</summary>
        public GuideFacts(int entryCount)
        {
            if (entryCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entryCount));
            }

            _entries = new GuideQuestEntry[entryCount];
            for (int i = 0; i < entryCount; i++)
            {
                _entries[i] = new GuideQuestEntry();
            }
        }

        /// <summary>날짜 (1 부터).</summary>
        public int Day { get; set; }

        /// <summary>오늘 비가 내리면 true.</summary>
        public bool IsRaining { get; set; }

        /// <summary>새 게임에 남긴 작물의 수.</summary>
        public int LeftoverTotal { get; set; }

        /// <summary>그 칸에 아직 서 있는 다 자란 그 작물의 수.</summary>
        public int LeftoverRipe { get; set; }

        /// <summary>가방에 남은 작물이 들어가면 true.</summary>
        public bool HasLeftoverRoom { get; set; }

        /// <summary>자라는 중인 작물의 수 (다 자란 것은 빼고).</summary>
        public int GrowingCrops { get; set; }

        /// <summary>자라는 중인 작물 가운데 오늘 마른 것의 수.</summary>
        public int DryCrops { get; set; }

        /// <summary>팔 것이 될 작물의 수: 다 자란 것과, 철이 가기 전에 다 자랄 것.</summary>
        public int PromisingCrops { get; set; }

        /// <summary>자는 집이 있는 지역과 이미 무엇이 자라는 지역의 빈 흙 (맨흙과 갈린 흙). 어차피 날마다 가는 곳이다.</summary>
        public int FreeSoil { get; set; }

        /// <summary>아직 가꾸지 않는 다른 지역의 빈 흙. 여기에 심으면 날마다 한 곳을 더 돌아야 한다.</summary>
        public int SpareSoil { get; set; }

        /// <summary>지금 심을 흙이 고양이가 있는 지역에 있으면 true.</summary>
        public bool IsSoilHere { get; set; }

        /// <summary>그 흙이 아직 가꾸지 않는 지역의 것이면 true. 집의 밭에 다 못 심을 씨앗을 들고 거기 와 있을 때다.</summary>
        public bool IsSpareSoilHere { get; set; }

        /// <summary>고양이가 있는 지역의 마른 작물의 수.</summary>
        public int DryHere { get; set; }

        /// <summary>고양이가 게시판과 가게가 있는 지역에 있으면 true.</summary>
        public bool IsErrandHere { get; set; }

        /// <summary>출하 상자가 고양이가 있는 지역에 있으면 true.</summary>
        public bool IsBoxHere { get; set; }

        /// <summary>가방의 씨앗 가운데 오늘 심으면 철이 가기 전에 다 자랄 것의 수.</summary>
        public int PlantableSeeds { get; set; }

        /// <summary>가방에 든 수확물의 수 (채집물, 물고기, 동물 산물 포함).</summary>
        public int ProduceInBag { get; set; }

        /// <summary>출하 상자에 무엇이든 들어 있으면 true. 내일 아침에 재화가 된다.</summary>
        public bool IsBoxFilled { get; set; }

        /// <summary>게임을 연 뒤 상자에 넣은 적이 있거나 상자가 차 있으면 true.</summary>
        public bool HasShipped { get; set; }

        /// <summary>가방의 빈 칸의 수.</summary>
        public int EmptySlots { get; set; }

        /// <summary>가방에 빈 칸이 있으면 true.</summary>
        public bool HasEmptySlot => EmptySlots > 0;

        /// <summary>상자에 넣어 가방을 비울 수 있으면 true (수확물, 씨앗, 가구가 있다).</summary>
        public bool CanEmptyBag { get; set; }

        /// <summary>낚싯대가 가방에 있으면 true.</summary>
        public bool HasRod { get; set; }

        /// <summary>지금 철에 걸릴 수 있는 물고기가 무엇이든 가방에 들어가면 true. 무엇이 걸릴지는 드리워 봐야 안다.</summary>
        public bool HasFishRoom { get; set; }

        /// <summary>오늘 나 있고 아직 줍지 않은 팔 것의 자리의 수 (모든 지역). 게시판에 다녀온 뒤 다른 지역에 남은 의뢰의 것은 뺀다: 상자가 받지 않는다.</summary>
        public int ForageSpots { get; set; }

        /// <summary>그 가운데 고양이가 있는 지역의 것.</summary>
        public int ForageHere { get; set; }

        /// <summary>가진 재화.</summary>
        public int Coins { get; set; }

        /// <summary>찬 상자와 가방의 수확물 전부의 값. 상자가 남길 의뢰의 것도 들어 있다.</summary>
        public int GoodsCoins { get; set; }

        /// <summary>팔 것이 될 작물 (PromisingCrops) 전부의 값. 의뢰의 것도 들어 있다.</summary>
        public int CropCoins { get; set; }

        /// <summary>다 자란 작물의 칸의 수 (의뢰의 것이 아니어도).</summary>
        public int RipeCrops { get; set; }

        /// <summary>다 자란 작물 가운데 가방에 들어가는 것이 있으면 true.</summary>
        public bool HasHarvestRoom { get; set; }

        /// <summary>가장 싼 씨앗을 오늘 심으면 철이 가기 전에 다 자라면 true.</summary>
        public bool IsCheapestSeedUseful { get; set; }

        /// <summary>가방에 가장 싼 씨앗이 더 들어가면 true.</summary>
        public bool HasCheapestSeedRoom { get; set; }

        /// <summary>가방에 든 가장 싼 씨앗의 수.</summary>
        public int CheapestSeeds { get; set; }

        /// <summary>지금 가게가 파는 가장 싼 씨앗의 값. 파는 것이 없으면 0.</summary>
        public int CheapestSeedPrice { get; set; }

        /// <summary>게임을 연 뒤 씨앗 가게를 열었거나 씨앗을 샀으면 true.</summary>
        public bool HasOpenedShop { get; set; }

        /// <summary>지금 집 밖에 있는 이웃의 수 (모든 지역).</summary>
        public int NeighborsOutdoors { get; set; }

        /// <summary>이웃 누구와든 말한 적이 있으면 true.</summary>
        public bool HasGreeted { get; set; }

        /// <summary>이웃 누구에게든 선물한 적이 있으면 true.</summary>
        public bool HasGifted { get; set; }

        /// <summary>게임을 연 뒤 게시판을 열었으면 true.</summary>
        public bool HasOpenedBoard { get; set; }

        /// <summary>의뢰를 알면 true: 게시판을 연 적이나 낸 적이 있다.</summary>
        public bool IsQuestKnown { get; set; }

        /// <summary>출하 상자가 의뢰의 것을 남기면 true (QuestController.IsKeepingGoods). 의뢰를 안 뒤에도 며칠은 아닐 수 있다.</summary>
        public bool IsBoxKeeping { get; set; }

        /// <summary>
        /// 의뢰의 것을 모아 게시판에 내게 할 때면 true. 상자가 아직 다 가져가는 며칠에는 게시판이 있는 지역에 와 있는 동안만이다: 모은 자리에서 바로 낸다.
        /// 농장에서 모으라 하면 바로 옆의 상자에 그것을 팔라고 하게 된다.
        /// </summary>
        public bool IsCollecting => IsQuestKnown && (IsBoxKeeping || IsErrandHere);

        /// <summary>의뢰를 마쳤으면 true.</summary>
        public bool IsQuestComplete { get; set; }

        /// <summary>의뢰의 아직 내지 않은 재화.</summary>
        public int RemainingQuestCoins { get; set; }

        /// <summary>의뢰의 필요한 재화.</summary>
        public int RequiredQuestCoins { get; set; }

        /// <summary>지금까지 낸 아이템의 수와 재화의 합. 냈는지를 앞뒤로 견주는 데만 쓴다.</summary>
        public int DeliveredTotal { get; set; }

        /// <summary>열린 목장에 가 본 적이 있으면 true.</summary>
        public bool HasVisitedRanch { get; set; }

        /// <summary>목장의 동물을 한 번이라도 돌봤으면 true (일꾼이 돌본 것도).</summary>
        public bool HasTendedAnimal { get; set; }

        /// <summary>지금 있는 동물의 수.</summary>
        public int AnimalCount { get; set; }

        /// <summary>의뢰의 아이템 줄의 수.</summary>
        public int EntryCount => _entries.Length;

        /// <summary>의뢰의 줄의 수: 아이템 줄과, 재화를 바라면 그 한 줄.</summary>
        public int QuestRows => _entries.Length + (RequiredQuestCoins > 0 ? 1 : 0);

        /// <summary>가방의 수확물 가운데 출하 상자가 남기는 수: 의뢰에 아직 모자란 만큼 (결정 201). 상자가 다 가져가는 동안에는 0 이다.</summary>
        public int CountKept()
        {
            return IsBoxKeeping ? CountQuestGoods() : 0;
        }

        /// <summary>가방의 수확물 가운데 게시판에 내러 갈 수.</summary>
        public int CountForBoard()
        {
            return IsCollecting ? CountQuestGoods() : 0;
        }

        /// <summary>가방의 수확물 가운데 이웃에게 줘도 되는 수: 의뢰에 낼 것이 아닌 것. 의뢰를 아직 몰라도 낼 것은 뺀다.</summary>
        public int CountGifts()
        {
            return ProduceInBag - CountQuestGoods();
        }

        /// <summary>의뢰의 아이템 줄이 모두 찼으면 true. 게시판은 그 뒤에야 재화를 받는다 (결정 202).</summary>
        public bool AreItemsDelivered()
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Remaining > 0)
                {
                    return false;
                }
            }

            return true;
        }

        // 가방의 것 가운데 의뢰에 아직 모자란 만큼.
        private int CountQuestGoods()
        {
            int count = 0;
            for (int i = 0; i < _entries.Length; i++)
            {
                count += Math.Min(_entries[i].InBag, _entries[i].Remaining);
            }

            return count;
        }

        /// <summary>의뢰에서 다 낸 줄의 수.</summary>
        public int CountFinishedRows()
        {
            int finished = RequiredQuestCoins > 0 && RemainingQuestCoins < 1 ? 1 : 0;
            for (int i = 0; i < _entries.Length; i++)
            {
                finished += _entries[i].Remaining < 1 ? 1 : 0;
            }

            return finished;
        }

        /// <summary>의뢰의 index 번째 아이템 줄. 돌려준 객체의 값을 그대로 고쳐 쓴다.</summary>
        public GuideQuestEntry GetEntry(int index)
        {
            return _entries[index];
        }
    }
}
