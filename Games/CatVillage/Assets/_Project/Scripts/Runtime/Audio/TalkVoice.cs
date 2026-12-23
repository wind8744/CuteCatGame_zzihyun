using CatGames.Cats;

namespace CatGames.CatVillage.Audio
{
    /// <summary>말을 걸었을 때 이웃이 낼 소리를 고르는 규칙 (M10e §2.6). 주사위는 밖에서 굴린다.</summary>
    public static class TalkVoice
    {
        /// <summary>
        /// 말수(talkChance)에 걸려 조용하면 false. 밤이면 하품, 아니면 meowShare 만큼 야옹이고 나머지는 브릅이다.
        /// 두 주사위는 0 이상 1 미만이다.
        /// </summary>
        public static bool TryPick(float talkChance, float meowShare, bool isNight, double chanceRoll, double kindRoll, out CatVoiceId voice)
        {
            voice = isNight ? CatVoiceId.Yawn : kindRoll < meowShare ? CatVoiceId.Meow : CatVoiceId.Trill;
            return chanceRoll < talkChance;
        }
    }
}
