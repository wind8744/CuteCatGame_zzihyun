using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 목장의 장부와 "ranch" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 동물이 몇이고 어느 단계에 오는지는 받은 장부에게 묻는다 (에셋을 모른다).
    /// 버전 2 부터 축사의 단계를 적고 모든 단계의 동물을 적는다. 버전 1 을 읽는 분기는 없다: 단계가 없으면 0 이고 (넓히지 않은 축사),
    /// 그 버전이 적은 세 마리의 기록은 앞의 세 자리 그대로고, 뒤에 붙은 동물은 빈 기록이다. 동물은 끝에만 붙인다.
    /// </summary>
    public static class RanchSaveCodec
    {
        /// <summary>지금 쓰는 "ranch" 섹션의 버전.</summary>
        public const int CurrentVersion = 2;

        // 넓히지 않은 축사의 단계.
        private const int BaseLevel = 0;

        /// <summary>모든 단계의 동물을 번호 순서로 담고 축사의 단계를 담는다. 아직 오지 않은 동물은 빈 기록이다.</summary>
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

            return new RanchSaveData(animals, ledger.Level);
        }

        /// <summary>
        /// target 은 방금 만든 빈 장부다 (0 단계). 건너뛴 기록의 수를 돌려준다. 단계를 고친 것은 세지 않는다 (target.Level 과 data.Level 을 견주면 안다).
        /// 넣기 전에 전부 검증한다. 던졌다면 target 을 건드리지 않은 것이다.
        /// 저장된 단계가 끝 단계를 넘으면 끝 단계로 자른다. 저장된 단계보다 뒤에 오는 동물에게 빈 기록이 아닌 것이 있으면
        /// 축사의 단계를 그 동물에 맞춰 올린다 (있던 동물의 돌봄과 산출물을 버리지 않는다).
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
            Validate(animals, count, data.Level);

            target.SetLevel(Math.Min(data.Level, target.MaxLevel));

            // 동물이 줄었으면 남는 기록을 버린다. 늘었으면 새 동물은 빈 채로 남는다.
            int restored = Math.Min(count, target.AnimalCount);
            int skipped = count - restored;
            for (int i = 0; i < restored; i++)
            {
                RanchAnimalSaveData saved = animals[i];
                bool isEmpty = saved.TendedDay == RanchLedger.NoDay && saved.ReadyDay == RanchLedger.NoDay
                    && saved.CollectedDay == RanchLedger.NoDay;
                int required = target.GetAnimalLevel(i);
                if (!isEmpty && required > target.Level)
                {
                    // 어느 단계에도 오지 않는 동물의 기록은 지금 없는 동물의 것이다.
                    if (required > target.MaxLevel)
                    {
                        skipped++;
                        continue;
                    }

                    // 저장된 단계보다 뒤에 오는 동물이다. 기록을 버리지 않고 축사를 그 단계까지 넓힌 것으로 읽는다.
                    target.SetLevel(required);
                }

                target.Set(i, saved.TendedDay, saved.ReadyDay, saved.CollectedDay);
            }

            return skipped;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(List<RanchAnimalSaveData> animals, int count, int level)
        {
            // 끝 단계를 넘는 값은 수치를 줄이면 정상 저장에서도 생기므로 잘라 읽는다. 음수는 이 주인이 쓰지 않는다.
            if (level < BaseLevel)
            {
                throw new InvalidDataException("ranch 섹션의 단계가 음수다: " + Text(level));
            }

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
