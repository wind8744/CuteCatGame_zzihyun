using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 농사와 경제의 임시 데이터와 그림. 아이템 표(값 포함)와 작물 표가 SO 에셋 값의 원본이고 (빌더는 실행할 때마다 모든 필드를 다시 쓴다),
    /// 표의 검증, 작물 타일과 아이콘(아이템마다 하나, 동전 하나) 그리기, 아이템·작물·카탈로그·게임 설정 에셋 만들기를 맡는다.
    /// 그림은 화면을 보지 않고 정한 출발값이다. 캡처를 보고 고칠 때는 에셋이 아니라 여기를 고치고 빌더를 다시 돌린다.
    /// </summary>
    internal static class PlaceholderFarming
    {
        internal const string ItemIconsFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Items";
        internal const string CatalogAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_ItemCatalog_Main.asset";
        internal const string GameSettingsAssetPath =
            PlaceholderWorldBuilder.DataFolder + "/SO_GameSettings_Main.asset";

        /// <summary>재화 표시와 가게 창이 쓰는 동전 아이콘. 아이템이 아니라서 카탈로그에 없다. 씬 빌더가 이 경로로 다시 불러온다.</summary>
        internal const string CoinIconPath = ItemIconsFolder + IconSpritePrefix + CoinIconName + PngExtension;

        /// <summary>재화 표시와 가게 창이 쓰는 동전. 새 아이콘(M10b S5b)이 임시 그림을 덮는다. 씬 빌더는 씬을 연 뒤에 이것으로 다시 불러온다.</summary>
        internal static Sprite LoadCoinIcon()
        {
            return PaintedIcons.Resolve(PaintedIcons.CoinName, LoadRequiredAsset<Sprite>(CoinIconPath));
        }

        /// <summary>가방(= 핫바)의 칸 수. SO_GameSettings_Main 과 Game 씬의 핫바 조립이 함께 쓴다.</summary>
        internal const int BagSlotCount = 12;

        /// <summary>가게 창의 줄 수. Game 씬의 가게 창 조립과 표의 검증(계절마다 파는 씨앗의 수)이 함께 쓴다.</summary>
        internal const int ShopRowCount = 3;

        // 하루와 무관한 수치 (SO_GameSettings_Main). 주기 저장 간격과 안내가 떠 있는 시간은 실제 시간(초)이다.
        private const float AutoSaveSeconds = 30f;
        private const float NoticeSeconds = 1.5f;

        // 한 번만 일러 주는 안내 (공방의 일꾼, M11b S18) 가 떠 있는 시간과, 이만큼을 못 채우고 덮이면 다시 띄우는 시간 (실제 시간, 초).
        private const float HintSeconds = 3f;
        private const float HintMinSeconds = 1f;

        // 가질 수 있는 재화의 상한 (SO_GameSettings_Main). 아이템의 값은 이보다 클 수 없다.
        internal const int MaxCoins = 999999;

        // 누른 채 갈고 심기에서 간 칸을 심기까지의 쉼 (SO_GameSettings_Main, 게임 시간, 초).
        internal const float FarmTaskSeconds = 0.2f;

        // 걷는 주민의 다음 칸이 차 있을 때 기다리는 시간 (SO_GameSettings_Main, 게임 시간, 초). 마주 오는 고양이가 한 칸(주민 속도 2 칸/초로 약 0.5초)을
        // 비켜 지나갈 만큼이고, 그 뒤로는 돌아가거나 지나간다. 길 위에 선 플레이어 앞에서 오래 서 있지 않는다.
        internal const float CellWaitSeconds = 0.6f;

        // 탭한 프레임에 열린 창이 버튼을 받지 않는 시간 (SO_GameSettings_Main, 실제 시간, 초). 광클의 두 탭 사이(0.1–0.2초)보다 조금 길고,
        // 창을 보고 버튼을 고르는 데 걸리는 시간(0.4초 넘게)보다 짧아 느껴지지 않는다.
        internal const float WindowTapGuardSeconds = 0.25f;

        // 으뜸 버튼이 재화를 쓰는 확인 창(넓히기)이 버튼도 키도 받지 않는 시간 (SO_GameSettings_Main, 실제 시간, 초, M11 R2).
        // 밭일의 박자 (한 칸 걷고 누르기, 0.3–0.5초) 하나를 넘긴다: 줄 끝의 표지판에서 창이 뜬 뒤의 다음 누름이 사지 않는다.
        // 창의 글자 세 줄을 읽는 시간보다 짧아 일부러 사는 사람은 기다리지 않는다.
        internal const float SpendGuardSeconds = 0.5f;

        // 밭 가까이의 카메라 (SO_GameSettings_Main). 흙의 사각형에서 3칸 안이면 흙 전체가 보이게 치우친다 (큰길에서 밭으로 들어서는 거리).
        // 위 띠는 시계 줄(캔버스 1080 중 아래 여백까지 108, 가장 낮은 19.5:9 캔버스에서 약 11 %)에 여유를 둔 값, 아래 띠는 안내의 아랫단 여백이다.
        internal const float FarmCameraRange = 3f;

        // 그 바깥 1.5칸에 걸쳐 치우침을 줄인다 (M10d S7). 경계에서 켜고 끄면 조이스틱으로 경계를 오가는 동안 카메라가 0.15초씩 미끄러진다.
        // 1.5칸은 걷기 속도(4칸/초)로 약 0.4초라 SmoothDamp(0.15초)보다 길어 옮겨 가는 것이 걸음에 붙어 보인다.
        internal const float FarmCameraBlend = 1.5f;

        // 좌우는 따로다 (M11 R1). 끝 단계의 밭(10칸)이 16:9 화면(13.3칸)에 가까워, 좌우로 3칸을 붙들면 고양이가 화면 끝 반 칸까지 밀리고
        // 1.5칸에 걸쳐 놓는 동안 카메라가 걸음의 5배로 돈다 (계산과 시험 FarmCameraWalkTests). 붙드는 거리 1.5칸은 표지판 (15, 9) 의 동쪽에 선 자리 (16, 9) 까지다:
        // 표지판 곁의 어느 자리에서 사도 살 땅 전체가 보이고 산 순간 카메라가 움직이지 않는다. 그 바깥 4.5칸에 걸쳐 고르게 놓아 최고 속도가 걸음의 2배쯤이다.
        // 좌우 여유 0.2: 치우쳐도 고양이가 화면 좌우 끝에서 너비의 20 % (16:9 에서 2.7칸, 667 pt 폭에서 133 pt) 안쪽에 남는다. 엄지가 쉬는 자리의 바깥이다.
        // 더 크면 16:9 에서 표지판 아래 (15, 8) 에 섰을 때 밭의 왼쪽 열이 잘린다 (0.2125 까지 안 잘린다).
        internal const float FarmCameraSideRange = 1.5f;
        internal const float FarmCameraSideBlend = 4.5f;
        internal const float CameraSideKeep = 0.2f;
        internal const float CameraTopInset = 0.12f;
        internal const float CameraBottomInset = 0.04f;

        // 가방에 든 것의 표시 (SO_GameSettings_Main, 실제 시간, M10c R2). 1.2초: 안내(1.5초)보다 짧은 곁눈질 신호이고, 밭 끌기의 칸 사이(0.2초 + 걷기)보다
        // 길어 연달아 거둔 수가 한 표시에 쌓인다. 튐은 0.24초에 1.12배: 칸이 커진 것이 보이되 이웃 지도 버튼에 닿지 않는다.
        internal const float GainShowSeconds = 1.2f;
        internal const float GainBounceSeconds = 0.24f;
        internal const float GainBounceScale = 1.12f;

        // 심을 씨앗을 고르라고 펼친 가방 판에서 고를 것이 아닌 칸의 비침 (M10f S1).
        internal const float SlotDimAlpha = 0.3f;

        // 고를 칸의 그림이 숨 쉬듯 커졌다 돌아온다 (M10f 고침 1): 옅은 칸들 사이에서 어디를 눌러야 하는지 눈이 간다.
        internal const float SlotPulseScale = 1.16f;
        internal const float SlotPulseSeconds = 0.9f;

        // 출하 상자가 고른 씨앗이나 가구를 팔기 전의 물음 (M10f S1 나, 실제 시간). 비싼 요리를 먹기 전의 물음과 같은 값이다.
        private const float ShipConfirmSeconds = 3f;
        private const float ShipConfirmMinGapSeconds = 0.4f;

        // 가게 줄의 여러 개 버튼이 한 번에 사는 수 (SO_GameSettings_Main, M11 S5). 넓힌 밭 40 칸의 씨앗을 네 누름에 산다.
        // 씨앗 한 묶음(99)에 들어가야 빈 칸 하나로 산다 (아래 검증).
        internal const int ShopBulkCount = 10;

        // 값이 없는 아이템의 값 칸. 도구는 사지도 팔지도 못하고, 수확물은 사지 못한다.
        private const int NoPrice = 0;

        // 씨앗의 파는 값은 사는 값을 이 수로 나눈 몫이다 (절반, 나머지는 버린다). 되팔아 재화를 벌 수 없다.
        private const int SeedSellDivisor = 2;

        // 씨앗이 아닌 아이템의 작물 칸.
        private const string NoCrop = "";

        // 물고기와 채집물의 묶음과 시작 수량 (수확물과 같다).
        private const int WildMaxStack = 99;
        private const int WildStartingCount = 0;

        // 가구의 묶음과 시작 수량.
        private const int FurnitureMaxStack = 99;
        private const int FurnitureStartingCount = 0;

        private const string ItemAssetPrefix = "/SO_Item_";
        private const string CropAssetPrefix = "/SO_Crop_";
        private const string IconSpritePrefix = "/SPR_Icon_";
        private const string CropTilePrefix = "Crop";
        private const string CoinIconName = "Coin";
        private const string AssetExtension = ".asset";
        private const string PngExtension = ".png";

        // 작물 그림의 배율 (M10b S4f). 타일의 변환으로 칸의 가운데를 중심으로 줄여, 흙(한 칸 그대로)의 가운데에 심긴 것처럼 보인다.
        // 다 자란 작물의 보이는 크기가 약 0.5 칸이 되어 0.6 칸의 고양이보다 조금 작다. 동작의 대상은 칸 단위라 그대로다.
        internal const float CropScale = 0.75f;

        // 그림의 가운데. 한 변이 짝수라 가운데는 두 픽셀 사이다.
        private const float Center = (PlaceholderArt.TileSize - 1) * 0.5f;

        /// <summary>
        /// 아이템 표: id, 종류, 최대 묶음, 시작 수량, (씨앗이면) 심기는 작물의 id, 가게에서 사는 값, 출하해서 파는 값.
        /// 이 순서가 카탈로그의 순서이고 새 게임의 가방에 시작 물품이 놓이는 칸의 순서다. id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// 새 게임은 봄에 심을 수 있는 씨앗 두 가지와 낚싯대로 시작한다 (낚싯대는 주인이 끝 칸에 따로 놓는다).
        /// 괭이와 물뿌리개는 M11 에서 없앴다 (§9 171, CreateRetiredItemIds). 씨앗의 파는 값은 사는 값의 절반이다 (나머지는 버린다).
        /// 사는 값이 있는 아이템 가운데 그 계절에 심을 수 있는 씨앗이 이 순서대로 가게 창의 줄이 된다.
        /// 새 아이템은 끝에 붙인다 (앞의 순서가 바뀌면 시작 물품의 칸과 가게의 줄이 바뀐다).
        /// 낚싯대 뒤의 열하나는 물고기와 채집물이다. 그 표(PlaceholderWilds.CreateSpecs)의 순서대로 붙는다.
        /// 그 뒤의 둘은 축사의 산출물이다. 그 표(PlaceholderRanch.CreateProducts)의 순서대로 붙는다.
        /// 그 뒤의 여섯은 요리다. 그 표(PlaceholderCooking.CreateDishes)의 앞의 FirstDishCount 개가 순서대로 붙는다.
        /// 그 뒤의 열여섯은 가구다 (가구 여덟과 도감의 기념 가구 여덟). 그 표(PlaceholderDecor.CreateFurniture)의 순서대로 붙는다.
        /// 그 뒤의 셋은 공방의 가공품이다 (M11b). 그 표(PlaceholderAtelier.CreateGoods)의 순서대로 붙는다.
        /// 끝의 둘은 가공품을 쓰는 요리다 (M11b S14, 요리의 표의 나머지). 새 아이템은 늘 끝에 붙인다 (앞의 번호가 밀리지 않게).
        /// </summary>
        internal static ItemSpec[] CreateItemSpecs()
        {
            var items = new List<ItemSpec>
            {
                new ItemSpec("CatnipSeeds", ItemKind.Seed, 99, 6, "Catnip", 10, 5),
                new ItemSpec("CarrotSeeds", ItemKind.Seed, 99, 6, "Carrot", 20, 10),
                new ItemSpec("PumpkinSeeds", ItemKind.Seed, 99, 0, "Pumpkin", 40, 20),
                new ItemSpec("Catnip", ItemKind.Produce, 99, 0, NoCrop, NoPrice, 25),
                new ItemSpec("Carrot", ItemKind.Produce, 99, 0, NoCrop, NoPrice, 60),
                new ItemSpec("Pumpkin", ItemKind.Produce, 99, 0, NoCrop, NoPrice, 130),
                new ItemSpec("TomatoSeeds", ItemKind.Seed, 99, 0, "Tomato", 30, 15),
                new ItemSpec("RadishSeeds", ItemKind.Seed, 99, 0, "Radish", 15, 7),
                new ItemSpec("CabbageSeeds", ItemKind.Seed, 99, 0, "Cabbage", 50, 25),
                new ItemSpec("Tomato", ItemKind.Produce, 99, 0, NoCrop, NoPrice, 100),
                new ItemSpec("Radish", ItemKind.Produce, 99, 0, NoCrop, NoPrice, 35),
                new ItemSpec("Cabbage", ItemKind.Produce, 99, 0, NoCrop, NoPrice, 170),
                new ItemSpec("FishingRod", ItemKind.FishingRod, 1, 1, NoCrop, NoPrice, NoPrice),
            };

            // 물고기와 채집물은 수확물과 같은 종류다 (출하하고 선물한다). 사지 못하고, 가방에 없이 시작한다.
            PlaceholderWilds.WildSpec[] wilds = PlaceholderWilds.CreateSpecs();
            for (int i = 0; i < wilds.Length; i++)
            {
                items.Add(new ItemSpec(
                    wilds[i].Id, ItemKind.Produce, WildMaxStack, WildStartingCount, NoCrop, NoPrice, wilds[i].SellPrice));
            }

            // 축사의 산출물도 수확물과 같은 종류다 (출하하고 선물한다). 묶음과 시작 수량은 물고기·채집물과 같다.
            PlaceholderRanch.ProductSpec[] products = PlaceholderRanch.CreateProducts();
            for (int i = 0; i < products.Length; i++)
            {
                items.Add(new ItemSpec(
                    products[i].Id, ItemKind.Produce, WildMaxStack, WildStartingCount, NoCrop, NoPrice,
                    products[i].SellPrice));
            }

            // 요리도 수확물과 같은 종류다 (출하하고 선물한다). 먹을 수 있는가는 레시피의 결과인가로 답한다.
            PlaceholderCooking.DishSpec[] dishes = PlaceholderCooking.CreateDishes();
            for (int i = 0; i < PlaceholderCooking.FirstDishCount; i++)
            {
                items.Add(new ItemSpec(
                    dishes[i].Id, ItemKind.Produce, WildMaxStack, WildStartingCount, NoCrop, NoPrice, dishes[i].SellPrice));
            }

            // 가구는 새 종류다 (선물도 밭일도 아니다). 가게의 값은 꾸미기의 수치가 갖고 여기의 사는 값은 없다. 파는 값은 가구 표의 것이다.
            PlaceholderDecor.FurnitureSpec[] furniture = PlaceholderDecor.CreateFurniture();
            for (int i = 0; i < furniture.Length; i++)
            {
                items.Add(new ItemSpec(
                    furniture[i].Id, ItemKind.Furniture, FurnitureMaxStack, FurnitureStartingCount, NoCrop, NoPrice,
                    furniture[i].SellPrice));
            }

            // 공방의 가공품도 수확물과 같은 종류다 (출하하고 선물한다). 묶음과 시작 수량은 축사의 산출물과 같다.
            PlaceholderAtelier.GoodSpec[] goods = PlaceholderAtelier.CreateGoods();
            for (int i = 0; i < goods.Length; i++)
            {
                items.Add(new ItemSpec(
                    goods[i].Id, ItemKind.Produce, WildMaxStack, WildStartingCount, NoCrop, NoPrice, goods[i].SellPrice));
            }

            // 나머지 요리 (M11b S14). 앞의 여섯과 같은 종류다.
            for (int i = PlaceholderCooking.FirstDishCount; i < dishes.Length; i++)
            {
                items.Add(new ItemSpec(
                    dishes[i].Id, ItemKind.Produce, WildMaxStack, WildStartingCount, NoCrop, NoPrice, dishes[i].SellPrice));
            }

            return items.ToArray();
        }

        /// <summary>
        /// 없앤 아이템의 id (M11: 괭이, 물뿌리개). 빌더가 그 아이템의 에셋(SO_Item_&lt;id&gt;)을 지우고, 아이템 표가 이 id 를 다시 쓰지 못하게 막는다
        /// ("inventory" 버전 2 까지의 저장을 읽을 때 이 id 의 칸을 비운다. InventorySaveCodec.IsRetiredFarmTool).
        /// 아이콘 그림도 지운다 (M11 R2, §9 178): 임시 그림은 여기서 (RetiredIconPath), 새 그림은 그림 들이기가 (PaintedArtBuilder.CreateRetiredFiles).
        /// 동작 버튼의 그림(SPR_Action_*)은 지우지 않는다 (갈기와 물의 그림이 그 도구의 모양이다).
        /// </summary>
        internal static string[] CreateRetiredItemIds()
        {
            return new[] { "Hoe", "WateringCan" };
        }

        /// <summary>없앤 아이템의 에셋 경로.</summary>
        internal static string RetiredItemAssetPath(string id)
        {
            return PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + id + AssetExtension;
        }

        /// <summary>아무도 그리지 않게 된 임시 아이콘의 경로 (없앤 아이템, 화풍 그림만 쓰는 아이템).</summary>
        internal static string RetiredIconPath(string id)
        {
            return ItemIconsFolder + IconSpritePrefix + id + PngExtension;
        }

        /// <summary>
        /// 화풍 그림만 있는 아이템이면 true: 축사의 산출물, 요리, 공방의 가공품 (M11b S16). 임시 그림을 그리지 않고, 남아 있던 임시 그림 파일은 빌더가 지운다.
        /// </summary>
        internal static bool IsPaintedOnly(string itemId)
        {
            return PlaceholderRanch.IsProduct(itemId) || PlaceholderCooking.IsDish(itemId) || PlaceholderAtelier.IsGood(itemId);
        }

        /// <summary>
        /// 작물 표: id, 다 자라는 데 걸리는 물 준 날의 수, 한 번의 수확량, 수확물의 아이템 id, 심을 수 있는 계절.
        /// id 는 저장 파일에 들어가므로 바꾸지 않는다.
        /// </summary>
        internal static CropSpec[] CreateCropSpecs()
        {
            return new[]
            {
                new CropSpec("Catnip", 2, 1, "Catnip", Seasons(Season.Spring, Season.Summer)),
                new CropSpec("Carrot", 3, 1, "Carrot", Seasons(Season.Spring, Season.Autumn)),
                new CropSpec("Pumpkin", 4, 1, "Pumpkin", Seasons(Season.Autumn)),
                new CropSpec("Tomato", 4, 1, "Tomato", Seasons(Season.Summer)),
                new CropSpec("Radish", 2, 1, "Radish", Seasons(Season.Winter)),
                new CropSpec("Cabbage", 5, 1, "Cabbage", Seasons(Season.Autumn, Season.Winter)),
            };
        }

        /// <summary>작물 색 표: 작물 id, 잎 색, 열매 색, 씨앗 색. 작물 타일과 씨앗·수확물 아이콘이 함께 쓴다.</summary>
        internal static CropPalette[] CreateCropPalettes()
        {
            return new[]
            {
                new CropPalette(
                    "Catnip",
                    new Color32(96, 174, 104, 255), new Color32(186, 140, 220, 255), new Color32(236, 220, 180, 255)),
                new CropPalette(
                    "Carrot",
                    new Color32(86, 160, 90, 255), new Color32(240, 150, 60, 255), new Color32(224, 200, 160, 255)),
                new CropPalette(
                    "Pumpkin",
                    new Color32(70, 140, 80, 255), new Color32(246, 206, 76, 255), new Color32(244, 232, 200, 255)),
                new CropPalette(
                    "Tomato",
                    new Color32(78, 150, 70, 255), new Color32(226, 70, 60, 255), new Color32(240, 214, 150, 255)),
                new CropPalette(
                    "Radish",
                    new Color32(110, 180, 96, 255), new Color32(236, 110, 150, 255), new Color32(214, 190, 150, 255)),
                new CropPalette(
                    "Cabbage",
                    new Color32(60, 130, 90, 255), new Color32(190, 230, 150, 255), new Color32(228, 226, 190, 255)),
            };
        }

        /// <summary>표가 서로 맞는지, 그릴 그림이 서로 다른지 확인한다. 하나라도 어긋나면 InvalidOperationException 이다. 에셋을 건드리지 않는다.</summary>
        internal static void Validate()
        {
            ItemSpec[] items = CreateItemSpecs();
            CropSpec[] crops = CreateCropSpecs();
            CropPalette[] palettes = CreateCropPalettes();

            ValidateItems(items, crops);
            ValidateCrops(items, crops, palettes);
            ValidateShopRows(items, crops);
            ValidateArt(items, crops, palettes);
        }

        /// <summary>작물 타일 스물네 장, 아이템마다 아이콘 한 장, 동전 아이콘 한 장을 만든다. Validate 를 통과한 표로만 부른다.</summary>
        internal static FarmArt BuildArt()
        {
            ItemSpec[] items = CreateItemSpecs();
            CropSpec[] crops = CreateCropSpecs();
            CropPalette[] palettes = CreateCropPalettes();
            CropStage[] stages = CreateStages();

            var art = new FarmArt();
            for (int i = 0; i < crops.Length; i++)
            {
                CropPalette palette = FindPalette(palettes, crops[i].Id);
                var tiles = new Tile[stages.Length];
                for (int stageIndex = 0; stageIndex < stages.Length; stageIndex++)
                {
                    // 배열의 자리가 곧 단계의 번호다 (CropDefinition 이 그 번호로 꺼낸다).
                    CropStage stage = stages[stageIndex];
                    Tile tile = PlaceholderArt.CreateTile(GetCropTileName(crops[i].Id, stage), PaintCropStage(stage, palette));

                    // 타일맵은 놓을 때 타일의 변환을 칸에 쓴다. LockTransform 으로 칸의 변환이 다른 코드에 덮이지 않게 한다.
                    tile.transform = Matrix4x4.Scale(new Vector3(CropScale, CropScale, 1f));
                    tile.flags = TileFlags.LockColor | TileFlags.LockTransform;
                    EditorUtility.SetDirty(tile);
                    tiles[stageIndex] = tile;
                }

                art.StageTiles.Add(crops[i].Id, tiles);
            }

            for (int i = 0; i < items.Length; i++)
            {
                if (IsPaintedOnly(items[i].Id))
                {
                    art.Icons.Add(items[i].Id, PaintedIcons.Load(items[i].Id));
                    continue;
                }

                string path = ItemIconsFolder + IconSpritePrefix + items[i].Id + PngExtension;
                // 임시 그림은 늘 그린다 (그림끼리 겹치지 않는지 보는 검증이 전부를 견준다). 새 아이콘이 있는 아이템은 그것을 쓴다 (M10b S5b).
                Sprite placeholder = PlaceholderArt.CreateSprite(path, PaintIcon(items[i], crops, palettes));
                art.Icons.Add(items[i].Id, PaintedIcons.Resolve(items[i].Id, placeholder));
            }

            art.Coin = PaintedIcons.Resolve(PaintedIcons.CoinName, PlaceholderArt.CreateSprite(CoinIconPath, PaintCoinIcon()));
            return art;
        }

        /// <summary>아이템·작물·카탈로그·게임 설정 에셋을 만들고 표의 값으로 모든 필드를 다시 쓴다.</summary>
        internal static void BuildDataAssets(FarmArt art)
        {
            ItemSpec[] itemSpecs = CreateItemSpecs();
            CropSpec[] cropSpecs = CreateCropSpecs();

            // 아이템과 작물이 서로를 가리킨다. 에셋을 전부 만든 뒤에 참조를 넣는다.
            var items = new Dictionary<string, ItemDefinition>();
            for (int i = 0; i < itemSpecs.Length; i++)
            {
                string path = PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemSpecs[i].Id + AssetExtension;
                items.Add(itemSpecs[i].Id, LoadOrCreateAsset<ItemDefinition>(path));
            }

            var crops = new Dictionary<string, CropDefinition>();
            for (int i = 0; i < cropSpecs.Length; i++)
            {
                string path = PlaceholderWorldBuilder.DataFolder + CropAssetPrefix + cropSpecs[i].Id + AssetExtension;
                crops.Add(cropSpecs[i].Id, LoadOrCreateAsset<CropDefinition>(path));
            }

            var catalogItems = new List<Object>();
            for (int i = 0; i < itemSpecs.Length; i++)
            {
                ItemSpec spec = itemSpecs[i];
                ItemDefinition item = items[spec.Id];
                SetString(item, "_id", spec.Id);
                // ItemKind 는 번호가 비어 있다 (없앤 괭이와 물뿌리개의 1 과 2). 선언 순서의 번호가 아니라 값으로 쓴다.
                SetEnumValue(item, "_kind", (int)spec.Kind);
                SetObject(item, "_icon", art.Icons[spec.Id]);
                SetInt(item, "_maxStack", spec.MaxStack);
                SetInt(item, "_startingCount", spec.StartingCount);
                SetInt(item, "_buyPrice", spec.BuyPrice);
                SetInt(item, "_sellPrice", spec.SellPrice);
                if (spec.Kind == ItemKind.Seed)
                {
                    SetObject(item, "_crop", crops[spec.CropId]);
                }
                else
                {
                    // 표에서 씨앗이 아니게 된 아이템에 예전 작물이 남지 않게 매번 비운다.
                    ClearObject(item, "_crop");
                }

                // 값으로 쓴 것이 그 종류로 읽히는지 본다. 번호와 값이 어긋나면 다른 종류가 들어간다.
                if (item.Kind != spec.Kind)
                {
                    throw new InvalidOperationException(
                        "아이템 " + spec.Id + " 의 종류가 표와 다르게 들어갔다: " + item.Kind + " != " + spec.Kind);
                }

                catalogItems.Add(item);
            }

            for (int i = 0; i < cropSpecs.Length; i++)
            {
                CropSpec spec = cropSpecs[i];
                CropDefinition crop = crops[spec.Id];
                SetString(crop, "_id", spec.Id);
                SetInt(crop, "_daysToGrow", spec.DaysToGrow);
                SetObject(crop, "_produce", items[spec.ProduceId]);
                SetInt(crop, "_harvestCount", spec.HarvestCount);
                SetObjectArray(crop, "_stageTiles", new List<Object>(art.StageTiles[spec.Id]));
                SetBoolArray(crop, "_growsInSeason", spec.GrowsInSeason);
            }

            var catalog = LoadOrCreateAsset<ItemCatalog>(CatalogAssetPath);
            SetObjectArray(catalog, "_items", catalogItems);

            // 카탈로그가 더는 가리키지 않게 된 뒤에 없앤 아이템의 에셋을 지운다 (.meta 도 함께). 이미 없으면 아무 일도 없다.
            DeleteRetiredItemAssets();

            var settings = LoadOrCreateAsset<GameSettings>(GameSettingsAssetPath);
            SetFloat(settings, "_autoSaveSeconds", AutoSaveSeconds);
            SetInt(settings, "_bagSlotCount", BagSlotCount);
            SetFloat(settings, "_noticeSeconds", NoticeSeconds);
            SetFloat(settings, "_hintSeconds", HintSeconds);
            SetFloat(settings, "_hintMinSeconds", HintMinSeconds);
            SetInt(settings, "_maxCoins", MaxCoins);
            SetFloat(settings, "_farmTaskSeconds", FarmTaskSeconds);
            SetFloat(settings, "_cellWaitSeconds", CellWaitSeconds);
            SetFloat(settings, "_windowTapGuardSeconds", WindowTapGuardSeconds);
            SetFloat(settings, "_spendGuardSeconds", SpendGuardSeconds);
            SetFloat(settings, "_farmCameraRange", FarmCameraRange);
            SetFloat(settings, "_farmCameraBlend", FarmCameraBlend);
            SetFloat(settings, "_farmCameraSideRange", FarmCameraSideRange);
            SetFloat(settings, "_farmCameraSideBlend", FarmCameraSideBlend);
            SetFloat(settings, "_cameraSideKeep", CameraSideKeep);
            SetFloat(settings, "_cameraTopInset", CameraTopInset);
            SetFloat(settings, "_cameraBottomInset", CameraBottomInset);
            SetFloat(settings, "_gainShowSeconds", GainShowSeconds);
            SetFloat(settings, "_gainBounceSeconds", GainBounceSeconds);
            SetFloat(settings, "_gainBounceScale", GainBounceScale);
            SetFloat(settings, "_slotDimAlpha", SlotDimAlpha);
            SetFloat(settings, "_slotPulseScale", SlotPulseScale);
            SetFloat(settings, "_slotPulseSeconds", SlotPulseSeconds);
            SetInt(settings, "_shopBulkCount", ShopBulkCount);
            SetFloat(settings, "_shipConfirmSeconds", ShipConfirmSeconds);
            SetFloat(settings, "_shipConfirmMinGapSeconds", ShipConfirmMinGapSeconds);
        }

        private static void DeleteRetiredItemAssets()
        {
            string[] retired = CreateRetiredItemIds();
            for (int i = 0; i < retired.Length; i++)
            {
                DeleteRetiredAsset(RetiredItemAssetPath(retired[i]));
                DeleteRetiredAsset(RetiredIconPath(retired[i]));
            }

            // 화풍 그림만 쓰게 된 아이템의 임시 그림 (S16).
            ItemSpec[] items = CreateItemSpecs();
            for (int i = 0; i < items.Length; i++)
            {
                if (IsPaintedOnly(items[i].Id))
                {
                    DeleteRetiredAsset(RetiredIconPath(items[i].Id));
                }
            }
        }

        private static void DeleteRetiredAsset(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) == null)
            {
                return;
            }

            // 쓰던 것을 끊은 것이 디스크에 적힌 뒤에 지운다.
            AssetDatabase.SaveAssets();
            if (!AssetDatabase.DeleteAsset(path))
            {
                throw Invalid("없앤 아이템의 에셋을 지우지 못했다: " + path);
            }
        }

        // ------------------------------------------------------------------ 검증

        private static void ValidateItems(ItemSpec[] items, CropSpec[] crops)
        {
            // 없앤 id 의 목록과 저장을 옮기는 코드가 아는 id 가 같아야 한다. 어긋나면 에셋만 지워지고 옛 저장의 칸이 "모르는 아이템"으로 읽힌다.
            string[] retired = CreateRetiredItemIds();
            for (int i = 0; i < retired.Length; i++)
            {
                if (!InventorySaveCodec.IsRetiredFarmTool(retired[i]))
                {
                    throw Invalid("없앤 아이템의 id 를 가방의 저장 옮김이 모른다: " + retired[i]);
                }
            }

            var ids = new HashSet<string>();
            int starterItemCount = 0;
            for (int i = 0; i < items.Length; i++)
            {
                ItemSpec item = items[i];
                RequireAsciiId("아이템", item.Id, i);
                if (!ids.Add(item.Id))
                {
                    throw Invalid("아이템 id 가 겹친다: " + item.Id);
                }

                // 옛 저장을 읽을 때 그 id 의 칸을 비우므로, 같은 id 의 새 아이템은 옛 저장에서 사라진다.
                if (InventorySaveCodec.IsRetiredFarmTool(item.Id) || Array.IndexOf(retired, item.Id) >= 0)
                {
                    throw Invalid("없앤 아이템의 id 를 다시 쓴다: " + item.Id);
                }

                if (item.Kind == ItemKind.None)
                {
                    throw Invalid("아이템의 종류가 None 이다: " + item.Id);
                }

                bool isSeed = item.Kind == ItemKind.Seed;
                bool hasCrop = !string.IsNullOrEmpty(item.CropId);
                if (isSeed && !hasCrop)
                {
                    throw Invalid("씨앗에 작물이 없다: " + item.Id);
                }

                if (!isSeed && hasCrop)
                {
                    throw Invalid("씨앗이 아닌 아이템에 작물이 있다: " + item.Id + " → " + item.CropId);
                }

                if (isSeed && FindCrop(crops, item.CropId) == null)
                {
                    throw Invalid("씨앗의 작물이 작물 표에 없다: " + item.Id + " → " + item.CropId);
                }

                // 수확물 아이콘의 색은 그 수확물을 내는 작물의 색 표에서 온다. 물고기와 채집물, 축사의 산출물, 요리, 공방의 가공품은 자기 표의 그림으로 그린다.
                if (item.Kind == ItemKind.Produce && !PlaceholderWilds.IsWild(item.Id)
                    && !PlaceholderRanch.IsProduct(item.Id) && !PlaceholderCooking.IsDish(item.Id)
                    && !PlaceholderAtelier.IsGood(item.Id)
                    && FindCropOfProduce(crops, item.Id) == null)
                {
                    throw Invalid("수확물을 내는 작물이 작물 표에 없다: " + item.Id);
                }

                if (item.MaxStack < 1)
                {
                    throw Invalid("최대 묶음이 1 보다 작다: " + item.Id + " = " + item.MaxStack);
                }

                if (item.StartingCount < 0 || item.StartingCount > item.MaxStack)
                {
                    throw Invalid(
                        "시작 수량이 0 과 최대 묶음 사이가 아니다: " + item.Id + " = " + item.StartingCount
                        + " (최대 묶음 " + item.MaxStack + ")");
                }

                if (item.StartingCount > 0)
                {
                    starterItemCount++;
                }

                // 여러 개 사기가 한 묶음에 들어가야 빈 칸 하나로 산다. 넘치면 빈 칸이 있어도 "가방이 가득"이 뜰 수 있다.
                if (item.BuyPrice > 0 && ShopBulkCount > item.MaxStack)
                {
                    throw Invalid("가게의 여러 개 사기가 최대 묶음보다 크다: " + item.Id + " = " + item.MaxStack + " < " + ShopBulkCount);
                }

                ValidatePrices(item);
            }

            // 시작 물품은 종류마다 한 칸을 쓴다 (시작 수량이 최대 묶음을 넘지 않으므로).
            if (starterItemCount > BagSlotCount)
            {
                throw Invalid("시작 물품의 종류가 가방의 칸보다 많다: " + starterItemCount + " > " + BagSlotCount);
            }
        }

        // 가게 창은 그 계절에 심을 수 있는 작물의 씨앗(사는 값이 있는 것)을 줄마다 하나씩 보인다.
        // 줄이 모자라면 팔지 못하는 씨앗이 생기고, 하나도 없으면 그 계절에 심을 것을 구할 길이 없다. ValidateCrops 를 통과한 표로만 부른다.
        private static void ValidateShopRows(ItemSpec[] items, CropSpec[] crops)
        {
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                int soldCount = 0;
                for (int i = 0; i < items.Length; i++)
                {
                    ItemSpec item = items[i];
                    if (item.Kind != ItemKind.Seed || item.BuyPrice <= 0)
                    {
                        continue;
                    }

                    if (FindCrop(crops, item.CropId).GrowsInSeason[season])
                    {
                        soldCount++;
                    }
                }

                if (soldCount < 1)
                {
                    throw Invalid("가게가 파는 씨앗이 하나도 없는 계절이 있다: " + (Season)season);
                }

                if (soldCount > ShopRowCount)
                {
                    throw Invalid(
                        "한 계절에 파는 씨앗이 가게 창의 줄보다 많다: " + (Season)season + " = " + soldCount + " > " + ShopRowCount);
                }
            }
        }

        // 가게는 씨앗만 팔고 출하 상자는 수확물과 씨앗을 받는다. 도구는 사지도 팔지도 못한다.
        // 씨앗에 사는 값이 없으면 다 쓴 뒤에 다시 구할 길이 없고, 수확물에 파는 값이 없으면 출하해도 재화가 늘지 않는다.
        // 씨앗의 파는 값은 사는 값의 절반이다. 사는 값보다 작아야 가게에서 사서 되팔아 재화를 벌 수 없다.
        // 가구도 출하한다 (파는 값이 있어야 한다). 사는 값은 여기에 없고, 파는 값이 얼마여야 하는가는 PlaceholderDecor 의 검증이 본다.
        // 도감의 기념 가구만은 파는 값이 없어야 한다 (출하하고 다시 받아 재화를 불릴 수 없다).
        private static void ValidatePrices(ItemSpec item)
        {
            if (item.BuyPrice < 0 || item.SellPrice < 0)
            {
                throw Invalid("값이 0 보다 작다: " + item.Id + " = 사는 값 " + item.BuyPrice + ", 파는 값 " + item.SellPrice);
            }

            if (item.BuyPrice > MaxCoins || item.SellPrice > MaxCoins)
            {
                throw Invalid(
                    "값이 재화의 상한보다 크다: " + item.Id + " = 사는 값 " + item.BuyPrice + ", 파는 값 " + item.SellPrice
                    + " (상한 " + MaxCoins + ")");
            }

            bool isSeed = item.Kind == ItemKind.Seed;
            bool isProduce = item.Kind == ItemKind.Produce;
            bool isFurniture = item.Kind == ItemKind.Furniture;
            if (!isSeed && item.BuyPrice > 0)
            {
                throw Invalid("씨앗이 아닌 아이템에 사는 값이 있다: " + item.Id + " = " + item.BuyPrice);
            }

            if (!isProduce && !isSeed && !isFurniture && item.SellPrice > 0)
            {
                throw Invalid("수확물도 씨앗도 가구도 아닌 아이템에 파는 값이 있다: " + item.Id + " = " + item.SellPrice);
            }

            if (isSeed && item.BuyPrice == 0)
            {
                throw Invalid("씨앗에 사는 값이 없다: " + item.Id);
            }

            if (isProduce && item.SellPrice == 0)
            {
                throw Invalid("수확물에 파는 값이 없다: " + item.Id);
            }

            if (isSeed && item.SellPrice == 0)
            {
                throw Invalid("씨앗에 파는 값이 없다: " + item.Id);
            }

            bool isReward = isFurniture && (PlaceholderDecor.IsTrophy(item.Id) || PlaceholderDecor.IsFestival(item.Id));
            if (isFurniture && !isReward && item.SellPrice == 0)
            {
                throw Invalid("가구에 파는 값이 없다: " + item.Id);
            }

            if (isReward && item.SellPrice != 0)
            {
                throw Invalid("기념·축제 가구에 파는 값이 있다: " + item.Id + " = " + item.SellPrice);
            }

            if (isSeed && item.SellPrice >= item.BuyPrice)
            {
                throw Invalid(
                    "씨앗의 파는 값이 사는 값보다 작지 않다 (되팔아 재화를 벌 수 있다): " + item.Id + " = 사는 값 " + item.BuyPrice
                    + ", 파는 값 " + item.SellPrice);
            }

            if (isSeed && item.SellPrice != item.BuyPrice / SeedSellDivisor)
            {
                throw Invalid(
                    "씨앗의 파는 값이 사는 값의 절반이 아니다: " + item.Id + " = 사는 값 " + item.BuyPrice + ", 파는 값 " + item.SellPrice);
            }
        }

        private static void ValidateCrops(ItemSpec[] items, CropSpec[] crops, CropPalette[] palettes)
        {
            var ids = new HashSet<string>();
            for (int i = 0; i < crops.Length; i++)
            {
                CropSpec crop = crops[i];
                RequireAsciiId("작물", crop.Id, i);
                if (!ids.Add(crop.Id))
                {
                    throw Invalid("작물 id 가 겹친다: " + crop.Id);
                }

                ItemSpec produce = FindItem(items, crop.ProduceId);
                if (produce == null)
                {
                    throw Invalid("작물의 수확물이 아이템 표에 없다: " + crop.Id + " → " + crop.ProduceId);
                }

                if (produce.Kind != ItemKind.Produce)
                {
                    throw Invalid("작물의 수확물의 종류가 Produce 가 아니다: " + crop.Id + " → " + produce.Id);
                }

                if (crop.DaysToGrow < 1)
                {
                    throw Invalid("작물의 일수가 1 보다 작다: " + crop.Id + " = " + crop.DaysToGrow);
                }

                if (crop.HarvestCount < 1)
                {
                    throw Invalid("작물의 수확량이 1 보다 작다: " + crop.Id + " = " + crop.HarvestCount);
                }

                if (FindPalette(palettes, crop.Id) == null)
                {
                    throw Invalid("작물 색 표에 빠진 작물이 있다: " + crop.Id);
                }

                // 계절의 번호가 자리다. 네 자리가 다 있어야 하고, 어느 계절에도 심을 수 없는 작물은 씨앗이 팔리지 않는다.
                if (crop.GrowsInSeason == null || crop.GrowsInSeason.Length != GameCalendar.SeasonCount)
                {
                    throw Invalid("작물의 계절이 네 자리가 아니다: " + crop.Id);
                }

                if (Array.IndexOf(crop.GrowsInSeason, true) < 0)
                {
                    throw Invalid("어느 계절에도 심을 수 없는 작물이다: " + crop.Id);
                }
            }
        }

        // 그림을 메모리에만 그려 본다. 줄 그림의 크기가 틀리면 여기서 멈추고, 전부(갈린 흙, 물 준 흙, 작물 스물넷, 아이템마다의 아이콘,
        // 출하 상자, 가게 좌판, 동전, 낚시의 찌와 느낌표)이 서로 다른 그림인지 확인한다. 같은 그림이 둘이면 화면에서 단계나 아이템을 구분할 수 없다.
        private static void ValidateArt(ItemSpec[] items, CropSpec[] crops, CropPalette[] palettes)
        {
            CropStage[] stages = CreateStages();
            for (int i = 0; i < stages.Length; i++)
            {
                if ((int)stages[i] != i)
                {
                    throw Invalid("작물 단계의 순서가 CropStage 의 값과 다르다: " + stages[i] + " != " + i);
                }
            }

            var names = new List<string>();
            var paintings = new List<Color32[]>();
            names.Add("SoilTilled");
            paintings.Add(PlaceholderArt.PaintTilledSoil());
            names.Add("SoilWatered");
            paintings.Add(PlaceholderArt.PaintWateredSoil());

            for (int i = 0; i < crops.Length; i++)
            {
                CropPalette palette = FindPalette(palettes, crops[i].Id);
                for (int stageIndex = 0; stageIndex < stages.Length; stageIndex++)
                {
                    names.Add(GetCropTileName(crops[i].Id, stages[stageIndex]));
                    paintings.Add(PaintCropStage(stages[stageIndex], palette));
                }
            }

            for (int i = 0; i < items.Length; i++)
            {
                if (IsPaintedOnly(items[i].Id))
                {
                    continue;
                }

                names.Add("Icon_" + items[i].Id);
                paintings.Add(PaintIcon(items[i], crops, palettes));
            }

            names.Add("ShippingBin");
            paintings.Add(PlaceholderArt.PaintShippingBin());
            names.Add("ShopStall");
            paintings.Add(PlaceholderArt.PaintShopStall());
            names.Add("Icon_" + CoinIconName);
            paintings.Add(PaintCoinIcon());
            names.Add("FishingBobber");
            paintings.Add(PlaceholderWilds.PaintBobber());
            names.Add("FishingAlert");
            paintings.Add(PlaceholderWilds.PaintAlert());

            for (int i = 0; i < paintings.Count; i++)
            {
                for (int other = i + 1; other < paintings.Count; other++)
                {
                    if (AreSamePixels(paintings[i], paintings[other]))
                    {
                        throw Invalid("임시 그림 둘이 같다: " + names[i] + ", " + names[other]);
                    }
                }
            }
        }

        // id 는 저장 파일과 에셋 이름에 들어간다. 영어 글자와 숫자만 쓴다.
        private static void RequireAsciiId(string label, string id, int index)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw Invalid(index + "번째 " + label + "에 id 가 없다");
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';
                if (!isLetter && !isDigit)
                {
                    throw Invalid(label + " id 에 영어 글자와 숫자가 아닌 글자가 있다: " + id);
                }
            }
        }

        internal static bool AreSamePixels(Color32[] first, Color32[] second)
        {
            if (first.Length != second.Length)
            {
                return false;
            }

            for (int i = 0; i < first.Length; i++)
            {
                if (first[i].r != second[i].r || first[i].g != second[i].g
                    || first[i].b != second[i].b || first[i].a != second[i].a)
                {
                    return false;
                }
            }

            return true;
        }

        private static ItemSpec FindItem(ItemSpec[] items, string id)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Id == id)
                {
                    return items[i];
                }
            }

            return null;
        }

        private static CropSpec FindCrop(CropSpec[] crops, string id)
        {
            for (int i = 0; i < crops.Length; i++)
            {
                if (crops[i].Id == id)
                {
                    return crops[i];
                }
            }

            return null;
        }

        // 그 아이템을 수확물로 내는 첫 작물.
        private static CropSpec FindCropOfProduce(CropSpec[] crops, string produceId)
        {
            for (int i = 0; i < crops.Length; i++)
            {
                if (crops[i].ProduceId == produceId)
                {
                    return crops[i];
                }
            }

            return null;
        }

        private static CropPalette FindPalette(CropPalette[] palettes, string cropId)
        {
            for (int i = 0; i < palettes.Length; i++)
            {
                if (palettes[i].CropId == cropId)
                {
                    return palettes[i];
                }
            }

            return null;
        }

        // 작물 표의 "심을 수 있는 계절" 칸. 계절의 번호가 배열의 자리다.
        private static bool[] Seasons(params Season[] seasons)
        {
            var grows = new bool[GameCalendar.SeasonCount];
            for (int i = 0; i < seasons.Length; i++)
            {
                grows[(int)seasons[i]] = true;
            }

            return grows;
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("농사 표나 임시 그림이 틀렸다. " + problem);
        }

        // ------------------------------------------------------------------ 작물 타일

        // 작물 타일 배열의 순서. CropStage 의 값(0 ~ 3)과 같은 순서여야 한다 (ValidateArt).
        private static CropStage[] CreateStages()
        {
            return new[] { CropStage.Seed, CropStage.Sprout, CropStage.Growing, CropStage.Mature };
        }

        // PlaceholderArt.CreateTile 이 SPR_Tile_ 과 TILE_ 을 앞에 붙인다: TILE_Crop<작물>_<단계>.
        private static string GetCropTileName(string cropId, CropStage stage)
        {
            return CropTilePrefix + cropId + "_" + stage.ToString();
        }

        // 작물 타일은 흙 그림 위에 겹쳐 그리므로 배경이 투명하다.
        private static Color32[] PaintCropStage(CropStage stage, CropPalette palette)
        {
            switch (stage)
            {
                case CropStage.Seed:
                    return PaintSeedStage(palette.Seed);
                case CropStage.Sprout:
                    return PaintSproutStage(palette.Leaf);
                case CropStage.Growing:
                    return PaintGrowingStage(palette.Leaf);
                case CropStage.Mature:
                    return PaintMatureStage(palette.Leaf, palette.Fruit);
                default:
                    throw Invalid("모르는 작물 단계다: " + stage);
            }
        }

        // 흙 위에 뿌린 씨앗 세 알.
        private static Color32[] PaintSeedStage(Color32 seed)
        {
            Color32[] pixels = NewClearCanvas();
            PaintRun(pixels, 4, 5, 5, seed);
            PaintRun(pixels, 9, 10, 7, seed);
            PaintRun(pixels, 6, 7, 10, seed);
            return pixels;
        }

        // 줄기 하나와 양쪽으로 벌어진 떡잎.
        private static Color32[] PaintSproutStage(Color32 leaf)
        {
            Color32[] pixels = NewClearCanvas();
            for (int y = 3; y <= 6; y++)
            {
                PaintRun(pixels, 7, 8, y, leaf);
            }

            PlaceholderArt.SetPixel(pixels, 5, 7, leaf);
            PlaceholderArt.SetPixel(pixels, 6, 7, leaf);
            PlaceholderArt.SetPixel(pixels, 6, 8, leaf);
            PlaceholderArt.SetPixel(pixels, 9, 7, leaf);
            PlaceholderArt.SetPixel(pixels, 10, 7, leaf);
            PlaceholderArt.SetPixel(pixels, 9, 8, leaf);
            return pixels;
        }

        // 짧은 줄기 위의 작은 잎 뭉치. 줄기는 잎 뭉치의 아랫변(y 5)에 닿게 y 4 까지 올린다.
        private static Color32[] PaintGrowingStage(Color32 leaf)
        {
            Color32[] pixels = NewClearCanvas();
            for (int y = 1; y <= 4; y++)
            {
                PaintRun(pixels, 7, 8, y, leaf);
            }

            FillCircle(pixels, Center, Center, 3.5f, leaf);
            return pixels;
        }

        // 큰 잎 뭉치 가운데에 열매가 보인다. 열매의 흰 점은 윤기다.
        private static Color32[] PaintMatureStage(Color32 leaf, Color32 fruit)
        {
            Color32[] pixels = NewClearCanvas();
            FillCircle(pixels, Center, Center, 5.5f, leaf);
            FillCircle(pixels, Center, Center, 3f, fruit);
            PlaceholderArt.SetPixel(pixels, 8, 9, new Color32(255, 255, 255, 255));
            return pixels;
        }

        // ------------------------------------------------------------------ 아이콘

        private static Color32[] PaintIcon(ItemSpec item, CropSpec[] crops, CropPalette[] palettes)
        {
            switch (item.Kind)
            {
                case ItemKind.Seed:
                    return PaintSeedPacketIcon(FindPalette(palettes, item.CropId).Fruit);
                case ItemKind.Produce:
                {
                    if (PlaceholderWilds.IsWild(item.Id))
                    {
                        return PlaceholderWilds.PaintIcon(item.Id);
                    }

                    CropPalette palette = FindPalette(palettes, FindCropOfProduce(crops, item.Id).Id);
                    return PaintProduceIcon(palette.Fruit, palette.Leaf);
                }

                case ItemKind.FishingRod:
                    return PaintFishingRodIcon();

                case ItemKind.Furniture:
                    return PlaceholderDecor.PaintPicture(item.Id);

                default:
                    throw Invalid("아이콘을 그릴 수 없는 종류다: " + item.Id + " (" + item.Kind + ")");
            }
        }

        // 왼쪽 아래에서 오른쪽 위로 가는 대, 끝에서 늘어진 줄, 줄 끝의 빨간 찌.
        private static Color32[] PaintFishingRodIcon()
        {
            string[] rows =
            {
                "................",
                "............ooo.",
                "...........orro.",
                "..........orrol.",
                ".........orro.l.",
                "........orro..l.",
                ".......orro...l.",
                "......orro...ff.",
                ".....orro....ff.",
                "....orro........",
                "...orro.........",
                "..orro..........",
                ".orro...........",
                "orro............",
                "ooo.............",
                "................",
            };

            return PaintRows(
                "FishingRod", rows, "orlf",
                new[]
                {
                    CreateOutlineColor(), new Color32(150, 105, 60, 255), new Color32(225, 225, 235, 255),
                    new Color32(220, 70, 60, 255),
                });
        }

        // 크림색 씨앗 봉투. 가운데의 동그라미가 그 씨앗에서 나는 열매의 색이다.
        private static Color32[] PaintSeedPacketIcon(Color32 fruit)
        {
            // 봉투의 네 변과 접힌 선의 자리.
            int left = 3;
            int right = 12;
            int bottom = 2;
            int top = 13;
            int foldY = 11;

            Color32 outline = CreateOutlineColor();
            var paper = new Color32(250, 240, 220, 255);
            Color32[] pixels = NewClearCanvas();
            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    bool isEdge = x == left || x == right || y == bottom || y == top;
                    PlaceholderArt.SetPixel(pixels, x, y, isEdge || y == foldY ? outline : paper);
                }
            }

            FillCircle(pixels, Center, Center, 2.5f, fruit);
            return pixels;
        }

        // 윤곽선을 두른 둥근 열매와 꼭지의 잎 세 점.
        private static Color32[] PaintProduceIcon(Color32 fruit, Color32 leaf)
        {
            // 꼭지가 들어갈 자리를 위에 남기려고 열매를 한 픽셀 내려 그린다.
            float fruitCenterY = Center - 1f;

            Color32[] pixels = NewClearCanvas();
            FillCircle(pixels, Center, fruitCenterY, 6f, CreateOutlineColor());
            FillCircle(pixels, Center, fruitCenterY, 5f, fruit);
            PlaceholderArt.SetPixel(pixels, 7, 12, leaf);
            PlaceholderArt.SetPixel(pixels, 8, 12, leaf);
            PlaceholderArt.SetPixel(pixels, 7, 13, leaf);
            return pixels;
        }

        // 윤곽선을 두른 금빛 동전. 안쪽의 밝은 원이 돋을새김이고 왼쪽 위의 흰 점이 윤기다.
        private static Color32[] PaintCoinIcon()
        {
            Color32[] pixels = NewClearCanvas();
            FillCircle(pixels, Center, Center, 6f, new Color32(150, 104, 40, 255));
            FillCircle(pixels, Center, Center, 5f, new Color32(246, 196, 64, 255));
            FillCircle(pixels, Center, Center, 2.5f, new Color32(255, 226, 120, 255));
            PlaceholderArt.SetPixel(pixels, 5, 10, new Color32(255, 255, 255, 255));
            return pixels;
        }

        // ------------------------------------------------------------------ 그리기 도우미

        internal static Color32 CreateOutlineColor()
        {
            return new Color32(92, 64, 51, 255);
        }

        internal static Color32[] NewClearCanvas()
        {
            return PlaceholderArt.NewCanvas(new Color32(0, 0, 0, 0));
        }

        // y 줄의 fromX 부터 toX 까지(둘 다 포함)를 칠한다.
        private static void PaintRun(Color32[] pixels, int fromX, int toX, int y, Color32 color)
        {
            for (int x = fromX; x <= toX; x++)
            {
                PlaceholderArt.SetPixel(pixels, x, y, color);
            }
        }

        // 픽셀의 좌표가 원 안(경계 포함)이면 칠한다. 가운데가 두 픽셀 사이(7.5)면 좌우·위아래가 대칭이다.
        internal static void FillCircle(Color32[] pixels, float centerX, float centerY, float radius, Color32 color)
        {
            for (int y = 0; y < PlaceholderArt.TileSize; y++)
            {
                for (int x = 0; x < PlaceholderArt.TileSize; x++)
                {
                    float dx = x - centerX;
                    float dy = y - centerY;
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        PlaceholderArt.SetPixel(pixels, x, y, color);
                    }
                }
            }
        }

        // 줄 그림을 픽셀로 옮긴다. 맨 윗줄이 그림의 위쪽이다. symbols 의 i 번째 글자를 colors 의 i 번째 색으로 칠하고 그 밖의 글자는 투명하게 둔다.
        internal static Color32[] PaintRows(string name, string[] rows, string symbols, Color32[] colors)
        {
            if (rows.Length != PlaceholderArt.TileSize || symbols.Length != colors.Length)
            {
                throw Invalid(name + " 그림의 줄 수나 색 표가 틀렸다");
            }

            Color32[] pixels = NewClearCanvas();
            for (int row = 0; row < rows.Length; row++)
            {
                if (rows[row].Length != PlaceholderArt.TileSize)
                {
                    throw Invalid(name + " 그림의 " + row + "번째 줄 길이가 다르다");
                }

                for (int x = 0; x < rows[row].Length; x++)
                {
                    int color = symbols.IndexOf(rows[row][x]);
                    if (color >= 0)
                    {
                        PlaceholderArt.SetPixel(pixels, x, PlaceholderArt.TileSize - 1 - row, colors[color]);
                    }
                }
            }

            return pixels;
        }

        /// <summary>아이템 표의 한 줄.</summary>
        internal sealed class ItemSpec
        {
            public ItemSpec(
                string id, ItemKind kind, int maxStack, int startingCount, string cropId, int buyPrice, int sellPrice)
            {
                Id = id;
                Kind = kind;
                MaxStack = maxStack;
                StartingCount = startingCount;
                CropId = cropId;
                BuyPrice = buyPrice;
                SellPrice = sellPrice;
            }

            public string Id { get; }
            public ItemKind Kind { get; }
            public int MaxStack { get; }
            public int StartingCount { get; }
            public string CropId { get; }
            public int BuyPrice { get; }
            public int SellPrice { get; }
        }

        /// <summary>작물 표의 한 줄.</summary>
        internal sealed class CropSpec
        {
            public CropSpec(string id, int daysToGrow, int harvestCount, string produceId, bool[] growsInSeason)
            {
                Id = id;
                DaysToGrow = daysToGrow;
                HarvestCount = harvestCount;
                ProduceId = produceId;
                GrowsInSeason = growsInSeason;
            }

            public string Id { get; }
            public int DaysToGrow { get; }
            public int HarvestCount { get; }
            public string ProduceId { get; }

            /// <summary>심을 수 있는 계절. 계절의 번호(Spring 0 ~ Winter 3)가 자리다.</summary>
            public bool[] GrowsInSeason { get; }
        }

        /// <summary>작물 하나의 임시 그림 색.</summary>
        internal sealed class CropPalette
        {
            public CropPalette(string cropId, Color32 leaf, Color32 fruit, Color32 seed)
            {
                CropId = cropId;
                Leaf = leaf;
                Fruit = fruit;
                Seed = seed;
            }

            public string CropId { get; }
            public Color32 Leaf { get; }
            public Color32 Fruit { get; }
            public Color32 Seed { get; }
        }

        /// <summary>BuildArt 가 만든 그림 에셋. 작물 id 로 단계 타일 넷(단계 번호 순)을, 아이템 id 로 아이콘을 찾는다. Coin 은 동전 아이콘이다.</summary>
        internal sealed class FarmArt
        {
            public Dictionary<string, Tile[]> StageTiles { get; } = new Dictionary<string, Tile[]>();
            public Dictionary<string, Sprite> Icons { get; } = new Dictionary<string, Sprite>();
            public Sprite Coin { get; set; }
        }
    }
}
