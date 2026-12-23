using System;
using System.Collections.Generic;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 합격 기준의 예외는 이 표 하나에만 둔다. 줄마다 까닭을 적는다. 기준을 넘게 된 홀이 남아 있으면 테스트가 지우라고 한다.
    /// </summary>
    public static class HoleExceptions
    {
        public static IReadOnlyList<HoleException> All => new HoleException[]
        {
            new HoleException("06_Foil", HoleRule.GimmickWorks,
                "은박지는 답을 없애는 대신 좁힌다. 빼도 가장 나은 길은 같지만 (전문 99 %), 벽에 튕겨 가는 셋째 길이 56 → 89 % 로 열리고 고양이가 거르는 톡이 62 → 39 % 로 준다. 장치를 처음 소개하는 홀이고, 그림이 이미 나온 거실이라 옮기지 않았다."),
        };

        public static bool Has(string name, HoleRule rule)
        {
            foreach (HoleException exception in All)
            {
                if (exception.Rule == rule && string.Equals(exception.Name, name, StringComparison.Ordinal)) return true;
            }

            return false;
        }
    }
}
