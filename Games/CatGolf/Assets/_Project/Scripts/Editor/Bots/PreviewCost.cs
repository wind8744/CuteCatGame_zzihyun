using System;
using System.Diagnostics;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>미리보기 한 번에 드는 시간 (허브 §16.5 의 예산은 1 ms).</summary>
    public readonly struct PreviewCost
    {
        private const int Shots = 200;
        private const int DirectionStride = 1367;
        private const int WeakestStep = 1000;
        private const int RangeStride = 50;
        private const int Repeats = 3;

        private PreviewCost(double average, double worst)
        {
            AverageMicroseconds = average;
            WorstMicroseconds = worst;
        }

        public double AverageMicroseconds { get; }

        /// <summary>가장 오래 걸리는 톡. 같은 톡을 세 번 재어 가장 짧은 것을 쓴다 (다른 프로그램이 끼어든 것을 뺀다).</summary>
        public double WorstMicroseconds { get; }

        /// <summary>티에서 방향과 세기를 바꿔 가며 200번 겨눈다.</summary>
        public static PreviewCost Measure(Field field, WalkMap map)
        {
            var preview = new ShotPreview(field, map);
            double toMicroseconds = 1000000.0 / Stopwatch.Frequency;
            double sum = 0.0;
            double worst = 0.0;
            for (int i = 0; i < Shots; i++)
            {
                var shot = new ShotInput((ushort)(i * DirectionStride), (ushort)(WeakestStep + i * RangeStride));
                long best = long.MaxValue;
                for (int repeat = 0; repeat < Repeats; repeat++)
                {
                    long start = Stopwatch.GetTimestamp();
                    preview.Compute(field.Hole.TeeX, field.Hole.TeeY, shot);
                    best = Math.Min(best, Stopwatch.GetTimestamp() - start);
                }

                sum += best * toMicroseconds;
                worst = Math.Max(worst, best * toMicroseconds);
            }

            return new PreviewCost(sum / Shots, worst);
        }
    }
}
