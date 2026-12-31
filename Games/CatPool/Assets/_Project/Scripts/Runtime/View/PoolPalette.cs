using UnityEngine;

namespace CatGames.CatPool.View
{
    /// <summary>시제품의 색. 편은 색과 모양(둥근 점, 세모) 둘로 갈린다. 진짜 그림은 S4 에서 만든다.</summary>
    internal static class PoolPalette
    {
        public static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);
        public static Color Cloth => new Color32(0x9C, 0xA8, 0xA1, 0xFF);
        public static Color Rail => new Color32(0x6E, 0x66, 0x60, 0xFF);
        public static Color Hole => new Color32(0x12, 0x0E, 0x10, 0xFF);

        /// <summary>열린 구멍에서 새는 불빛.</summary>
        public static Color Lamp => new Color32(0xFF, 0xE2, 0x7A, 0xFF);
        public static Color Line => new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public static Color Board => new Color32(0x33, 0x3D, 0x39, 0xFF);
        public static Color Slot => new Color32(0x59, 0x66, 0x60, 0xFF);
        public static Color Chalk => new Color32(0xF5, 0xF1, 0xE4, 0xFF);

        /// <summary>흰 공을 잃는다. 늘 가위표와 함께 쓴다.</summary>
        public static Color Loss => new Color32(0xE6, 0x2E, 0x3C, 0xFF);
        public static Color Cue => new Color32(0xFF, 0xFD, 0xF4, 0xFF);

        private static Color Mine => new Color32(0xFF, 0x8A, 0x1F, 0xFF);
        private static Color Theirs => new Color32(0x3A, 0x6C, 0xF0, 0xFF);

        public static Color Of(int side) => side == 0 ? Mine : Theirs;

        /// <summary>공의 색. 0 은 흰 공이다.</summary>
        public static Color Ball(int ball)
        {
            switch (ball)
            {
                case 0: return Cue;
                case 1: return new Color32(0xF7, 0xCF, 0x3A, 0xFF);
                case 2: return new Color32(0x4F, 0x8E, 0xDB, 0xFF);
                case 3: return new Color32(0xE0, 0x4C, 0x42, 0xFF);
                case 4: return new Color32(0x8D, 0x5F, 0xC4, 0xFF);
                case 5: return new Color32(0xF1, 0x95, 0x44, 0xFF);
                case 6: return new Color32(0x3F, 0x9F, 0x67, 0xFF);
                case 7: return new Color32(0x9B, 0x54, 0x3A, 0xFF);
                case 8: return new Color32(0x4A, 0x46, 0x50, 0xFF);
                default: return new Color32(0xF2, 0x9C, 0xBE, 0xFF);
            }
        }
    }
}
