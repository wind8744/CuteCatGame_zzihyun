using UnityEngine.Localization.Settings;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 배역의 이름이 표의 어느 글인가: 중계의 글과 대진 카드가 같은 이름을 쓴다. AI 의 고양이는 제 이름이고, 사람이 모는 고양이는 Scheme 이 정한 법으로 부른다.
    /// </summary>
    public static class CastNames
    {
        /// <summary>
        /// 사람이 모는 고양이를 부르는 법 (M2 T1 의 시안 둘 가운데 A). 사용자가 고른 뒤에는 이 줄과 HumanKey 의 진 쪽 가지, 그 글 (MakjaStrings) 을 지운다.
        /// </summary>
        public const HumanNaming Scheme = HumanNaming.Fur;

        /// <summary>
        /// 털로 부르는 이름의 키 앞부분. 뒤에 HeroFursAsset 의 이름이 붙고, 같은 털이 둘 이상이면 그 뒤에 점과 번호가 붙는다 ("name.fur.Tuxedo.2").
        /// 털 고르기 화면의 이름 (fur.*) 과 따로 둔다: 대진 카드의 이름 칸에 들어가는 짧은 글이어야 한다.
        /// </summary>
        public const string FurKeyPrefix = "name.fur.";

        /// <summary>자리로 부를 때 (시안 B) 상대 사람과 같은 편의 다른 사람.</summary>
        public const string RivalKey = "name.Rival";
        public const string AllyKey = "name.Ally";

        /// <summary>같은 털에 붙는 번호의 끝 (1 .. MaxNumber). 온라인의 사람 수다.</summary>
        public const int MaxNumber = OnlinePlan.PlaceCount;

        private const string NumberDot = ".";

        /// <summary>그 배역의 이름이 든 키. personaPrefix 는 고양이 이름의 키 앞부분이다.</summary>
        public static string KeyOf(in CastName name, PersonaAsset persona, string personaPrefix, HumanNaming scheme)
        {
            return HumanKey(name, scheme) ?? personaPrefix + persona.PersonaName;
        }

        /// <summary>사람이 모는 고양이의 이름이 든 키. 고양이의 제 이름으로 부를 자리면 (AI, 자리로 부를 때의 나) null 이다.</summary>
        public static string HumanKey(in CastName name, HumanNaming scheme)
        {
            if (name.Side == CastSide.Ai) return null;
            if (scheme == HumanNaming.Fur)
            {
                string key = FurKeyPrefix + name.Fur;
                return name.Number > 0 ? key + NumberDot + NumberText.Whole(name.Number) : key;
            }

            switch (name.Side)
            {
                case CastSide.Rival:
                    return RivalKey;
                case CastSide.Ally:
                    return AllyKey;
                default:
                    return null;
            }
        }

        /// <summary>그 배역을 부르는 이름을 표에서 읽는다 (할당이 있다: 경기가 차려질 때만 부른다).</summary>
        public static string Resolve(in CastName name, PersonaAsset persona, string personaPrefix, HumanNaming scheme)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, KeyOf(name, persona, personaPrefix, scheme));
        }
    }
}
