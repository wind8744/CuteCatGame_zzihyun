using UnityEngine;

namespace CatGames.CatMakja.Editor
{
    /// <summary>화면의 색. 그림(Art/Pipeline/makja/art_ui.py)의 색과 맞춘다.</summary>
    internal static class UiPalette
    {
        public static readonly Color32 Cream = new Color32(255, 240, 218, 255);
        public static readonly Color32 Ink = new Color32(35, 29, 36, 255);
        public static readonly Color32 Tray = new Color32(236, 214, 190, 255);
        public static readonly Color32 SoftInk = new Color32(112, 92, 88, 255);
        public static readonly Color32 Mint = new Color32(184, 230, 196, 255);

        // 우리와 상대. 어두운 띠 위의 글과 밝은 판의 바탕이 따로다.
        public static readonly Color32 AllyText = new Color32(150, 214, 255, 255);
        public static readonly Color32 EnemyText = new Color32(255, 190, 150, 255);
        public static readonly Color32 EnemyArrow = new Color32(255, 138, 76, 255);
        public static readonly Color32 AllyFill = new Color32(205, 232, 250, 255);
        public static readonly Color32 EnemyFill = new Color32(255, 219, 198, 255);
        public static readonly Color32 Rush = new Color32(214, 64, 58, 255);
        public static readonly Color32 Gold = new Color32(255, 210, 92, 255);
        public static readonly Color32 DotOff = new Color32(120, 110, 118, 255);

        // 아직 얻지 못한 스티커의 그림자
        public static readonly Color32 StickerShadow = new Color32(58, 50, 60, 70);
        public static readonly Color32 Charging = new Color32(255, 246, 220, 255);
    }
}
