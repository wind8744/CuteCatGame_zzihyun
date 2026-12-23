using System;
using System.Collections.Generic;
using System.IO;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>시뮬레이션 테스트의 판: 수치와 홀의 글을 저장소의 파일에서 읽는다. SO 와 그 글이 같은지는 DataBuilderTests 가 본다.</summary>
    internal static class GolfBed
    {
        public const string DataFolder = "Assets/_Project/Scripts/Editor/Data";

        // 벽 없는 넓은 방. 컵은 구석에 치워 둔다.
        private const string EmptyRoom = "size 14 16 / par 2 / tee 0 2 / cup -6.4 15.4 / ";
        private const double ToRadians = Math.PI / 180.0;

        public static ShotTuning Tuning()
        {
            return ShotTuningText.Parse(File.ReadAllText(DataFolder + "/ShotTuning.txt"));
        }

        /// <summary>넓은 방에 이것만 놓은 판.</summary>
        public static Field Room(string parts = "")
        {
            return new Field(HoleText.Parse(EmptyRoom + parts), Tuning());
        }

        /// <summary>처음부터 적은 홀의 판.</summary>
        public static Field Hole(string text)
        {
            return new Field(HoleText.Parse(text), Tuning());
        }

        public static Stroke StrokeOn(Field field)
        {
            return new Stroke(field, new WalkMap(field));
        }

        public static ShotInput Shot(double degrees, double range)
        {
            return ShotInput.FromAngle(degrees * ToRadians, range, Tuning());
        }

        /// <summary>저장소의 홀 36개. 이름과 글이다.</summary>
        public static IEnumerable<KeyValuePair<string, string>> Holes()
        {
            string[] files = Directory.GetFiles(DataFolder + "/Holes", "*.txt");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files) yield return new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
        }

        /// <summary>홀마다의 판과 길 표.</summary>
        public static IEnumerable<(string Name, Field Field, WalkMap Map)> Fields()
        {
            ShotTuning tuning = Tuning();
            foreach (KeyValuePair<string, string> hole in Holes())
            {
                var field = new Field(HoleText.Parse(hole.Value), tuning);
                yield return (hole.Key, field, new WalkMap(field));
            }
        }

        /// <summary>온 방향과 세기를 고루 덮는 톡 count 개.</summary>
        public static IEnumerable<ShotInput> Spread(int count)
        {
            // 서로 나누어떨어지지 않는 걸음이라 방향과 세기가 고루 섞인다
            const int DirectionStride = 25031;
            const int RangeStride = 3571;
            const int Weakest = 400;
            const int RangeSpan = 10601;
            for (int i = 0; i < count; i++) yield return new ShotInput((ushort)(i * DirectionStride), (ushort)(Weakest + i * RangeStride % RangeSpan));
        }

        public static double Speed(in BallState ball)
        {
            return Math.Sqrt(ball.VelocityX * ball.VelocityX + ball.VelocityY * ball.VelocityY);
        }
    }
}
