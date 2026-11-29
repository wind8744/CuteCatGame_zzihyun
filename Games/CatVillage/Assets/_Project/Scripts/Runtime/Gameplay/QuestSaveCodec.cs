using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 의뢰의 진행과 "quest" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 지금 의뢰에 어떤 줄이 있는지는 받은 진행에게 묻는다 (에셋을 모른다).
    /// </summary>
    public static class QuestSaveCodec
    {
        private const int NotFound = -1;

        /// <summary>모든 줄을 의뢰의 순서 그대로 담는다 (낸 수가 0 인 줄도).</summary>
        public static QuestSaveData Capture(QuestProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            int count = progress.EntryCount;
            var itemIds = new List<string>(count);
            var counts = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                itemIds.Add(progress.GetItemId(i));
                counts.Add(progress.GetDelivered(i));
            }

            return new QuestSaveData(itemIds, counts, progress.DeliveredCoins, progress.CompletedDay);
        }

        /// <summary>target 은 방금 만든 진행이다. 고쳐 읽은 값의 수를 돌려준다. 넣기 전에 전부 검증한다: 던졌다면 target 을 건드리지 않은 것이다.</summary>
        public static int Restore(QuestSaveData data, QuestProgress target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (data == null)
            {
                throw new InvalidDataException("quest 섹션이 비어 있다");
            }

            // 목록이 없는 것은 빈 목록으로 본다.
            List<string> itemIds = data.ItemIds;
            List<int> counts = data.Counts;
            int idCount = itemIds == null ? 0 : itemIds.Count;
            int countCount = counts == null ? 0 : counts.Count;
            Validate(data, itemIds, counts, idCount, countCount);

            int repaired = 0;
            for (int i = 0; i < idCount; i++)
            {
                // 의뢰의 표가 바뀌어 사라진 줄의 기록은 버린다.
                int index = target.IndexOf(itemIds[i]);
                if (index == NotFound)
                {
                    repaired++;
                    continue;
                }

                // 필요 수가 줄었으면 낸 수를 새 필요 수로 자른다.
                int delivered = counts[i];
                int required = target.GetRequired(index);
                if (delivered > required)
                {
                    delivered = required;
                    repaired++;
                }

                target.SetDelivered(index, delivered);
            }

            // 재화는 한 번에 내므로 주인이 쓰는 값은 0 이거나 전부다. 그 사이의 값(손으로 고친 저장)은 그대로 읽는다:
            // 다음 납품이 남은 것을 한 번에 낼 수 있을 때 낸다.
            int coins = data.Coins;
            if (coins > target.RequiredCoins)
            {
                coins = target.RequiredCoins;
                repaired++;
            }

            target.SetDeliveredCoins(coins);

            // 완수한 날짜가 있으면 낸 수가 모자라도 완수다. 필요 수가 늘어도 열린 축사는 닫히지 않는다.
            target.SetCompletedDay(data.CompletedDay);
            return repaired;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(QuestSaveData data, List<string> itemIds, List<int> counts, int idCount, int countCount)
        {
            if (idCount != countCount)
            {
                throw new InvalidDataException("quest 섹션의 두 목록의 길이가 다르다: id " + Text(idCount) + ", 수 " + Text(countCount));
            }

            for (int i = 0; i < idCount; i++)
            {
                // 배열의 원소가 글자가 아니었으면 빈 글자가 아니라 null 로 읽힐 수 있다. 둘을 같게 본다.
                if (string.IsNullOrEmpty(itemIds[i]))
                {
                    throw new InvalidDataException("quest 섹션의 줄에 아이템 id 가 없다: 줄 " + Text(i));
                }

                if (counts[i] < 0)
                {
                    throw new InvalidDataException("quest 섹션의 낸 수가 음수다: 줄 " + Text(i) + ", 값 " + Text(counts[i]));
                }

                // 줄은 넷 안팎이라 앞의 것을 전부 다시 훑어도 된다.
                for (int earlier = 0; earlier < i; earlier++)
                {
                    if (string.Equals(itemIds[earlier], itemIds[i], StringComparison.Ordinal))
                    {
                        string lines = Text(earlier) + ", " + Text(i) + ": " + itemIds[i];
                        throw new InvalidDataException("quest 섹션에 같은 아이템의 줄이 둘이다: 줄 " + lines);
                    }
                }
            }

            if (data.Coins < 0)
            {
                throw new InvalidDataException("quest 섹션의 낸 재화가 음수다: " + Text(data.Coins));
            }

            if (data.CompletedDay < 0)
            {
                throw new InvalidDataException("quest 섹션의 완수한 날짜가 음수다: " + Text(data.CompletedDay));
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
