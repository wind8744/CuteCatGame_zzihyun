using System;
using UnityEngine;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 새 아이콘(Art/Painted/Icons, M10b S5b)을 임시 아이콘 위에 덮는 곳. 새 그림이 있는 이름은 새 그림을, 없는 이름은 임시 그림을 쓴다.
    /// 새 그림은 임시 그림과 이름(SPR_Icon_&lt;이름&gt;)이 같고 폴더만 다르다. 그림은 먼저 Build Painted Art 로 들여와 있어야 한다.
    /// 나머지 아이템은 M10d 까지 임시 아이콘(Point, 16 px)을 쓴다. 두 규칙은 파일마다 따로 들여와 섞여도 서로를 바꾸지 않는다.
    /// </summary>
    internal static class PaintedIcons
    {
        /// <summary>새 아이콘의 폴더. Art/Pipeline/make_icons.py 가 쓴다.</summary>
        internal const string IconsFolder = PaintedArtBuilder.PaintedFolder + "/Icons";

        /// <summary>새 아이콘을 담는 아틀라스 (PaintedArt.json 의 _atlas).</summary>
        internal const string AtlasName = "ATL_Icons";

        /// <summary>재화 표시의 동전. 아이템이 아니다.</summary>
        internal const string CoinName = "Coin";

        /// <summary>설정 톱니. 아이템이 아니다.</summary>
        internal const string GearName = "Gear";

        private const string SpritePrefix = "/SPR_Icon_";
        private const string PngExtension = ".png";

        /// <summary>
        /// 새 그림이 있는 아이콘의 이름 (아이템 id, 동전, 톱니). 첫날에 보이는 것들이다 (봄 가게의 캣닢·호박 씨앗과 캣닢은 S5c).
        /// Hoe 와 WateringCan 은 M11 에서 아이템이 없어져 그림만 남았다 (지우는 에셋은 아이템 둘뿐이다. 목록과 아틀라스는 그대로 지킨다).
        /// </summary>
        internal static string[] Names()
        {
            return new[] { "Hoe", "WateringCan", "RadishSeeds", "CarrotSeeds", "Radish", "Carrot", "FishingRod", "CatnipSeeds", "PumpkinSeeds", "Catnip", CoinName, GearName };
        }

        /// <summary>그 이름의 새 아이콘 경로.</summary>
        internal static string SpritePath(string name)
        {
            return IconsFolder + SpritePrefix + name + PngExtension;
        }

        /// <summary>그 이름에 새 아이콘이 있는가.</summary>
        internal static bool IsPainted(string name)
        {
            return Array.IndexOf(Names(), name) >= 0;
        }

        /// <summary>
        /// 그 이름에 쓸 아이콘. 새 그림이 있는 이름이면 새 그림을, 아니면 placeholder 를 돌려준다.
        /// 새 그림이 들여와 있지 않으면 임시 그림으로 조용히 물러서지 않고 멈춘다 (먼저 CatGames/Setup/Build Painted Art).
        /// </summary>
        internal static Sprite Resolve(string name, Sprite placeholder)
        {
            return IsPainted(name) ? LoadRequiredAsset<Sprite>(SpritePath(name)) : placeholder;
        }
    }
}
