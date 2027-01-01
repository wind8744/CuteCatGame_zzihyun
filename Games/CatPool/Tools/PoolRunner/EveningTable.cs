using System;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>첫 엔딩까지의 시간을 봇의 샷 수와 화면에서 잰 보기의 몫으로 어림한다 (허브 §10.3). 겨누고 고르는 때는 사람을 재지 않은 추정이다.</summary>
    internal static class EveningTable
    {
        private const double MyShot = 9.0;
        private const double MySeat = 2.5;

        // 한 판에서 보기만 하는 몫. 진짜 연출의 때로 32–37 % 를 쟀다 (M1, WaitingTests).
        private const double WatchedShare = 0.35;

        // 결과를 읽고 시계에서 다음 판을 여는 때
        private const double Between = 10.0;

        // 수업 여섯을 두 번씩 만에 풀 때. 하나에 겨누기, 자리, 구르고 다시 놓이기까지.
        private const double Lessons = 6 * 2 * (MyShot + MySeat + 4.0);

        // 들어오는 장면과 엔딩
        private const double Scenes = 20.0;
        private const int LossesToSkip = 3;
        private const double Minute = 60.0;

        public static void Print(PoolData data, int games)
        {
            Console.WriteLine($"첫 엔딩까지, 상대마다 {games}판. 세 번 이어 지면 다음 시간으로 간다고 셈한다");
            Console.WriteLine("| 솜씨 | 한 판 (s, 짧은–긴 시각) | 치르는 판 | 판에 쓰는 분 | 모두 (분) | 두고 가는 시각 |");
            Console.WriteLine("|---|---|---|---|---|---|");
            Hand normal = data.Hand(PoolData.NormalHand);
            foreach (string person in new[] { "Novice", PoolData.NormalHand, "Expert" })
            {
                double shortest = double.MaxValue, longest = 0.0, matches = 0.0, seconds = 0.0, skipped = 0.0;
                foreach (string name in data.NamesOf(PoolDataKind.Rivals))
                {
                    MatchStats s = PoolSurvey.Against(data, data.Rival(name), data.Hand(person), normal, games);
                    double one = (s.PerGame(Tally.ShotsOfA) * MyShot + s.PerGame(Tally.TurnsOfA) * MySeat) / (1.0 - WatchedShare);
                    double lost = 1.0 - s.WinRate / 100.0;
                    double tries = 0.0;
                    for (int i = 0; i < LossesToSkip; i++) tries += Math.Pow(lost, i);
                    shortest = Math.Min(shortest, one);
                    longest = Math.Max(longest, one);
                    matches += tries;
                    seconds += tries * (one + Between);
                    skipped += Math.Pow(lost, LossesToSkip);
                }

                Console.WriteLine($"| {person} | {shortest:F0}–{longest:F0} | {matches:F1} | {seconds / Minute:F0} | {(seconds + Lessons + Scenes) / Minute:F0} | {skipped:F1} |");
            }
        }
    }
}
