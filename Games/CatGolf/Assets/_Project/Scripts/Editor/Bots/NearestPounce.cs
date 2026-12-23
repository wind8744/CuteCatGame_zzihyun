using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>손이 어긋난 틱에 덮칠 수 없을 때, 앞뒤로 가장 가까운 되는 틱을 찾는다.</summary>
    internal static class NearestPounce
    {
        /// <summary>within 틱 안에 없으면 -1.</summary>
        public static int Find(Stroke stroke, int tick, int within)
        {
            int last = stroke.LastTick - stroke.LeapTicks - 1;
            int from = Math.Max(0, Math.Min(tick, Math.Max(0, last)));
            for (int d = 0; d <= within; d++)
            {
                if (from - d >= 0 && stroke.CanPounceAt(from - d)) return from - d;
                if (from + d <= last && stroke.CanPounceAt(from + d)) return from + d;
            }

            return -1;
        }
    }
}
