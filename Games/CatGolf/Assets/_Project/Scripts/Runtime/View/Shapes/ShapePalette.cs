using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>도형 그림의 색과 그리는 차례.</summary>
    internal static class ShapePalette
    {
        public const int FloorOrder = 0;
        public const int ZoneOrder = 1;
        public const int ZoneMarkOrder = 2;
        public const int WallOrder = 3;
        public const int TrailOrder = 4;
        public const int DimOrder = 5;
        public const int CupOrder = 6;
        public const int OtherCatOrder = 7;
        public const int BandOrder = 11;
        public const int FootOrder = 12;
        public const int DotOrder = 13;
        public const int MarkOrder = 15;
        public const int ReachOrder = 17;
        public const int CatOrder = 18;
        public const int ArrowOrder = 23;
        public const int BallOrder = 26;
        public const int FingerOrder = 30;

        public static Color Outside => new Color32(0x2F, 0x4F, 0x47, 0xFF);
        public static Color Floor => new Color32(0x5F, 0x98, 0x84, 0xFF);
        public static Color HighWall => new Color32(0x3B, 0x2A, 0x22, 0xFF);
        public static Color Foil => new Color32(0xB4, 0xBF, 0xC8, 0xFF);
        public static Color FoilCrease => new Color32(0x93, 0xA0, 0xAB, 0xFF);
        public static Color Sun => new Color32(0xF2, 0xCB, 0x5A, 0xFF);
        public static Color SunRay => new Color32(0xE0, 0xB0, 0x3A, 0xFF);
        public static Color Catnip => new Color32(0x3C, 0x74, 0x35, 0xFF);
        public static Color Leaf => new Color32(0xA6, 0xE3, 0x6C, 0xFF);
        public static Color Water => new Color32(0x3E, 0x86, 0xC4, 0xFF);
        public static Color Wave => new Color32(0x9C, 0xD0, 0xF0, 0xFF);
        public static Color Sand => new Color32(0xE4, 0xD0, 0x9A, 0xFF);
        public static Color SandGrain => new Color32(0xB9, 0x9C, 0x5E, 0xFF);
        public static Color Slope => new Color32(0x86, 0xB8, 0x74, 0xFF);
        public static Color SlopeMark => new Color32(0x4A, 0x78, 0x44, 0xFF);
        public static Color Box => new Color32(0xB8, 0x84, 0x50, 0xFF);
        public static Color BoxMouth => new Color32(0x4A, 0x30, 0x1C, 0xFF);
        public static Color Cup => new Color32(0x1C, 0x1A, 0x20, 0xFF);
        public static Color Flag => new Color32(0xE8, 0x4B, 0x3C, 0xFF);
        public static Color Cat => new Color32(0xF7, 0x9F, 0x3C, 0xFF);
        public static Color CatEar => new Color32(0xD0, 0x72, 0x1E, 0xFF);
        public static Color OtherCat => new Color32(0xD9, 0xD5, 0xE6, 0xFF);
        public static Color OtherCatEar => new Color32(0x8E, 0x86, 0xA8, 0xFF);
        public static Color Kkami => new Color32(0x3A, 0x36, 0x44, 0xFF);
        public static Color KkamiEar => new Color32(0x6E, 0x66, 0x80, 0xFF);
        public static Color Mochi => new Color32(0xF6, 0xEE, 0xE0, 0xFF);
        public static Color MochiEar => new Color32(0xE6, 0xB8, 0xA8, 0xFF);
        public static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);
        public static Color Band => new Color32(0xF2, 0x8F, 0xB2, 0xFF);
        public static Color Pink => new Color32(0xFF, 0x4F, 0x8B, 0xFF);
        public static Color Foot => new Color32(0xD4, 0x1C, 0x66, 0xFF);
        public static Color PaleBand => new Color32(0xFF, 0xD3, 0xE2, 0xFF);

        public static Color Book(int index)
        {
            switch (index % 3)
            {
                case 0: return new Color32(0xC9, 0x5B, 0x4A, 0xFF);
                case 1: return new Color32(0xE3, 0xC0, 0x74, 0xFF);
                default: return new Color32(0x4E, 0x7F, 0xB5, 0xFF);
            }
        }

        public static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
