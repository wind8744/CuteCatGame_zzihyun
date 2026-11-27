using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 재화·출하 상자의 모델과 "economy" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 아이템의 최대 묶음은 델리게이트로 받는다 (에셋을 모른다).
    /// </summary>
    public static class EconomySaveCodec
    {
        /// <summary>재화와, 상자의 항목을 처음 넣은 순서 그대로 담는다.</summary>
        public static EconomySaveData Capture(Wallet wallet, Shipment shipment)
        {
            if (wallet == null)
            {
                throw new ArgumentNullException(nameof(wallet));
            }

            if (shipment == null)
            {
                throw new ArgumentNullException(nameof(shipment));
            }

            int entryCount = shipment.EntryCount;
            var bin = new List<ShipmentEntrySaveData>(entryCount);
            for (int i = 0; i < entryCount; i++)
            {
                bin.Add(new ShipmentEntrySaveData(shipment.GetItemId(i), shipment.GetCount(i)));
            }

            return new EconomySaveData(wallet.Coins, bin);
        }

        /// <summary>
        /// wallet 과 shipment 는 방금 만든 빈 것이다. 검증을 통과한 값만 넣는다. 고치거나 건너뛴 곳의 수를 돌려준다.
        /// maxStackOf 는 아이템 id → 최대 묶음이고, 0 이하면 모르는 아이템이다. 던졌다면 wallet 과 shipment 를 건드리지 않은 것이다.
        /// </summary>
        public static int Restore(EconomySaveData data, Wallet wallet, Shipment shipment, Func<string, int> maxStackOf)
        {
            if (wallet == null)
            {
                throw new ArgumentNullException(nameof(wallet));
            }

            if (shipment == null)
            {
                throw new ArgumentNullException(nameof(shipment));
            }

            if (maxStackOf == null)
            {
                throw new ArgumentNullException(nameof(maxStackOf));
            }

            // 던지는 검사를 전부 먼저 한다. 여기를 지나면 아래에서는 던지지 않는다.
            Validate(data);

            int adjusted = 0;

            // 재화의 상한이 줄었다. 넘치는 만큼 자른다.
            int coins = data.Coins;
            if (coins > wallet.MaxCoins)
            {
                coins = wallet.MaxCoins;
                adjusted++;
            }

            wallet.Set(coins);

            // 수의 위쪽 상한은 없다 (상자는 가방과 달리 묶음에 매이지 않는다). 종류도 가리지 않는다: 수확물도 씨앗도, 값이 없는 아이템도 그대로 둔다.
            List<ShipmentEntrySaveData> bin = data.Bin;
            for (int i = 0; i < bin.Count; i++)
            {
                ShipmentEntrySaveData saved = bin[i];

                // 사라진 아이템의 항목은 건너뛴다.
                if (maxStackOf(saved.ItemId) <= 0)
                {
                    adjusted++;
                    continue;
                }

                shipment.Add(saved.ItemId, saved.Count);
            }

            return adjusted;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(EconomySaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("economy 섹션이 비어 있다");
            }

            // 빈 목록은 정상이다 (빈 상자). 목록의 타입이 어긋난 파일도 빈 목록으로 읽혀 여기를 지난다.
            List<ShipmentEntrySaveData> bin = data.Bin;
            if (bin == null)
            {
                throw new InvalidDataException("economy 섹션에 출하 상자의 목록이 없다");
            }

            if (data.Coins < 0)
            {
                throw new InvalidDataException("economy 섹션의 재화가 음수다: " + Text(data.Coins));
            }

            for (int i = 0; i < bin.Count; i++)
            {
                ShipmentEntrySaveData saved = bin[i];
                if (saved == null)
                {
                    throw new InvalidDataException("economy 섹션의 출하 항목이 비어 있다: 항목 " + Text(i));
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                if (string.IsNullOrEmpty(saved.ItemId))
                {
                    throw new InvalidDataException("economy 섹션의 출하 항목에 아이템이 없다: 항목 " + Text(i) + ", 수 " + Text(saved.Count));
                }

                if (saved.Count < 1)
                {
                    throw new InvalidDataException("economy 섹션의 출하 항목의 수가 1 보다 작다: 항목 " + Text(i) + ", 아이템 " + saved.ItemId + ", 수 " + Text(saved.Count));
                }

                // 주인은 아이템 id 마다 항목 하나만 쓴다. 앞의 항목은 이미 null 과 빈 id 를 지났다.
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(bin[j].ItemId, saved.ItemId, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("economy 섹션에 같은 아이템의 출하 항목이 둘이다: 항목 " + Text(j) + " 와 " + Text(i) + ", 아이템 " + saved.ItemId);
                    }
                }
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
