using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방 일꾼의 하루치의 규칙 (M11b): 일꾼이 맡는 설비마다 칸 하나씩, 다 된 것을 받는 상자로 꺼내고 바로 상자의 재료를 빈 칸에 넣는다.
    /// 꺼내기와 넣기가 번갈아라 상자는 한순간에 하나만 더 찬다 (전부 꺼낸 뒤에 넣으면 칸의 수만큼 더 찬다).
    /// 넣는 재료는 상자에 든 것뿐이다 (목장 일꾼이 가져온 것). 손으로만 쓰는 설비는 넣지도 꺼내지도 않는다.
    /// 설비의 순서대로 칸 하나씩, 더 옮길 것이 없을 때까지 돈다. 상자에 자리가 없으면 꺼내지 못한 것은 그 칸에서 기다린다 (잃는 것이 없다).
    /// 장부 둘만 바꾼다. 날짜는 인자의 것이다. 무엇이 재료인지는 설비마다의 id 로 받는다.
    /// </summary>
    public static class AtelierShift
    {
        // 칸 하나에 재료도 가공품도 하나다.
        private const int MovedPerSlot = 1;

        /// <summary>
        /// 그날 일꾼이 할 일이 있으면 true: 상자에 자리가 있고 꺼낼 것이 있거나, 빈 칸이 있고 그 재료가 상자에 있다. 아무것도 바꾸지 않는다.
        /// 참이면 Run 은 반드시 하나 이상을 옮긴다. ingredientIds 는 설비의 번호 순서의 재료 id 고, 손으로만 쓰는 설비의 자리는 비어 있다 (null 이나 빈 글자).
        /// 장부나 목록이 null 이면 ArgumentNullException, 목록의 길이가 설비의 수와 다르면 ArgumentException.
        /// </summary>
        public static bool HasWork(AtelierLedger ledger, string[] ingredientIds, WorkRoster crate, int day)
        {
            RequireArguments(ledger, ingredientIds, crate);
            for (int station = 0; station < ingredientIds.Length; station++)
            {
                if (IsTended(ledger, ingredientIds, station)
                    && (CanTake(ledger, crate, station, day) || CanLoad(ledger, ingredientIds, crate, station)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 그날 일꾼이 재료가 없어 쉬는 것이면 true: 할 일이 없고 (HasWork 가 거짓) 빈 칸은 있다. 그러면 그 빈 칸의 재료는 상자에 없다.
        /// 칸이 전부 만드는 중이라 쉬는 날은 false 다 (까닭이 재료가 아니다). 아무것도 바꾸지 않는다. 인자는 HasWork 와 같다.
        /// </summary>
        public static bool LacksIngredients(AtelierLedger ledger, string[] ingredientIds, WorkRoster crate, int day)
        {
            if (HasWork(ledger, ingredientIds, crate, day))
            {
                return false;
            }

            for (int station = 0; station < ingredientIds.Length; station++)
            {
                if (IsTended(ledger, ingredientIds, station) && ledger.CountFree(station) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 그날의 하루치를 한다. 상자로 꺼내 온 가공품의 수를 돌려준다 (넣기만 한 날은 0 이다). 인자는 HasWork 와 같다.
        /// </summary>
        public static int Run(AtelierLedger ledger, string[] ingredientIds, WorkRoster crate, int day)
        {
            RequireArguments(ledger, ingredientIds, crate);
            int brought = 0;

            // 옮길 것이 없을 때까지 설비를 되풀이해 돈다: 뒤의 설비에 재료를 넣어 난 자리로 앞의 설비의 것을 꺼낼 수 있다 (상자가 가득 찬 날).
            // 오늘 넣은 것은 오늘 다 되지 않으므로 (밤이 하나 이상이다) 이 고리는 끝난다.
            bool hasMoved = true;
            while (hasMoved)
            {
                hasMoved = false;
                for (int station = 0; station < ingredientIds.Length; station++)
                {
                    if (!IsTended(ledger, ingredientIds, station))
                    {
                        continue;
                    }

                    // 자리를 먼저 본다. 비운 칸은 되돌리지 못한다.
                    if (CanTake(ledger, crate, station, day) && ledger.TakeReady(station, day, out string productId))
                    {
                        crate.AddToCrate(productId, MovedPerSlot);
                        brought += MovedPerSlot;
                        hasMoved = true;
                    }

                    // 빈 칸을 먼저 본다. 재료만 줄고 칸이 빈 채로 남지 않는다.
                    if (CanLoad(ledger, ingredientIds, crate, station) && crate.TryTakeFromCrate(ingredientIds[station]))
                    {
                        ledger.Load(station, day);
                        hasMoved = true;
                    }
                }
            }

            return brought;
        }

        // 일꾼이 맡고 지금 단계에 서 있는 설비인가. 칸이 없는 설비 (공방이 없거나 아직 열리지 않았다) 에 남은 넘친 기록은 건드리지 않는다.
        private static bool IsTended(AtelierLedger ledger, string[] ingredientIds, int station)
        {
            return !string.IsNullOrEmpty(ingredientIds[station]) && ledger.GetCapacity(station) > 0;
        }

        private static bool CanTake(AtelierLedger ledger, WorkRoster crate, int station, int day)
        {
            return crate.CrateRoom >= MovedPerSlot && ledger.CountReady(station, day) > 0;
        }

        private static bool CanLoad(AtelierLedger ledger, string[] ingredientIds, WorkRoster crate, int station)
        {
            return ledger.CountFree(station) > 0 && crate.CountInCrate(ingredientIds[station]) >= MovedPerSlot;
        }

        private static void RequireArguments(AtelierLedger ledger, string[] ingredientIds, WorkRoster crate)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (ingredientIds == null)
            {
                throw new ArgumentNullException(nameof(ingredientIds));
            }

            if (crate == null)
            {
                throw new ArgumentNullException(nameof(crate));
            }

            if (ingredientIds.Length != ledger.StationCount)
            {
                throw new ArgumentException("재료의 목록의 길이가 설비의 수와 다르다", nameof(ingredientIds));
            }
        }
    }
}
