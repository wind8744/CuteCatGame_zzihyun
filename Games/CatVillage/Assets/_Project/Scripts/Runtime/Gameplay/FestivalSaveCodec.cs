using System;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>장부와 DTO 를 오간다. 엔진을 모른다.</summary>
    public static class FestivalSaveCodec
    {
        /// <summary>장부를 DTO 로. ledger 가 null 이면 ArgumentNullException.</summary>
        public static FestivalSaveData Capture(FestivalLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            return new FestivalSaveData(ledger.Tickets, ledger.EntryDay, ledger.EntryScore);
        }

        /// <summary>DTO 를 장부에. 잘라 낸 값의 수(0 또는 1)를 돌려준다. 읽을 수 없으면 InvalidDataException 이고 장부는 그대로다.</summary>
        public static int Restore(FestivalSaveData data, FestivalLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (data == null)
            {
                throw new InvalidDataException("festival 섹션이 비어 있다");
            }

            if (data.Tickets < 0)
            {
                throw new InvalidDataException("festival 섹션의 표가 음수다");
            }

            if (data.EntryDay < 0)
            {
                throw new InvalidDataException("festival 섹션의 출품한 날이 음수다");
            }

            if (data.EntryScore < 0)
            {
                throw new InvalidDataException("festival 섹션의 출품 점수가 음수다");
            }

            // 검사를 전부 한 뒤에 한 번만 쓴다. 도중에 던지면 장부가 그대로다.
            return ledger.Restore(data.Tickets, data.EntryDay, data.EntryScore) ? 1 : 0;
        }
    }
}
