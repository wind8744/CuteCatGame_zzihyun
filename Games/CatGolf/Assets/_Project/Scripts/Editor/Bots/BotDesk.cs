using System;
using System.Threading;
using System.Threading.Tasks;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>봇 하나가 생각하며 쓰는 것 한 벌. 스레드마다 하나씩 갖고 되풀이해 쓴다.</summary>
    public sealed class BotDesk
    {
        public BotDesk(Field field, WalkMap map)
        {
            Stroke = new Stroke(field, map);
            Preview = new ShotPreview(field, map);
        }

        public Stroke Stroke { get; }
        public ShotPreview Preview { get; }

        /// <summary>덮친 뒤의 공.</summary>
        public BallTrack After { get; } = new BallTrack();

        /// <summary>견주어 보느라 굴리는 공.</summary>
        public BallTrack Trial { get; } = new BallTrack();

        /// <summary>0 부터 count 까지를 여러 스레드로 나눠 돌린다. 차례에 기대지 않는 일만 맡긴다.</summary>
        internal static void ForEach(int count, Field field, WalkMap map, Action<int, BotDesk> work)
        {
            // 화면을 쓰는 사람을 위해 하나는 남긴다
            var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };
            using var desks = new ThreadLocal<BotDesk>(() => new BotDesk(field, map));
            Parallel.For(0, count, options, i => work(i, desks.Value));
        }
    }
}
