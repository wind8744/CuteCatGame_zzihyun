using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 채집 장부와 "forage" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 지금 지도에 그 자리가 있는지는 받은 델리게이트로 묻는다 (에셋을 모른다).
    /// </summary>
    public static class ForageSaveCodec
    {
        /// <summary>모든 기록을 처음 주운 순서 그대로 담는다. 빈 장부는 빈 목록이다.</summary>
        public static ForageSaveData Capture(ForageLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            int count = ledger.Count;
            var spots = new List<ForageSpotSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                Vector2Int cell = ledger.GetCell(i);
                spots.Add(new ForageSpotSaveData(ledger.GetRegionId(i), cell.x, cell.y, ledger.GetPickedDay(i)));
            }

            return new ForageSaveData(spots);
        }

        /// <summary>
        /// target 은 방금 만든 빈 장부다. isSpot: (지역 id, 칸) → 지금 채집 자리인가. 건너뛰거나 옮긴 기록의 수를 돌려준다.
        /// 넣기 전에 전부 검증한다. 던졌다면 target 을 건드리지 않은 것이다.
        /// </summary>
        public static int Restore(ForageSaveData data, ForageLedger target, Func<string, Vector2Int, bool> isSpot)
        {
            return Restore(data, target, isSpot, null);
        }

        /// <summary>
        /// Restore 와 같고, 지금 자리가 아닌 칸의 기록은 버리기 전에 moveSpot 에 묻는다. 예전 지도의 자리면 옮겨 간 자리로 읽는다
        /// (지도를 넓히기 전의 저장, M10b S4g). 옮긴 기록도 고친 기록으로 센다. 옮길 자리에 이미 기록이 있으면 버린다.
        /// moveSpot 이 null 이면 옮기지 않는다.
        /// </summary>
        public static int Restore(ForageSaveData data, ForageLedger target, Func<string, Vector2Int, bool> isSpot, RegionCellMove moveSpot)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (isSpot == null)
            {
                throw new ArgumentNullException(nameof(isSpot));
            }

            if (data == null)
            {
                throw new InvalidDataException("forage 섹션이 비어 있다");
            }

            // 목록이 없는 것은 빈 목록으로 본다. 새 게임의 정상 값이 빈 목록이다.
            List<ForageSpotSaveData> spots = data.Spots;
            int count = spots == null ? 0 : spots.Count;
            Validate(spots, count);

            int skipped = 0;
            for (int i = 0; i < count; i++)
            {
                ForageSpotSaveData saved = spots[i];
                var cell = new Vector2Int(saved.CellX, saved.CellY);

                // 지도가 바뀌어 자리가 아니게 된 칸이나 사라진 지역의 기록은 버린다. 다만 자리가 옮겨 간 칸이면 그 자리로 읽는다.
                if (!isSpot(saved.RegionId, cell))
                {
                    skipped++;
                    if (moveSpot == null
                        || !moveSpot(saved.RegionId, cell, out Vector2Int moved)
                        || !isSpot(saved.RegionId, moved)
                        || target.Contains(saved.RegionId, moved))
                    {
                        continue;
                    }

                    cell = moved;
                }

                target.MarkPicked(saved.RegionId, cell, saved.PickedDay);
            }

            return skipped;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(List<ForageSpotSaveData> spots, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ForageSpotSaveData saved = spots[i];
                if (saved == null)
                {
                    throw new InvalidDataException("forage 섹션의 기록이 비어 있다: 기록 " + Text(i));
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                if (string.IsNullOrEmpty(saved.RegionId))
                {
                    throw new InvalidDataException("forage 섹션의 기록에 지역 id 가 없다: 기록 " + Text(i));
                }

                if (saved.PickedDay < 1)
                {
                    throw new InvalidDataException("forage 섹션의 주운 날짜가 1 보다 작다: 기록 " + Text(i) + ", 값 " + Text(saved.PickedDay));
                }

                // 기록은 여덟 줄 안팎이라 앞의 것을 전부 다시 훑어도 된다.
                for (int earlier = 0; earlier < i; earlier++)
                {
                    ForageSpotSaveData other = spots[earlier];
                    if (other.CellX == saved.CellX && other.CellY == saved.CellY
                        && string.Equals(other.RegionId, saved.RegionId, StringComparison.Ordinal))
                    {
                        string spot = saved.RegionId + " " + Text(saved.CellX) + ", " + Text(saved.CellY);
                        throw new InvalidDataException("forage 섹션에 같은 자리의 기록이 둘이다: 기록 " + Text(earlier) + ", " + Text(i) + ", 자리 " + spot);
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
