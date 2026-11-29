using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 목장의 장부와 "ranch" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 동물이 몇인지는 받은 장부에게 묻는다 (에셋을 모른다).
    /// </summary>
    public static class RanchSaveCodec
    {
        /// <summary>모든 동물을 번호 순서로 담는다.</summary>
        public static RanchSaveData Capture(RanchLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            int count = ledger.AnimalCount;
            var animals = new List<RanchAnimalSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                animals.Add(new RanchAnimalSaveData(
                    ledger.GetTendedDay(i), ledger.GetReadyDay(i), ledger.GetCollectedDay(i)));
            }

            return new RanchSaveData(animals);
        }

        /// <summary>
        /// target 은 방금 만든 빈 장부다. 건너뛴 기록의 수를 돌려준다.
        /// 넣기 전에 전부 검증한다. 던졌다면 target 을 건드리지 않은 것이다.
        /// </summary>
        public static int Restore(RanchSaveData data, RanchLedger target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (data == null)
            {
                throw new InvalidDataException("ranch 섹션이 비어 있다");
            }

            // 목록이 없는 것은 빈 목록으로 본다.
            List<RanchAnimalSaveData> animals = data.Animals;
            int count = animals == null ? 0 : animals.Count;
            Validate(animals, count);

            // 동물이 줄었으면 남는 기록을 버린다. 늘었으면 새 동물은 빈 채로 남는다.
            int restored = Math.Min(count, target.AnimalCount);
            for (int i = 0; i < restored; i++)
            {
                RanchAnimalSaveData saved = animals[i];
                target.Set(i, saved.TendedDay, saved.ReadyDay, saved.CollectedDay);
            }

            return count - restored;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(List<RanchAnimalSaveData> animals, int count)
        {
            for (int i = 0; i < count; i++)
            {
                RanchAnimalSaveData saved = animals[i];
                if (saved == null)
                {
                    throw new InvalidDataException("ranch 섹션의 기록이 비어 있다: 기록 " + Text(i));
                }

                if (saved.TendedDay < 0 || saved.ReadyDay < 0 || saved.CollectedDay < 0)
                {
                    string days = Text(saved.TendedDay) + ", " + Text(saved.ReadyDay) + ", " + Text(saved.CollectedDay);
                    throw new InvalidDataException("ranch 섹션의 날짜가 음수다: 기록 " + Text(i) + ", 값 " + days);
                }
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
