using System;
using UnityEngine;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 새 아이콘(Art/Painted/Icons, M10b S5b)을 임시 아이콘 위에 덮는 곳. 새 그림이 있는 이름은 새 그림을, 없는 이름은 임시 그림을 쓴다.
    /// 새 그림은 임시 그림과 이름(SPR_Icon_&lt;이름&gt;)이 같고 폴더만 다르다. 그림은 먼저 Build Painted Art 로 들여와 있어야 한다.
    /// 아이템은 모두 새 그림을 쓴다 (M10i).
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

        /// <summary>축제의 표. 아이템이 아니다.</summary>
        internal const string TicketName = "Ticket";

        /// <summary>HUD 의 "오늘 축제" 깃발. 아이템이 아니다.</summary>
        internal const string FestivalName = "Festival";

        /// <summary>HUD 의 먹은 표시. 아이템이 아니다.</summary>
        internal const string FedName = "Fed";

        private const string SpritePrefix = "/SPR_Icon_";
        private const string PngExtension = ".png";

        /// <summary>
        /// 새 그림이 있는 아이콘의 이름 (아이템 id, 동전, 톱니, 날씨, 표, 깃발, 먹은 표시). 앞의 열은 첫날에 보이는 것들이고 (봄 가게의 캣닢·호박 씨앗과 캣닢은 S5c),
        /// 그 뒤의 열셋은 축사의 산출물, 공방의 가공품, 요리다 (M11b S16. 이것들은 임시 그림이 없다. PlaceholderFarming.IsPaintedOnly).
        /// 그 뒤의 다섯은 부엌의 재료 줄에 서는 물고기 둘과 채집물 둘과 양배추다 (M11c S20, §9 187. 임시 그림은 남아 있고 여기서 새 그림으로 바뀐다).
        /// 그 뒤의 열하나는 마지막까지 16 px 이던 씨앗 봉투 둘, 작물 둘, 물고기 셋, 채집물 넷이다 (M11c 병합 뒤. 임시 그림은 위와 같이 남아 있다).
        /// 그 뒤의 셋은 HUD 의 날씨 그림이다 (M10g S2, PlaceholderSeasons.LoadWeatherIcon. 임시 그림은 남아 있다).
        /// 그 뒤의 열은 기본 가구 여덟과 집들이 깔개와 집 넓히기다 (M10h. 임시 그림이 없다. PlaceholderFarming.IsPaintedOnly).
        /// 그 뒤의 열여섯은 기념 가구 여덟과 축제 가구 여덟이고 (M10i. 임시 그림이 없다), 끝의 셋은 축제의 표, HUD 의 깃발과 먹은 표시다 (M10i. 임시 그림이 없다. CreateRetiredFiles).
        /// 일흔한 장 모두 Art/Pipeline 의 make_icons.py 가 코드로 그린다 (앞의 열도 M11c S20 에 생성 그림에서 코드 그림으로 바꿨다).
        /// Hoe 와 WateringCan 은 M11 에서 아이템이 없어졌고 그림도 지웠다 (§9 178, PaintedArtBuilder.CreateRetiredFiles).
        /// </summary>
        internal static string[] Names()
        {
            return new[]
            {
                "RadishSeeds", "CarrotSeeds", "Radish", "Carrot", "FishingRod", "CatnipSeeds", "PumpkinSeeds", "Catnip", CoinName, GearName,
                "Egg", "Milk", "Cheese", "PickledEgg", "AgedCheese",
                "FishSkewer", "Salad", "HotPot", "Pudding", "CatnipCookie", "CarrotCake", "CheeseOmelet", "EggSalad",
                "Minnow", "Trout", "Mushroom", "Clover", "Cabbage",
                "CabbageSeeds", "TomatoSeeds", "Pumpkin", "Tomato", "Smelt", "Carp", "Catfish", "Dandelion", "Berry", "Acorn", "Pinecone",
                "WeatherClear", "WeatherRain", "WeatherSnow",
                "Chair", "Table", "Rug", "PlantPot", "CatnipPillow", "FishTank", "PumpkinLamp", "PineTree", "WelcomeRug",
                PlaceholderDecor.ExpansionIconName,
                "TrophyCrops", "TrophyFish", "TrophyForage", "TrophyRanch", "TrophyDishes", "TrophyFurniture", "TrophyPets", "TrophyResidents",
                "TulipVase", "FlowerArch", "ShellChime", "FishFlag", "AcornBasket", "LeafLamp", "IceLantern", "SnowCat",
                TicketName, FestivalName, FedName,
            };
        }

        /// <summary>화풍 그림으로 바뀐 표, 깃발, 먹은 표시의 임시 그림 (M10i). 남아 있으면 빌더가 지운다. 아이템의 임시 아이콘은 PlaceholderFarming 이 지운다.</summary>
        internal static string[] CreateRetiredFiles()
        {
            return new[]
            {
                PlaceholderFarming.RetiredIconPath(TicketName), PlaceholderFarming.RetiredIconPath(FestivalName), PlaceholderFarming.RetiredIconPath(FedName),
            };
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
            return IsPainted(name) ? Load(name) : placeholder;
        }

        /// <summary>그 이름의 새 아이콘. 들여와 있지 않으면 멈춘다.</summary>
        internal static Sprite Load(string name)
        {
            return LoadRequiredAsset<Sprite>(SpritePath(name));
        }
    }
}
