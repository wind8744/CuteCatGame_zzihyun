using System;
using UnityEngine;
using CatGames.CatPool.Progress;

namespace CatGames.CatPool.View
{
    /// <summary>표시의 색. 편은 색과 모양(둥근 점, 세모) 둘로 갈린다. 물건의 색은 그림에 있다 (Art/Pipeline/pool).</summary>
    internal static class PoolPalette
    {
        public static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);
        public static Color Hole => new Color32(0x12, 0x0E, 0x10, 0xFF);

        /// <summary>앉을 수 있는 구멍의 속.</summary>
        public static Color Lit => new Color32(0xFF, 0xF3, 0xCF, 0xFF);

        /// <summary>열린 구멍에서 새는 불빛.</summary>
        public static Color Lamp => new Color32(0xFF, 0xE2, 0x7A, 0xFF);

        /// <summary>불 꺼진 방과 아침 볕.</summary>
        public static Color Night => new Color32(0x12, 0x16, 0x30, 0xFF);
        public static Color Morning => new Color32(0xFF, 0xDC, 0x8C, 0xFF);
        public static Color Line => new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public static Color Slot => new Color32(0x59, 0x66, 0x60, 0xFF);
        public static Color Chalk => new Color32(0xF5, 0xF1, 0xE4, 0xFF);

        /// <summary>흰 공을 잃는다. 늘 가위표와 함께 쓴다.</summary>
        public static Color Loss => new Color32(0xE6, 0x2E, 0x3C, 0xFF);
        public static Color Cue => new Color32(0xFF, 0xFD, 0xF4, 0xFF);

        private static Color Mine => new Color32(0xFF, 0x8A, 0x1F, 0xFF);
        private static Color Theirs => new Color32(0x3A, 0x6C, 0xF0, 0xFF);

        public static Color Of(int side) => side == 0 ? Mine : Theirs;

        /// <summary>초크의 가루와 발자국. 초크 그림의 바른 면보다 옅다: 천 위에서 보여야 한다.</summary>
        public static Color ChalkOf(ChalkChoice chalk)
        {
            switch (chalk)
            {
                case ChalkChoice.Blue: return new Color32(0xA0, 0xDB, 0xFA, 0xFF);
                case ChalkChoice.Pink: return new Color32(0xFF, 0xAE, 0xCC, 0xFF);
                case ChalkChoice.Orange: return new Color32(0xFF, 0xB9, 0x72, 0xFF);
                case ChalkChoice.Yellow: return new Color32(0xFF, 0xE2, 0x7D, 0xFF);
                case ChalkChoice.White: return Chalk;
                default: throw new ArgumentOutOfRangeException(nameof(chalk), chalk, "없는 초크다");
            }
        }

        /// <summary>천의 색. 당구대 그림의 천과 같다 (PoolArtTests 가 본다).</summary>
        public static Color ClothOf(ClothChoice cloth)
        {
            switch (cloth)
            {
                case ClothChoice.Green: return new Color32(0x7F, 0xB0, 0x9F, 0xFF);
                case ClothChoice.Navy: return new Color32(0x31, 0x3E, 0x66, 0xFF);
                case ClothChoice.Brick: return new Color32(0x8F, 0x4D, 0x40, 0xFF);
                case ClothChoice.DawnViolet: return new Color32(0x7C, 0x6A, 0x8A, 0xFF);
                default: throw new ArgumentOutOfRangeException(nameof(cloth), cloth, "없는 천이다");
            }
        }
    }
}
