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
                "은박지는 답을 없애는 대신 좁힌다. 빼도 가장 나은 길은 같지만 (전문 99 %), 벽에 튕겨 가는 셋째 길이 22 %p 더 열린다. 장치를 처음 소개하는 홀이라 답이 하나뿐인 배치로 옮기지 않았다.",
                "foil"),
            new HoleException("09_UnderTheTable", HoleRule.GimmickWorks,
                "이 홀이 묻는 것은 책 더미 앞에 세우는 첫 타다 (책 더미를 막으면 두 타가 54 → 91 % 로 뒤집힌다). 컵 둘레의 은박지는 고양이가 걸어 들어갈 길만 늦춘다. 디자인 리뷰가 그대로 두기로 한 홀이다.",
                "foil"),
            new HoleException("18_AlongTheFence", HoleRule.GimmickWorks,
                "둘째 타는 나비에게 보내도, 나비 없이 벽에 튕겨도 된다 (두 타 95 → 98 %). 첫 타를 두 연못 사이에 세우는 결정은 물이 만든다. 디자인 리뷰가 그대로 두기로 한 홀이다.",
                "nabi"),
            new HoleException("21_Catnip", HoleRule.GimmickWorks,
                "은박지는 답이 아니라 캣닢을 거든다. 은박지가 없으면 캣닢을 빼도 전문 95 %, 사람 48 % 가 들어가는데, 깔면 26 %, 3 % 로 떨어진다. 은박지만 빼면 사람 59 → 66 % 라 기준에 못 미친다.",
                "foil"),
            new HoleException("23_KkamiOnTheWall", HoleRule.GimmickWorks,
                "물은 한 수가 아니라 벽을 돌아가는 안전한 길에 놓였다. 크기와 자리를 네 가지로 바꿔 보니 둘은 그대로였고, 둘은 물이 답에 닿는 대신 안전한 길이나 파의 기준이 무너졌다.",
                "water"),
            new HoleException("26_SunAndCatnip", HoleRule.GimmickWorks,
                "볕은 답을 바꾸지 않고 좁힌다: 빼면 사람의 한 수가 48 → 71 % 로 쉬워져 기준(25 %p)에 조금 못 미친다. 볕을 네 가지로 옮겨 봐도 71 % 는 그대로였다. 홀을 가르는 것은 캣닢이다.",
                "sun"),
            new HoleException("35_EveryoneIsHere", HoleRule.GimmickWorks,
                "모찌는 세게 친 공을 까미 앞에 세워 주는 받침이다. 알맞은 세기로 까미 앞에 바로 세워도 되어, 빼도 확률이 그대로다 (사람 59.5 → 58.5 %). 까미나 나비를 빼면 답이 사라진다.",
                "mochi"),
        };

        /// <summary>그 홀의 그 어긋남이 표에 있는가.</summary>
        public static bool Has(string name, HoleFault fault)
        {
            foreach (HoleException exception in All)
            {
                if (exception.Covers(fault) && string.Equals(exception.Name, name, StringComparison.Ordinal)) return true;
            }

            return false;
        }
    }
}
