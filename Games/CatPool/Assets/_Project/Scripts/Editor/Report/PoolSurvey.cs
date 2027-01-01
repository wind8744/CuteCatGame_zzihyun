using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>표마다 누구를 어느 당구대와 그림에서 겨루게 하나 (M1 §7.1). 실행기의 표와 도장이 같은 것을 부른다.</summary>
    internal static class PoolSurvey
    {
        /// <summary>9시의 그림. 첫 샷을 일부러 쉽게 두었다 (허브 §7).</summary>
        public const string FirstRack = "Jelly";

        /// <summary>표의 평균을 내는 그림 다섯. 젤리는 가르치는 그림이라 뺀다.</summary>
        public static string[] Racks => new[] { "Paw", "Fish", "Yarn", "Face", "Bone" };

        /// <summary>첫 샷을 재는 그림과 그 당구대 (허브 §7). 그림 다섯은 보통 대에서, 얼굴은 쥐구멍 대에서도 잰다.</summary>
        public static KeyValuePair<string, string>[] Openings => new[]
        {
            new KeyValuePair<string, string>("Paw", "Plain"),
            new KeyValuePair<string, string>("Fish", "Plain"),
            new KeyValuePair<string, string>("Yarn", "Plain"),
            new KeyValuePair<string, string>("Face", "Plain"),
            new KeyValuePair<string, string>("Bone", "Plain"),
            new KeyValuePair<string, string>("Paw", "Nap"),
            new KeyValuePair<string, string>("Yarn", "TwoNaps"),
            new KeyValuePair<string, string>("Face", "MouseHole"),
        };

        /// <summary>보통 대에서 그림 다섯을 games 판씩 친 합.</summary>
        public static MatchStats OnAllRacks(PoolData data, BotStyle styleOfA, Hand handOfA, BotStyle styleOfB, Hand handOfB, int games, bool hasCats = true, bool seesLooks = false)
        {
            var total = new MatchStats();
            foreach (string rack in Racks) total.Add(MatchPlayer.Many(data.Setup(PoolData.PlainTable, rack, hasCats), styleOfA, handOfA, styleOfB, handOfB, games, seesLooks: seesLooks));
            return total;
        }

        /// <summary>사람 대역이 버릇이나 앞발, 손이 다른 상대와 보통 대에서 겨룬 합.</summary>
        public static MatchStats AgainstHabit(PoolData data, BotStyle rival, Hand hand, Hand rivalHand, double reach, int games)
        {
            var total = new MatchStats();
            foreach (string rack in Racks)
            {
                var setup = new MatchSetup(data.Tuning, data.Table(PoolData.PlainTable), data.Rack(rack), data.Tuning.PawReach, reach);
                total.Add(MatchPlayer.Many(setup, BotStyle.Sight(), hand, rival, rivalHand, games));
            }

            return total;
        }

        /// <summary>사람 대역이 하룻밤의 상대 하나와 겨룬 것.</summary>
        public static MatchStats Against(PoolData data, Rival rival, Hand hand, Hand normal, int games, bool seesLooks = false)
        {
            return Against(data, rival, BotStyle.Sight(), hand, normal, games, seesLooks);
        }

        /// <summary>사람 대역이 진심인 상대 하나와 겨룬 것 (허브 §8.3). isMeFirst 면 늘 내가 먼저 친다.</summary>
        public static MatchStats InEarnest(PoolData data, Rival rival, Hand hand, Hand normal, int games, bool isMeFirst)
        {
            return MatchPlayer.Many(data.Setup(rival), BotStyle.Sight(), hand, rival.Style, normal.Times(rival.HandScale), games, isAFirst: isMeFirst);
        }

        /// <summary>그 버릇의 사람이 하룻밤의 상대 하나와 겨룬 것.</summary>
        public static MatchStats Against(PoolData data, Rival rival, BotStyle me, Hand hand, Hand normal, int games, bool seesLooks = false)
        {
            return MatchPlayer.Many(data.Setup(rival), me, hand, rival.Style, normal.Times(rival.HandScale), games, seesLooks: seesLooks);
        }
    }
}
