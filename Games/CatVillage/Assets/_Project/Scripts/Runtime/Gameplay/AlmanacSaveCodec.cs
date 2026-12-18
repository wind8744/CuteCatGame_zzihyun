using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>도감의 장부와 "almanac" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.</summary>
    public static class AlmanacSaveCodec
    {
        /// <summary>지금 쓰는 섹션 버전.</summary>
        public const int CurrentVersion = 2;

        /// <summary>
        /// 받을 자격의 목록이 없던 마지막 섹션 버전 (M11a 까지). 이 버전까지의 저장은 그때의 칸 (IsFirstVersionCell) 으로 다 찼던 분류의 자격을
        /// 읽을 때 한 번 채운다: M11b 가 목장과 요리의 분류에 칸을 더해, 다 채우고 아직 받지 않은 기념 가구가 잠긴 것으로 돌아가지 않게 한다.
        /// </summary>
        public const int LastVersionWithoutEarned = 1;

        // 버전 1 의 저장이 적힌 때 (M11a) 에 아이템의 칸이 있던 분류. 그 기념 가구의 id 로 가리킨다 (자격의 목록에 적히는 글자와 같다).
        private const string FirstVersionTrophyCropsId = "TrophyCrops";
        private const string FirstVersionTrophyFishId = "TrophyFish";
        private const string FirstVersionTrophyForageId = "TrophyForage";
        private const string FirstVersionTrophyRanchId = "TrophyRanch";
        private const string FirstVersionTrophyDishesId = "TrophyDishes";
        private const string FirstVersionTrophyFurnitureId = "TrophyFurniture";

        /// <summary>
        /// 버전 1 의 저장이 적힌 때 (M11a) 에 그 분류의 칸이던 아이템이면 true. 분류는 그 기념 가구의 id 로 가리킨다.
        /// 그런 저장의 분류가 "그때 다 찼는가"는 이 칸들만으로 본다.
        /// 포함 목록이다: 뒤의 빌드가 분류에 더하는 칸은 여기에 없으므로 저절로 "그때는 없던 칸"이다. 칸을 더할 때 이 목록을 고치지 않는다
        /// (M11b 의 가공품 셋과 요리 둘이 그렇게 빠져 있다).
        /// 옛 저장 파일과 맞물린 글자라 바꾸지도 늘리지도 않는다. 모르는 분류, 다른 분류의 칸, null, 빈 글자는 false. 할당이 없다.
        /// </summary>
        public static bool IsFirstVersionCell(string trophyId, string itemId)
        {
            switch (trophyId)
            {
                case FirstVersionTrophyCropsId:
                    switch (itemId)
                    {
                        case "Catnip":
                        case "Carrot":
                        case "Pumpkin":
                        case "Tomato":
                        case "Radish":
                        case "Cabbage":
                            return true;
                        default:
                            return false;
                    }

                case FirstVersionTrophyFishId:
                    switch (itemId)
                    {
                        case "Minnow":
                        case "Carp":
                        case "Catfish":
                        case "Trout":
                        case "Smelt":
                            return true;
                        default:
                            return false;
                    }

                case FirstVersionTrophyForageId:
                    switch (itemId)
                    {
                        case "Dandelion":
                        case "Clover":
                        case "Berry":
                        case "Acorn":
                        case "Mushroom":
                        case "Pinecone":
                            return true;
                        default:
                            return false;
                    }

                case FirstVersionTrophyRanchId:
                    switch (itemId)
                    {
                        case "Egg":
                        case "Milk":
                            return true;
                        default:
                            return false;
                    }

                case FirstVersionTrophyDishesId:
                    switch (itemId)
                    {
                        case "FishSkewer":
                        case "Salad":
                        case "HotPot":
                        case "Pudding":
                        case "CatnipCookie":
                        case "CarrotCake":
                            return true;
                        default:
                            return false;
                    }

                case FirstVersionTrophyFurnitureId:
                    switch (itemId)
                    {
                        case "Chair":
                        case "Table":
                        case "Rug":
                        case "PlantPot":
                        case "CatnipPillow":
                        case "FishTank":
                        case "PumpkinLamp":
                        case "PineTree":
                            return true;
                        default:
                            return false;
                    }

                default:
                    return false;
            }
        }

        /// <summary>장부를 기록한 순서대로 DTO 에 담는다. ledger 가 null 이면 ArgumentNullException.</summary>
        public static AlmanacSaveData Capture(AlmanacLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            int itemCount = ledger.ItemCount;
            var items = new List<string>(itemCount);
            for (int i = 0; i < itemCount; i++)
            {
                items.Add(ledger.GetItemId(i));
            }

            int giftCount = ledger.GiftCount;
            var gifts = new List<AlmanacGiftSaveData>(giftCount);
            for (int i = 0; i < giftCount; i++)
            {
                gifts.Add(new AlmanacGiftSaveData(ledger.GetGiftResidentId(i), ledger.GetGiftItemId(i)));
            }

            int earnedCount = ledger.EarnedCount;
            var earned = new List<string>(earnedCount);
            for (int i = 0; i < earnedCount; i++)
            {
                earned.Add(ledger.GetEarnedId(i));
            }

            return new AlmanacSaveData(items, gifts, earned);
        }

        /// <summary>
        /// 빈 장부에 읽어 넣고 건너뛴 줄의 수를 돌려준다. 칸이 없는 id·쌍과 표에 없는 기념 가구는 건너뛴다 (겹쳐 있어도 줄마다 센다).
        /// ledger 가 null 이면 ArgumentNullException, 이미 기록이 있는 장부면 ArgumentException.
        /// data 가 null 이거나 원소·id 가 비어 있거나 칸이 있는 것이 겹치면 InvalidDataException. 목록이 null 이면 빈 목록으로 읽는다
        /// (버전 1 의 글자에는 자격의 목록이 없다).
        /// 던졌다면 ledger 에 앞의 줄이 들어가 있을 수 있다. 부른 쪽은 그 장부를 버린다.
        /// </summary>
        public static int Restore(AlmanacSaveData data, AlmanacLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (ledger.ItemCount > 0 || ledger.GiftCount > 0 || ledger.EarnedCount > 0)
            {
                throw new ArgumentException("이미 기록이 있는 장부에는 복원하지 않는다", nameof(ledger));
            }

            if (data == null)
            {
                throw new InvalidDataException("almanac 섹션이 비어 있다");
            }

            int skipped = 0;
            List<string> items = data.Items;
            int itemCount = items == null ? 0 : items.Count;
            for (int i = 0; i < itemCount; i++)
            {
                string itemId = items[i];
                if (string.IsNullOrEmpty(itemId))
                {
                    throw new InvalidDataException("almanac 섹션의 " + Text(i) + "번째 아이템에 id 가 없다");
                }

                // 사라진 아이템, 도구, 기념 가구의 줄은 건너뛴다.
                if (!ledger.IsTrackedItem(itemId))
                {
                    skipped++;
                    continue;
                }

                if (!ledger.MarkItem(itemId))
                {
                    throw new InvalidDataException("almanac 섹션에 같은 아이템이 두 번 있다: " + itemId);
                }
            }

            List<AlmanacGiftSaveData> gifts = data.Gifts;
            int giftCount = gifts == null ? 0 : gifts.Count;
            for (int i = 0; i < giftCount; i++)
            {
                AlmanacGiftSaveData gift = gifts[i];
                if (gift == null)
                {
                    throw new InvalidDataException("almanac 섹션의 " + Text(i) + "번째 선물이 비어 있다");
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                string residentId = gift.ResidentId;
                string itemId = gift.ItemId;
                if (string.IsNullOrEmpty(residentId) || string.IsNullOrEmpty(itemId))
                {
                    throw new InvalidDataException("almanac 섹션의 " + Text(i) + "번째 선물에 id 가 없다");
                }

                // 평범한 선물과 사라진 주민의 줄은 건너뛴다.
                if (!ledger.IsTrackedGift(residentId, itemId))
                {
                    skipped++;
                    continue;
                }

                if (!ledger.MarkGift(residentId, itemId))
                {
                    throw new InvalidDataException("almanac 섹션에 같은 선물이 두 번 있다: " + residentId + ", " + itemId);
                }
            }

            List<string> earned = data.Earned;
            int earnedCount = earned == null ? 0 : earned.Count;
            for (int i = 0; i < earnedCount; i++)
            {
                string trophyId = earned[i];
                if (string.IsNullOrEmpty(trophyId))
                {
                    throw new InvalidDataException("almanac 섹션의 " + Text(i) + "번째 자격에 id 가 없다");
                }

                // 사라진 기념 가구의 줄은 건너뛴다.
                if (!ledger.IsTrackedTrophy(trophyId))
                {
                    skipped++;
                    continue;
                }

                if (!ledger.MarkEarned(trophyId))
                {
                    throw new InvalidDataException("almanac 섹션에 같은 자격이 두 번 있다: " + trophyId);
                }
            }

            return skipped;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
