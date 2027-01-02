using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 친 공이 둘째 공에 가장 가까워지는 때 (M2 §8 S5). 곡이 이때에 맞춰 가라앉는다: 닿는 샷이면 닿는 때이고, 놓치는 샷이면 비껴 지나는 때라 곡만 들어서는 어느 쪽인지 모른다.
    /// 그림과 소리만의 일이라 결과와 상관없다. 할당하지 않는다.
    /// </summary>
    public static class ClosestApproach
    {
        /// <summary>그때 (친 때부터의 초). 첫 공에도 안 닿았거나 그 뒤로 한 번도 다가가지 않았으면 다 멎는 때다.</summary>
        public static double TimeOf(CaromRecord record, CaromSetup setup)
        {
            int first = CaromBalls.None;
            double touched = 0.0;
            for (int i = 0; i < record.EventCount; i++)
            {
                ref readonly CaromEvent happened = ref record.EventAt(i);
                if (happened.Kind != CaromEventKind.Ball || (happened.Ball != record.Cue && happened.Other != record.Cue)) continue;
                int ball = happened.Ball == record.Cue ? happened.Other : happened.Ball;
                if (!IsTarget(ball, setup)) continue;
                if (first == CaromBalls.None)
                {
                    first = ball;
                    touched = happened.Time;
                }
                else if (ball != first)
                {
                    return happened.Time;
                }
            }

            return first == CaromBalls.None ? record.Duration : NearestPass(record, setup, SecondOf(first, record.Cue, setup), touched);
        }

        // 다가가다 멀어지기 시작하는 (또는 둘 다 멎는) 때들 가운데 가장 가까웠던 때
        private static double NearestPass(CaromRecord record, CaromSetup setup, int second, double from)
        {
            double nearest = double.PositiveInfinity;
            double at = record.Duration;
            double last = Apart(record, second, from);
            bool isComing = false;
            for (int tick = (int)(from / setup.TickTime) + 1; tick <= record.Ticks + 1; tick++)
            {
                // 마지막 틱의 뒤는 그대로라 오던 것도 거기서 그친다
                double now = Apart(record, second, tick * setup.TickTime);
                if (isComing && now >= last && last < nearest)
                {
                    nearest = last;
                    at = (tick - 1) * setup.TickTime;
                }

                isComing = now < last;
                last = now;
            }

            return at;
        }

        private static double Apart(CaromRecord record, int ball, double time)
        {
            record.PositionAt(record.Cue, time, out double x, out double y);
            record.PositionAt(ball, time, out double otherX, out double otherY);
            return (x - otherX) * (x - otherX) + (y - otherY) * (y - otherY);
        }

        // 사구의 상대 공은 맞힐 공이 아니다
        private static bool IsTarget(int ball, CaromSetup setup) => setup.Game == CaromGame.Three || CaromBalls.IsRed(ball);

        private static int SecondOf(int first, int cue, CaromSetup setup)
        {
            for (int ball = 0; ball < setup.BallCount; ball++) if (ball != first && ball != cue && IsTarget(ball, setup)) return ball;
            return CaromBalls.None;
        }
    }
}
