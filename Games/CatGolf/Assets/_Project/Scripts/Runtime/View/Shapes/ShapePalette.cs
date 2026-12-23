using UnityEngine;

namespace CatGames.CatGolf.View
{
    /// <summary>도형으로 그리는 방의 색과 그리는 차례.</summary>
    internal static class ShapePalette
    {
        public const int FloorOrder = ViewOrder.Floor;
        public const int ZoneOrder = ViewOrder.Zone;
        public const int ZoneMarkOrder = ViewOrder.ZoneMark;
        public const int WallOrder = ViewOrder.Wall;
        public const int CupOrder = ViewOrder.Cup;
        public const int OtherCatOrder = ViewOrder.OtherCat;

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
        public static Color OtherCat => new Color32(0xD9, 0xD5, 0xE6, 0xFF);
        public static Color OtherCatEar => new Color32(0x8E, 0x86, 0xA8, 0xFF);
        public static Color Kkami => new Color32(0x3A, 0x36, 0x44, 0xFF);
        public static Color KkamiEar => new Color32(0x6E, 0x66, 0x80, 0xFF);
        public static Color Ink => new Color32(0x26, 0x20, 0x24, 0xFF);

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
