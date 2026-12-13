namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 탭 한 번이 어느 갈래인지 정한다. 순서가 곧 우선순위다: 낚시 중이면 당기기, 밭 끌기의 예약이 남았는데 고양이 자신을 누르면 그만두기, 그다음 밭일, 드리우기, 줍기,
    /// 제자리 먹기(같은 칸의 대상이 먼저), 꾸미기, 애완동물, 창을 여는 대상, 나머지는 평소의 이동이다 (몸으로 하는 대상은 걸어가서 한다). 상태가 없는 순수 로직이라 할당이 없다.
    /// </summary>
    public static class TapRouter
    {
        /// <summary>물은 답으로 탭의 갈래를 정한다.</summary>
        public static TapIntent Route(TapFacts facts)
        {
            if (Has(facts, TapFacts.Fishing)) return TapIntent.Pull;
            // 예약이 남은 동안 고양이 자신을 누르면 그만두기다. 자기 칸의 밭일·먹기보다 먼저다 (예약이 없으면 그대로).
            if (Has(facts, TapFacts.OwnCell) && Has(facts, TapFacts.FarmQueued)) return TapIntent.CancelFarm;
            if (Has(facts, TapFacts.Farm)) return TapIntent.Farm;
            if (Has(facts, TapFacts.Cast)) return TapIntent.Cast;
            if (Has(facts, TapFacts.Forage)) return TapIntent.Forage;

            // 자기 칸이 아니면 요리를 골랐어도 먹지 않는다. 같은 칸에 선 주민이 있으면 그쪽이 먼저다.
            if (Has(facts, TapFacts.OwnCell) && Has(facts, TapFacts.HoldsDish) && !Has(facts, TapFacts.Interactable))
            {
                return TapIntent.Eat;
            }

            if (Has(facts, TapFacts.Decor)) return TapIntent.Decor;
            if (Has(facts, TapFacts.Pet)) return TapIntent.Pet;

            // 평소의 이동이 대상으로 걸어가던 자리다. 그 앞의 갈래 순서는 바꾸지 않는다.
            if (Has(facts, TapFacts.Interactable) && Has(facts, TapFacts.OpensOnTap)) return TapIntent.Open;
            return TapIntent.Move;
        }

        // Enum.HasFlag 는 박싱이 있을 수 있어 비트로 본다.
        private static bool Has(TapFacts facts, TapFacts flag)
        {
            return (facts & flag) != 0;
        }
    }
}
