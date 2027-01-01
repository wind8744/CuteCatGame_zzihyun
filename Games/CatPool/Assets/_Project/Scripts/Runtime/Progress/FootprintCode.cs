using System;
using System.Collections.Generic;
using CatGames.CatPool.Data;
using CatGames.Core;

namespace CatGames.CatPool.Progress
{
    /// <summary>발자국을 저장에 적는 꼴: 하나에 정수 셋 (가로, 세로, 도) 을 한 줄로 잇는다.</summary>
    internal static class FootprintCode
    {
        /// <summary>한 판에서 남기는 가장 많은 발자국. 넘으면 오래된 것부터 버린다: 사장님이 보는 천에는 나중 것이 위에 있다.</summary>
        public const int Most = 400;

        private const int Parts = 3;
        private const int FullTurn = 360;

        // 당구대는 폭 1, 길이 1.65 다. 다른 비율의 대가 생겨도 넉넉하다.
        private const int Farthest = 5000;

        /// <summary>빠진 키를 알아보게 하는 처음 값.</summary>
        public static int[] Missing() => new int[1];

        public static int[] Write(IReadOnlyList<Footprint> prints)
        {
            var numbers = new int[prints.Count * Parts];
            for (int i = 0; i < prints.Count; i++)
            {
                numbers[i * Parts] = prints[i].X;
                numbers[i * Parts + 1] = prints[i].Y;
                numbers[i * Parts + 2] = prints[i].Degrees;
            }

            return numbers;
        }

        /// <summary>적힌 발자국. 하나라도 못 쓸 값이면 비어 있다.</summary>
        public static List<Footprint> ReadOrEmpty(int[] numbers)
        {
            try
            {
                return Read(numbers);
            }
            catch (FormatException exception)
            {
                CatLog.Warn("발자국을 읽지 못해 비운다: " + exception.Message);
                return new List<Footprint>();
            }
        }

        private static List<Footprint> Read(int[] numbers)
        {
            if (numbers == null || numbers.Length % Parts != 0 || numbers.Length > Most * Parts) throw new FormatException("발자국의 목록이 아니다");
            var prints = new List<Footprint>(numbers.Length / Parts);
            for (int i = 0; i < numbers.Length; i += Parts)
            {
                if (!IsPlace(numbers[i]) || !IsPlace(numbers[i + 1]) || numbers[i + 2] < 0 || numbers[i + 2] >= FullTurn) throw new FormatException("쓸 수 없는 발자국이다: " + i / Parts);
                prints.Add(new Footprint(numbers[i], numbers[i + 1], numbers[i + 2]));
            }

            return prints;
        }

        private static bool IsPlace(int value) => value >= 0 && value <= Farthest;
    }
}
