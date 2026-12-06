using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>도감의 장부와 "almanac" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.</summary>
    public static class AlmanacSaveCodec
    {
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

            return new AlmanacSaveData(items, gifts);
        }

        /// <summary>
        /// 빈 장부에 읽어 넣고 건너뛴 줄의 수를 돌려준다. 칸이 없는 id·쌍은 건너뛴다 (겹쳐 있어도 줄마다 센다).
        /// ledger 가 null 이면 ArgumentNullException, 이미 기록이 있는 장부면 ArgumentException.
        /// data 가 null 이거나 원소·id 가 비어 있거나 칸이 있는 것이 겹치면 InvalidDataException. 두 목록이 null 이면 빈 목록으로 읽는다.
        /// 던졌다면 ledger 에 앞의 줄이 들어가 있을 수 있다. 부른 쪽은 그 장부를 버린다.
        /// </summary>
        public static int Restore(AlmanacSaveData data, AlmanacLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (ledger.ItemCount > 0 || ledger.GiftCount > 0)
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

            return skipped;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
