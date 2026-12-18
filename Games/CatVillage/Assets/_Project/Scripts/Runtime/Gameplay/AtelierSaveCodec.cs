using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 장부와 "atelier" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 설비가 무엇이고 무엇을 만드는지는 받은 장부에게 묻는다 (에셋을 모른다).
    /// 던지는 것은 섹션 전체가 뜻이 없을 때뿐이다 (빈 섹션, 음수 단계). 기록 하나가 잘못됐으면 그 기록만 버린다:
    /// 섹션을 통째로 버리면 재화를 치르고 지은 단계와 나머지 칸에 든 것까지 잃고 다음 저장이 그것을 덮어쓴다 (ADR 0002, farm·ranch 와 같은 규칙).
    /// 오늘이 며칠인지는 모른다 (시계는 다른 섹션이다): 너무 먼 "다 되는 날"을 당기는 것은 주인이 날짜를 안 뒤에 한다 (AtelierLedger.PullReadyDays).
    /// </summary>
    public static class AtelierSaveCodec
    {
        /// <summary>지금 쓰는 "atelier" 섹션의 버전.</summary>
        public const int CurrentVersion = 1;

        // 공방을 짓지 않은 단계.
        private const int BaseLevel = 0;

        // 날짜는 1 부터다. 0 은 "없음"이고 차 있는 칸에는 쓰지 않는다.
        private const int FirstDay = 1;

        /// <summary>공방의 단계와 차 있는 칸을 넣은 순서 그대로 담는다. 빈 칸은 담지 않는다.</summary>
        public static AtelierSaveData Capture(AtelierLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            int count = ledger.SlotCount;
            var slots = new List<AtelierSlotSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                slots.Add(new AtelierSlotSaveData(
                    ledger.GetStation(ledger.GetSlotStation(i)).Id, ledger.GetSlotItemId(i), ledger.GetSlotReadyDay(i)));
            }

            return new AtelierSaveData(ledger.Level, slots);
        }

        /// <summary>
        /// target 은 방금 만든 빈 장부다 (0 단계). 버린 기록의 수를 돌려준다. 단계를 고친 것은 세지 않는다 (target.Level 과 data.Level 을 견주면 안다).
        /// 던지는 것은 빈 섹션과 음수 단계뿐이고, 그때는 target 을 건드리지 않은 것이다.
        /// 저장된 단계가 끝 단계를 넘으면 끝 단계로 자른다. 기록의 목록이 없으면 빈 목록이다.
        /// 이 주인이 쓰지 않는 값이 든 기록 (빈 원소, 지금 없는 설비, 그 설비가 만들지 않는 아이템 — 빈 id 와 지금 없는 아이템도 여기에 든다 —,
        /// 1 보다 작은 다 되는 날) 은 그 기록만 버리고 센다. 단계와 나머지 기록은 그대로다.
        /// 설비의 칸의 수보다 많은 기록은 버리지 않는다 (꺼낼 수 있고, 줄 때까지 새로 넣지 못한다). 기록 때문에 단계를 올리지도 않는다.
        /// </summary>
        public static int Restore(AtelierSaveData data, AtelierLedger target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (data == null)
            {
                throw new InvalidDataException("atelier 섹션이 비어 있다");
            }

            Validate(data.Level);

            target.SetLevel(Math.Min(data.Level, target.MaxLevel));

            // 목록이 없는 것은 빈 목록으로 본다.
            List<AtelierSlotSaveData> slots = data.Slots;
            int count = slots == null ? 0 : slots.Count;
            int dropped = 0;
            for (int i = 0; i < count; i++)
            {
                AtelierSlotSaveData saved = slots[i];
                int station = saved == null ? AtelierLedger.NoStation : target.IndexOfStation(saved.StationId);

                // 이 주인이 쓰지 않는 값이 든 기록은 그것만 버린다. 던지면 지은 단계와 나머지 칸까지 잃는다.
                if (station == AtelierLedger.NoStation || saved.ReadyDay < FirstDay
                    || !string.Equals(target.GetStation(station).ProductId, saved.ItemId, StringComparison.Ordinal))
                {
                    dropped++;
                    continue;
                }

                target.AddRestored(station, saved.ItemId, saved.ReadyDay);
            }

            return dropped;
        }

        // 섹션 전체가 뜻이 없는 경우만 던진다. 아무것도 바꾸지 않는다.
        private static void Validate(int level)
        {
            // 끝 단계를 넘는 값은 수치를 줄이면 정상 저장에서도 생기므로 잘라 읽는다. 음수는 이 주인이 쓰지 않고, 무엇으로 고쳐 읽을지 알 수 없다.
            if (level < BaseLevel)
            {
                throw new InvalidDataException("atelier 섹션의 단계가 음수다: " + level.ToString(CultureInfo.InvariantCulture));
            }
        }
    }
}
