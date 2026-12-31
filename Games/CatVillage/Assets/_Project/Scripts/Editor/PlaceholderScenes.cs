using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Components;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Cats;
using CatGames.Core.Localization;
using CatGames.UI;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// Boot / Title / Game 씬의 내용을 채운다. 빌더가 만드는 루트는 이름으로 지우고 다시 만들고,
    /// 템플릿에서 온 카메라와 라이트는 남긴 채 컴포넌트만 없으면 더한다.
    /// 씬을 열면 그 전에 불러온 에셋 참조가 무효가 되므로 필요한 에셋은 씬을 연 뒤에 경로로 다시 불러온다.
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        internal const string ScenesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Scenes";

        /// <summary>
        /// 게임 카메라의 반 높이 (칸). 화면 세로에 7.5 칸이 보인다. 고양이를 0.6 칸으로 줄이며 함께 당겼다 (사용자 결정 F, M10b S4e. 전에는 5.5).
        /// 이보다 작은 방은 CameraFollow 가 가운데에 고정한다.
        /// </summary>
        internal const float CameraOrthographicSize = 3.75f;

        /// <summary>정산 때의 밤을 곱하는 셰이더 (손으로 쓴 파일) 와, 빌더가 만드는 그 머티리얼 (M10h S8c).</summary>
        internal const string NightShaderPath = PlaceholderWorldBuilder.ProjectRoot + "/Art/Materials/SH_NightBackdrop.shader";
        internal const string NightMaterialPath = PlaceholderWorldBuilder.ProjectRoot + "/Art/Materials/MAT_NightBackdrop.mat";
        private const int FaderSortingOrder = 100;

        // 접는 핫바 (캔버스 단위, M10c S5). 화면 오른쪽 아래(Safe Area 안)에 지금 든 것 한 칸(Toggle)과 그 위의 꺾쇠만 있고,
        // 누르면 그 위에 4 × 3 칸의 판(Panel)이 펼쳐진다 (M10d R2: 6 × 2 는 왼쪽 위 칸이 오른손 엄지에서 멀었다). 칸은 한 변 120 (기기에서 48pt 쯤), 칸 사이 틈 8,
        // 판은 칸 줄보다 사방으로 12 크다. 판은 528 × 400 이고 오른변이 조작 뭉치의 오른변(동작 버튼 그림의 오른변)과 같다.
        private const string HotbarName = "Hotbar";
        private const float HotbarEdgeMargin = 24f;
        private const float HotbarSlotSize = 120f;
        private const float HotbarSlotPitch = 128f;
        private const float HotbarPadding = 12f;
        private const int HotbarColumns = 4;
        private const float HotbarPanelGap = 12f;
        private const float HotbarIconSize = 96f;
        private const float HotbarCountWidth = 72f;
        private const float HotbarCountHeight = 48f;
        private const float HotbarCountFontSize = 34f;
        private const float HotbarCountInsetX = -6f;
        private const float HotbarCountInsetY = 2f;

        // 접힌 칸의 윗변에 붙는 귀(꺾쇠가 든 크림색 탭, M10c R2). 귀의 아랫단은 칸 안으로 HotbarTabOverlap 만큼 들어가 칸의 테와 고른 테를 덮는다.
        // 그래서 귀와 칸이 테 하나로 이어진 한 덩어리로 보인다. 칸 위로 보이는 귀의 높이는 TabHeight - Overlap 이다.
        private const float HotbarTabOverlap = 7f;
        private const float HotbarTabVisible = UiKit.TabHeight - HotbarTabOverlap;

        // 접힌 칸(든 것)과 지도 버튼은 가장 작은 폰(SE 가로, 1 단위 ≈ 0.3473 pt)에서 48 pt 다 (M10d S6a, SA 시안: 120 단위 = 41 pt 는 44 pt 기준에 못 미쳤다).
        // 펼친 판의 칸은 그대로 120 이다 (누르는 영역은 EnsureHitSize 가 넓힌다).
        private const float HotbarHeldSize = 140f;

        // Toggle 의 높이: 칸과 그 위로 보이는 귀.
        private const float HotbarToggleHeight = HotbarHeldSize + HotbarTabVisible;

        // 고른 것이 없는 접힌 칸: 위쪽의 가방 그림과 아래쪽의 "찬 칸/칸 수" (칸의 가운데가 원점).
        private const float HotbarBagIconSize = 60f;
        private const float HotbarBagIconY = 16f;
        private const float HotbarBagCountY = -34f;
        private const float HotbarBagCountWidth = 108f;
        private const float HotbarBagCountHeight = 44f;
        private const float HotbarBagCountFontSize = 32f;
        private const string HotbarBagCountSample = "0/12";

        // 가방에 든 것의 "그림 +N" (접힌 칸 위). 오른변이 칸의 오른변과 같고 귀 위로 HotbarGainGap 만큼 떨어진다. 탭을 받지 않는다.
        // 폭은 세 자리 "+999" 가 드는 값이다.
        private const float HotbarGainGap = 8f;
        private const float HotbarGainWidth = 180f;
        private const float HotbarGainHeight = 72f;
        private const float HotbarGainIconSize = 56f;
        private const float HotbarGainIconInset = 12f;
        private const float HotbarGainFontSize = 40f;
        private const string HotbarGainSample = "+1";

        // 안내는 화면 아래 가운데(Safe Area 안)에 뜬다. 오른쪽 아래 조작 뭉치(지도까지)와 겹치지 않게 가운데에서 왼쪽으로 조금 비킨다 (M10d S6a):
        // 가장 좁은 4:3 화면에서 지도의 왼변보다 왼쪽이고, 16:9 에서는 눈에 띄지 않는 정도다 (폭의 3 %).
        private const float NoticeBottomMargin = 24f;
        private const float NoticeLeftShift = 64f;
        private const float NoticeWidth = 560f;
        private const float NoticeHeight = 72f;
        private const float NoticeTop = NoticeBottomMargin + NoticeHeight;

        // 가운데 창(가게, 게시판, 요리, 일꾼, 가구, 도감, 축제, 설정, 지도)은 화면 세로 가운데에 앵커를 두고, 아래 안내의 윗변과
        // 위 시계 판의 아랫변 사이 한가운데에 선다 (M10c S7). 그래서 창 위·아래의 빈 띠가 어느 화면비에서도 같다.
        // 앵커가 가운데라 Safe Area 는 위·아래 여백 차의 반만큼 옮긴다 (SafeAreaFitter). 아래 여백(홈 막대)만큼 안내가 오르면 창은 그 반만 오른다.
        private const float WindowCenterY = (NoticeTop - (HudTopMargin + HudPlateHeight)) * 0.5f;

        // NoticeHud 가 띄울 때 넣는 글자와 같다. 씬에 미리 넣어 두어 배치를 글자가 든 채로 확인한다.
        private const string BagFullText = "Bag is full";

        // 시계 판 (캔버스 단위). 화면 위 가운데에 붙는다. 재화 표시가 이 판의 오른쪽 옆에 같은 높이로 놓인다.
        private const float ClockWidth = 520f;
        private const float HudPlateHeight = 84f;
        private const float HudTopMargin = 24f;

        // 재화 표시: 시계 판의 오른변에서 이만큼 떨어진 판 위에 동전 그림과 숫자를 왼쪽부터 놓는다.
        // 숫자의 폭은 여섯 자리(재화의 상한)가 들어가는 값이다.
        // M10a S6: Jua 의 숫자는 LiberationSans 보다 넓어 48pt "444444" 가 180.9 다 (172 에는 안 든다). 판의 폭(260)과 톱니의 자리는 그대로 두고
        // 숫자 칸을 동전 그림 쪽으로 6 당겨(80 -> 74, 그림의 오른변 70 과 틈 4) 폭을 186 으로 넓힌다. 오른변은 판의 오른변(260)과 같다.
        private const float CoinsGap = 16f;
        private const float CoinsWidth = 260f;
        private const float CoinIconInset = 14f;
        private const float CoinIconSize = 56f;
        private const float CoinsLabelInset = 74f;
        private const float CoinsLabelWidth = 186f;
        private const float CoinsLabelHeight = 72f;
        private const float CoinsFontSize = 48f;

        // 날씨 표시: 시계 판의 왼변에서 이만큼 떨어진 정사각형 판 위에 오늘 날씨의 그림을 놓는다 (재화 표시의 틈·그림 크기와 같은 값).
        private const float WeatherGap = 16f;
        private const float WeatherIconSize = 56f;

        // 가게 창. 자리는 가운데 창과 같다 (WindowCenterY). 높이는 다른 가운데 창도 함께 쓴다.
        // 창 안의 좌표는 창의 가운데가 원점이다: 윗줄(제목, 가진 재화, Close)과 그 아래의 줄 셋.
        private const float ShopWindowWidth = 960f;
        private const float ShopWindowHeight = 540f;
        private const float ShopHeaderY = 202f;
        private const float ShopFirstRowY = 82f;
        private const float ShopRowPitch = 132f;

        // 가게 줄의 두 버튼 (M11 S5, R2). 줄의 판은 900 폭 (−450..450): 여러 개는 −20..160, Buy 는 200..440 (폭은 예전의 최소 240 그대로).
        // 여러 개가 왼쪽이다 (R2): 첫 줄의 오른쪽 버튼은 머리줄의 Close (220..460) 바로 아래라, Close 를 누르려다 빗나간 손가락이 열 개가 아니라 하나를 산다.
        // 사이 40 은 하나를 누르려다 열 개를 사지 않을 만큼이다. 여러 개의 폭 180 은 누름 영역의 최소 (MinHitSize 128) 보다 넓다.
        // 높이 110 은 그림이고 누르는 영역은 위아래로 9 씩 넓혀 128 이다 (줄의 간격 132 안에서 위아래 줄과 4 떨어진다).
        // 가게의 Close 는 누르는 영역을 위로만 넓힌다 (아랫변 154 그대로): 첫 줄 버튼의 누르는 영역 (윗변 146) 과 8 떨어진다.
        private const float ShopBuyX = 320f;
        private const float ShopBuyWidth = 240f;
        private const float ShopBuyManyX = 70f;
        private const float ShopBuyManyWidth = 180f;
        private const float ShopRowButtonHeight = 110f;

        // 여러 개 버튼에 씬이 저장하는 견본 글자. ShopPanel 이 Awake 에서 표의 글자로 덮는다.
        private const string ShopBuyManySample = "x10";
        private const string ShopRowNamePrefix = "Row";

        // 대사 창. 아랫변이 오른쪽 아래 조작 뭉치의 작은 버튼 줄(접힌 핫바 칸과 그 귀, 지도 버튼)의 윗변에서 이만큼 위다 (M10c R2: 지도 버튼이 아래로 와
        // 4:3 화면에서 창과 겹쳤다. M10d S6a: 뭉치가 넓어져 19.5:9 에서도 칸의 귀가 창 밑에 온다). 동작 버튼은 대사 중에 숨는다. 높이는 전과 같은 320 이고 윗변(472)은 가장 낮은 캔버스(19.5:9, 높이 979)의 가운데보다 아래라
        // 화면 가운데에 선 두 고양이를 가리지 않는다. 본문 칸은 가장 넓은 글자로 접힌 두 줄과 호감도 줄이 드는 200 이다 (ResidentLayoutTests).
        // 폭은 가장 좁은 화면(4:3, 캔버스 폭 1663)에서도 오른쪽 아래의 접힌 핫바와 겹치지 않는 값이다 (1663 - 2 × (24 + 120 + 16) = 1343).
        // 창 안의 좌표는 창의 가운데가 원점이다: 윗줄의 이름(왼쪽)과 주기 버튼(오른쪽)은 윗변에서 DialogueTopInset 아래에 윗변을 맞추고,
        // 본문(대사, 호감도)은 그 아래에서 위로 붙여 쓴다 (이름과 본문 사이가 벌어지지 않는다).
        private const float DialogueWindowGap = 12f;
        private const float DialogueWindowBottom = HotbarEdgeMargin + HotbarToggleHeight + DialogueWindowGap;
        private const float DialogueWindowWidth = 1320f;
        private const float DialogueWindowHeight = 320f;
        private const float DialogueTopInset = 18f;
        private const float DialogueTitleX = -410f;
        private const float DialogueTitleWidth = 420f;
        private const float DialogueTitleHeight = 72f;
        private const float DialogueTitleY = DialogueWindowHeight * 0.5f - DialogueTopInset - DialogueTitleHeight * 0.5f;
        private const float DialogueBodyWidth = 1240f;
        private const float DialogueBodyGap = 6f;
        private const float DialogueBodyBottomInset = 12f;
        private const float DialogueTitleFontSize = 56f;
        private const float DialogueBodyFontSize = 48f;

        // 씬에 미리 넣어 두는 글자. 배치를 글자가 든 채로 확인한다. 플레이 중에는 ResidentController 가 넣는다.
        private const string DialogueSampleTitle = "Mochi";

        // 대사 창의 "주기" 버튼: 이름 줄의 오른쪽 끝 (창의 가운데가 원점). 왼쪽에 든 것의 그림, 오른쪽에 글자. 강조색이다.
        // 윗변이 이름과 같은 높이(창의 윗변에서 DialogueTopInset)라 창의 테에 걸치지 않는다.
        private const string DialogueGiveName = "GiveButton";
        private const float DialogueGiveWidth = 300f;
        private const float DialogueGiveHeight = 84f;
        private const float DialogueGiveInset = 40f;
        private const float DialogueGiveY = DialogueWindowHeight * 0.5f - DialogueTopInset - DialogueGiveHeight * 0.5f;
        private const float DialogueGiveIconSize = 72f;
        private const float DialogueGiveIconInset = 16f;
        private const string DialogueSampleBody = "Hello.\nFriendship 0 / 5";

        private const string ResidentsRootName = "Residents";
        private const string FishingRootName = "Fishing";
        private const string BobberName = "Bobber";
        private const string AlertName = "Alert";
        private const string ForagingRootName = "Foraging";
        private const string SpotNamePrefix = "Spot";
        private const string QuestsRootName = "Quests";
        private const string RanchRootName = "Ranch";
        private const string AtelierRootName = "Atelier";
        private const string AnimalNamePrefix = "Animal";
        private const string AnimalSpriteName = "Sprite";
        private const string AnimalHeartName = "Heart";
        private const string ProductNamePrefix = "Product";
        private const string QuestRowNamePrefix = "Row";

        // 게시판 창의 줄: 두 칸씩 놓는다. 가게 창과 같은 창(ShopWindowWidth × ShopWindowHeight) 안의 좌표다.
        private const int QuestColumnCount = 2;
        private const float QuestLeftColumnX = -230f;
        private const float QuestColumnPitch = 460f;
        private const float QuestFirstRowY = 82f;
        private const float QuestRowPitch = 122f;
        private const float QuestBottomRowY = -170f;
        private const float QuestCellWidth = 440f;
        private const float QuestCellHeight = 110f;
        private const float QuestIconX = -160f;
        private const float QuestItemIconSize = 96f;
        private const float QuestCountX = 55f;
        private const float QuestCountWidth = 290f;
        private const float QuestCountHeight = 80f;
        private const float QuestFontSize = 52f;

        // 다 낸 줄의 발바닥 도장 (목표 판의 것). 수의 오른쪽이다.
        private const float QuestStampX = 178f;
        private const float QuestStampSize = 52f;
        private const float QuestStampTilt = -12f;

        // 재화 줄의 "마지막에" 표. 줄의 오른쪽 위 모서리에 걸친다: 수와 겹치지 않는다.
        private const float QuestTagFontSize = 30f;
        private static readonly Vector2 s_questTagPosition = new Vector2(155f, 47f);
        private static readonly Vector2 s_questTagSize = new Vector2(122f, 42f);
        private const string QuestEmptyProgress = "0 / 0";

        // 요리 창. 가게 창과 같은 가운데(WindowCenterY)에 서고 더 넓고 높다. 레시피 여덟이 두 칸씩 네 줄이라 (M11b S14) 높이가 가게 창보다 한 줄(ShopRowPitch)만큼 크다:
        // 가장 낮은 캔버스(19.5:9, 높이 979)에서도 위 시계 판·아래 안내와 50 안팎 떨어져 넘기기(스크롤) 없이 다 보인다.
        // 창은 위·아래로 반씩 자란다. 그래서 머리줄과 줄의 y 는 가게 창의 값(ShopHeaderY, ShopFirstRowY 에서 ShopRowPitch 씩)보다 KitchenLift 위다.
        // Cook 과 Eat 은 그림 110 그대로 누르는 영역만 MinHitSize 로 넓힌다: 위아래 줄과 4, 첫 줄과 Close 사이 8 이 남는다.
        // 칸 안의 좌표는 칸의 가운데가 원점이다: 왼쪽부터 요리 아이콘, 재료 칸 셋(아이콘과 "가진 수/필요 수"), Cook 버튼, Eat 버튼.
        // 창의 폭은 가장 좁은 화면(4:3)의 캔버스 폭 1662.77 안이다. 창의 양옆 여백 12, 두 칸 사이 8 이라 칸의 폭은 (1660 - 24 - 8) / 2 = 814 다.
        // 칸(-407..407) 안: 여백 5, 요리 96(-402..-306), 틈 4, 재료 칸 셋 420(-302..118), 틈 4, Cook 152(122..274), 틈 4, Eat 124(278..402), 여백 5.
        // 버튼의 글자는 52pt 다. "Cook" 의 폭은 122.14 (실측) 라 양옆 14.9 가 남고, "Eat" 의 폭은 100 이하로 보아 (가정) 양옆 12 이상이 남는다.
        private const string CookingRootName = "Cooking";
        private const string KitchenRowNamePrefix = "Row";
        private const string KitchenIngredientNamePrefix = "Ingredient";
        private const int KitchenColumnCount = 2;
        private const float KitchenWindowWidth = 1660f;
        private const float KitchenWindowHeight = ShopWindowHeight + ShopRowPitch;
        private const float KitchenLift = ShopRowPitch * 0.5f;
        private const float KitchenTitleX = -650f;
        private const float KitchenCloseX = 690f;
        private const float KitchenLeftColumnX = -411f;
        private const float KitchenColumnPitch = 822f;
        private const float KitchenCellWidth = 814f;
        private const float KitchenCellHeight = 120f;
        private const float KitchenDishX = -354f;
        private const float KitchenDishIconSize = 96f;
        private const float KitchenFirstSlotX = -232f;
        private const float KitchenSlotPitch = 140f;
        private const float KitchenSlotWidth = 140f;
        private const float KitchenSlotHeight = 100f;
        // 재료의 그림은 칸의 왼쪽 끝 (-70) 에 붙이고 숫자 (-8 부터) 와의 사이에 틈 8 을 둔다 (M11b S18: 60 이던 그림이 -10 까지 와서
        // 폭을 채우는 그림 (치즈, 생선) 이 숫자에 닿았다). 그림은 54 다 (-70..-16).
        private const float KitchenIngredientIconSize = 54f;
        private const float KitchenIngredientIconX = -KitchenSlotWidth * 0.5f + KitchenIngredientIconSize * 0.5f;
        // M10a S6: Jua 의 36pt "44/4" 는 85.1 이라 76 에 들지 않는다. 칸(140)은 이웃 칸과 맞닿고 요리 버튼도 붙어 있어 숫자의 칸을 넓힐 수 있는 것은
        // 왼쪽으로 2 뿐이었다 (왼변 -6 -> -8, 폭 78). 그래서 두 언어 공통으로 32pt 로 내린다 (75.6).
        private const float KitchenCountX = 31f;
        private const float KitchenCountWidth = 78f;
        private const float KitchenCountHeight = 60f;
        private const float KitchenCountFontSize = 32f;
        private const string KitchenEmptyCount = "0/0";
        private const float KitchenCookX = 198f;
        private const float KitchenCookWidth = 152f;
        private const float KitchenCookHeight = 110f;
        private const float KitchenEatX = 340f;
        private const float KitchenEatWidth = 124f;

        // 가구 창. 요리 창과 폭이 같고 높이는 가게 창(ShopWindowHeight)과 같다. 칸은 두 칸씩 세 줄이다. 머리줄에 왼쪽부터 제목(-810..-490), 가진 재화(-130..130), Close(570..810).
        // 줄(반폭 407) 안의 좌표는 줄의 가운데가 원점이다: 아이콘(-402..-306), 값 칸 셋(-302..-142, -142..18, 18..178), 버튼(200..400).
        // 값 칸 안에는 그림(-80..-20)과 글자(-16..80)가 틈 4 를 두고 놓인다.
        // 글자의 폭은 실측이다: 56pt "Furniture" 225.31, 52pt "Make" 127.59, 36pt "9999" 80.38 · "99/10" 90.42.
        private const string FurnitureRowNamePrefix = "Row";
        private const string FurnitureCostNamePrefix = "Cost";
        private const string FurnitureTitleText = "Furniture";
        private const string FurnitureOrderText = "Buy";
        private const string FurnitureEmptyCost = "0";
        private const float FurnitureCoinsX = 0f;
        private const float FurnitureIconX = -354f;
        private const float FurnitureIconSize = 96f;
        private const float FurnitureFirstCostX = -222f;
        private const float FurnitureCostPitch = 160f;
        private const float FurnitureCostWidth = 160f;
        private const float FurnitureCostHeight = 100f;
        private const float FurnitureCostIconX = -50f;
        private const float FurnitureCostIconSize = 60f;
        // M10a S6: Jua 의 36pt "44/44" 는 107.7 이라 96 에 들지 않는다. 값 칸(160) 안에서 그림(-80..-20)의 오른쪽에 남는 것은 100 이고
        // 그것도 모자란다. 왼변을 그림과의 틈 2 까지(-16 -> -18, 폭 98) 넓히고 두 언어 공통으로 32pt 로 내린다 (95.7).
        private const float FurnitureCostLabelX = 31f;
        private const float FurnitureCostLabelWidth = 98f;
        private const float FurnitureCostLabelHeight = 60f;
        private const float FurnitureCostFontSize = 32f;
        private const float FurnitureOrderX = 300f;
        private const float FurnitureOrderWidth = 200f;
        private const float FurnitureOrderHeight = 110f;

        // 도감 창. 가구 창과 같은 창(폭, 아랫변, 높이)이다. 창 안의 좌표는 창의 가운데가 원점이다 (반폭 830, 반높이 270).
        // 머리줄에 왼쪽부터 제목(-810..-490), 진행(-480..-280), 기념 가구의 그림(-260..-180), Claim(-160..80), Close(570..810).
        // 그 아래 탭 여덟이 한 줄(-812..812, y 54..138), 칸 열이 다섯씩 두 줄(-816..816, 윗줄 y -102..40, 아랫줄 y -254..-112)이다.
        // 칸(반폭 160, 반높이 71) 안의 좌표는 칸의 가운데가 원점이다: 그림(-152..-56, y -33..63), 이름(-52..156, y 19..59), 자세한 줄(-52..156, y -17..17), 표시 열(-149..149, y -64..-36).
        // 글자의 폭은 실측이다: 56pt "Almanac" 219.45, 48pt "26/29" 120.56, 52pt "Claimed" 192.28, 36pt "Neighbors" 164.52, 28pt "Pumpkin Lamp" 188.84, 26pt "Friendship 5/5" 165.38.
        private const string AlmanacTabNamePrefix = "Tab";
        private const string AlmanacCellNamePrefix = "Cell";
        private const string AlmanacMarkNamePrefix = "Mark";
        private const string AlmanacEmptyProgress = "0/0";
        private const string AlmanacTabText = "Tab";
        private const string AlmanacUnknownName = "???";
        private const string AlmanacClaimText = "Claim";
        private const float AlmanacTitleFontSize = 56f;
        private const float AlmanacTitleWidth = 320f;
        private const float AlmanacHeaderHeight = 96f;
        private const float AlmanacProgressX = -380f;
        private const float AlmanacProgressWidth = 200f;
        private const float AlmanacProgressFontSize = 48f;
        private const float AlmanacTrophyX = -220f;
        private const float AlmanacTrophySize = 80f;
        private const float AlmanacClaimX = -40f;
        private const float AlmanacButtonWidth = 240f;
        private const float AlmanacFirstTabX = -714f;
        private const float AlmanacTabPitch = 204f;
        private const float AlmanacTabY = 96f;
        private const float AlmanacTabWidth = 196f;
        private const float AlmanacTabHeight = 84f;
        private const float AlmanacTabFontSize = 36f;
        private const int AlmanacColumnCount = 5;
        private const float AlmanacFirstCellX = -656f;
        private const float AlmanacCellPitchX = 328f;
        private const float AlmanacFirstCellY = -31f;
        private const float AlmanacCellPitchY = 152f;
        private const float AlmanacCellWidth = 320f;
        private const float AlmanacCellHeight = 142f;
        private const float AlmanacIconX = -104f;
        private const float AlmanacIconY = 15f;
        private const float AlmanacIconSize = 96f;
        private const float AlmanacTextX = 52f;
        private const float AlmanacTextWidth = 208f;
        private const float AlmanacNameY = 39f;
        private const float AlmanacNameHeight = 40f;
        // Jua 의 영어(UI 키트 시안 B)에서 가장 긴 이름 "Trophy Furniture" 가 칸(208)에 들게 28 에서 줄였다.
        private const float AlmanacNameFontSize = 26f;
        private const float AlmanacDetailY = 0f;
        private const float AlmanacDetailHeight = 34f;
        private const float AlmanacDetailFontSize = 26f;
        private const float AlmanacFirstMarkX = -135f;
        private const float AlmanacMarkPitch = 30f;
        private const float AlmanacMarkY = -50f;
        private const float AlmanacMarkSize = 28f;

        // 축제 창. 가구·도감 창과 같은 자리, 같은 크기다 (1660 × 540). 창 안의 좌표는 창의 가운데가 원점이다 (반폭 830, 반높이 270).
        // 머리줄(y 202): 제목(-810..-490), 표의 그림(-72..-8), 가진 표(0..120), Close(570..810).
        // 왼쪽 절반: 출품 칸 여섯이 세 칸씩 두 줄(-814..-8, 위 142, 아래 -110), 그 아래 힌트(-814..-280)와 Enter(-270..-8). 결과의 줄 넷은 같은 자리에 겹쳐 놓고 꺼 둔다 (-814..-8, y 82 에서 88 씩).
        // 오른쪽 절반: 가게의 줄 둘 (가구 창의 줄과 같은 자리와 크기), 그 아래 발 글자.
        // 글자의 폭은 실측이다: 56pt "Snow Feast" 295.63 · "99" 62.52, 52pt "Enter" 124.56 · "Buy" 88.28, 40pt "Nothing to enter" 285.59 · "Kkami" 112.56 · "345" 66.98 · "+12" 67.91 · "2nd" 66.98 · "Today only" 189.53, 32pt "x99" 51.73.
        private const string FestivalRootName = "Festival";
        private const string GuideRootName = "Guide";
        private const string FestivalFlagName = "Festival";
        private const string FestivalEntryNamePrefix = "Entry";
        private const string FestivalResultNamePrefix = "Result";
        private const string FestivalPrizeNamePrefix = "Prize";
        private const string FestivalTitleText = "Fair";
        private const string FestivalEmptyNumber = "0";
        private const string FestivalEmptyCount = "x0";
        private const string FestivalEmptyReward = "+0";
        private const string FestivalHintText = "Pick an entry";
        private const string FestivalPlayerName = "You";
        private const float FestivalHeaderFontSize = 56f;
        private const float FestivalTextFontSize = 40f;
        private const float FestivalCountFontSize = 32f;
        private const float FestivalTitleWidth = 320f;
        private const float FestivalHeaderHeight = 96f;
        private const float FestivalTicketIconX = -40f;
        private const float FestivalTicketIconSize = 64f;
        private const float FestivalTicketsX = 60f;
        private const float FestivalTicketsWidth = 120f;
        private const float FestivalCloseWidth = 240f;
        private const int FestivalEntryColumnCount = 3;
        private const float FestivalFirstEntryX = -683f;
        private const float FestivalEntryPitchX = 272f;
        private const float FestivalEntryPitchY = 132f;
        private const float FestivalEntryWidth = 262f;
        private const float FestivalEntryHeight = 120f;
        private const float FestivalEntryIconX = -75f;
        private const float FestivalIconSize = 96f;
        private const float FestivalEntryTextX = 48f;
        private const float FestivalEntryTextWidth = 150f;
        private const float FestivalPointsY = 22f;
        private const float FestivalPointsHeight = 56f;
        private const float FestivalCountY = -30f;
        private const float FestivalCountHeight = 44f;
        private const float FestivalBottomY = -182f;
        private const float FestivalBottomHeight = 110f;
        private const float FestivalHintX = -547f;
        private const float FestivalHintWidth = 534f;
        private const float FestivalEnterX = -139f;
        private const float FestivalEnterWidth = 262f;
        private const float FestivalResultX = -411f;
        private const float FestivalResultPitch = 88f;
        private const float FestivalResultWidth = 806f;
        private const float FestivalResultHeight = 80f;
        private const float FestivalLineHeight = 72f;
        private const float FestivalRankX = -343f;
        private const float FestivalRankWidth = 100f;
        private const float FestivalNameX = -170f;
        private const float FestivalNameWidth = 220f;
        private const float FestivalScoreX = 60f;
        private const float FestivalScoreWidth = 160f;
        private const float FestivalRewardX = 300f;
        private const float FestivalRewardWidth = 180f;
        private const float FestivalRewardIconX = -60f;
        private const float FestivalSmallIconSize = 56f;
        private const float FestivalRewardLabelX = 30f;
        private const float FestivalRewardLabelWidth = 100f;
        private const float FestivalPrizeX = 411f;
        private const float FestivalPrizeWidth = 814f;
        private const float FestivalPrizeHeight = 120f;
        private const float FestivalPrizeIconX = -354f;
        private const float FestivalCostIconX = -262f;
        private const float FestivalCostX = -170f;
        private const float FestivalCostWidth = 100f;
        private const float FestivalCostY = -30f;
        private const float FestivalCostHeight = 56f;
        private const float FestivalBuyX = 300f;
        private const float FestivalBuyWidth = 200f;
        private const float FestivalBuyHeight = 110f;

        // 축제 창의 제목: 왼쪽으로 붙인다. 왼변은 첫 출품 칸의 왼변에서 이만큼 안쪽이다. 가장 긴 "Snow Feast" 는 56pt 에서 295.63 이다.
        private const float FestivalTitleInset = 16f;
        private const float FestivalTitleX =
            FestivalFirstEntryX - FestivalEntryWidth * 0.5f + FestivalTitleInset + FestivalTitleWidth * 0.5f;

        // 가게의 줄의 가구 이름: 그림의 오른변과 Buy 의 왼변 사이에서 양쪽으로 여백을 뺀 칸의 윗줄이다. 아랫줄은 표의 그림과 값이다.
        private const float FestivalPrizeNameFontSize = 36f;
        private const float FestivalPrizeNameMargin = 16f;
        private const float FestivalPrizeNameLeft = FestivalPrizeIconX + FestivalIconSize * 0.5f + FestivalPrizeNameMargin;
        private const float FestivalPrizeNameRight = FestivalBuyX - FestivalBuyWidth * 0.5f - FestivalPrizeNameMargin;
        private const float FestivalPrizeNameX = (FestivalPrizeNameLeft + FestivalPrizeNameRight) * 0.5f;
        private const float FestivalPrizeNameWidth = FestivalPrizeNameRight - FestivalPrizeNameLeft;
        private const float FestivalPrizeNameY = 26f;
        private const float FestivalPrizeNameHeight = 52f;

        // 축제의 깃발: 먹은 표시의 왼변에서 이만큼 떨어진 같은 크기의 판 위에 그림 하나를 놓는다.
        private const float FestivalGap = 16f;

        // 설정 톱니: 재화 표시의 오른쪽 옆에 같은 높이로 놓이는 그림 하나(84 × 84)다. Game 의 UI_Hud 와 Title 의 UI_TitleScreen 이 같은 앵커·같은 좌표를 쓴다.
        // x 는 화면의 가운데에서 톱니의 왼변까지의 거리다 (시계 반폭 + 틈 + 재화 폭 + 틈 = 552). 모서리가 아니라 위 가운데에 두는 까닭: 19.5:9 화면의 세이프 인셋.
        // 누르는 영역은 그림보다 사방으로 SettingsHitPadding 만큼 넓어 MinHitSize 다 (128 × 128).
        private const string SettingsGearName = "Settings";
        private const string SettingsPanelName = "UI_Settings";
        private const float SettingsGap = 16f;
        private const float SettingsHitPadding = (MinHitSize - HudPlateHeight) * 0.5f;

        // 손가락으로 누르기 좋은 한 변의 하한 (캔버스 단위). 지원하는 가장 작은 화면(16:9, 667 × 375 pt)에서 CanvasScaler(1920 × 1080, 너비·높이 반반)는
        // 1 pt 를 약 2.88 캔버스 단위로 그려 44 pt 가 약 127 이다. HUD 버튼, 핫바의 칸, 창의 Close 는 그림은 그대로 두고 누르는 영역(raycastPadding)만 이만큼 넓힌다.
        private const float MinHitSize = 128f;
        private const string CloseButtonName = "CloseButton";
        private const string PrimaryButtonName = "PrimaryButton";
        private const string SecondaryButtonName = "SecondaryButton";

        // 설정 창. 가게 창의 자리와 높이(540)에 셋째 줄만큼을 더하고 (두 씬의 값은 아래) 폭이 넓다: 가장 낮은 캔버스에 줄을 더할 높이가 없어 소리의 줄을 오른쪽 열에 둔다 (M10e S4).
        // 폭 1540 은 일꾼 창과 같고 가장 좁은 화면(4:3, 캔버스 폭 1662)에 든다. 창 안의 좌표는 창의 가운데가 원점이다:
        // 머리줄(y ShopHeaderY)에 제목(-720..-400)과 Close(480..720). 그 아래 두 줄(y 40, -120) 의 왼쪽 열은 언어와 조작 손, 오른쪽 열은 음악과 효과음이다.
        // 제목과 줄의 이름은 왼쪽으로 붙여 제 열의 왼변(-720, 126)에 맞추고, 두 열 사이에 가는 선을 긋는다: 가운데로 맞추면 짧은 이름이 두 열 어디에도 붙지 않고 뜬다 (S10b).
        // 진동 (M10e S8) 은 오른쪽 열의 셋째 줄이다. Game 은 그 왼쪽에 안내의 스위치와 타이틀로가 있고 (M10f S7), Title 의 창은 줄의 간격이 다르다 (SettingsTitleSceneRowPitch).
        // 왼쪽 열은 글자(-720..-490)와 버튼 둘(272 × 110: -480..-208, -198..74), 그 24 옆에 선(98..102), 다시 24 옆이 오른쪽 열의 글자다.
        private const float SettingsWindowWidth = 1540f;
        private const float SettingsTitleX = -560f;
        private const float SettingsTitleWidth = 320f;
        private const float SettingsHeaderHeight = 96f;
        private const float SettingsCloseX = 600f;
        private const float SettingsCloseWidth = 240f;
        private const float SettingsRowLabelX = -605f;
        private const float SettingsLanguageLabelWidth = 230f;
        private const float SettingsLanguageLabelFontSize = 48f;
        private const float SettingsLanguageRowY = 40f;
        private const float SettingsRowPitch = 160f;
        private const float SettingsHandRowY = SettingsLanguageRowY - SettingsRowPitch;
        private const float SettingsRowButtonFirstX = -344f;
        private const float SettingsLanguageButtonPitch = 282f;
        private const float SettingsLanguageButtonWidth = 272f;
        private const float SettingsLanguageButtonHeight = 110f;
        private const string HandButtonNamePrefix = "HandButton";

        // 두 열을 가르는 선. 첫 줄의 버튼의 윗변에서 마지막 줄의 버튼의 아랫변까지이고, 진동 줄이 없는 기기에서는 그 줄만큼 짧다.
        private const string SettingsDividerName = "Divider";
        private const float SettingsDividerX = 100f;
        private const float SettingsDividerWidth = 4f;

        // 음량 줄 (M10e S4). 줄의 가운데가 원점이다: 글자(-289..-109), 덜 단추(-53), 칸 다섯(101 을 가운데로 36 간격), 더 단추(255).
        // 두 단추는 그림(100 × 110)보다 누르는 영역이 넓어 MinHitSize 다. 칸 다섯이라 한 번에 20 % 씩 움직인다. 두 단추의 누르는 영역 사이(11..191)는 칸을 바로 누르는 자리다 (SettingVolume).
        private const string SettingsMusicName = "MusicVolume";
        private const string SettingsSfxName = "SfxVolume";
        private const int SettingsVolumeSteps = 5;
        private const float SettingsVolumeX = 415f;

        // 두 열 사이의 선 (102) 에 닿지 않는 폭이다. 더 단추의 누르는 영역만 오른쪽으로 12 나간다.
        private const float SettingsVolumeWidth = 614f;
        private const float SettingsVolumeLabelLeft = -289f;
        private const float SettingsVolumeLabelWidth = 180f;
        private const float SettingsVolumeLessX = -53f;
        private const float SettingsVolumeMoreX = 255f;
        private const float SettingsVolumeButtonWidth = 100f;
        private const float SettingsVolumePipX = 101f;
        private const float SettingsVolumePipPitch = 36f;
        private const float SettingsVolumePipWidth = 28f;
        private const float SettingsVolumePipHeight = 72f;

        // 칸은 창 안의 판(Plate)의 틀을 작게 그린 것이다. 모서리가 칸의 폭을 넘지 않게 줄인다.
        private const float SettingsVolumePipBorderScale = 3f;

        // 진동 줄 (M10e S8): 음량 줄과 같은 자리의 글자와 스위치 하나. 스위치의 오른변(305)은 더 단추의 오른변과 같고 높이는 음량 칸과 같다.
        // 줄 전체(614 × MinHitSize)를 누른다. 판(Plate)의 모서리가 반원이 되게 틀을 키운다.
        private const string SettingsVibrationName = "Vibration";

        // 영어 "Vibration" 이 201.6 (실측) 이라 음량 줄의 글자 칸보다 넓다. 왼변은 같다.
        private const float SettingsToggleLabelWidth = 210f;
        private const float SettingsToggleWidth = 136f;

        // 스위치를 두르는 갈색 테의 굵기. 버튼의 테와 같다.
        private const string SettingsToggleRimName = "Rim";
        private const float SettingsToggleHeight = SettingsVolumePipHeight;
        private const float SettingsToggleX = SettingsVolumeMoreX + (SettingsVolumeButtonWidth - SettingsToggleWidth) * 0.5f;
        private const float SettingsToggleKnobX = (SettingsToggleWidth - SettingsToggleHeight) * 0.5f;

        // 안내의 스위치 (M10f S7, Game 만): 맨 아랫줄의 왼쪽. 글자는 줄의 이름과, 스위치는 첫 버튼과 왼변이 같다. 누르는 영역은 줄 전체 (376 × MinHitSize) 다.
        private const string SettingsGuideName = "Guide";
        private const float SettingsGuideLeft = SettingsRowLabelX - SettingsLanguageLabelWidth * 0.5f;
        private const float SettingsGuideWidth = SettingsRowButtonFirstX - SettingsLanguageButtonWidth * 0.5f + SettingsToggleWidth - SettingsGuideLeft;

        // Title 의 설정 창 (M10e S8). 줄이 셋이라 가게 창보다 72 높다. 아랫변은 그대로 두고 위로만 자란다: 아래에 Start 단추가 있고,
        // 위는 가장 낮은 캔버스(979)에서 톱니와 45 떨어진다. 줄의 간격은 누르는 영역(MinHitSize)이 겹치지 않는 136 이고 아래 여백은 55 다.
        // 진동을 못 내는 기기에서는 창이 한 줄만큼 낮아진다 (SettingsPanel). 내용은 그때 그대로 있게 창의 윗변에 매단다.
        private const float SettingsTitleSceneExtra = 72f;
        private const float SettingsTitleSceneRowPitch = 136f;

        // Game 의 설정 창은 맨 아래에 "타이틀로" 줄이 더 있어 그만큼 높다 (M10d R4). 가운데(WindowCenterY)는 같고 위·아래로 반씩 자란다:
        // 가장 낮은 캔버스(19.5:9, 높이 979)에서 위 시계 판·아래 안내와 32 씩 떨어진다. 위의 줄들은 창의 윗변에서 Title 의 창과 같은 거리에 있다.
        // 버튼은 왼쪽 열의 둘째 버튼 밑 (그 왼쪽은 안내의 스위치, 오른쪽 열은 진동 줄이다), 줄의 간격은 위의 줄들과 같고 그림(110)보다 누르는 영역을 MinHitSize 까지 넓힌다. 아래 여백은 85 다.
        private const string SettingsTitleButtonName = "TitleButton";
        private const string SettingsTitleConfirmName = "UI_TitleConfirm";
        private const float SettingsTitleRowExtra = 150f;

        // 둘째 버튼과 같은 열, 같은 폭이다 (M10f S7. 안내의 스위치와 146 떨어져 그 줄의 선택지로 읽히지 않는다).
        private const float SettingsTitleButtonWidth = SettingsLanguageButtonWidth;
        private const float SettingsTitleButtonX = SettingsRowButtonFirstX + SettingsLanguageButtonPitch;
        private const float SettingsTitleButtonY = SettingsHandRowY - SettingsRowPitch;

        // 타이틀로 확인 창 (M10d R5): 창의 아랫변이 타이틀로 버튼의 누르는 영역(MinHitSize) 윗변보다 TitleConfirmClearance 위다.
        // 그래서 창의 예·아니오가 타이틀로를 누른 손가락 밑에 놓이지 않는다. 좌표는 화면 가운데가 원점이다 (다른 확인 창은 0).
        private const float ConfirmWindowHeight = 440f;

        // 넓히기 확인 창 (M11 S3, R1, R2). 제목, 본문 두 줄 (무엇이 열리는지, 밭이면 덤), 값의 줄, 살 수 없는 까닭 한 줄, 버튼 둘이 위에서 아래로 놓인다.
        // R2 에서 본문이 두 줄이 되어 창을 60 키우고 (620 → 680) 본문의 높이를 150 으로 했다. 위아래 여백은 그대로다 (제목 위 45, 버튼 아래 50).
        private const string ExpandConfirmName = "UI_ExpandConfirm";
        private const float ExpandWindowHeight = 680f;
        private const float ExpandTitleY = 255f;
        private const float ExpandBodyY = 135f;
        private const float ExpandBodyHeight = 150f;
        private const float ExpandBodyFontSize = 48f;
        private const float ExpandButtonWidth = 320f;
        private const float ExpandButtonHeight = 110f;

        // 값의 줄 (R1): 동전 그림 56 과 48pt 숫자. 묶음의 왼쪽 끝이 틀의 14, 네 자리 숫자("2000" 실측 약 107)의 오른쪽 끝이 181 이라
        // 묶음의 가운데가 틀(폭 260)의 가운데보다 32 왼쪽이다. 틀을 그만큼 오른쪽에 둔다. 그 아래에 모자란 수 한 줄.
        private const float ExpandCostX = 32f;
        private const float ExpandCostY = -25f;
        private const float ExpandNoteY = -108f;
        private const float ExpandNoteHeight = 72f;
        private const float ExpandNoteFontSize = 44f;
        private const float ExpandButtonY = -235f;
        private const float TitleConfirmClearance = 16f;
        private const float TitleConfirmCenterY =
            WindowCenterY + SettingsTitleButtonY + SettingsTitleRowExtra * 0.5f + MinHitSize * 0.5f + TitleConfirmClearance + ConfirmWindowHeight * 0.5f;

        // 일꾼 창. 머리줄, 일의 줄 넷, 발치 줄이다 (M11b S13). 자리는 다른 가운데 창과 같고 (WindowCenterY) 위·아래로 반씩 자란다.
        // 높이 712 는 가장 낮은 캔버스(19.5:9, 높이 약 979)에서 Safe Area 의 아래 여백(홈 막대 약 53)을 빼도 안내와 시계 사이(약 722)에 드는 값이다 (지도 창과 같은 셈).
        // 그래서 줄의 간격이 주민 버튼의 누르는 높이(MinHitSize)와 같고, 머리줄과 발치 줄의 요소는 84 다: 14 + 84 + 8 + (줄 판 116 + 틈 12) × 3 + 116 + 8 + 84 + 14.
        // 창 안의 좌표는 창의 가운데가 원점이다 (반폭 770): 머리줄에 왼쪽부터 제목(-750..-450), 맡길 수 있는 호감도(-430..-140), 상자의 수(-115..155), Take(175..355), Close(530..750).
        // 줄(-750..750) 안의 좌표는 줄의 가운데가 원점이다: 일의 이름(-745..-535), 동전(-523..-467), 일당(-460..-360), 주민의 버튼 셋(-345..-115, -95..135, 155..385), 상태(400..730).
        // 발치 줄의 글자, 동전, 합계는 줄의 이름, 동전, 일당과 같은 열이라 일당의 합으로 읽힌다. 오른쪽 끝이 빈 자리 채우기(350..750)다.
        // 글자가 칸에 드는지는 WorkLayoutTests 와 KoreanLayoutTests 가 ko·en 으로 본다.
        private const string WorkRootName = "Work";
        private const string DecorRootName = "Decor";
        private const string PetsRootName = "Pets";
        private const string AlmanacRootName = "Almanac";
        private const string PetNamePrefix = "Pet";
        private const string PetSpriteName = "Sprite";
        private const string PetBadgeName = "Badge";
        private const string WorkRowNamePrefix = "Row";
        private const string WorkCellNamePrefix = "Cell";
        private const float WorkWindowWidth = 1540f;
        private const float WorkTitleX = -600f;
        private const float WorkTitleWidth = 300f;
        private const float WorkTitleFontSize = 56f;
        private const float WorkHintX = -285f;
        private const float WorkHintWidth = 290f;
        private const float WorkHintHeight = 72f;
        private const float WorkHintFontSize = 40f;
        private const float WorkCrateLabelX = 20f;
        private const float WorkCrateLabelWidth = 270f;
        private const float WorkCrateLabelHeight = 80f;
        private const float WorkCrateFontSize = 48f;
        private const float WorkTakeX = 265f;
        private const float WorkTakeWidth = 180f;
        private const float WorkCloseX = 640f;
        private const float WorkCloseWidth = 220f;
        private const float WorkHeaderHeight = 84f;
        private const float WorkRowWidth = 1500f;
        private const float WorkRowHeight = 116f;
        private const float WorkRowPitch = MinHitSize;

        // 창의 변과 머리줄·발치 줄 사이, 머리줄·발치 줄과 줄의 판 사이.
        private const float WorkEdgeInset = 14f;
        private const float WorkBandGap = 8f;
        private const float WorkBandPitch = WorkHeaderHeight * 0.5f + WorkBandGap + WorkRowHeight * 0.5f;
        private const float WorkWindowHeight =
            (WorkEdgeInset + WorkHeaderHeight * 0.5f + WorkBandPitch) * 2f + WorkRowPitch * (PlaceholderWork.PanelRowCount - 1);
        private const float WorkHeaderY = WorkWindowHeight * 0.5f - WorkEdgeInset - WorkHeaderHeight * 0.5f;
        private const float WorkFirstRowY = WorkHeaderY - WorkBandPitch;
        private const float WorkFooterY = -WorkHeaderY;
        private const float WorkMaxPayFontSize = 36f;
        private const float WorkFillWidth = 400f;
        private const float WorkFillX = WorkRowWidth * 0.5f - WorkFillWidth * 0.5f;
        private const float WorkJobX = -640f;
        private const float WorkJobWidth = 210f;
        private const float WorkJobHeight = 90f;

        // 가장 긴 이름 "Workshop" 이 줄의 판과 동전에 붙지 않게 일당(52)보다 조금 작다.
        private const float WorkJobFontSize = 46f;
        private const float WorkRowFontSize = 52f;
        private const float WorkCoinX = -495f;
        private const float WorkCoinSize = 56f;
        private const float WorkWageX = -410f;
        private const float WorkWageWidth = 100f;
        private const float WorkWageHeight = 80f;
        private const float WorkFirstCellX = -230f;
        private const float WorkCellPitch = 250f;
        private const float WorkCellWidth = 230f;
        private const float WorkCellHeight = 100f;

        private const float WorkStatusX = 565f;
        private const float WorkStatusWidth = 330f;
        private const float WorkStatusHeight = 80f;
        private const float WorkStatusFontSize = 44f;

        // 씬에 미리 넣어 두는 글자. 배치를 글자가 든 채로 확인한다. 플레이 중에는 WorkController 가 넣는다.
        private const string WorkSampleHint = "Friendship 2+";
        private const string WorkSampleCrate = "Box 0/80";
        private const string WorkSampleMaxPay = "0";

        // 먹은 표시: 날씨 판의 왼변에서 이만큼 떨어진 정사각형 판 위에 그림 하나를 놓는다 (날씨 표시와 같은 크기).
        private const float FedGap = 16f;
        private const float FedIconSize = 56f;

        // 하루의 정산과 "그동안" 의 크림 판 (M10h S4). Safe Area 의 오른변에서 SummaryMargin 만큼 안쪽, 세로는 Safe Area 의 가운데다.
        // 방은 조작 뭉치의 반대쪽으로 붙어 침대가 어느 손에서도 판의 왼쪽에 남으므로 좌우를 바꾸지 않는다 (틈은 SummaryPanelTests 가 잰다).
        // 높이는 내용에 맞춰 DaySummaryPanel 이 정한다. 여기 있는 것은 폭과 고정된 줄의 높이, 글자 크기다.
        private const string SummarySheetName = "Sheet";
        private const string SummaryCoinsName = "Coins";
        private const float SummaryWidth = 860f;
        private const float SummaryMargin = 40f;
        private const float SummaryContentWidth = 764f;
        private const float SummarySampleHeight = 420f;
        private const float SummaryTitleFontSize = 60f;
        private const float SummaryTitleHeight = 72f;
        private const float SummaryLeadFontSize = 36f;
        private const float SummaryCoinSize = 68f;
        private const float SummaryCoinGap = 16f;
        private const float SummaryCoinsFontSize = 64f;
        private const float SummaryCoinsHeight = 76f;
        private const float SummaryDividerHeight = 3f;
        private const float SummaryLinesFontSize = 36f;
        private const float SummaryLinesMinFontSize = 28f;

        // 받은 선물의 줄 (M10h S8): 그림과 한 문장. 글자는 줄들과 같은 크기로 띄울 때 정해진다.
        private const string SummaryGiftName = "Gift";
        private const float SummaryGiftIconSize = 64f;
        private const float SummaryGiftGap = 16f;

        // 닫는 법은 가장 작은 폰에서도 읽혀야 한다 (M10h S8): 본문과 같은 36 단위 (SE 에서 12.5 pt), 색은 판 위에서 대비 4.5:1 이상인 UiStyle.HintText.
        private const float SummaryHintFontSize = 36f;
        private const float SummaryHintHeight = 44f;
        private const float SummaryScreenMargin = 24f;
        private const float SummaryTopPadding = 44f;
        private const float SummaryBottomPadding = 40f;
        private const float SummaryRowGap = 24f;

        // 줄들의 글자를 다 줄이고도 넘치는 날 (줄이 전부 있고 선물도 받은 날의 19.5:9) 에 틈이 좁아지는 끝 (M10h S8).
        private const float SummaryMinRowGap = 12f;

        // 새 게임의 털 고르기 (M10b S5). 창은 화면 가운데의 1500 × 860, 카드 셋이 가운데 줄에, 버튼 둘이 아래 줄에 있다.
        private const string FurPickerName = "UI_FurPicker";
        private const string FurCardNamePrefix = "Card";
        private const float FurWindowWidth = 1500f;
        private const float FurWindowHeight = 860f;
        private const float FurTitleY = 340f;
        private const float FurTitleWidth = 1300f;
        private const float FurTitleHeight = 110f;
        private const float FurTitleFontSize = 72f;
        private const float FurCardPitch = 450f;
        private const float FurCardY = 30f;
        private const float FurCardWidth = 400f;
        private const float FurCardHeight = 480f;
        private const float FurCatY = 50f;
        private const float FurCatSize = 300f;
        private const float FurNameY = -165f;
        private const float FurNameWidth = 360f;
        private const float FurNameHeight = 80f;
        private const float FurButtonX = 220f;
        private const float FurButtonY = -320f;
        private const float FurButtonWidth = 360f;
        private const float FurButtonHeight = 110f;
        private const string ResidentNamePrefix = "Resident_";
        private const string AudioRootName = "Audio";
        private const string WorldAudioRootName = "WorldAudio";
        private const string LanguageButtonNamePrefix = "LanguageButton";

        internal static void BuildBootScene()
        {
            Scene scene = OpenScene(SceneNames.Boot);
            RemoveRoot(scene, "Bootstrap");

            var bootstrap = new GameObject("Bootstrap");
            bootstrap.AddComponent<GameBootstrap>();

            FindCamera(scene).backgroundColor = UiStyle.Current.Background;
            SaveScene(scene);
        }

        // 씬에 저장되는 모습이 곧 저장이 없을 때의 모습이다: Continue 는 꺼져 있고 새 게임 버튼의 글자는 "Start" 다.
        internal static void BuildTitleScene()
        {
            Scene scene = OpenScene(SceneNames.Title);
            // 제목의 고양이는 주인공의 기본 털 선 자세 (새 그림, M10b S3). 임시 플레이어 그림은 S4 에서 지웠다.
            Sprite catSprite = LoadRequiredAsset<Sprite>(PaintedCats.HeroSpritePath(PaintedCats.DefaultFurId, CatPose.Stand));
            Sprite gearSprite = PlaceholderArt.BuildGearIcon();
            RemoveRoot(scene, "UI_TitleScreen");
            RemoveRoot(scene, "EventSystem");
            RemoveRoot(scene, AudioRootName);

            Color32 cream = UiStyle.Current.Background;
            FindCamera(scene).backgroundColor = cream;

            GameObject canvasObject = CreateCanvas("UI_TitleScreen", 0);

            Image background = CreateImage(canvasObject.transform, "Background", cream);
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            Image cat = CreateImage(canvasObject.transform, "Cat", Color.white);
            cat.sprite = catSprite;
            cat.preserveAspect = true;
            cat.raycastTarget = false;
            Place(cat.rectTransform, new Vector2(0f, 190f), new Vector2(288f, 288f));

            Color32 titleColor = UiStyle.Current.TitleText;
            CreateLocalizedText(canvasObject.transform, "Title", TextKeys.TitleGame, 150f, titleColor,
                new Vector2(0f, -70f), new Vector2(1400f, 200f));

            Button continueButton = CreateLocalizedButton(canvasObject.transform, "ContinueButton", TextKeys.TitleContinue,
                new Vector2(0f, -230f), new Vector2(520f, 110f));

            // 새 게임 버튼의 글자는 TitleScreen 이 쓴다. 씬에는 견본만 굽고 바인딩을 붙이지 않는다.
            Button newGameButton = CreateButton(
                canvasObject.transform, "NewGameButton", PlaceholderStrings.English(TextKeys.TitleStart),
                new Vector2(0f, -370f), new Vector2(520f, 110f));

            // 둘 다 화면의 주된 버튼이라 강조색이다 (저장이 없으면 새 게임 버튼 하나만 보인다).
            MakePrimary(continueButton);
            MakePrimary(newGameButton);

            // 톱니는 두 확인 창과 설정 창의 Blocker 보다 앞에 둔다 (창이 떠 있는 동안 Blocker 가 톱니를 가린다).
            Button settingsButton = CreateSettingsGear(canvasObject.transform, gearSprite, false);
            ModalPanel confirm = CreateConfirmPanel(canvasObject.transform, "UI_NewGameConfirm", TextKeys.TitleConfirmNew);
            SettingsPanel settingsPanel = CreateSettings(canvasObject.transform, false);

            // 털 고르기는 마지막 자식이라 떠 있는 동안 그 Blocker 가 톱니와 타이틀의 버튼을 모두 가린다.
            FurPickerPanel furPicker = CreateFurPicker(canvasObject.transform);
            AddSafeAreaFitter(canvasObject);
            SetObject(settingsPanel, "_fitter", canvasObject.GetComponent<SafeAreaFitter>());

            var titleScreen = canvasObject.AddComponent<TitleScreen>();
            SetObject(titleScreen, "_continueButton", continueButton);
            SetObject(titleScreen, "_newGameButton", newGameButton);
            SetObject(titleScreen, "_newGameLabel", newGameButton.GetComponentInChildren<TextMeshProUGUI>(true));
            SetObject(titleScreen, "_confirm", confirm);
            SetObject(titleScreen, "_furPicker", furPicker);
            SetObject(titleScreen, "_settingsButton", settingsButton);
            SetObject(titleScreen, "_settingsPanel", settingsPanel);

            continueButton.gameObject.SetActive(false);

            CreateEventSystem();
            CreateAudio(null);
            ApplyButtonSounds(scene);
            ApplyLocalizedFonts(scene);
            SaveScene(scene);
        }

        internal static void BuildGameScene()
        {
            Scene scene = OpenScene(SceneNames.Game);
            WorldDefinition world = LoadRequiredAsset<WorldDefinition>(PlaceholderWorldBuilder.WorldAssetPath);
            GameObject playerPrefab = LoadRequiredAsset<GameObject>(PlaceholderWorldBuilder.PlayerPrefabPath);
            DaySettings settings = LoadRequiredAsset<DaySettings>(PlaceholderWorldBuilder.DaySettingsAssetPath);
            SeasonSettings seasons = LoadRequiredAsset<SeasonSettings>(PlaceholderSeasons.SettingsAssetPath);
            ItemCatalog catalog = LoadRequiredAsset<ItemCatalog>(PlaceholderFarming.CatalogAssetPath);
            GameSettings gameSettings = LoadRequiredAsset<GameSettings>(PlaceholderFarming.GameSettingsAssetPath);
            TileBase tilledTile = LoadRequiredAsset<TileBase>(PlaceholderArt.SoilTilledTilePath);
            TileBase wateredTile = LoadRequiredAsset<TileBase>(PlaceholderArt.SoilWateredTilePath);
            Sprite coinSprite = PlaceholderFarming.LoadCoinIcon();
            WildSettings wildSettings = LoadRequiredAsset<WildSettings>(PlaceholderWilds.SettingsAssetPath);
            Sprite bobberSprite = LoadRequiredAsset<Sprite>(PlaceholderWilds.BobberSpritePath);
            Sprite alertSprite = LoadRequiredAsset<Sprite>(PlaceholderWilds.AlertSpritePath);
            QuestDefinition quest = LoadRequiredAsset<QuestDefinition>(PlaceholderRanch.QuestAssetPath);
            RanchSettings ranchSettings = LoadRequiredAsset<RanchSettings>(PlaceholderRanch.SettingsAssetPath);
            AtelierSettings atelierSettings = LoadRequiredAsset<AtelierSettings>(PlaceholderAtelier.SettingsAssetPath);
            ExpansionSettings expansionSettings = LoadRequiredAsset<ExpansionSettings>(PlaceholderExpansion.SettingsAssetPath);
            GuideSettings guideSettings = LoadRequiredAsset<GuideSettings>(PlaceholderGuide.SettingsAssetPath);
            NewGameSettings newGameSettings = LoadRequiredAsset<NewGameSettings>(PlaceholderNewGame.SettingsAssetPath);
            Sprite farmSignSprite = LoadRequiredAsset<Sprite>(PlaceholderExpansion.FarmSignSpritePath);
            Sprite ranchSignSprite = LoadRequiredAsset<Sprite>(PlaceholderExpansion.RanchSignSpritePath);
            Sprite atelierSignSprite = LoadRequiredAsset<Sprite>(PlaceholderExpansion.AtelierSignSpritePath);
            Sprite badgeOnSprite = LoadRequiredAsset<Sprite>(PlaceholderExpansion.BadgeOnSpritePath);
            Sprite badgeOffSprite = LoadRequiredAsset<Sprite>(PlaceholderExpansion.BadgeOffSpritePath);
            List<Object> weedTiles = PlaceholderExpansion.LoadWeedTiles();
            Sprite heartSprite = LoadRequiredAsset<Sprite>(PaintedCreatures.HeartMarkPath);
            CookingSettings cookingSettings = LoadRequiredAsset<CookingSettings>(PlaceholderCooking.SettingsAssetPath);
            Sprite fedSprite = LoadRequiredAsset<Sprite>(PlaceholderCooking.FedIconPath);
            WorkSettings workSettings = LoadRequiredAsset<WorkSettings>(PlaceholderWork.SettingsAssetPath);
            DecorSettings decorSettings = LoadRequiredAsset<DecorSettings>(PlaceholderDecor.SettingsAssetPath);
            PetSettings petSettings = LoadRequiredAsset<PetSettings>(PlaceholderPets.SettingsAssetPath);
            AlmanacSettings almanacSettings = LoadRequiredAsset<AlmanacSettings>(PlaceholderAlmanac.SettingsAssetPath);
            FestivalSettings festivalSettings = LoadRequiredAsset<FestivalSettings>(PlaceholderFestival.SettingsPath);
            Sprite ticketSprite = LoadRequiredAsset<Sprite>(PlaceholderFestival.TicketIconPath);
            Sprite festivalSprite = LoadRequiredAsset<Sprite>(PlaceholderFestival.FestivalIconPath);
            Sprite gearSprite = PlaceholderArt.BuildGearIcon();

            // 계절의 타일은 봄, 여름, 가을, 겨울 순이다 (Season 의 번호가 배열의 자리다).
            var grassTiles = new List<Object>();
            var treeTiles = new List<Object>();
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                grassTiles.Add(LoadRequiredAsset<TileBase>(PlaceholderSeasons.GetGrassTilePath(season)));
                treeTiles.Add(LoadRequiredAsset<TileBase>(PlaceholderSeasons.GetTreeTilePath(season)));
            }

            Sprite clearIcon = PlaceholderSeasons.LoadWeatherIcon(Weather.Clear);
            Sprite rainIcon = PlaceholderSeasons.LoadWeatherIcon(Weather.Rain);
            Sprite snowIcon = PlaceholderSeasons.LoadWeatherIcon(Weather.Snow);
            Texture2D rainOverlay = LoadRequiredAsset<Texture2D>(PlaceholderSeasons.GetOverlayPath(Weather.Rain));
            Texture2D snowOverlay = LoadRequiredAsset<Texture2D>(PlaceholderSeasons.GetOverlayPath(Weather.Snow));
            FriendshipSettings friendshipSettings =
                LoadRequiredAsset<FriendshipSettings>(PlaceholderResidents.FriendshipSettingsAssetPath);
            PlaceholderResidents.ResidentSpec[] residentSpecs = PlaceholderResidents.CreateSpecs();
            var residentDefinitions = new ResidentDefinition[residentSpecs.Length];
            var residentPoses = new CatPoseSet[residentSpecs.Length];
            for (int i = 0; i < residentSpecs.Length; i++)
            {
                string residentId = residentSpecs[i].Id;
                residentDefinitions[i] =
                    LoadRequiredAsset<ResidentDefinition>(PlaceholderResidents.GetResidentAssetPath(residentId));
                residentPoses[i] = LoadRequiredAsset<CatPoseSet>(PaintedCats.ResidentPoseSetPath(residentId));
            }

            RemoveRoot(scene, "GameSession");
            RemoveRoot(scene, "World");
            RemoveRoot(scene, "P_CatPlayer");
            RemoveRoot(scene, "DayCycle");
            RemoveRoot(scene, "Farming");
            RemoveRoot(scene, "Economy");
            RemoveRoot(scene, ResidentsRootName);
            RemoveRoot(scene, FishingRootName);
            RemoveRoot(scene, ForagingRootName);
            RemoveRoot(scene, QuestsRootName);
            RemoveRoot(scene, RanchRootName);
            RemoveRoot(scene, AtelierRootName);
            RemoveRoot(scene, CookingRootName);
            RemoveRoot(scene, WorkRootName);
            RemoveRoot(scene, DecorRootName);
            RemoveRoot(scene, PetsRootName);
            RemoveRoot(scene, AlmanacRootName);
            RemoveRoot(scene, FestivalRootName);
            RemoveRoot(scene, MapRootName);
            RemoveRoot(scene, GuideRootName);
            RemoveRoot(scene, "UI_Hud");
            RemoveRoot(scene, "EventSystem");
            RemoveRoot(scene, AudioRootName);
            RemoveRoot(scene, WorldAudioRootName);

            Camera camera = FindCamera(scene);
            camera.orthographic = true;
            camera.orthographicSize = CameraOrthographicSize;
            camera.backgroundColor = new Color32(74, 122, 84, 255);
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow>();
            }

            // 라이트는 씬에 원래 있던 것을 쓴다. 켜진 Global 라이트가 둘이면 Unity 가 오류를 낸다.
            Light2D globalLight = FindGlobalLight(scene);
            DayNightLight dayNight = globalLight.GetComponent<DayNightLight>();
            if (dayNight == null)
            {
                dayNight = globalLight.gameObject.AddComponent<DayNightLight>();
            }

            SetObject(dayNight, "_settings", settings);
            SetObject(dayNight, "_camera", camera);
            SetObject(dayNight, "_seasons", seasons);

            // 루트는 GameSession, P_CatPlayer, World, DayCycle, Farming, Economy, Residents, Fishing, Foraging, Quests, Ranch, Atelier, Cooking, Work, Decor, Pets, Almanac, Festival, Map, Guide, UI_Hud, EventSystem, Audio, WorldAudio 순서로 만든다.
            var sessionObject = new GameObject("GameSession");
            sessionObject.AddComponent<GameSession>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            var controller = player.GetComponent<PlayerController>();

            var worldObject = new GameObject("World");
            var worldController = worldObject.AddComponent<WorldController>();
            var autoSave = worldObject.AddComponent<AutoSave>();
            var scenery = worldObject.AddComponent<SeasonScenery>();
            var traffic = worldObject.AddComponent<CellTraffic>();

            var dayObject = new GameObject("DayCycle");
            var dayCycle = dayObject.AddComponent<DayCycle>();

            // 가방과 밭의 주인. 밭의 상태는 지역 프리팹이 아니라 여기에 있다.
            var farmingObject = new GameObject("Farming");
            var inventory = farmingObject.AddComponent<InventoryController>();
            var farm = farmingObject.AddComponent<FarmController>();

            // 밭 넓히기를 사는 표지판과, 밭의 단계에 맞춰 잠긴 칸의 덮개와 그 표지판을 입히는 쪽.
            // 농장 지역은 프리팹이고 표지판은 여기에 있다 (꺼진 채로 저장하고 농장에서 자리를 정해 켠다).
            var farmScenery = farmingObject.AddComponent<FarmExpansionScenery>();
            ExpansionSign farmSign = CreateExpansionSign(
                farmingObject.transform, PlaceholderExpansion.FarmSignName, ExpansionKind.Farm, farmSignSprite, badgeOnSprite, badgeOffSprite,
                expansionSettings);

            // 재화와 출하 상자의 주인. 가방은 Farming 의 것을 쓴다.
            var economyObject = new GameObject("Economy");
            var economy = economyObject.AddComponent<EconomyController>();

            // 호감도의 주인과 주민 오브젝트들. 주민은 지역 프리팹이 아니라 여기에 있고, 꺼진 채로 저장한다.
            var residentsObject = new GameObject(ResidentsRootName);
            var residentController = residentsObject.AddComponent<ResidentController>();
            var residents = new List<Object>();
            for (int i = 0; i < residentSpecs.Length; i++)
            {
                residents.Add(CreateResident(
                    residentsObject.transform, residentSpecs[i].Id, residentDefinitions[i], residentPoses[i]));
            }

            // 낚시의 주인과 찌. 찌와 느낌표는 꺼진 채로 저장하고 FishingController 가 오브젝트를 켜고 끈다.
            var fishingObject = new GameObject(FishingRootName);
            var fishing = fishingObject.AddComponent<FishingController>();
            SpriteRenderer bobber = CreateWildSprite(
                fishingObject.transform, BobberName, bobberSprite, PlaceholderWilds.WildSortingOrder);
            bobber.transform.localScale = new Vector3(PlaceholderWilds.BobberScale, PlaceholderWilds.BobberScale, 1f);
            SpriteRenderer alert = CreateWildSprite(
                bobber.transform, AlertName, alertSprite, PlaceholderWilds.AlertSortingOrder);

            // 느낌표는 찌를 따라 움직이는 자식이다. 높이와 크기는 월드 값이라 찌의 배율로 나눠 놓는다.
            float alertLocalScale = PlaceholderWilds.AlertScale / PlaceholderWilds.BobberScale;
            alert.transform.localPosition = new Vector3(0f, PlaceholderWilds.AlertOffsetY / PlaceholderWilds.BobberScale, 0f);
            alert.transform.localScale = new Vector3(alertLocalScale, alertLocalScale, 1f);

            // 채집의 주인과 채집물의 그림. 그림은 비워 꺼진 채로 저장하고 ForageController 가 지금 지역의 자리에 놓는다.
            var foragingObject = new GameObject(ForagingRootName);
            var forage = foragingObject.AddComponent<ForageController>();
            var spotRenderers = new List<Object>();
            for (int i = 0; i < PlaceholderWilds.SpotPoolSize; i++)
            {
                SpriteRenderer spot = CreateWildSprite(
                    foragingObject.transform, SpotNamePrefix + i, null, PlaceholderWilds.WildSortingOrder);
                spotRenderers.Add(spot);
            }

            // 의뢰의 주인. 게시판은 지역 프리팹(Village)에 있고 진행은 여기에 있다.
            var questsObject = new GameObject(QuestsRootName);
            var questController = questsObject.AddComponent<QuestController>();

            // 목장의 주인과 동물·산출물의 오브젝트. 목장 지역은 프리팹이고 동물은 여기에 있다.
            // 그림은 비워 꺼진 채로 저장하고 RanchController 가 목장에서 자리와 그림을 정해 켠다.
            var ranchObject = new GameObject(RanchRootName);
            var ranchController = ranchObject.AddComponent<RanchController>();
            var ranchAnimals = new List<Object>();
            CatPoseSet animalPoses = LoadRequiredAsset<CatPoseSet>(
                PaintedCreatures.AnimalPoseSetPath(PlaceholderRanch.CreateAnimals()[0].Id));
            for (int i = 0; i < PlaceholderRanch.AnimalPoolSize; i++)
            {
                ranchAnimals.Add(CreateAnimal(ranchObject.transform, i, ranchController, heartSprite, animalPoses, camera));
            }

            var ranchProducts = new List<Object>();
            for (int i = 0; i < PlaceholderRanch.AnimalPoolSize; i++)
            {
                ranchProducts.Add(CreateAnimalProduct(ranchObject.transform, i, ranchController));
            }

            // 축사 넓히기를 사는 표지판. 밭의 것과 같은 그림이고 RanchController 가 열린 목장에서 자리를 정해 켠다.
            ExpansionSign ranchSign = CreateExpansionSign(
                ranchObject.transform, PlaceholderExpansion.RanchSignName, ExpansionKind.Ranch, ranchSignSprite, badgeOnSprite, badgeOffSprite,
                expansionSettings);

            // 공방의 주인 (M11b). 표지판, 오두막, 설비는 이 루트 아래에 꺼진 채로 있고 주인이 목장에서 자리를 정해 켠다 (S11).
            var atelierObject = new GameObject(AtelierRootName);
            var atelierController = atelierObject.AddComponent<AtelierController>();
            CreateAtelierWorld(
                atelierObject.transform, atelierController, atelierSettings, expansionSettings, atelierSignSprite, badgeOnSprite, badgeOffSprite,
                player.transform);

            // 요리의 주인. 화덕은 지역 프리팹(Home)에 있고 레시피와 요리 창의 내용은 여기서 나온다.
            var cookingObject = new GameObject(CookingRootName);
            var cooking = cookingObject.AddComponent<CookingController>();

            // 일꾼의 주인. 게시판은 지역 프리팹(Home)에 있고 배정과 일꾼 창의 내용은 여기서 나온다.
            var workObject = new GameObject(WorkRootName);
            var workController = workObject.AddComponent<WorkController>();

            // 집 꾸미기의 주인. 놓인 조각은 지역 프리팹(Home)이 아니라 여기에 있고, 집에 들어설 때마다 그 지역의 층에 칠한다.
            var decorObject = new GameObject(DecorRootName);
            var decor = decorObject.AddComponent<DecorController>();

            // 애완동물의 주인과 오브젝트. 종마다 하나이고 지역 프리팹이 아니라 여기에 있다. 그림은 비워 꺼진 채로 저장하고 PetController 가 자리와 그림을 정해 켠다.
            var petsObject = new GameObject(PetsRootName);
            var petController = petsObject.AddComponent<PetController>();
            var petObjects = new List<Object>();
            for (int i = 0; i < petSettings.PetCount; i++)
            {
                petObjects.Add(CreatePet(petsObject.transform, i, petSettings.GetPet(i).Poses, camera));
            }

            // 도감의 주인. 책장은 지역 프리팹(Home)에 있고 기록과 도감 창의 내용은 여기서 나온다.
            var almanacObject = new GameObject(AlmanacRootName);
            var almanac = almanacObject.AddComponent<AlmanacController>();

            // 축제의 주인. 부스는 지역 프리팹(Village)에 있고 단계와 표와 축제 창의 내용은 여기서 나온다.
            var festivalObject = new GameObject(FestivalRootName);
            var festival = festivalObject.AddComponent<FestivalController>();

            // 지도의 주인. 상태가 없고, 지도 창에 지금 지역·잠김·주민 얼굴을 채워 띄우고 고른 지역으로 옮긴다.
            var mapObject = new GameObject(MapRootName);
            var mapController = mapObject.AddComponent<MapController>();

            // 안내의 주인 (M10f). 화면이 없다: 다른 주인들을 읽어 지금의 목표와 가리킬 곳을 알리기만 한다.
            var guideObject = new GameObject(GuideRootName);
            var guide = guideObject.AddComponent<GuideController>();
            var guideLines = guideObject.AddComponent<GuideLines>();

            // 자식 순서가 그리는 순서다. 떨어지는 무늬는 맨 아래에 그려진다. 시계, 날씨, 재화, 핫바, 가게 창, 안내, 대사 창은 페이더에 함께 가려지고, 두 패널은 페이더 위에 그려진다.
            // 그래서 지역 전환과 잠자기 흐름 중에는 핫바가 눌리지 않는다 (페이더와 패널이 그 위에서 탭을 가로챈다).
            // 가게 창은 핫바 위, 안내 아래다: 창의 Blocker 가 핫바와 월드 탭을 가로채고, 가게에서 뜬 안내는 창 위에 그려진다.
            // 게시판 창은 가게 창과 같은 자리다 (둘은 함께 뜨지 않는다). 가게 창 다음, 안내 앞에 둔다.
            // 요리 창은 게시판 창과 같은 자리다 (둘은 함께 뜨지 않는다). 게시판 창 다음, 안내 앞에 둔다.
            // 일꾼 창도 같은 자리다 (함께 뜨지 않는다). 요리 창 다음, 안내 앞에 둔다: 창에서 뜬 안내가 창 위에 그려진다.
            // 가구 창도 같은 자리다 (함께 뜨지 않는다). 일꾼 창 다음, 안내 앞에 둔다.
            // 도감 창도 같은 자리다 (함께 뜨지 않는다). 가구 창 다음, 안내 앞에 둔다.
            // 축제 창도 같은 자리다 (함께 뜨지 않는다). 도감 창 다음, 안내 앞에 둔다.
            // 설정 톱니는 축제의 깃발 다음, 핫바 앞이다. 설정 창도 같은 자리다 (함께 뜨지 않는다). 축제 창 다음, 안내 앞에 둔다.
            // 지도 버튼은 톱니 다음이고, 지도 창은 설정 창 다음, 안내 앞이다 (함께 뜨지 않는다).
            // 대사 창은 안내 위다: 화면 전체의 버튼이 핫바와 월드 탭을 가로챈다.
            GameObject hud = CreateCanvas("UI_Hud", FaderSortingOrder);
            RawImage weatherPattern = CreateWeatherOverlay(hud.transform, rainOverlay);

            // 떠 있는 조이스틱 구역은 떨어지는 무늬 바로 다음, 누르는 HUD 의 맨 아래 형제다 (같은 자리의 다른 UI 가 먼저 맞는다).
            var controls = LoadRequiredAsset<ControlSettings>(ControlSettingsAssetPath);
            CreateStick(hud.transform, controls, player.transform, camera);
            CreateClock(hud.transform, settings, seasons);
            WeatherHud weather = CreateWeather(hud.transform, clearIcon);
            CreateCoins(hud.transform, coinSprite);
            CreateFed(hud.transform, fedSprite);
            CreateFestivalFlag(hud.transform, festivalSprite);
            CreateSettingsGear(hud.transform, gearSprite, true);

            // 안내의 목표 판과 가리킴 (M10f S4). 조작 뭉치와 창이 그 위에 그려진다.
            GuideGoalPlate guideGoal = CreateGuideGoal(hud.transform, guideSettings, camera);
            CreateGuidePointer(hud.transform, guideGoal, guideSettings, camera, player.transform);
            Button mapButton = CreateMapButton(hud.transform);
            ActionPadButton actionButton = CreateActionButton(hud.transform, controls);
            HotbarHud hotbar = CreateHotbar(hud.transform, catalog, actionButton);
            ShopPanel shop = CreateShop(hud.transform, catalog, coinSprite, seasons, gameSettings);
            QuestBoardPanel questBoard = CreateQuestBoard(hud.transform, coinSprite);
            KitchenPanel kitchen = CreateKitchen(hud.transform);
            WorkPanel work = CreateWork(hud.transform, coinSprite);
            FurniturePanel furniture = CreateFurniture(hud.transform, coinSprite);
            AlmanacPanel almanacPanel = CreateAlmanac(hud.transform);
            FestivalPanel festivalPanel = CreateFestival(hud.transform, ticketSprite);
            SettingsPanel settingsPanel = CreateSettings(hud.transform, true);
            MapPanel mapPanel = CreateMap(hud.transform, world, residentSpecs.Length);
            NoticeHud notice = CreateNotice(hud.transform, gameSettings, festivalSettings, guideSettings);
            ModalPanel dialogue = CreateDialoguePanel(hud.transform, "UI_Dialogue");

            // 대사 창이 떠 있는 동안 그 아래의 안내를 숨긴다 (창의 어두운 막 밑에서 흐리게 남지 않게, M10c R2).
            HideWhileShown hideNotice = dialogue.gameObject.AddComponent<HideWhileShown>();
            SetObject(hideNotice, "_target", notice.GetComponent<CanvasGroup>());

            // 누른 프레임에 열리는 창들(대상이 여는 창, 대사, 지도). 연타의 둘째 누름이 창 안의 버튼을 누르지 않게 한다.
            AddWindowTapGuard(FindContent(shop), gameSettings);
            AddWindowTapGuard(FindContent(questBoard), gameSettings);
            AddWindowTapGuard(FindContent(kitchen), gameSettings);
            AddWindowTapGuard(FindContent(work), gameSettings);
            AddWindowTapGuard(FindContent(furniture), gameSettings);
            AddWindowTapGuard(FindContent(almanacPanel), gameSettings);
            AddWindowTapGuard(FindContent(festivalPanel), gameSettings);
            AddWindowTapGuard(FindContent(mapPanel), gameSettings);
            AddWindowTapGuard(dialogue.gameObject, gameSettings);

            // 정산 판의 바탕. 여기까지 만든 HUD 전부를 끈다: 위에 더 만드는 것은 막과 확인 창과 정산 판뿐이다.
            NightBackdrop night = CreateNightBackdrop(hud.transform, settings, notice.GetComponent<CanvasGroup>(), camera);
            Image faderImage = CreateImage(hud.transform, "ScreenFader", Color.black);
            Stretch(faderImage.rectTransform);
            var faderGroup = faderImage.gameObject.AddComponent<CanvasGroup>();
            faderGroup.alpha = 0f;
            faderGroup.blocksRaycasts = false;
            faderGroup.interactable = false;
            var fader = faderImage.gameObject.AddComponent<ScreenFader>();

            ModalPanel sleepConfirm = CreateConfirmPanel(hud.transform, "UI_SleepConfirm", TextKeys.SleepConfirm);

            // 넓히기 확인 (M11 S3). 표지판마다 같은 창을 쓰고, 제목과 본문은 그 줄의 주인이 띄울 때 채운다.
            // 막 뜬 동안 누름도 키도 받지 않는다 (R2). 재화를 쓰는 창이라 다른 창보다 길게 막는다 (GameSettings.SpendGuardSeconds):
            // 밭일을 박자에 맞춰 누르다 줄 끝의 표지판에서 창이 떴을 때 다음 박자가 "넓히기"가 되지 않는다.
            ModalPanel expandConfirm = CreateExpandPanel(hud.transform, ExpandConfirmName, coinSprite);
            WindowTapGuard expandGuard = AddWindowTapGuard(expandConfirm.gameObject, gameSettings);
            SetEnumIndex(expandGuard, "_kind", (int)WindowGuardKind.Spending);

            // 설정 창의 타이틀로 확인 (M10d R4). 설정 창보다 뒤의 자식이라 그 위에 뜨고, 그 Blocker 가 설정 창의 버튼을 가린다.
            // 창을 타이틀로 버튼의 누르는 영역 위로 올리고 막 뜬 동안 누름을 막는다 (M10d R5): 타이틀로를 두 번 누른 둘째 누름이 예·아니오가 되지 않는다.
            ModalPanel titleConfirm = CreateConfirmPanel(
                hud.transform, SettingsTitleConfirmName, TextKeys.SettingsToTitleConfirm, TitleConfirmCenterY);
            AddWindowTapGuard(titleConfirm.gameObject, gameSettings);
            SetObject(settingsPanel, "_titleConfirm", titleConfirm);

            // 막 뜬 동안 누름도 키도 받지 않는다 (M10h): 화면 전체가 버튼이라 잠 확인을 누르던 손의 연타가 읽기 전에 넘긴다.
            DaySummaryPanel daySummary = CreateSummaryPanel(hud.transform, "UI_DaySummary", coinSprite);
            WindowTapGuard summaryGuard = AddWindowTapGuard(daySummary.gameObject, gameSettings);
            SetEnumIndex(summaryGuard, "_kind", (int)WindowGuardKind.Summary);
            AddSafeAreaFitter(hud);
            SetObject(daySummary, "_safeArea", hud.GetComponent<SafeAreaFitter>());
            SetObject(settingsPanel, "_fitter", hud.GetComponent<SafeAreaFitter>());

            // 창의 키보드·게임패드 단축 (M10d S6b). 그리는 순서대로: 가운데 창들, 대사 창, 잠 확인, 정산.
            var keyWindows = new List<KeyWindow>
            {
                CloseOnlyWindow(shop),
                CloseOnlyWindow(questBoard),
                CloseOnlyWindow(kitchen),
                CloseOnlyWindow(work),
                CloseOnlyWindow(furniture),
                CloseOnlyWindow(almanacPanel),
                CloseOnlyWindow(festivalPanel),
                CloseOnlyWindow(settingsPanel),
                CloseOnlyWindow(mapPanel),
            };
            Button dialogueClose = FindButton(dialogue.transform, PrimaryButtonName);
            keyWindows.Add(new KeyWindow(dialogue.gameObject, dialogueClose, dialogueClose, FindButton(dialogue.transform, DialogueGiveName)));
            keyWindows.Add(new KeyWindow(
                sleepConfirm.gameObject, FindButton(sleepConfirm.transform, PrimaryButtonName), FindButton(sleepConfirm.transform, SecondaryButtonName), null));
            keyWindows.Add(new KeyWindow(
                expandConfirm.gameObject, FindButton(expandConfirm.transform, PrimaryButtonName), FindButton(expandConfirm.transform, SecondaryButtonName), null));
            keyWindows.Add(new KeyWindow(
                titleConfirm.gameObject, FindButton(titleConfirm.transform, PrimaryButtonName), FindButton(titleConfirm.transform, SecondaryButtonName), null));
            Button summaryClose = FindButton(daySummary.transform, PrimaryButtonName);
            keyWindows.Add(new KeyWindow(daySummary.gameObject, summaryClose, summaryClose, null));
            List<Object> keyHints = CreateKeyHints(actionButton, hotbar, mapButton);
            AddHudKeys(hud, hotbar, gameSettings, keyWindows, keyHints);
            SetObject(notice, "_keyHints", hud.GetComponent<KeyHints>());
            AddHudCornerReporter(hud, actionButton, hotbar, mapButton);
            AddHudMirror(hud, actionButton, hotbar, mapButton, notice, keyHints);

            SetObject(worldController, "_world", world);
            SetObject(worldController, "_newGame", newGameSettings);
            SetObject(worldController, "_player", player.GetComponent<CatMover>());
            SetObject(worldController, "_cameraFollow", follow);
            SetObject(worldController, "_fader", fader);

            SetObject(controller, "_world", worldController);
            SetObject(controller, "_farm", farm);
            SetObject(controller, "_fishing", fishing);
            SetObject(controller, "_forage", forage);
            SetObject(controller, "_cooking", cooking);
            SetObject(controller, "_decor", decor);
            SetObject(controller, "_pets", petController);
            SetObject(controller, "_economy", economy);
            SetObject(controller, "_guide", guide);

            // 동작 버튼의 대상 표시 (꺾쇠). 플레이어의 제안을 LateUpdate 에 그린다.
            ActionTargetMark targetMark = PlaceholderTargetMark.CreateMark(worldObject.transform, controller, worldController, petController, controls);

            // 먹이 말풍선 (M11c S21): 누르면 먹이를 주게 되는 애완동물의 머리 위에 먹힐 것을 보인다.
            PetFoodBubble foodBubble = PaintedCreatures.CreateBubble(worldObject.transform, controller, worldController, petController);

            // 애완동물과 주민의 머리에서 떠오르는 하트 (M11c S22, M10e S10b): 쓰다듬기, 좋아하는 먹이, 하트 오름, 친구가 됨, 호감도 오름.
            HeartPops hearts = PaintedCreatures.CreateHearts(worldObject.transform);

            // 빈 누름·거절의 갸웃, 밭일 칸마다의 통 튐과 흙·물 조각 (M10d R2).
            PlaceholderPlayerCues.CreateCues(worldObject.transform, controller, controls);

            // 밟는 가구 위에서 멈추면 웅크려 쉬기 (M10h S6).
            PlaceholderPlayerCues.CreateRest(worldObject.transform, controller, worldController, decor, controls);

            // 넓어지는 순간의 연출 (M11 S8): 걷히는 덮개, 먼지, 반짝임, 새 동물의 등장. 밭의 모습을 입히는 쪽과 목장의 주인이 부른다.
            ExpansionCues expansionCues = PlaceholderExpansion.CreateCues(
                worldObject.transform, expansionSettings, PlaceholderRegions.CreateSpecs(), ranchAnimals.Count, player);

            SetObject(autoSave, "_settings", gameSettings);

            SetObject(scenery, "_seasons", seasons);
            SetObject(scenery, "_world", worldController);
            SetObjectArray(scenery, "_grassTiles", grassTiles);
            SetObjectArray(scenery, "_treeTiles", treeTiles);

            SetObject(weather, "_seasons", seasons);
            SetObject(weather, "_icon", weather.transform.Find("Icon").GetComponent<Image>());
            SetObject(weather, "_clearIcon", clearIcon);
            SetObject(weather, "_rainIcon", rainIcon);
            SetObject(weather, "_snowIcon", snowIcon);
            SetObject(weather, "_overlay", weatherPattern);
            SetObject(weather, "_rainOverlay", rainOverlay);
            SetObject(weather, "_snowOverlay", snowOverlay);

            SetObject(inventory, "_catalog", catalog);
            SetObject(inventory, "_settings", gameSettings);

            SetObject(farm, "_catalog", catalog);
            SetObject(farm, "_worldDefinition", world);
            SetObject(farm, "_newGame", newGameSettings);
            SetObject(farm, "_world", worldController);
            SetObject(farm, "_inventory", inventory);
            SetObject(farm, "_tilledTile", tilledTile);
            SetObject(farm, "_wateredTile", wateredTile);
            SetObject(farm, "_seasons", seasons);
            SetObject(farm, "_expansion", expansionSettings);
            SetObject(farm, "_economy", economy);
            SetObject(farm, "_expandConfirm", expandConfirm);

            SetObject(farmScenery, "_farm", farm);
            SetObject(farmScenery, "_world", worldController);
            SetObject(farmScenery, "_worldDefinition", world);
            SetObject(farmScenery, "_seasons", seasons);
            SetObject(farmScenery, "_expansion", expansionSettings);
            SetObject(farmScenery, "_sign", farmSign);
            SetObjectArray(farmScenery, "_weedTiles", weedTiles);
            SetObjectArray(farmScenery, "_weedTufts", PlaceholderExpansion.LoadWeedTufts());
            SetObject(farmScenery, "_cues", expansionCues);

            SetObject(economy, "_catalog", catalog);
            SetObject(economy, "_settings", gameSettings);
            SetObject(economy, "_inventory", inventory);
            SetObject(economy, "_seasons", seasons);
            SetObject(economy, "_quests", questController);

            SetObject(follow, "_target", player.transform);
            SetObject(follow, "_settings", gameSettings);
            SetObject(follow, "_controls", controls);
            SetObject(follow, "_mark", targetMark);
            SetObject(follow, "_bubble", foodBubble);

            SetObject(dayCycle, "_settings", settings);
            SetObject(dayCycle, "_world", worldController);
            SetObject(dayCycle, "_player", controller);
            SetObject(dayCycle, "_playerCat", player.GetComponent<CatStateDriver>());
            SetObject(dayCycle, "_fader", fader);
            SetObject(dayCycle, "_night", night);
            SetObject(dayCycle, "_sleepConfirm", sleepConfirm);
            SetObject(dayCycle, "_daySummary", daySummary);
            SetObject(dayCycle, "_shop", shop);
            SetObject(dayCycle, "_residents", residentController);
            SetObject(dayCycle, "_seasons", seasons);
            SetObject(dayCycle, "_quests", questController);
            SetObject(dayCycle, "_cooking", cooking);
            SetObject(dayCycle, "_work", workController);
            SetObject(dayCycle, "_decor", decor);
            SetObject(dayCycle, "_almanac", almanac);
            SetObject(dayCycle, "_festival", festival);
            SetObject(dayCycle, "_settingsPanel", settingsPanel);
            SetObject(dayCycle, "_map", mapController);
            SetObject(dayCycle, "_farm", farm);
            SetObject(dayCycle, "_ranch", ranchController);
            SetObject(dayCycle, "_atelier", atelierController);

            var mapCards = new List<Object>();
            for (int i = 0; i < world.RegionCount; i++)
            {
                mapCards.Add(world.GetRegion(i));
            }

            SetObject(mapController, "_world", worldController);
            SetObjectArray(mapController, "_cards", mapCards);
            SetObject(mapController, "_ranchRegion", FindRegion(world, PlaceholderRegions.RanchId));
            SetObject(mapController, "_ranch", ranchController);
            SetObject(mapController, "_fishing", fishing);
            SetObject(mapController, "_residents", residentController);
            SetObject(mapController, "_playerCat", player.GetComponent<CatAnimator>());
            SetObject(mapController, "_panel", mapPanel);

            SetObject(guide, "_settings", guideSettings);
            SetObject(guide, "_newGame", newGameSettings);
            SetObject(guide, "_quest", quest);
            SetObject(guide, "_catalog", catalog);
            SetObject(guide, "_seasons", seasons);
            SetObject(guide, "_wild", wildSettings);
            SetObject(guide, "_ranchSettings", ranchSettings);
            SetObject(guide, "_worldDefinition", world);
            SetObject(guide, "_world", worldController);
            SetObject(guide, "_farm", farm);
            SetObject(guide, "_inventory", inventory);
            SetObject(guide, "_economy", economy);
            SetObject(guide, "_quests", questController);
            SetObject(guide, "_residents", residentController);
            SetObject(guide, "_ranch", ranchController);
            SetObject(guide, "_forage", forage);
            SetObject(guide, "_decor", decor);
            SetObject(guide, "_player", controller);
            SetObject(guide, "_playerMover", player.GetComponent<CatMover>());

            SetObject(guideLines, "_guide", guide);
            SetObject(guideLines, "_settings", guideSettings);
            SetObject(guideLines, "_catalog", catalog);
            SetObject(guideLines, "_seasons", seasons);
            SetObject(guideLines, "_wild", wildSettings);
            SetObject(guideLines, "_workSettings", workSettings);
            SetObject(guideLines, "_decorSettings", decorSettings);
            SetObject(guideLines, "_player", controller);
            SetObject(guideLines, "_inventory", inventory);
            SetObject(guideLines, "_residents", residentController);
            SetObject(guideLines, "_quests", questController);
            SetObject(guideLines, "_ranch", ranchController);
            SetObject(guideLines, "_work", workController);
            SetObject(guideLines, "_pets", petController);
            SetObject(guideLines, "_almanac", almanac);
            SetObject(guideLines, "_cooking", cooking);
            SetObject(guideLines, "_decor", decor);
            SetObject(guideLines, "_festival", festival);
            SetObject(guideLines, "_fishing", fishing);

            SetObject(questController, "_quest", quest);
            SetObject(questController, "_inventory", inventory);
            SetObject(questController, "_economy", economy);
            SetObject(questController, "_board", questBoard);
            SetObject(questController, "_guide", guide);

            SetObject(cooking, "_settings", cookingSettings);
            SetObject(cooking, "_inventory", inventory);
            SetObject(cooking, "_kitchen", kitchen);
            SetObject(cooking, "_player", player.GetComponent<CatMover>());

            SetObject(decor, "_settings", decorSettings);
            SetObject(decor, "_worldDefinition", world);
            SetObject(decor, "_world", worldController);
            SetObject(decor, "_inventory", inventory);
            SetObject(decor, "_player", player.GetComponent<CatMover>());
            SetObject(decor, "_economy", economy);
            SetObject(decor, "_panel", furniture);

            SetObject(petController, "_settings", petSettings);
            SetObject(petController, "_feel", LoadRequiredAsset<CreatureFeelSettings>(PaintedCreatures.FeelSettingsPath));
            SetObject(petController, "_worldDefinition", world);
            SetObject(petController, "_world", worldController);
            SetObject(petController, "_inventory", inventory);
            SetObject(petController, "_decor", decor);
            SetObject(petController, "_player", player.GetComponent<CatMover>());
            SetObjectArray(petController, "_pets", petObjects);
            SetObject(petController, "_hearts", hearts);

            SetObject(almanac, "_settings", almanacSettings);
            SetObject(almanac, "_decorSettings", decorSettings);
            SetObject(almanac, "_inventory", inventory);
            SetObject(almanac, "_economy", economy);
            SetObject(almanac, "_decor", decor);
            SetObject(almanac, "_panel", almanacPanel);
            SetObject(almanac, "_residents", residentController);
            SetObject(almanac, "_pets", petController);
            SetObject(almanac, "_friendship", friendshipSettings);
            SetObject(almanac, "_petSettings", petSettings);

            SetObject(festival, "_settings", festivalSettings);
            SetObject(festival, "_seasons", seasons);
            SetObject(festival, "_inventory", inventory);
            SetObject(festival, "_world", worldController);
            SetObject(festival, "_panel", festivalPanel);

            SetObject(workController, "_settings", workSettings);
            SetObject(workController, "_catalog", catalog);
            SetObject(workController, "_residents", residentController);
            SetObject(workController, "_panel", work);
            SetObject(workController, "_seasons", seasons);
            SetObject(workController, "_farm", farm);
            SetObject(workController, "_economy", economy);
            SetObject(workController, "_ranch", ranchController);
            SetObject(workController, "_inventory", inventory);
            SetObject(workController, "_atelier", atelierController);

            SetObject(ranchController, "_settings", ranchSettings);
            SetObject(ranchController, "_world", worldController);
            SetObject(ranchController, "_quests", questController);
            SetObject(ranchController, "_inventory", inventory);
            SetObjectArray(ranchController, "_animals", ranchAnimals);
            SetObjectArray(ranchController, "_products", ranchProducts);
            SetObject(ranchController, "_economy", economy);
            SetObject(ranchController, "_expansion", expansionSettings);
            SetObject(ranchController, "_expandConfirm", expandConfirm);
            SetObject(ranchController, "_sign", ranchSign);
            SetObject(ranchController, "_cues", expansionCues);

            SetObject(atelierController, "_settings", atelierSettings);
            SetObject(atelierController, "_expansion", expansionSettings);
            SetObject(atelierController, "_world", worldController);
            SetObject(atelierController, "_quests", questController);
            SetObject(atelierController, "_inventory", inventory);
            SetObject(atelierController, "_economy", economy);
            SetObject(atelierController, "_expandConfirm", expandConfirm);
            SetObject(atelierController, "_cues", expansionCues);

            SetObject(residentController, "_settings", friendshipSettings);
            SetObject(residentController, "_world", worldController);
            SetObject(residentController, "_inventory", inventory);
            SetObject(residentController, "_dialogue", dialogue);
            SetObjectArray(residentController, "_residents", residents);
            SetObject(residentController, "_hearts", hearts);
            SetObject(residentController, "_feel", LoadRequiredAsset<CreatureFeelSettings>(PaintedCreatures.FeelSettingsPath));
            SetObject(residentController, "_dialogueWindow", dialogue.transform.Find("Window"));
            SetObject(residentController, "_view", camera);

            // 고양이끼리 겹치지 않게: 플레이어와 주민의 칸을 예약에 적고 주민의 걸음이 묻는 문이 된다.
            var walkers = new List<Object>();
            for (int i = 0; i < residents.Count; i++)
            {
                walkers.Add(((Resident)residents[i]).GetComponent<CatMover>());
            }

            SetObject(traffic, "_world", worldController);
            SetObject(traffic, "_player", player.GetComponent<CatMover>());
            SetObject(traffic, "_settings", gameSettings);
            SetObject(traffic, "_controls", controls);
            SetObjectArray(traffic, "_walkers", walkers);

            SetObject(fishing, "_settings", wildSettings);
            SetObject(fishing, "_catalog", catalog);
            SetObject(fishing, "_seasons", seasons);
            SetObject(fishing, "_worldDefinition", world);
            SetObject(fishing, "_world", worldController);
            SetObject(fishing, "_inventory", inventory);
            SetObject(fishing, "_bobber", bobber);
            SetObject(fishing, "_alert", alert);

            SetObject(forage, "_settings", wildSettings);
            SetObject(forage, "_seasons", seasons);
            SetObject(forage, "_world", worldController);
            SetObject(forage, "_inventory", inventory);
            SetObjectArray(forage, "_spotRenderers", spotRenderers);
            SetFloat(forage, "_iconScale", PlaceholderWilds.ForageScale);

            UsePointerOnlyUi(CreateEventSystem());
            SoundBoard board = CreateAudio(seasons);
            CreateWorldAudio(board, worldController, world, seasons, player, camera, ranchSettings, residents, ranchAnimals);
            ApplyButtonSounds(scene);
            ApplyLocalizedFonts(scene);
            SaveScene(scene);
        }

        // 찌, 느낌표처럼 월드에 뜨는 그림 하나. 주민과 같이 기본 재질이라 낮밤의 조명을 함께 받는다. 꺼진 채로 저장한다.
        private static SpriteRenderer CreateWildSprite(Transform parent, string name, Sprite sprite, int sortingOrder)
        {
            var spriteObject = new GameObject(name);
            spriteObject.transform.SetParent(parent, false);
            var spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = sortingOrder;
            spriteObject.SetActive(false);
            return spriteRenderer;
        }

        // 목장의 동물 오브젝트 하나: 틀 Body 아래의 Sprite 와 그 머리 위에 뜨는 Heart. 그림은 RanchController 가 정의에서 읽어 놓는다.
        // 주민과 같이 기본 재질이라 낮밤의 조명을 함께 받는다. 첫 놓기가 Awake 보다 먼저이므로 참조를 여기서 넣어 둔다. 꺼진 채로 저장한다.
        private static Animal CreateAnimal(
            Transform parent, int index, RanchController ranch, Sprite heartSprite, CatPoseSet defaultPoses, Camera view)
        {
            var animalObject = new GameObject(AnimalNamePrefix + index);
            animalObject.transform.SetParent(parent, false);
            var animal = animalObject.AddComponent<Animal>();

            // 몸: 틀 → 그림. 숨·기쁨의 트윈은 그림에 걸리고 (CatAnimator), 가만히 있는 동안 가끔 끄덕이고 돌아본다 (CreatureBody).
            // 자세 모음은 놓일 때 종의 것으로 바뀐다. 번호가 씨앗이라 줄지어 선 동물이 다른 박자로 숨 쉰다.
            CreatureBody body = PaintedCreatures.AddBody(animalObject, AnimalSpriteName, defaultPoses, view, index, true);
            SpriteRenderer spriteRenderer = body.GetComponent<SpriteRenderer>();

            // 하트는 그림의 자식이다: 몸이 튀면 함께 튄다.
            SpriteRenderer heart = CreateWildSprite(
                animalObject.transform, AnimalHeartName, heartSprite, PlaceholderRanch.HeartSortingOrder);
            PaintedCreatures.AttachMark(body, heart.transform);
            SetObject(animal, "_ranch", ranch);
            SetObject(animal, "_body", body);
            SetFloat(animal, "_heartLift", PlaceholderRanch.HeartLift);
            SetFloat(animal, "_bodyScale", PaintedCreatures.BodyScale);
            SetFloat(animal, "_feetLift", PaintedCreatures.FeetLift);
            SetInt(animal, "_index", index);
            SetObject(animal, "_sprite", spriteRenderer);
            SetObject(animal, "_heart", heart.gameObject);

            animalObject.SetActive(false);
            return animal;
        }

        // 넓히기를 사는 표지판 하나: 자식 Sprite (판) 와 그 구석의 Badge (+ 딱지). 판의 발(피벗)이 칸의 가운데에 온다 (타일맵에 서는 소품과 같다).
        // 뿌리의 Sorting Group 이 둘을 한 덩어리로 판의 발에서 앞뒤를 가린다 (고양이와 같다). 묶음 안에서 딱지가 판 위다.
        // 딱지는 살 수 있는지에 따라 그림이 바뀌고 살 수 있을 때 통통 뛴다 (ExpansionSign). 씬에는 모자랄 때의 회색으로 둔다.
        // 주민과 같이 기본 재질이라 낮밤의 조명을 함께 받는다. 첫 놓기가 Awake 보다 먼저이므로 참조를 여기서 넣어 둔다. 꺼진 채로 저장한다.
        private static ExpansionSign CreateExpansionSign(
            Transform parent, string name, ExpansionKind kind, Sprite sprite, Sprite badgeOn, Sprite badgeOff, ExpansionSettings settings)
        {
            var signObject = new GameObject(name);
            signObject.transform.SetParent(parent, false);
            var group = signObject.AddComponent<SortingGroup>();
            group.sortingOrder = PaintedArtRules.CharacterSortingOrder;
            var sign = signObject.AddComponent<ExpansionSign>();

            var spriteObject = new GameObject(PlaceholderExpansion.SignSpriteName);
            spriteObject.transform.SetParent(signObject.transform, false);
            var spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            PaintedArtRules.ApplyCharacterSorting(spriteRenderer);

            var badgeObject = new GameObject(PlaceholderExpansion.SignBadgeName);
            badgeObject.transform.SetParent(signObject.transform, false);
            badgeObject.transform.localPosition = PlaceholderExpansion.SignBadgeOffset;
            var badgeRenderer = badgeObject.AddComponent<SpriteRenderer>();
            badgeRenderer.sprite = badgeOff;
            PaintedArtRules.ApplyCharacterSorting(badgeRenderer);
            badgeRenderer.sortingOrder = PaintedArtRules.CharacterSortingOrder + 1;

            SetEnumIndex(sign, "_kind", (int)kind);
            SetObject(sign, "_sprite", spriteRenderer);
            SetObject(sign, "_badge", badgeRenderer);
            SetObject(sign, "_badgeOn", badgeOn);
            SetObject(sign, "_badgeOff", badgeOff);
            SetObject(sign, "_settings", settings);

            signObject.SetActive(false);
            return sign;
        }

        // 애완동물 오브젝트 하나: 틀 Body 아래의 Sprite 와 그 머리 위에 뜨는 Badge. 그림과 표시는 PetController 가 정해 놓는다.
        // 주민과 같이 기본 재질이라 낮밤의 조명을 함께 받는다. 첫 놓기가 Awake 보다 먼저이므로 참조를 여기서 넣어 둔다. 꺼진 채로 저장한다.
        private static Pet CreatePet(Transform parent, int index, CatPoseSet poses, Camera view)
        {
            var petObject = new GameObject(PetNamePrefix + index);
            petObject.transform.SetParent(parent, false);
            var pet = petObject.AddComponent<Pet>();

            // 몸: 틀 → 그림. 숨·걸음·기쁨·시무룩의 트윈은 그림에 걸린다 (CatAnimator). 혼자 돌아보지는 않는다: 볼 쪽은 주인이 정한다.
            // 씨앗은 목장 동물의 번호와 겹치지 않게 띄운다.
            CreatureBody body = PaintedCreatures.AddBody(petObject, PetSpriteName, poses, view, PlaceholderRanch.AnimalPoolSize + index, false);
            SpriteRenderer spriteRenderer = body.GetComponent<SpriteRenderer>();

            // 표시는 그림의 자식이다: 몸이 튀면 함께 튄다. 자리는 놓일 때 종의 키로 정한다.
            SpriteRenderer badge = CreateWildSprite(
                petObject.transform, PetBadgeName, null, PlaceholderPets.BadgeSortingOrder);
            PaintedCreatures.AttachMark(body, badge.transform);

            SetObject(pet, "_sprite", spriteRenderer);
            SetObject(pet, "_body", body);
            SetObject(pet, "_badge", badge);
            SetFloat(pet, "_badgeLift", PlaceholderRanch.HeartLift);
            SetFloat(pet, "_bodyScale", PaintedCreatures.BodyScale);
            SetFloat(pet, "_feetLift", PaintedCreatures.FeetLift);

            pet.gameObject.SetActive(false);
            return pet;
        }

        // 동물이 낸 산출물 오브젝트 하나. 채집물과 같은 정렬 순서다. 그림은 비워 꺼진 채로 저장한다.
        private static AnimalProduct CreateAnimalProduct(Transform parent, int index, RanchController ranch)
        {
            SpriteRenderer spriteRenderer = CreateWildSprite(
                parent, ProductNamePrefix + index, null, PlaceholderRanch.ProductSortingOrder);
            var product = spriteRenderer.gameObject.AddComponent<AnimalProduct>();

            SetObject(product, "_ranch", ranch);
            SetInt(product, "_index", index);
            SetObject(product, "_sprite", spriteRenderer);
            return product;
        }

        // 주민 오브젝트 하나. 플레이어 프리팹과 같은 조립이다 (CatMover 와 고양이의 몸, PaintedCats.AddCatBody). 프리팹으로 저장하지 않는다.
        // 첫 놓기가 Awake 보다 먼저이므로 자기 CatMover 도 여기서 넣어 둔다. 꺼진 채로 저장하고 ResidentController 가 켠다.
        private static Resident CreateResident(Transform parent, string id, ResidentDefinition definition, CatPoseSet poses)
        {
            var residentObject = new GameObject(ResidentNamePrefix + id);
            residentObject.transform.SetParent(parent, false);
            var mover = residentObject.AddComponent<CatMover>();
            var resident = residentObject.AddComponent<Resident>();
            CatStateDriver cat = PaintedCats.AddCatBody(residentObject, poses);

            SetFloat(mover, "_speed", PlaceholderResidents.ResidentWalkSpeed);
            SetObject(resident, "_definition", definition);
            SetObject(resident, "_mover", mover);
            SetObject(resident, "_cat", cat);

            residentObject.SetActive(false);
            return resident;
        }

        private static Scene OpenScene(string sceneName)
        {
            return EditorSceneManager.OpenScene(ScenesFolder + "/" + sceneName + ".unity", OpenSceneMode.Single);
        }

        private static void SaveScene(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new IOException("씬 저장 실패: " + scene.path);
            }
        }

        private static void RemoveRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static Camera FindCamera(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Camera camera = root.GetComponentInChildren<Camera>(true);
                if (camera != null)
                {
                    return camera;
                }
            }

            throw new InvalidOperationException("씬에 카메라가 없다: " + scene.path);
        }

        private static Light2D FindGlobalLight(Scene scene)
        {
            var found = new List<Light2D>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light2D light in root.GetComponentsInChildren<Light2D>(true))
                {
                    if (light.lightType == Light2D.LightType.Global)
                    {
                        found.Add(light);
                    }
                }
            }

            if (found.Count != 1)
            {
                throw new InvalidOperationException(
                    scene.path + " 의 Global Light 2D 가 정확히 하나가 아니다: " + found.Count);
            }

            return found[0];
        }

        // ------------------------------------------------------------------ UI 조립
        // 좌표는 캔버스 단위(1920 × 1080 기준)다. 캔버스의 실제 크기는 화면비에 따라 달라지므로 가운데에 두는 UI 는
        // 가운데 1600 × 900 안에 두고, 화면 가장자리에 붙는 것(시계, 핫바, 안내)은 그 변에 앵커를 둔다.

        private static GameObject CreateCanvas(string name, int sortingOrder)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject;
        }

        private static InputSystemUIInputModule CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();
            return eventSystem.GetComponent<InputSystemUIInputModule>();
        }

        // 화면 위 가운데의 시계. 반투명 판 위에 글자를 얹는다. 둘 다 탭을 가리지 않는다.
        private static ClockHud CreateClock(Transform parent, DaySettings settings, SeasonSettings seasons)
        {
            Image plate = CreatePillImage(parent, "Clock");
            plate.raycastTarget = false;

            var topCenter = new Vector2(0.5f, 1f);
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = topCenter;
            rect.anchoredPosition = new Vector2(0f, -HudTopMargin);
            rect.sizeDelta = new Vector2(ClockWidth, HudPlateHeight);

            var hud = plate.gameObject.AddComponent<ClockHud>();

            TextMeshProUGUI label = CreateText(plate.transform, "Label", "Spring 1  06:00", 48f, UiStyle.Current.Text,
                Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);

            SetObject(hud, "_label", label);
            SetObject(hud, "_settings", settings);
            SetObject(hud, "_seasons", seasons);
            return hud;
        }

        // 비나 눈이 오는 날 바깥에서 화면에 떨어지는 무늬. UI_Hud 의 첫 자식이라 모든 HUD 요소 아래, 월드 위에 그려진다.
        // 중첩 캔버스에 두어 무늬를 미는 동안 HUD 의 나머지가 다시 만들어지지 않게 한다. 탭을 받지 않는다 (GraphicRaycaster 가 없다).
        // Pattern 은 꺼진 채로 저장하고 WeatherHud 가 켠다. 씬에 저장되는 텍스처는 비의 무늬다.
        private static RawImage CreateWeatherOverlay(Transform parent, Texture rainOverlay)
        {
            var overlayObject = new GameObject("WeatherOverlay", typeof(RectTransform), typeof(Canvas));
            overlayObject.transform.SetParent(parent, false);
            Stretch((RectTransform)overlayObject.transform);

            var patternObject = new GameObject("Pattern", typeof(RectTransform));
            patternObject.transform.SetParent(overlayObject.transform, false);
            var pattern = patternObject.AddComponent<RawImage>();
            pattern.texture = rainOverlay;
            pattern.color = Color.white;
            pattern.raycastTarget = false;
            Stretch(pattern.rectTransform);

            patternObject.SetActive(false);
            return pattern;
        }

        // 시계의 왼쪽 옆에 같은 높이로 놓이는 오늘 날씨의 그림. 반투명 판 위에 그림 하나를 얹는다. 어느 것도 탭을 가리지 않는다.
        // 씬에 저장되는 그림은 맑음이다 (새 게임의 첫날). 날씨는 플레이 중에 WeatherHud 가 날짜로 정한다.
        private static WeatherHud CreateWeather(Transform parent, Sprite clearIcon)
        {
            Image plate = CreatePillImage(parent, "Weather");
            plate.raycastTarget = false;

            // 앵커는 시계와 같은 위 가운데고, 피벗은 판의 오른쪽 위다. 그래서 x 가 화면의 가운데에서 판의 오른변까지의 거리다.
            var topCenter = new Vector2(0.5f, 1f);
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-(ClockWidth * 0.5f + WeatherGap), -HudTopMargin);
            rect.sizeDelta = new Vector2(HudPlateHeight, HudPlateHeight);

            var hud = plate.gameObject.AddComponent<WeatherHud>();

            Image icon = CreateImage(plate.transform, "Icon", Color.white);
            icon.sprite = clearIcon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, Vector2.zero, new Vector2(WeatherIconSize, WeatherIconSize));
            return hud;
        }

        // 날씨 판의 왼쪽 옆에 같은 높이로 놓이는 먹은 표시. Fed 는 늘 켜져 버스를 듣고, 반투명 판(Plate)과 그 위의 그림만 켰다 끈다.
        // 판은 꺼진 채로 저장한다 (먹지 않은 것이 기본이다). 어느 것도 탭을 가리지 않는다.
        private static FedHud CreateFed(Transform parent, Sprite fedSprite)
        {
            var fedObject = new GameObject("Fed", typeof(RectTransform));
            fedObject.transform.SetParent(parent, false);

            // 앵커는 시계와 같은 위 가운데고, 피벗은 오른쪽 위다. 그래서 x 가 화면의 가운데에서 오른변까지의 거리다.
            var topCenter = new Vector2(0.5f, 1f);
            var rect = (RectTransform)fedObject.transform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(
                -(ClockWidth * 0.5f + WeatherGap + HudPlateHeight + FedGap), -HudTopMargin);
            rect.sizeDelta = new Vector2(HudPlateHeight, HudPlateHeight);

            var hud = fedObject.AddComponent<FedHud>();

            Image plate = CreatePillImage(fedObject.transform, "Plate");
            plate.raycastTarget = false;
            Stretch(plate.rectTransform);

            Image icon = CreateImage(plate.transform, "Icon", Color.white);
            icon.sprite = fedSprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, Vector2.zero, new Vector2(FedIconSize, FedIconSize));

            SetObject(hud, "_plate", plate.gameObject);
            plate.gameObject.SetActive(false);
            return hud;
        }

        // 먹은 표시의 왼쪽 옆에 같은 높이로 놓이는 축제의 깃발. Festival 은 늘 켜져 버스를 듣고, 반투명 판(Plate)과 그 위의 그림만 켰다 끈다.
        // 판은 꺼진 채로 저장한다 (축제 날이 아닌 것이 기본이다). 판의 CanvasGroup 으로 열기 전의 깃발을 흐리게 한다. 어느 것도 탭을 가리지 않는다.
        private static FestivalHud CreateFestivalFlag(Transform parent, Sprite festivalSprite)
        {
            var flagObject = new GameObject(FestivalFlagName, typeof(RectTransform));
            flagObject.transform.SetParent(parent, false);

            // 앵커와 피벗은 먹은 표시와 같다. x 가 화면의 가운데에서 오른변까지의 거리다.
            var topCenter = new Vector2(0.5f, 1f);
            var rect = (RectTransform)flagObject.transform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(
                -(ClockWidth * 0.5f + WeatherGap + HudPlateHeight + FedGap + HudPlateHeight + FestivalGap), -HudTopMargin);
            rect.sizeDelta = new Vector2(HudPlateHeight, HudPlateHeight);

            var hud = flagObject.AddComponent<FestivalHud>();

            Image plate = CreatePillImage(flagObject.transform, "Plate");
            plate.raycastTarget = false;
            Stretch(plate.rectTransform);
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Image icon = CreateImage(plate.transform, "Icon", Color.white);
            icon.sprite = festivalSprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, Vector2.zero, new Vector2(FedIconSize, FedIconSize));

            SetObject(hud, "_plate", plate.gameObject);
            SetObject(hud, "_group", group);
            plate.gameObject.SetActive(false);
            return hud;
        }

        // 재화 표시의 오른쪽 옆에 같은 높이로 놓이는 설정 톱니. 그림 하나가 곧 버튼이다 (Image + Button). 글자가 없다.
        // Game 의 것은 SettingsButton 이 눌림을 버스에 싣고, Title 의 것은 TitleScreen 이 onClick 을 쌍으로 건다 (이 함수는 연결하지 않는다).
        // 누르는 영역은 raycastPadding 으로만 넓힌다 (그림의 크기는 그대로).
        // 톱니 그림은 원판 지름의 이 비율이다 (지도 버튼의 그림과 같은 비율).
        private const float SettingsGearIconRatio = 0.7f;

        private static Button CreateSettingsGear(Transform parent, Sprite gearSprite, bool isPublisher)
        {
            // 다른 HUD 처럼 크림 원판(갈색 테) 위에 톱니를 얹는다 (M10d R3: 맨 톱니는 풀밭·나무 위에서 묻혔다). 누르는 것은 원판이다.
            Image image = CreateImage(parent, SettingsGearName, Color.white);
            image.sprite = UiKit.Load(UiKit.HudDisc);
            image.raycastTarget = true;
            Image gear = CreateImage(image.transform, "Icon", Color.white);
            gear.sprite = gearSprite;
            gear.preserveAspect = true;
            gear.raycastTarget = false;
            Place(gear.rectTransform, Vector2.zero, Vector2.one * HudPlateHeight * SettingsGearIconRatio);
            image.raycastPadding = new Vector4(
                -SettingsHitPadding, -SettingsHitPadding, -SettingsHitPadding, -SettingsHitPadding);

            // 앵커는 시계와 같은 위 가운데고, 피벗은 그림의 왼쪽 위다. 그래서 x 가 화면의 가운데에서 그림의 왼변까지의 거리다.
            var topCenter = new Vector2(0.5f, 1f);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(ClockWidth * 0.5f + CoinsGap + CoinsWidth + SettingsGap, -HudTopMargin);
            rect.sizeDelta = new Vector2(HudPlateHeight, HudPlateHeight);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (isPublisher)
            {
                image.gameObject.AddComponent<SettingsButton>();
            }

            return button;
        }

        // 시계의 오른쪽 옆에 같은 높이로 놓이는 재화 표시. 반투명 판 위에 동전 그림과 숫자를 얹는다. 어느 것도 탭을 가리지 않는다.
        // 씬에 저장되는 글자는 새 게임의 재화 "0" 이다. 값은 플레이 중에 버스로 온다.
        private static CoinsHud CreateCoins(Transform parent, Sprite coinSprite)
        {
            Image plate = CreatePillImage(parent, "Coins");
            plate.raycastTarget = false;

            // 앵커는 시계와 같은 위 가운데고, 피벗은 판의 왼쪽 위다. 그래서 x 가 화면의 가운데에서 판의 왼변까지의 거리다.
            var topCenter = new Vector2(0.5f, 1f);
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(ClockWidth * 0.5f + CoinsGap, -HudTopMargin);
            rect.sizeDelta = new Vector2(CoinsWidth, HudPlateHeight);

            var hud = plate.gameObject.AddComponent<CoinsHud>();
            TextMeshProUGUI label = CreateCoinsContent(plate.transform, coinSprite, UiStyle.Current.Text);

            SetObject(hud, "_label", label);
            return hud;
        }

        // 동전 그림(Icon)과 그 오른쪽의 숫자(Label). 재화 표시와 가게 창의 가진 재화가 같은 배치를 쓴다. 숫자를 돌려준다.
        private static TextMeshProUGUI CreateCoinsContent(Transform parent, Sprite coinSprite, Color labelColor)
        {
            var middleLeft = new Vector2(0f, 0.5f);

            Image icon = CreateImage(parent, "Icon", Color.white);
            icon.sprite = coinSprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            PlaceAt(
                icon.rectTransform, middleLeft, new Vector2(CoinIconInset, 0f),
                new Vector2(CoinIconSize, CoinIconSize));

            TextMeshProUGUI label = CreateText(parent, "Label", "0", CoinsFontSize, labelColor,
                Vector2.zero, Vector2.zero);
            PlaceAt(
                label.rectTransform, middleLeft, new Vector2(CoinsLabelInset, 0f),
                new Vector2(CoinsLabelWidth, CoinsLabelHeight));
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        // 화면 아래 가운데의 핫바. 판과 칸만 탭을 받는다: 칸은 버튼이고, 판은 칸 사이의 틈을 누른 탭이 월드로 새지 않게 막는다.
        // 씬에 저장되는 모습은 빈 가방이다 (아이콘과 선택 표시는 꺼져 있고 수량 글자는 비어 있다). 내용은 플레이 중에 버스로 온다.
        private static HotbarHud CreateHotbar(Transform parent, ItemCatalog catalog, ActionPadButton actionButton)
        {
            UiStyle style = UiStyle.Current;
            int slotCount = PlaceholderFarming.BagSlotCount;
            int rowCount = (slotCount + HotbarColumns - 1) / HotbarColumns;
            float firstSlotX = -HotbarSlotPitch * (HotbarColumns - 1) * 0.5f;
            float firstSlotY = HotbarSlotPitch * (rowCount - 1) * 0.5f;
            var slotSize = new Vector2(HotbarSlotSize, HotbarSlotSize);
            var panelSize = new Vector2(
                HotbarSlotPitch * (HotbarColumns - 1) + HotbarSlotSize + HotbarPadding * 2f,
                HotbarSlotPitch * (rowCount - 1) + HotbarSlotSize + HotbarPadding * 2f);

            // 뿌리는 그림이 없는 자리다. 오른쪽 아래 조작 뭉치의 가운데(동작 버튼의 왼쪽)에 Toggle 의 크기로 붙는다 (M10d S6a, 사용자 결정 §9 168).
            var rootObject = new GameObject(HotbarName, typeof(RectTransform));
            rootObject.transform.SetParent(parent, false);
            var root = (RectTransform)rootObject.transform;
            var heldSize = new Vector2(HotbarHeldSize, HotbarHeldSize);
            PlaceAt(root, new Vector2(1f, 0f), new Vector2(-HeldRightOffset, HotbarEdgeMargin), new Vector2(HotbarHeldSize, HotbarToggleHeight));
            var hud = rootObject.AddComponent<HotbarHud>();

            // Toggle: 투명한 판이 칸과 귀를 함께 덮어 어느 쪽을 눌러도 펼친다. 누른 티는 칸의 그림이 낸다.
            Image toggleArea = CreateImage(root, "Toggle", new Color(1f, 1f, 1f, 0f));
            toggleArea.raycastTarget = true;
            Stretch(toggleArea.rectTransform);
            EnsureHitSize(toggleArea, new Vector2(HotbarHeldSize, HotbarToggleHeight));
            var toggle = toggleArea.gameObject.AddComponent<Button>();

            // 접힌 칸은 판 버튼처럼 크림 바탕에 갈색 테다 (빈 칸도 배경에서 읽힌다, M10c R2). 가방에 든 순간 이 그림이 튄다 (가운데 아래가 피벗).
            Image held = CreateSlicedImage(toggleArea.transform, "Held", UiKit.HudSlot);
            held.raycastTarget = false;
            PlaceAt(held.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, heldSize);
            toggle.targetGraphic = held;
            SlotParts heldParts = CreateSlotParts(held.transform, style);

            // 고른 것이 없을 때: 가방 그림과 "찬 칸/칸 수". 글자는 HotbarHud 가 쓴다 (숫자뿐이라 표를 지나지 않는다).
            var bagObject = new GameObject("Bag", typeof(RectTransform));
            bagObject.transform.SetParent(held.transform, false);
            Stretch((RectTransform)bagObject.transform);
            Image bagIcon = CreateImage(bagObject.transform, "Icon", Color.white);
            bagIcon.sprite = UiKit.Load(UiKit.Bag);
            bagIcon.preserveAspect = true;
            bagIcon.raycastTarget = false;
            Place(bagIcon.rectTransform, new Vector2(0f, HotbarBagIconY), new Vector2(HotbarBagIconSize, HotbarBagIconSize));
            TextMeshProUGUI bagCount = CreateText(bagObject.transform, "Count", HotbarBagCountSample, HotbarBagCountFontSize, style.Text,
                new Vector2(0f, HotbarBagCountY), new Vector2(HotbarBagCountWidth, HotbarBagCountHeight));

            // 귀: 칸의 윗변 가운데에 붙은 크림색 탭과 그 안의 꺾쇠. 칸의 마지막 자식이라 칸의 테와 고른 테 위에 그려져 둘을 잇는다.
            Image tab = CreateImage(held.transform, "Tab", Color.white);
            tab.sprite = UiKit.Load(UiKit.HudTab);
            tab.raycastTarget = false;
            PlaceAt(tab.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, HotbarTabVisible), new Vector2(UiKit.TabWidth, UiKit.TabHeight));
            Image chevron = CreateImage(tab.transform, "Chevron", Color.white);
            chevron.sprite = UiKit.Load(UiKit.Chevron);
            chevron.raycastTarget = false;
            Place(chevron.rectTransform, new Vector2(0f, HotbarTabOverlap * 0.5f), new Vector2(UiKit.ChevronWidth, UiKit.ChevronHeight));

            // 가방에 든 것: 귀 위의 알약에 그 그림과 "+N". 꺼진 채로 저장한다.
            Image gain = CreatePillImage(root, "Gain");
            gain.raycastTarget = false;
            RectTransform gainRect = gain.rectTransform;
            gainRect.anchorMin = Vector2.one;
            gainRect.anchorMax = Vector2.one;
            gainRect.pivot = new Vector2(1f, 0f);
            gainRect.anchoredPosition = new Vector2(0f, HotbarGainGap);
            gainRect.sizeDelta = new Vector2(HotbarGainWidth, HotbarGainHeight);
            Image gainIcon = CreateImage(gain.transform, "Icon", Color.white);
            gainIcon.preserveAspect = true;
            gainIcon.raycastTarget = false;
            PlaceAt(gainIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(HotbarGainIconInset, 0f),
                new Vector2(HotbarGainIconSize, HotbarGainIconSize));
            TextMeshProUGUI gainCount = CreateText(gain.transform, "Count", HotbarGainSample, HotbarGainFontSize, style.Text,
                Vector2.zero, Vector2.zero);
            Stretch(gainCount.rectTransform);
            gainCount.rectTransform.offsetMin = new Vector2(HotbarGainIconInset + HotbarGainIconSize, 0f);
            gain.gameObject.SetActive(false);

            // 펼친 판: 조작 뭉치의 위, 오른변을 뭉치의 오른변(동작 버튼 그림의 오른변)에 맞춘다 (M10d S6a). Toggle 에 맞추면 판이 왼쪽으로 뻗어
            // 4:3 화면에서 조이스틱 구역(왼쪽 45 %)에 들어간다. 아랫변은 동작 버튼의 누르는 영역 위다.
            // 판은 칸 사이의 틈을 누른 탭이 월드로 새지 않게 막는다. 씬에는 꺼진 채로 저장한다.
            Image panel = CreateSlicedImage(root, "Panel", UiKit.Bar);
            panel.raycastTarget = true;
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = Vector2.one;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(HeldRightOffset - HotbarEdgeMargin, HotbarPanelLift);
            panelRect.sizeDelta = panelSize;

            var buttons = new List<Object>();
            var icons = new List<Object>();
            var counts = new List<Object>();
            var selections = new List<Object>();
            for (int i = 0; i < slotCount; i++)
            {
                // 0 번부터 윗줄의 왼쪽에서 오른쪽으로 놓는다.
                int column = i % HotbarColumns;
                int row = i / HotbarColumns;
                Image slot = CreateSlicedImage(panel.transform, "Slot" + i, UiKit.Slot);
                slot.raycastTarget = true;
                Place(slot.rectTransform, new Vector2(firstSlotX + HotbarSlotPitch * column, firstSlotY - HotbarSlotPitch * row), slotSize);

                // 칸 사이의 틈(HotbarSlotPitch - HotbarSlotSize)이 누르는 영역의 넓힘보다 넓어 이웃 칸과 겹치지 않는다.
                EnsureHitSize(slot, slotSize);
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slot;
                SlotParts parts = CreateSlotParts(slot.transform, style);

                buttons.Add(button);
                icons.Add(parts.Icon);
                counts.Add(parts.Count);
                selections.Add(parts.Selection);
            }

            panel.gameObject.SetActive(false);

            SetObject(hud, "_catalog", catalog);
            SetObject(hud, "_pressAction", PlaceholderWorldBuilder.LoadActionReference(PlaceholderWorldBuilder.TapActionPath));
            SetObject(hud, "_moveAction", PlaceholderWorldBuilder.LoadActionReference(PlaceholderWorldBuilder.MoveActionPath));
            SetObject(hud, "_actAction", PlaceholderWorldBuilder.LoadActionReference(PlaceholderWorldBuilder.ActActionPath));
            SetObject(hud, "_toggleButton", toggle);
            SetObject(hud, "_panel", panelRect);
            SetObject(hud, "_chevron", chevron.rectTransform);
            SetObject(hud, "_settings", LoadRequiredAsset<GameSettings>(PlaceholderFarming.GameSettingsAssetPath));
            SetObject(hud, "_bag", bagObject);
            SetObject(hud, "_bagCount", bagCount);
            SetObject(hud, "_gain", gain.gameObject);
            SetObject(hud, "_gainIcon", gainIcon);
            SetObject(hud, "_gainCount", gainCount);
            SetObject(hud, "_bounce", held.rectTransform);
            SetObject(hud, "_actionArea", actionButton.GetComponent<Image>());
            SetObject(hud, "_heldIcon", heldParts.Icon);
            SetObject(hud, "_heldCount", heldParts.Count);
            SetObject(hud, "_heldSelection", heldParts.Selection);
            SetObjectArray(hud, "_slotButtons", buttons);
            SetObjectArray(hud, "_slotIcons", icons);
            SetObjectArray(hud, "_slotCounts", counts);
            SetObjectArray(hud, "_slotSelections", selections);
            return hud;
        }

        // 핫바 칸 하나의 속: 선택 표시(첫째 자식이라 아이콘과 수량 아래에 깔린다), 아이콘, 오른쪽 아래 구석의 수량 (두 자리까지).
        // 어느 것도 탭을 받지 않고, 처음에는 모두 꺼져 있거나 비어 있다.
        private static SlotParts CreateSlotParts(Transform slot, UiStyle style)
        {
            Image selection = CreateSlicedImage(slot, "Selection", UiKit.SlotSelected);
            Stretch(selection.rectTransform);
            selection.raycastTarget = false;
            selection.enabled = false;

            // 16 픽셀 그림을 6배로 그린다.
            Image icon = CreateImage(slot, "Icon", Color.white);
            Place(icon.rectTransform, Vector2.zero, new Vector2(HotbarIconSize, HotbarIconSize));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;

            TextMeshProUGUI count = CreateText(
                slot, "Count", string.Empty, HotbarCountFontSize, style.Text, Vector2.zero, Vector2.zero);
            PlaceAt(
                count.rectTransform, new Vector2(1f, 0f), new Vector2(HotbarCountInsetX, HotbarCountInsetY),
                new Vector2(HotbarCountWidth, HotbarCountHeight));
            count.alignment = TextAlignmentOptions.BottomRight;
            return new SlotParts(selection, icon, count);
        }

        // 루트 캔버스에 SafeAreaFitter 를 붙이고, Safe Area 를 따를 요소를 고른다: 화면 전체를 덮는 것(앵커 0..1)은 그대로 두고 그 안으로
        // 들어가 보며, 그 밖의 것(가장자리에 붙은 HUD, 창의 판과 그림자)은 그것을 옮긴다 (그 아래는 함께 따라온다).
        // 덮개(Blocker, 페이더, 화면 전체 버튼)는 화면 끝까지 그대로라 노치 쪽 틈으로 탭이 새지 않는다.
        private static void AddSafeAreaFitter(GameObject canvasObject)
        {
            var targets = new List<Object>();
            CollectSafeAreaTargets((RectTransform)canvasObject.transform, targets);
            var fitter = canvasObject.AddComponent<SafeAreaFitter>();
            SetObjectArray(fitter, "_targets", targets);
        }

        private static void CollectSafeAreaTargets(RectTransform parent, List<Object> targets)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = (RectTransform)parent.GetChild(i);
                if (child.name == StickZoneName || child.name == GuidePointerName)
                {
                    // 가리킴은 프레임마다 스스로 Safe Area 를 보고 놓인다 (GuidePointer). 조이스틱의 누르는 판은 화면 끝까지다 (노치 폰의 왼쪽·아래 가장자리에서도 잡힌다). 원판 그림만 FloatingStick 이 Safe Area 안으로 죈다 (M10d R1).
                    continue;
                }

                if (child.anchorMin == Vector2.zero && child.anchorMax == Vector2.one)
                {
                    CollectSafeAreaTargets(child, targets);
                }
                else
                {
                    targets.Add(child);
                }
            }
        }

        // 가게 창. UI_Shop 은 늘 켜져 버스를 듣고 (닫혀 있어도 재화를 안다) 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker, Close 버튼, 줄마다의 Buy 와 여러 개 (BuyManyButton) 버튼뿐이다.
        // 줄의 아이콘과 값은 ShopPanel 이 Awake 에서 카탈로그로 채운다. 씬에 저장되는 값의 글자는 "0" 이다.
        // 여러 개 버튼의 글자는 수치 에셋의 수로 ShopPanel 이 쓴다 (견본, 바인딩 없음).
        private static ShopPanel CreateShop(
            Transform parent, ItemCatalog catalog, Sprite coinSprite, SeasonSettings seasons, GameSettings settings)
        {
            var textColor = UiStyle.Current.Text;

            var shopObject = new GameObject("UI_Shop", typeof(RectTransform));
            shopObject.transform.SetParent(parent, false);
            Stretch((RectTransform)shopObject.transform);
            var panel = shopObject.AddComponent<ShopPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(shopObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            // 창은 화면 세로 가운데에 앵커를 두어 어느 화면비에서도 안내와 시계 사이 한가운데에 놓인다.
            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, ShopWindowWidth);
            StyleWindow(window);

            CreateLocalizedText(window.transform, "Title", TextKeys.ShopTitle, 56f, textColor,
                new Vector2(-300f, ShopHeaderY), new Vector2(320f, 96f));

            var coinsObject = new GameObject("Coins", typeof(RectTransform));
            coinsObject.transform.SetParent(window.transform, false);
            Place(
                (RectTransform)coinsObject.transform, new Vector2(40f, ShopHeaderY),
                new Vector2(CoinsWidth, HudPlateHeight));
            TextMeshProUGUI coinsLabel = CreateCoinsContent(coinsObject.transform, coinSprite, textColor);

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(340f, ShopHeaderY), new Vector2(240f, 96f));

            // 바로 아래가 첫 줄의 사기 버튼이다. 누르는 영역을 아래로는 넓히지 않는다.
            EnsureHitHeightUpward(closeButton.targetGraphic, new Vector2(240f, 96f));

            var rows = new List<Object>();
            var rowIcons = new List<Object>();
            var rowPrices = new List<Object>();
            var rowBuyButtons = new List<Object>();
            var rowBuyManyButtons = new List<Object>();
            var rowBuyManyLabels = new List<Object>();
            for (int i = 0; i < PlaceholderFarming.ShopRowCount; i++)
            {
                Image row = CreatePlateImage(window.transform, ShopRowNamePrefix + i);
                row.raycastTarget = false;
                Place(row.rectTransform, new Vector2(0f, ShopFirstRowY - ShopRowPitch * i), new Vector2(900f, 120f));

                // 16 픽셀 그림을 6배로 그린다. 그림은 ShopPanel 이 넣는다.
                Image icon = CreateImage(row.transform, "Icon", Color.white);
                Place(icon.rectTransform, new Vector2(-380f, 0f), new Vector2(96f, 96f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                Image priceIcon = CreateImage(row.transform, "PriceIcon", Color.white);
                priceIcon.sprite = coinSprite;
                priceIcon.raycastTarget = false;
                Place(priceIcon.rectTransform, new Vector2(-220f, 0f), new Vector2(CoinIconSize, CoinIconSize));

                TextMeshProUGUI price = CreateText(row.transform, "Price", "0", 52f, textColor,
                    new Vector2(-100f, 0f), new Vector2(160f, 80f));
                price.alignment = TextAlignmentOptions.MidlineLeft;

                // 버튼의 바탕은 줄의 판과 다른 강조색이다 (CreateButton 의 바탕은 줄의 판과 같은 색이라 켜진 버튼이 보이지 않는다).
                // 색 전환은 기본값이다. 값이 모자라 꺼진 버튼은 같은 색이 옅어져 켜진 버튼보다 흐리게 보인다.
                // 두 버튼 사이를 40 띄운다: 하나를 누르려다 열 개를 사지 않게. 여러 개가 왼쪽, 하나가 오른쪽 (Close 의 아래) 이다.
                // 누르는 영역의 높이는 MinHitSize 다 (그림은 110).
                var buyManySize = new Vector2(ShopBuyManyWidth, ShopRowButtonHeight);
                Button buyManyButton = CreateButton(row.transform, "BuyManyButton", ShopBuyManySample, new Vector2(ShopBuyManyX, 0f), buyManySize);
                MakePrimary(buyManyButton);
                EnsureHitSize(buyManyButton.targetGraphic, buyManySize);

                var buySize = new Vector2(ShopBuyWidth, ShopRowButtonHeight);
                Button buyButton = CreateLocalizedButton(row.transform, "BuyButton", TextKeys.ShopBuyOne, new Vector2(ShopBuyX, 0f), buySize);
                MakePrimary(buyButton);
                EnsureHitSize(buyButton.targetGraphic, buySize);

                rows.Add(row.gameObject);
                rowIcons.Add(icon);
                rowPrices.Add(price);
                rowBuyButtons.Add(buyButton);
                rowBuyManyButtons.Add(buyManyButton);
                rowBuyManyLabels.Add(buyManyButton.GetComponentInChildren<TextMeshProUGUI>(true));
            }

            SetObject(panel, "_catalog", catalog);
            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_coinsLabel", coinsLabel);
            SetObject(panel, "_closeButton", closeButton);
            SetObjectArray(panel, "_rows", rows);
            SetObjectArray(panel, "_rowIcons", rowIcons);
            SetObjectArray(panel, "_rowPrices", rowPrices);
            SetObjectArray(panel, "_rowBuyButtons", rowBuyButtons);
            SetObjectArray(panel, "_rowBuyManyButtons", rowBuyManyButtons);
            SetObjectArray(panel, "_rowBuyManyLabels", rowBuyManyLabels);
            SetObject(panel, "_seasons", seasons);
            SetObject(panel, "_settings", settings);

            contentObject.SetActive(false);
            return panel;
        }

        // 의뢰 게시판 창. 가게 창과 같은 뼈대, 같은 자리, 같은 크기다. UI_QuestBoard 는 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker, Close 버튼, Deliver 버튼뿐이다.
        // 줄의 아이콘과 수는 QuestController 가 창을 띄울 때 넣는다. 씬에 저장되는 글자는 "0 / 0" 이다.
        private static QuestBoardPanel CreateQuestBoard(Transform parent, Sprite coinSprite)
        {
            var textColor = UiStyle.Current.Text;
            var cellSize = new Vector2(QuestCellWidth, QuestCellHeight);

            var boardObject = new GameObject("UI_QuestBoard", typeof(RectTransform));
            boardObject.transform.SetParent(parent, false);
            Stretch((RectTransform)boardObject.transform);
            var panel = boardObject.AddComponent<QuestBoardPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(boardObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, ShopWindowWidth);
            StyleWindow(window);

            CreateLocalizedText(window.transform, "Title", TextKeys.QuestTitle, 56f, textColor,
                new Vector2(-300f, ShopHeaderY), new Vector2(320f, 96f));

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(340f, ShopHeaderY), new Vector2(240f, 96f));

            var rows = new List<Object>();
            var rowIcons = new List<Object>();
            var rowCounts = new List<Object>();
            var rowStamps = new List<Object>();
            for (int i = 0; i < PlaceholderRanch.QuestRowCount; i++)
            {
                var position = new Vector2(
                    QuestLeftColumnX + QuestColumnPitch * (i % QuestColumnCount),
                    QuestFirstRowY - QuestRowPitch * (i / QuestColumnCount));
                Image row = CreateQuestCell(
                    window.transform, QuestRowNamePrefix + i, position, cellSize,
                    null, QuestItemIconSize, textColor, out Image icon, out TextMeshProUGUI count, out Image stamp);

                rows.Add(row.gameObject);
                rowIcons.Add(icon);
                rowCounts.Add(count);
                rowStamps.Add(stamp.gameObject);
            }

            // 재화는 재료를 다 낸 뒤에 받으므로 맨 아래 줄이고, 그 전에는 QuestBoardPanel 이 줄의 판을 흐리게 하고 표를 붙인다.
            Image coinsRow = CreateQuestCell(
                window.transform, "Coins", new Vector2(QuestLeftColumnX, QuestBottomRowY), cellSize,
                coinSprite, CoinIconSize, textColor, out _, out TextMeshProUGUI coinsCount, out Image coinsStamp);
            Image coinsTag = CreatePillImage(coinsRow.transform, "Tag");
            coinsTag.raycastTarget = false;
            Place(coinsTag.rectTransform, s_questTagPosition, s_questTagSize);
            CreateLocalizedText(coinsTag.transform, "Label", TextKeys.QuestCoinsLast, QuestTagFontSize, textColor, Vector2.zero, s_questTagSize);

            // Deliver 와 완수 표시는 같은 자리다. 완수하면 QuestBoardPanel 이 버튼을 끄고 글자를 켠다.
            var actionPosition = new Vector2(QuestLeftColumnX + QuestColumnPitch, QuestBottomRowY);
            Button deliverButton = CreateLocalizedButton(
                window.transform, "DeliverButton", TextKeys.QuestDeliver, actionPosition, cellSize);
            MakePrimary(deliverButton);

            TextMeshProUGUI status = CreateLocalizedText(window.transform, "Status", TextKeys.QuestRestored, QuestFontSize, textColor,
                actionPosition, cellSize);
            status.gameObject.SetActive(false);

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_closeButton", closeButton);
            SetObject(panel, "_deliverButton", deliverButton);
            SetObject(panel, "_status", status.gameObject);
            SetObjectArray(panel, "_rows", rows);
            SetObjectArray(panel, "_rowIcons", rowIcons);
            SetObjectArray(panel, "_rowCounts", rowCounts);
            SetObject(panel, "_coinsCount", coinsCount);
            SetObject(panel, "_coinsPlate", coinsRow);
            SetObject(panel, "_coinsTag", coinsTag.gameObject);
            SetObjectArray(panel, "_rowStamps", rowStamps);
            SetObject(panel, "_coinsStamp", coinsStamp.gameObject);

            contentObject.SetActive(false);
            return panel;
        }

        // 요리 창. 게시판 창과 같은 뼈대, 같은 가운데고 더 넓고 한 줄만큼 높다. UI_Kitchen 은 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker, Close 버튼, 줄마다의 Cook 버튼과 Eat 버튼뿐이다.
        // 줄의 아이콘과 수는 CookingController 가 창을 띄울 때 넣는다. 씬에 저장되는 글자는 "0/0" 이다.
        private static KitchenPanel CreateKitchen(Transform parent)
        {
            var textColor = UiStyle.Current.Text;

            var kitchenObject = new GameObject("UI_Kitchen", typeof(RectTransform));
            kitchenObject.transform.SetParent(parent, false);
            Stretch((RectTransform)kitchenObject.transform);
            var panel = kitchenObject.AddComponent<KitchenPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(kitchenObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, KitchenWindowWidth, KitchenWindowHeight);
            StyleWindow(window);

            CreateLocalizedText(window.transform, "Title", TextKeys.KitchenTitle, 56f, textColor,
                new Vector2(KitchenTitleX, ShopHeaderY + KitchenLift), new Vector2(320f, 96f));

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(KitchenCloseX, ShopHeaderY + KitchenLift), new Vector2(240f, 96f));

            // 바로 아래가 첫 줄의 Cook 과 Eat 이다. 가게의 Close 처럼 누르는 영역을 아래로는 넓히지 않는다.
            EnsureHitHeightUpward(closeButton.targetGraphic, new Vector2(240f, 96f));

            // 재료 칸은 줄마다 셋씩 한 목록에 잇는다 (줄 * 한 줄의 칸 수 + 칸). KitchenPanel 이 이 번호로 찾는다.
            var rows = new List<Object>();
            var rowIcons = new List<Object>();
            var rowCookButtons = new List<Object>();
            var rowEatButtons = new List<Object>();
            var ingredientSlots = new List<Object>();
            var ingredientIcons = new List<Object>();
            var ingredientCounts = new List<Object>();
            for (int i = 0; i < PlaceholderCooking.KitchenRowCount; i++)
            {
                Image row = CreatePlateImage(window.transform, KitchenRowNamePrefix + i);
                row.raycastTarget = false;
                Place(
                    row.rectTransform,
                    new Vector2(
                        KitchenLeftColumnX + KitchenColumnPitch * (i % KitchenColumnCount),
                        ShopFirstRowY + KitchenLift - ShopRowPitch * (i / KitchenColumnCount)),
                    new Vector2(KitchenCellWidth, KitchenCellHeight));

                // 16 픽셀 그림을 6배로 그린다. 그림은 KitchenPanel 이 넣는다.
                Image dish = CreateImage(row.transform, "Dish", Color.white);
                Place(dish.rectTransform, new Vector2(KitchenDishX, 0f), new Vector2(KitchenDishIconSize, KitchenDishIconSize));
                dish.preserveAspect = true;
                dish.raycastTarget = false;

                for (int k = 0; k < PlaceholderCooking.KitchenIngredientSlots; k++)
                {
                    // 칸은 그림이 없는 빈 틀이다. 켜고 끄는 단위일 뿐이고 탭을 받지 않는다.
                    var slotObject = new GameObject(KitchenIngredientNamePrefix + k, typeof(RectTransform));
                    slotObject.transform.SetParent(row.transform, false);
                    Place(
                        (RectTransform)slotObject.transform,
                        new Vector2(KitchenFirstSlotX + KitchenSlotPitch * k, 0f),
                        new Vector2(KitchenSlotWidth, KitchenSlotHeight));

                    // CreateImage 는 탭을 받는 채로 만든다. 끄지 않으면 재료의 그림이 Blocker 대신 탭을 받는다.
                    Image icon = CreateImage(slotObject.transform, "Icon", Color.white);
                    Place(
                        icon.rectTransform, new Vector2(KitchenIngredientIconX, 0f),
                        new Vector2(KitchenIngredientIconSize, KitchenIngredientIconSize));
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;

                    TextMeshProUGUI count = CreateText(
                        slotObject.transform, "Count", KitchenEmptyCount, KitchenCountFontSize, textColor,
                        new Vector2(KitchenCountX, 0f), new Vector2(KitchenCountWidth, KitchenCountHeight));
                    count.alignment = TextAlignmentOptions.MidlineLeft;

                    ingredientSlots.Add(slotObject);
                    ingredientIcons.Add(icon);
                    ingredientCounts.Add(count);
                }

                // 버튼의 바탕은 가게의 Buy 와 같은 강조색이다. 재료가 모자라 꺼진 버튼은 같은 색이 옅어진다.
                var cookSize = new Vector2(KitchenCookWidth, KitchenCookHeight);
                Button cookButton = CreateLocalizedButton(row.transform, "CookButton", TextKeys.KitchenCook, new Vector2(KitchenCookX, 0f), cookSize);
                MakePrimary(cookButton);
                EnsureHitSize(cookButton.targetGraphic, cookSize);

                // Eat 도 같은 강조색이고 같은 방식으로 옅어진다 (가방에 그 요리가 없거나 오늘 이미 먹었을 때).
                var eatSize = new Vector2(KitchenEatWidth, KitchenCookHeight);
                Button eatButton = CreateLocalizedButton(row.transform, "EatButton", TextKeys.KitchenEat, new Vector2(KitchenEatX, 0f), eatSize);
                MakePrimary(eatButton);
                EnsureHitSize(eatButton.targetGraphic, eatSize);

                rows.Add(row.gameObject);
                rowIcons.Add(dish);
                rowCookButtons.Add(cookButton);
                rowEatButtons.Add(eatButton);
            }

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_closeButton", closeButton);
            SetObjectArray(panel, "_rows", rows);
            SetObjectArray(panel, "_rowIcons", rowIcons);
            SetObjectArray(panel, "_rowCookButtons", rowCookButtons);
            SetObjectArray(panel, "_rowEatButtons", rowEatButtons);
            SetObjectArray(panel, "_ingredientSlots", ingredientSlots);
            SetObjectArray(panel, "_ingredientIcons", ingredientIcons);
            SetObjectArray(panel, "_ingredientCounts", ingredientCounts);
            SetColor(panel, "_enoughColor", UiStyle.Current.Text);
            SetColor(panel, "_lackingColor", new Color32(200, 60, 50, 255));

            contentObject.SetActive(false);
            return panel;
        }

        // 일꾼 창. 요리 창과 같은 뼈대, 같은 가운데고 더 높다. UI_Work 는 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker, Close, Take, 빈 자리 채우기, 줄마다의 주민 버튼뿐이다.
        // 줄 넷과 상자의 묶음(Crate)은 켜진 채로 저장한다. 줄의 수, 상자의 보임, 버튼의 색과 상태는 WorkController 가 창을 채울 때 정한다.
        // 줄의 이름은 일의 표에서 채우는 순서로 온다 (WorkController 가 줄에 일을 놓는 순서와 같은 표다). 창은 그 글자를 건드리지 않는다.
        private static WorkPanel CreateWork(Transform parent, Sprite coinSprite)
        {
            var textColor = UiStyle.Current.Text;
            PlaceholderWork.JobSpec[] jobs = PlaceholderWork.CreateRowJobs();
            string[] workerIds = PlaceholderWork.CreateWorkerIds();

            var workObject = new GameObject("UI_Work", typeof(RectTransform));
            workObject.transform.SetParent(parent, false);
            Stretch((RectTransform)workObject.transform);
            var panel = workObject.AddComponent<WorkPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(workObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, WorkWindowWidth, WorkWindowHeight);
            StyleWindow(window);

            CreateLocalizedText(window.transform, "Title", TextKeys.WorkTitle, WorkTitleFontSize, textColor,
                new Vector2(WorkTitleX, WorkHeaderY), new Vector2(WorkTitleWidth, WorkHeaderHeight));

            TextMeshProUGUI hint = CreateText(window.transform, "Hint", WorkSampleHint, WorkHintFontSize, textColor,
                new Vector2(WorkHintX, WorkHeaderY), new Vector2(WorkHintWidth, WorkHintHeight));

            // 상자의 수와 Take 의 묶음. 그림이 없는 빈 틀이고 창의 가운데에 크기 0 으로 놓는다: 켜고 끄는 단위일 뿐이라 자식의 좌표가 창의 것과 같다.
            var crateObject = new GameObject("Crate", typeof(RectTransform));
            crateObject.transform.SetParent(window.transform, false);
            Place((RectTransform)crateObject.transform, Vector2.zero, Vector2.zero);

            TextMeshProUGUI crateLabel = CreateText(
                crateObject.transform, "Label", WorkSampleCrate, WorkCrateFontSize, textColor,
                new Vector2(WorkCrateLabelX, WorkHeaderY), new Vector2(WorkCrateLabelWidth, WorkCrateLabelHeight));

            var takeSize = new Vector2(WorkTakeWidth, WorkHeaderHeight);
            Button takeButton = CreateLocalizedButton(crateObject.transform, "TakeButton", TextKeys.WorkTake,
                new Vector2(WorkTakeX, WorkHeaderY), takeSize);
            MakePrimary(takeButton);

            // 바로 아래가 첫 줄의 주민 버튼이라 위로만 넓힌다. Close 의 아래는 상태 글자라 사방으로 고르게 넓힌 그대로 둔다.
            EnsureHitHeightUpward(takeButton.targetGraphic, takeSize);

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(WorkCloseX, WorkHeaderY), new Vector2(WorkCloseWidth, WorkHeaderHeight));

            // 버튼은 줄마다 셋씩 한 목록에 잇는다 (줄 * 한 줄의 버튼 수 + 열). WorkPanel 이 이 번호로 찾는다.
            var rows = new List<Object>();
            var rowWages = new List<Object>();
            var rowStatuses = new List<Object>();
            var cellButtons = new List<Object>();
            var cellImages = new List<Object>();
            var cellLabels = new List<Object>();
            for (int i = 0; i < PlaceholderWork.PanelRowCount; i++)
            {
                Image row = CreatePlateImage(window.transform, WorkRowNamePrefix + i);
                row.raycastTarget = false;
                Place(
                    row.rectTransform, new Vector2(0f, WorkFirstRowY - WorkRowPitch * i),
                    new Vector2(WorkRowWidth, WorkRowHeight));

                // 표에 없는 줄은 이름과 일당이 빈 채다 (검증이 표의 일을 줄 수만큼으로 묶는다).
                string wageLabel = i < jobs.Length
                    ? jobs[i].Wage.ToString(CultureInfo.InvariantCulture)
                    : string.Empty;

                // 표에 없는 줄의 이름은 빈 채라 바인딩이 없다.
                if (i < jobs.Length)
                {
                    CreateLocalizedText(row.transform, "Job", TextKeys.WorkJob(jobs[i].Job.ToString()), WorkJobFontSize, textColor,
                        new Vector2(WorkJobX, 0f), new Vector2(WorkJobWidth, WorkJobHeight));
                }
                else
                {
                    CreateText(row.transform, "Job", string.Empty, WorkJobFontSize, textColor,
                        new Vector2(WorkJobX, 0f), new Vector2(WorkJobWidth, WorkJobHeight));
                }

                // CreateImage 는 탭을 받는 채로 만든다. 끄지 않으면 동전 그림이 Blocker 대신 탭을 받는다.
                Image coin = CreateImage(row.transform, "Coin", Color.white);
                coin.sprite = coinSprite;
                coin.preserveAspect = true;
                coin.raycastTarget = false;
                Place(coin.rectTransform, new Vector2(WorkCoinX, 0f), new Vector2(WorkCoinSize, WorkCoinSize));

                TextMeshProUGUI wage = CreateText(row.transform, "Wage", wageLabel, WorkRowFontSize, textColor,
                    new Vector2(WorkWageX, 0f), new Vector2(WorkWageWidth, WorkWageHeight));

                for (int c = 0; c < PlaceholderWork.PanelColumnCount; c++)
                {
                    // 주민이 열보다 적으면 남는 버튼은 이름이 빈 채다.
                    string workerLabel = c < workerIds.Length ? workerIds[c] : string.Empty;
                    var cellSize = new Vector2(WorkCellWidth, WorkCellHeight);
                    Button cell = CreateButton(row.transform, WorkCellNamePrefix + c, workerLabel,
                        new Vector2(WorkFirstCellX + WorkCellPitch * c, 0f), cellSize);
                    EnsureHitSize(cell.targetGraphic, cellSize);
                    cellButtons.Add(cell);
                    cellImages.Add(cell.targetGraphic);
                    cellLabels.Add(cell.GetComponentInChildren<TextMeshProUGUI>(true));
                }

                TextMeshProUGUI status = CreateText(
                    row.transform, "Status", string.Empty, WorkStatusFontSize, textColor,
                    new Vector2(WorkStatusX, 0f), new Vector2(WorkStatusWidth, WorkStatusHeight));

                rows.Add(row.gameObject);
                rowWages.Add(wage);
                rowStatuses.Add(status);
            }

            // 발치 줄: 하루에 나갈 수 있는 가장 많은 일당 (줄의 일당과 같은 열)과 빈 자리 채우기.
            CreateLocalizedText(window.transform, "MaxPay", TextKeys.WorkMaxPay, WorkMaxPayFontSize, textColor,
                new Vector2(WorkJobX, WorkFooterY), new Vector2(WorkJobWidth, WorkHeaderHeight));
            Image payCoin = CreateImage(window.transform, "MaxPayCoin", Color.white);
            payCoin.sprite = coinSprite;
            payCoin.preserveAspect = true;
            payCoin.raycastTarget = false;
            Place(payCoin.rectTransform, new Vector2(WorkCoinX, WorkFooterY), new Vector2(WorkCoinSize, WorkCoinSize));
            TextMeshProUGUI maxPay = CreateText(window.transform, "MaxPayAmount", WorkSampleMaxPay, WorkRowFontSize, textColor,
                new Vector2(WorkWageX, WorkFooterY), new Vector2(WorkWageWidth, WorkWageHeight));

            var fillSize = new Vector2(WorkFillWidth, WorkHeaderHeight);
            Button fillButton = CreateLocalizedButton(window.transform, "FillButton", TextKeys.WorkFill,
                new Vector2(WorkFillX, WorkFooterY), fillSize);
            MakePrimary(fillButton);

            // 바로 위가 마지막 줄의 주민 버튼이라 아래로만 넓힌다.
            EnsureHitHeightDownward(fillButton.targetGraphic, fillSize);

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_closeButton", closeButton);
            SetObject(panel, "_hintLabel", hint);
            SetObject(panel, "_crate", crateObject);
            SetObject(panel, "_crateLabel", crateLabel);
            SetObject(panel, "_takeButton", takeButton);
            SetObject(panel, "_maxPayLabel", maxPay);
            SetObject(panel, "_fillButton", fillButton);
            SetObjectArray(panel, "_rows", rows);
            SetObjectArray(panel, "_rowWages", rowWages);
            SetObjectArray(panel, "_rowStatuses", rowStatuses);
            SetObjectArray(panel, "_cellButtons", cellButtons);
            SetObjectArray(panel, "_cellImages", cellImages);
            SetObjectArray(panel, "_cellLabels", cellLabels);

            // 맡지 않은 버튼은 보조 버튼 그대로, 맡은 주민의 버튼은 강조색에 가깝게 곱한다 (UI 키트의 고른 표시).
            SetColor(panel, "_idleColor", Color.white);
            SetColor(panel, "_assignedColor", UiStyle.Current.SelectedTint);

            contentObject.SetActive(false);
            return panel;
        }

        // 게시판 창의 칸 하나: 판, 왼쪽의 아이콘, 그 오른쪽의 "낸 수 / 필요 수". 어느 것도 탭을 받지 않는다.
        private static Image CreateQuestCell(
            Transform parent, string name, Vector2 position, Vector2 size,
            Sprite iconSprite, float iconSize, Color textColor, out Image icon, out TextMeshProUGUI count, out Image stamp)
        {
            Image plate = CreatePlateImage(parent, name);
            plate.raycastTarget = false;
            Place(plate.rectTransform, position, size);

            icon = CreateImage(plate.transform, "Icon", Color.white);
            icon.sprite = iconSprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, new Vector2(QuestIconX, 0f), new Vector2(iconSize, iconSize));

            count = CreateText(plate.transform, "Count", QuestEmptyProgress, QuestFontSize, textColor,
                new Vector2(QuestCountX, 0f), new Vector2(QuestCountWidth, QuestCountHeight));
            count.alignment = TextAlignmentOptions.MidlineLeft;

            stamp = CreateImage(plate.transform, "Stamp", Color.white);
            stamp.sprite = UiKit.LoadActionIcon(UiKit.ActionPaw);
            stamp.preserveAspect = true;
            stamp.raycastTarget = false;
            Place(stamp.rectTransform, new Vector2(QuestStampX, 0f), Vector2.one * QuestStampSize);
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, QuestStampTilt);
            stamp.gameObject.SetActive(false);
            return plate;
        }

        // 가구 창. 요리 창과 같은 뼈대, 같은 아랫변, 같은 크기다. UI_Furniture 는 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker, Close 버튼, 줄마다의 OrderButton 뿐이다.
        // 가게와 작업대가 이 창 하나를 쓴다. 제목, 가진 재화, 줄의 아이콘과 값 칸과 버튼의 글자는 DecorController 가 창을 띄울 때 넣는다.
        // 씬에 저장되는 글자는 제목 "Furniture", 값 "0", 버튼 "Buy" 다.
        private static FurniturePanel CreateFurniture(Transform parent, Sprite coinSprite)
        {
            var textColor = UiStyle.Current.Text;

            var furnitureObject = new GameObject("UI_Furniture", typeof(RectTransform));
            furnitureObject.transform.SetParent(parent, false);
            Stretch((RectTransform)furnitureObject.transform);
            var panel = furnitureObject.AddComponent<FurniturePanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(furnitureObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, KitchenWindowWidth);
            StyleWindow(window);

            TextMeshProUGUI title = CreateText(window.transform, "Title", FurnitureTitleText, 56f, textColor,
                new Vector2(KitchenTitleX, ShopHeaderY), new Vector2(320f, 96f));

            var coinsObject = new GameObject("Coins", typeof(RectTransform));
            coinsObject.transform.SetParent(window.transform, false);
            Place(
                (RectTransform)coinsObject.transform, new Vector2(FurnitureCoinsX, ShopHeaderY),
                new Vector2(CoinsWidth, HudPlateHeight));
            TextMeshProUGUI coinsLabel = CreateCoinsContent(coinsObject.transform, coinSprite, textColor);

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(KitchenCloseX, ShopHeaderY), new Vector2(240f, 96f));

            // 값 칸은 줄마다 셋씩 한 목록에 잇는다 (줄 * 한 줄의 칸 수 + 칸). FurniturePanel 이 이 번호로 찾는다.
            var rows = new List<Object>();
            var rowIcons = new List<Object>();
            var rowButtons = new List<Object>();
            var rowButtonLabels = new List<Object>();
            var costSlots = new List<Object>();
            var costIcons = new List<Object>();
            var costLabels = new List<Object>();
            for (int i = 0; i < PlaceholderDecor.PanelRowCount; i++)
            {
                Image row = CreatePlateImage(window.transform, FurnitureRowNamePrefix + i);
                row.raycastTarget = false;
                Place(
                    row.rectTransform,
                    new Vector2(
                        KitchenLeftColumnX + KitchenColumnPitch * (i % KitchenColumnCount),
                        ShopFirstRowY - ShopRowPitch * (i / KitchenColumnCount)),
                    new Vector2(KitchenCellWidth, KitchenCellHeight));

                // 16 픽셀 그림을 6배로 그린다. 그림은 FurniturePanel 이 넣는다.
                Image rowIcon = CreateImage(row.transform, "Icon", Color.white);
                Place(rowIcon.rectTransform, new Vector2(FurnitureIconX, 0f), new Vector2(FurnitureIconSize, FurnitureIconSize));
                rowIcon.preserveAspect = true;
                rowIcon.raycastTarget = false;

                for (int k = 0; k < PlaceholderDecor.PanelCostSlots; k++)
                {
                    // 칸은 그림이 없는 빈 틀이다. 켜고 끄는 단위일 뿐이고 탭을 받지 않는다.
                    var slotObject = new GameObject(FurnitureCostNamePrefix + k, typeof(RectTransform));
                    slotObject.transform.SetParent(row.transform, false);
                    Place(
                        (RectTransform)slotObject.transform,
                        new Vector2(FurnitureFirstCostX + FurnitureCostPitch * k, 0f),
                        new Vector2(FurnitureCostWidth, FurnitureCostHeight));

                    // CreateImage 는 탭을 받는 채로 만든다. 끄지 않으면 값 칸의 그림이 Blocker 대신 탭을 받는다.
                    Image costIcon = CreateImage(slotObject.transform, "Icon", Color.white);
                    Place(
                        costIcon.rectTransform, new Vector2(FurnitureCostIconX, 0f),
                        new Vector2(FurnitureCostIconSize, FurnitureCostIconSize));
                    costIcon.preserveAspect = true;
                    costIcon.raycastTarget = false;

                    TextMeshProUGUI costLabel = CreateText(
                        slotObject.transform, "Label", FurnitureEmptyCost, FurnitureCostFontSize, textColor,
                        new Vector2(FurnitureCostLabelX, 0f), new Vector2(FurnitureCostLabelWidth, FurnitureCostLabelHeight));
                    costLabel.alignment = TextAlignmentOptions.MidlineLeft;

                    costSlots.Add(slotObject);
                    costIcons.Add(costIcon);
                    costLabels.Add(costLabel);
                }

                // 버튼의 바탕은 가게의 Buy 와 같은 강조색이다. 값이나 재료가 모자라 꺼진 버튼은 같은 색이 옅어진다.
                Button orderButton = CreateButton(row.transform, "OrderButton", FurnitureOrderText,
                    new Vector2(FurnitureOrderX, 0f), new Vector2(FurnitureOrderWidth, FurnitureOrderHeight));
                MakePrimary(orderButton);

                rows.Add(row.gameObject);
                rowIcons.Add(rowIcon);
                rowButtons.Add(orderButton);
                rowButtonLabels.Add(orderButton.GetComponentInChildren<TextMeshProUGUI>(true));
            }

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_title", title);
            SetObject(panel, "_coinsLabel", coinsLabel);
            SetObject(panel, "_closeButton", closeButton);
            SetObjectArray(panel, "_rows", rows);
            SetObjectArray(panel, "_rowIcons", rowIcons);
            SetObjectArray(panel, "_rowButtons", rowButtons);
            SetObjectArray(panel, "_rowButtonLabels", rowButtonLabels);
            SetObjectArray(panel, "_costSlots", costSlots);
            SetObjectArray(panel, "_costIcons", costIcons);
            SetObjectArray(panel, "_costLabels", costLabels);
            SetColor(panel, "_enoughColor", UiStyle.Current.Text);
            SetColor(panel, "_lackingColor", new Color32(200, 60, 50, 255));

            contentObject.SetActive(false);
            return panel;
        }

        // 도감 창. 가구 창과 같은 뼈대, 같은 아랫변, 같은 크기다. UI_Almanac 은 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker, Close 와 Claim 버튼, 탭 버튼뿐이다.
        // 탭의 글자, 진행, 칸의 그림과 이름과 표시는 AlmanacController 가 창을 띄울 때 넣는다. 표시는 꺼진 채로 저장한다 (칸마다 켤 수를 주인이 정한다).
        // 씬에 저장되는 글자는 제목 "Almanac", 진행 "0/0", 탭 "Tab", 이름 "???", 빈 자세한 줄, 버튼 "Claim" 과 "Close" 다.
        private static AlmanacPanel CreateAlmanac(Transform parent)
        {
            var textColor = UiStyle.Current.Text;
            Color plateColor = Color.white;
            Color selectedColor = UiStyle.Current.SelectedTint;

            var almanacObject = new GameObject("UI_Almanac", typeof(RectTransform));
            almanacObject.transform.SetParent(parent, false);
            Stretch((RectTransform)almanacObject.transform);
            var panel = almanacObject.AddComponent<AlmanacPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(almanacObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, KitchenWindowWidth);
            StyleWindow(window);

            TextMeshProUGUI title = CreateLocalizedText(
                window.transform, "Title", TextKeys.AlmanacTitle, AlmanacTitleFontSize, textColor,
                new Vector2(KitchenTitleX, ShopHeaderY), new Vector2(AlmanacTitleWidth, AlmanacHeaderHeight));

            TextMeshProUGUI progress = CreateText(
                window.transform, "Progress", AlmanacEmptyProgress, AlmanacProgressFontSize, textColor,
                new Vector2(AlmanacProgressX, ShopHeaderY), new Vector2(AlmanacProgressWidth, AlmanacHeaderHeight));

            // 기념 가구의 그림. 그림과 색은 AlmanacPanel 이 넣는다.
            Image trophy = CreateImage(window.transform, "Trophy", Color.white);
            Place(trophy.rectTransform, new Vector2(AlmanacTrophyX, ShopHeaderY), new Vector2(AlmanacTrophySize, AlmanacTrophySize));
            trophy.preserveAspect = true;
            trophy.raycastTarget = false;

            Button claimButton = CreateButton(window.transform, "ClaimButton", AlmanacClaimText,
                new Vector2(AlmanacClaimX, ShopHeaderY), new Vector2(AlmanacButtonWidth, AlmanacHeaderHeight));
            MakePrimary(claimButton);

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(KitchenCloseX, ShopHeaderY), new Vector2(AlmanacButtonWidth, AlmanacHeaderHeight));

            var tabButtons = new List<Object>();
            var tabImages = new List<Object>();
            var tabLabels = new List<Object>();
            for (int i = 0; i < PlaceholderAlmanac.MaxCategories; i++)
            {
                Button tabButton = CreateButton(window.transform, AlmanacTabNamePrefix + i, AlmanacTabText,
                    new Vector2(AlmanacFirstTabX + AlmanacTabPitch * i, AlmanacTabY),
                    new Vector2(AlmanacTabWidth, AlmanacTabHeight));
                TextMeshProUGUI tabLabel = tabButton.GetComponentInChildren<TextMeshProUGUI>(true);
                tabLabel.fontSize = AlmanacTabFontSize;
                SetEnumIndex(tabButton.gameObject.AddComponent<ButtonSound>(), "_kind", (int)ButtonKind.Page);

                tabButtons.Add(tabButton);
                tabImages.Add(tabButton.targetGraphic);
                tabLabels.Add(tabLabel);
            }

            // 표시는 칸마다 열씩 한 목록에 잇는다 (칸 * 칸 하나의 표시 수 + 표시). AlmanacPanel 이 이 번호로 찾는다.
            var cells = new List<Object>();
            var cellIcons = new List<Object>();
            var cellNames = new List<Object>();
            var cellDetails = new List<Object>();
            var marks = new List<Object>();
            for (int i = 0; i < PlaceholderAlmanac.MaxCells; i++)
            {
                Image cell = CreatePlateImage(window.transform, AlmanacCellNamePrefix + i);
                cell.raycastTarget = false;
                Place(
                    cell.rectTransform,
                    new Vector2(
                        AlmanacFirstCellX + AlmanacCellPitchX * (i % AlmanacColumnCount),
                        AlmanacFirstCellY - AlmanacCellPitchY * (i / AlmanacColumnCount)),
                    new Vector2(AlmanacCellWidth, AlmanacCellHeight));

                // 16 픽셀 그림을 6배로 그린다. CreateImage 는 탭을 받는 채로 만든다. 끄지 않으면 칸의 그림이 Blocker 대신 탭을 받는다.
                Image cellIcon = CreateImage(cell.transform, "Icon", Color.white);
                Place(
                    cellIcon.rectTransform, new Vector2(AlmanacIconX, AlmanacIconY),
                    new Vector2(AlmanacIconSize, AlmanacIconSize));
                cellIcon.preserveAspect = true;
                cellIcon.raycastTarget = false;

                TextMeshProUGUI cellName = CreateText(
                    cell.transform, "Name", AlmanacUnknownName, AlmanacNameFontSize, textColor,
                    new Vector2(AlmanacTextX, AlmanacNameY), new Vector2(AlmanacTextWidth, AlmanacNameHeight));
                cellName.alignment = TextAlignmentOptions.MidlineLeft;

                TextMeshProUGUI cellDetail = CreateText(
                    cell.transform, "Detail", string.Empty, AlmanacDetailFontSize, textColor,
                    new Vector2(AlmanacTextX, AlmanacDetailY), new Vector2(AlmanacTextWidth, AlmanacDetailHeight));
                cellDetail.alignment = TextAlignmentOptions.MidlineLeft;

                for (int k = 0; k < PlaceholderAlmanac.MaxMarks; k++)
                {
                    Image mark = CreateImage(cell.transform, AlmanacMarkNamePrefix + k, Color.white);
                    Place(
                        mark.rectTransform, new Vector2(AlmanacFirstMarkX + AlmanacMarkPitch * k, AlmanacMarkY),
                        new Vector2(AlmanacMarkSize, AlmanacMarkSize));
                    mark.preserveAspect = true;
                    mark.raycastTarget = false;
                    mark.gameObject.SetActive(false);
                    marks.Add(mark);
                }

                cells.Add(cell.gameObject);
                cellIcons.Add(cellIcon);
                cellNames.Add(cellName);
                cellDetails.Add(cellDetail);
            }

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_title", title);
            SetObject(panel, "_progressLabel", progress);
            SetObject(panel, "_trophyIcon", trophy);
            SetObject(panel, "_claimButton", claimButton);
            SetObject(panel, "_claimLabel", claimButton.GetComponentInChildren<TextMeshProUGUI>(true));
            SetObject(panel, "_closeButton", closeButton);
            SetObjectArray(panel, "_tabButtons", tabButtons);
            SetObjectArray(panel, "_tabImages", tabImages);
            SetObjectArray(panel, "_tabLabels", tabLabels);
            SetObjectArray(panel, "_cells", cells);
            SetObjectArray(panel, "_cellIcons", cellIcons);
            SetObjectArray(panel, "_cellNames", cellNames);
            SetObjectArray(panel, "_cellDetails", cellDetails);
            SetObjectArray(panel, "_marks", marks);
            SetColor(panel, "_tabColor", plateColor);
            SetColor(panel, "_selectedTabColor", selectedColor);
            SetColor(panel, "_silhouetteColor", new Color32(0, 0, 0, 255));

            contentObject.SetActive(false);
            return panel;
        }

        // 축제 창. 가구 창과 같은 뼈대, 같은 아랫변, 같은 크기다. UI_Festival 은 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다. 탭을 받는 것은 Blocker 와 버튼 열(Close, 출품 칸 여섯, Enter, Buy 둘)뿐이다.
        // 제목, 가진 표, 칸의 그림과 점수와 개수, 결과의 줄, 가게의 그림과 이름과 값은 FestivalController 가 창을 띄울 때 넣는다.
        // Enter 와 Buy 는 같은 강조색(노랑)이고, 고른 칸의 판은 그것과 헷갈리지 않게 다른 색(민트)이다.
        // 결과의 줄들(ResultRoot)과 보상(Reward)은 꺼진 채로, Enter 와 Buy 는 누를 수 없는 채로 저장한다.
        // 씬에 저장되는 글자는 제목 "Fair", 수 "0", 개수 "x0", 힌트 "Pick an entry", 등수 "1st".."4th", 이름 "You", 보상 "+0", 발 글자 "Today only", 버튼 "Enter", "Buy", "Close" 다.
        private static FestivalPanel CreateFestival(Transform parent, Sprite ticketSprite)
        {
            var textColor = UiStyle.Current.Text;
            Color plateColor = Color.white;
            Color selectedColor = UiStyle.Current.SelectedTint;
            Color pickedColor = UiStyle.Current.SelectedTint;
            string[] rankKeys = { TextKeys.FestivalRank1, TextKeys.FestivalRank2, TextKeys.FestivalRank3, TextKeys.FestivalRank4 };

            var festivalObject = new GameObject("UI_Festival", typeof(RectTransform));
            festivalObject.transform.SetParent(parent, false);
            Stretch((RectTransform)festivalObject.transform);
            var panel = festivalObject.AddComponent<FestivalPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(festivalObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, KitchenWindowWidth);
            StyleWindow(window);

            TextMeshProUGUI title = CreateText(window.transform, "Title", FestivalTitleText, FestivalHeaderFontSize, textColor,
                new Vector2(FestivalTitleX, ShopHeaderY), new Vector2(FestivalTitleWidth, FestivalHeaderHeight));

            // 가운데로 두면 축제의 이름마다 시작하는 자리가 달라진다.
            title.alignment = TextAlignmentOptions.Left;

            // CreateImage 는 탭을 받는 채로 만든다. 끄지 않으면 그림이 Blocker 대신 탭을 받는다.
            Image ticketIcon = CreateImage(window.transform, "TicketIcon", Color.white);
            ticketIcon.sprite = ticketSprite;
            ticketIcon.preserveAspect = true;
            ticketIcon.raycastTarget = false;
            Place(
                ticketIcon.rectTransform, new Vector2(FestivalTicketIconX, ShopHeaderY),
                new Vector2(FestivalTicketIconSize, FestivalTicketIconSize));

            TextMeshProUGUI tickets = CreateText(
                window.transform, "Tickets", FestivalEmptyNumber, FestivalHeaderFontSize, textColor,
                new Vector2(FestivalTicketsX, ShopHeaderY), new Vector2(FestivalTicketsWidth, FestivalHeaderHeight));
            tickets.alignment = TextAlignmentOptions.MidlineLeft;

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(KitchenCloseX, ShopHeaderY), new Vector2(FestivalCloseWidth, FestivalHeaderHeight));

            // 출품 쪽: 칸 여섯, 힌트, Enter. 부모는 창과 같은 틀이라 자식의 좌표가 창의 좌표다.
            var entryRootObject = new GameObject("EntryRoot", typeof(RectTransform));
            entryRootObject.transform.SetParent(window.transform, false);
            Stretch((RectTransform)entryRootObject.transform);

            var entryButtons = new List<Object>();
            var entryPlates = new List<Object>();
            var entryIcons = new List<Object>();
            var entryPoints = new List<Object>();
            var entryCounts = new List<Object>();
            for (int i = 0; i < PlaceholderFestival.PanelEntryCount; i++)
            {
                // 칸의 판이 곧 버튼의 바탕이다. 탭은 이 판만 받는다.
                Image entryPlate = CreateSlicedImage(entryRootObject.transform, FestivalEntryNamePrefix + i, UiKit.SecondaryNormal);
                Place(
                    entryPlate.rectTransform,
                    new Vector2(
                        FestivalFirstEntryX + FestivalEntryPitchX * (i % FestivalEntryColumnCount),
                        ShopFirstRowY - FestivalEntryPitchY * (i / FestivalEntryColumnCount)),
                    new Vector2(FestivalEntryWidth, FestivalEntryHeight));
                var entryButton = entryPlate.gameObject.AddComponent<KitButton>();
                entryButton.targetGraphic = entryPlate;
                SetButtonSprites(entryButton, UiKit.SecondaryPressed);

                // 16 픽셀 그림을 6배로 그린다. 그림은 FestivalPanel 이 넣는다.
                Image entryIcon = CreateImage(entryPlate.transform, "Icon", Color.white);
                Place(entryIcon.rectTransform, new Vector2(FestivalEntryIconX, 0f), new Vector2(FestivalIconSize, FestivalIconSize));
                entryIcon.preserveAspect = true;
                entryIcon.raycastTarget = false;

                TextMeshProUGUI points = CreateText(
                    entryPlate.transform, "Points", FestivalEmptyNumber, FestivalTextFontSize, textColor,
                    new Vector2(FestivalEntryTextX, FestivalPointsY), new Vector2(FestivalEntryTextWidth, FestivalPointsHeight));
                points.alignment = TextAlignmentOptions.MidlineLeft;

                TextMeshProUGUI count = CreateText(
                    entryPlate.transform, "Count", FestivalEmptyCount, FestivalCountFontSize, textColor,
                    new Vector2(FestivalEntryTextX, FestivalCountY), new Vector2(FestivalEntryTextWidth, FestivalCountHeight));
                count.alignment = TextAlignmentOptions.MidlineLeft;

                entryButtons.Add(entryButton);
                entryPlates.Add(entryPlate);
                entryIcons.Add(entryIcon);
                entryPoints.Add(points);
                entryCounts.Add(count);
            }

            TextMeshProUGUI hint = CreateText(
                entryRootObject.transform, "Hint", FestivalHintText, FestivalTextFontSize, textColor,
                new Vector2(FestivalHintX, FestivalBottomY), new Vector2(FestivalHintWidth, FestivalBottomHeight));
            hint.alignment = TextAlignmentOptions.MidlineLeft;

            // 버튼의 바탕은 Buy 와 같은 강조색이다. 고른 칸이 없는 것이 기본이라 누를 수 없는 채로 저장한다.
            Button enterButton = CreateLocalizedButton(entryRootObject.transform, "EnterButton", TextKeys.FestivalEnter,
                new Vector2(FestivalEnterX, FestivalBottomY), new Vector2(FestivalEnterWidth, FestivalBottomHeight));
            MakePrimary(enterButton);
            enterButton.interactable = false;

            // 결과 쪽: 줄 넷. 출품 쪽과 같은 자리에 겹쳐 놓고 꺼 둔다.
            var resultRootObject = new GameObject("ResultRoot", typeof(RectTransform));
            resultRootObject.transform.SetParent(window.transform, false);
            Stretch((RectTransform)resultRootObject.transform);

            var resultPlates = new List<Object>();
            var resultNames = new List<Object>();
            var resultScores = new List<Object>();
            var resultRewards = new List<Object>();
            var resultRewardLabels = new List<Object>();
            for (int i = 0; i < PlaceholderFestival.PanelResultCount; i++)
            {
                Image resultPlate = CreatePlateImage(resultRootObject.transform, FestivalResultNamePrefix + i);
                resultPlate.raycastTarget = false;
                Place(
                    resultPlate.rectTransform, new Vector2(FestivalResultX, ShopFirstRowY - FestivalResultPitch * i),
                    new Vector2(FestivalResultWidth, FestivalResultHeight));

                // 등수는 줄의 자리가 정한다. 주인이 넣지 않는다.
                TextMeshProUGUI rank = CreateLocalizedText(
                    resultPlate.transform, "Rank", rankKeys[i], FestivalTextFontSize, textColor,
                    new Vector2(FestivalRankX, 0f), new Vector2(FestivalRankWidth, FestivalLineHeight));
                rank.alignment = TextAlignmentOptions.MidlineLeft;

                TextMeshProUGUI resultName = CreateText(
                    resultPlate.transform, "Name", FestivalPlayerName, FestivalTextFontSize, textColor,
                    new Vector2(FestivalNameX, 0f), new Vector2(FestivalNameWidth, FestivalLineHeight));
                resultName.alignment = TextAlignmentOptions.MidlineLeft;

                TextMeshProUGUI score = CreateText(
                    resultPlate.transform, "Score", FestivalEmptyNumber, FestivalTextFontSize, textColor,
                    new Vector2(FestivalScoreX, 0f), new Vector2(FestivalScoreWidth, FestivalLineHeight));
                score.alignment = TextAlignmentOptions.MidlineRight;

                // 보상은 그림이 없는 빈 틀이다. 플레이어의 줄에서만 켠다.
                var rewardObject = new GameObject("Reward", typeof(RectTransform));
                rewardObject.transform.SetParent(resultPlate.transform, false);
                Place(
                    (RectTransform)rewardObject.transform, new Vector2(FestivalRewardX, 0f),
                    new Vector2(FestivalRewardWidth, FestivalLineHeight));

                Image rewardIcon = CreateImage(rewardObject.transform, "Icon", Color.white);
                rewardIcon.sprite = ticketSprite;
                rewardIcon.preserveAspect = true;
                rewardIcon.raycastTarget = false;
                Place(
                    rewardIcon.rectTransform, new Vector2(FestivalRewardIconX, 0f),
                    new Vector2(FestivalSmallIconSize, FestivalSmallIconSize));

                TextMeshProUGUI rewardLabel = CreateText(
                    rewardObject.transform, "Label", FestivalEmptyReward, FestivalTextFontSize, textColor,
                    new Vector2(FestivalRewardLabelX, 0f), new Vector2(FestivalRewardLabelWidth, FestivalLineHeight));
                rewardLabel.alignment = TextAlignmentOptions.MidlineLeft;

                rewardObject.SetActive(false);
                resultPlates.Add(resultPlate);
                resultNames.Add(resultName);
                resultScores.Add(score);
                resultRewards.Add(rewardObject);
                resultRewardLabels.Add(rewardLabel);
            }

            resultRootObject.SetActive(false);

            // 가게의 줄 둘. 가구 창의 줄과 같은 자리와 크기다.
            var prizeRows = new List<Object>();
            var prizeIcons = new List<Object>();
            var prizeNames = new List<Object>();
            var prizeCosts = new List<Object>();
            var prizeButtons = new List<Object>();
            for (int i = 0; i < PlaceholderFestival.PanelPrizeCount; i++)
            {
                Image prizeRow = CreatePlateImage(window.transform, FestivalPrizeNamePrefix + i);
                prizeRow.raycastTarget = false;
                Place(
                    prizeRow.rectTransform, new Vector2(FestivalPrizeX, ShopFirstRowY - ShopRowPitch * i),
                    new Vector2(FestivalPrizeWidth, FestivalPrizeHeight));

                Image prizeIcon = CreateImage(prizeRow.transform, "Icon", Color.white);
                Place(prizeIcon.rectTransform, new Vector2(FestivalPrizeIconX, 0f), new Vector2(FestivalIconSize, FestivalIconSize));
                prizeIcon.preserveAspect = true;
                prizeIcon.raycastTarget = false;

                // 그림의 오른쪽에 두 줄: 위에 가구의 이름, 아래에 표의 그림과 값. 이름은 FestivalPanel 이 넣는다.
                TextMeshProUGUI prizeName = CreateText(
                    prizeRow.transform, "Name", string.Empty, FestivalPrizeNameFontSize, textColor,
                    new Vector2(FestivalPrizeNameX, FestivalPrizeNameY),
                    new Vector2(FestivalPrizeNameWidth, FestivalPrizeNameHeight));
                prizeName.alignment = TextAlignmentOptions.Left;

                Image costIcon = CreateImage(prizeRow.transform, "CostIcon", Color.white);
                costIcon.sprite = ticketSprite;
                costIcon.preserveAspect = true;
                costIcon.raycastTarget = false;
                Place(
                    costIcon.rectTransform, new Vector2(FestivalCostIconX, FestivalCostY),
                    new Vector2(FestivalSmallIconSize, FestivalSmallIconSize));

                TextMeshProUGUI cost = CreateText(
                    prizeRow.transform, "Cost", FestivalEmptyNumber, FestivalTextFontSize, textColor,
                    new Vector2(FestivalCostX, FestivalCostY), new Vector2(FestivalCostWidth, FestivalCostHeight));
                cost.alignment = TextAlignmentOptions.MidlineLeft;

                // 버튼의 바탕은 가게의 Buy 와 같은 강조색이다. 표가 모자란 것이 기본이라 누를 수 없는 채로 저장한다.
                Button buyButton = CreateLocalizedButton(prizeRow.transform, "BuyButton", TextKeys.CommonBuy,
                    new Vector2(FestivalBuyX, 0f), new Vector2(FestivalBuyWidth, FestivalBuyHeight));
                MakePrimary(buyButton);
                buyButton.interactable = false;

                prizeRows.Add(prizeRow.gameObject);
                prizeIcons.Add(prizeIcon);
                prizeNames.Add(prizeName);
                prizeCosts.Add(cost);
                prizeButtons.Add(buyButton);
            }

            CreateLocalizedText(window.transform, "Footer", TextKeys.FestivalFooter, FestivalTextFontSize, textColor,
                new Vector2(FestivalPrizeX, FestivalBottomY), new Vector2(FestivalPrizeWidth, FestivalBottomHeight));

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_title", title);
            SetObject(panel, "_ticketsLabel", tickets);
            SetObject(panel, "_closeButton", closeButton);
            SetObject(panel, "_entryRoot", entryRootObject);
            SetObjectArray(panel, "_entryButtons", entryButtons);
            SetObjectArray(panel, "_entryPlates", entryPlates);
            SetObjectArray(panel, "_entryIcons", entryIcons);
            SetObjectArray(panel, "_entryPoints", entryPoints);
            SetObjectArray(panel, "_entryCounts", entryCounts);
            SetObject(panel, "_hint", hint);
            SetObject(panel, "_enterButton", enterButton);
            SetObject(panel, "_resultRoot", resultRootObject);
            SetObjectArray(panel, "_resultPlates", resultPlates);
            SetObjectArray(panel, "_resultNames", resultNames);
            SetObjectArray(panel, "_resultScores", resultScores);
            SetObjectArray(panel, "_resultRewards", resultRewards);
            SetObjectArray(panel, "_resultRewardLabels", resultRewardLabels);
            SetObjectArray(panel, "_prizeRows", prizeRows);
            SetObjectArray(panel, "_prizeIcons", prizeIcons);
            SetObjectArray(panel, "_prizeNames", prizeNames);
            SetObjectArray(panel, "_prizeCosts", prizeCosts);
            SetObjectArray(panel, "_prizeButtons", prizeButtons);
            SetColor(panel, "_plateColor", plateColor);
            SetColor(panel, "_selectedColor", UiStyle.Current.HighlightTint);
            SetColor(panel, "_pickedColor", pickedColor);

            contentObject.SetActive(false);
            return panel;
        }

        // 설정 창. 가게 창과 같은 뼈대와 자리다 (두 씬이 같은 함수를 쓴다. 높이는 줄의 수를 따른다). UI_Settings 는 늘 켜져 있고 창의 내용인 Content 만 꺼진 채로 저장한다.
        // 떠 있는 동안 Blocker 가 뒤의 탭을 막는다. 탭을 받는 것은 Blocker, Close 버튼, 언어 버튼 둘, 조작 손 버튼 둘, 음량 줄 둘의 덜·더 단추, 진동 줄, (Game 만) 타이틀로다.
        // 언어 버튼은 그 언어의 language.name 글자와 그 언어의 글꼴로 굽는다. 바인딩과 글꼴 컴포넌트를 붙이지 않는다 (어느 언어에서도 자기 표기로 남는다).
        // 어느 칸이 고른 것인지는 창이 열릴 때와 언어가 바뀔 때 SettingsPanel 이 칠한다. 씬에는 모두 고르지 않은 색으로 저장한다.
        // hasTitleButton: Game 의 창이다 (맨 아래 타이틀로 줄, 그만큼 높은 창). Title 의 창은 그 줄이 없고 줄의 간격이 좁다.
        private static SettingsPanel CreateSettings(Transform parent, bool hasTitleButton)
        {
            var textColor = UiStyle.Current.Text;
            Color plateColor = Color.white;
            Color pickedColor = UiStyle.Current.SelectedTint;

            var settingsObject = new GameObject(SettingsPanelName, typeof(RectTransform));
            settingsObject.transform.SetParent(parent, false);
            Stretch((RectTransform)settingsObject.transform);
            var panel = settingsObject.AddComponent<SettingsPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(settingsObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            Image blocker = CreateImage(contentObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            float extra = hasTitleButton ? SettingsTitleRowExtra : SettingsTitleSceneExtra;
            PlaceCenterWindow(window.rectTransform, SettingsWindowWidth, ShopWindowHeight + extra);
            if (!hasTitleButton)
            {
                window.rectTransform.anchoredPosition += new Vector2(0f, extra * 0.5f);
            }

            StyleWindow(window);

            // 줄들은 창의 윗변에서 같은 거리에 둔다. 창이 위·아래로 반씩 자랐으니 그만큼 올린다.
            float lift = extra * 0.5f;
            float languageY = SettingsLanguageRowY + lift;
            float handY = hasTitleButton ? SettingsHandRowY + lift : languageY - SettingsTitleSceneRowPitch;
            float vibrationY = hasTitleButton ? SettingsTitleButtonY + lift : handY - SettingsTitleSceneRowPitch;

            CreateLocalizedText(window.transform, "Title", TextKeys.SettingsTitle, 56f, textColor,
                new Vector2(SettingsTitleX, ShopHeaderY + lift), new Vector2(SettingsTitleWidth, SettingsHeaderHeight)).alignment = TextAlignmentOptions.Left;

            // 위에 매단다: 진동 줄이 없을 때 아래만 짧아진다.
            Image divider = CreateImage(window.transform, SettingsDividerName, UiStyle.Current.SlotLine);
            divider.raycastTarget = false;
            Place(
                divider.rectTransform, new Vector2(SettingsDividerX, languageY + SettingsLanguageButtonHeight * 0.5f),
                new Vector2(SettingsDividerWidth, languageY - vibrationY + SettingsLanguageButtonHeight));
            divider.rectTransform.pivot = new Vector2(0.5f, 1f);

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(SettingsCloseX, ShopHeaderY + lift), new Vector2(SettingsCloseWidth, SettingsHeaderHeight));

            CreateLocalizedText(window.transform, "LanguageLabel", TextKeys.SettingsLanguage, SettingsLanguageLabelFontSize, textColor,
                new Vector2(SettingsRowLabelX, languageY), new Vector2(SettingsLanguageLabelWidth, SettingsHeaderHeight)).alignment = TextAlignmentOptions.Left;

            // 언어의 순서는 표를 만드는 목록의 순서다 (영어, 한국어). 버튼은 줄의 오른쪽에 놓인다.
            PlaceholderStrings.LanguageSpec[] languages = PlaceholderStrings.CreateLanguages();
            var buttons = new List<Object>();
            var marks = new List<Object>();
            var codes = new string[languages.Length];
            var choiceSize = new Vector2(SettingsLanguageButtonWidth, SettingsLanguageButtonHeight);
            for (int i = 0; i < languages.Length; i++)
            {
                float x = SettingsRowButtonFirstX + i * SettingsLanguageButtonPitch;
                Button button = CreateButton(
                    window.transform, LanguageButtonNamePrefix + i, PlaceholderStrings.Text(languages[i].Code, TextKeys.LanguageName),
                    new Vector2(x, languageY), choiceSize);
                EnsureHitSize(button.targetGraphic, choiceSize);

                // 글꼴은 그 언어의 것이다. 글꼴 에셋을 씬이 직접 가리키면 빌드에 두 번 실리므로 (플레이어와 Addressables 묶음)
                // 글꼴 표의 항목(언어마다의 글꼴)을 가리키되 그 언어로 고정하고, 글꼴을 언어에 맞추는 단계(ApplyLocalizedFonts)는 이 버튼을 건드리지 않는다.
                TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                var fixedFont = label.gameObject.AddComponent<LocalizedFontAsset>();
                SetString(fixedFont, "_fixedLocaleCode", languages[i].Code);
                fixedFont.AssetReference.SetReference(GameText.AssetTableName, GameText.FontKey);

                buttons.Add(button);
                marks.Add(button.targetGraphic);
                codes[i] = languages[i].Code;
            }

            // 조작 손 (M10d R2 좌우 반전): 오른손 · 왼손. 고른 칸은 SettingsPanel 이 기기 설정에서 읽어 칠한다.
            CreateLocalizedText(window.transform, "HandLabel", TextKeys.SettingsHand, SettingsLanguageLabelFontSize, textColor,
                new Vector2(SettingsRowLabelX, handY), new Vector2(SettingsLanguageLabelWidth, SettingsHeaderHeight)).alignment = TextAlignmentOptions.Left;
            string[] handKeys = { TextKeys.SettingsHandRight, TextKeys.SettingsHandLeft };
            var handButtons = new List<Object>();
            var handMarks = new List<Object>();
            for (int i = 0; i < handKeys.Length; i++)
            {
                Button handButton = CreateLocalizedButton(window.transform, HandButtonNamePrefix + i, handKeys[i],
                    new Vector2(SettingsRowButtonFirstX + i * SettingsLanguageButtonPitch, handY), choiceSize);
                EnsureHitSize(handButton.targetGraphic, choiceSize);
                handButtons.Add(handButton);
                handMarks.Add(handButton.targetGraphic);
            }

            // 음량 (M10e S4). 켠 칸의 수는 창이 열릴 때 SettingsPanel 이 기기 설정에서 읽어 칠한다.
            SetObject(panel, "_music", CreateVolumeRow(window.transform, SettingsMusicName, TextKeys.SettingsMusic, languageY));
            SetObject(panel, "_sfx", CreateVolumeRow(window.transform, SettingsSfxName, TextKeys.SettingsSfx, handY));
            SetObject(panel, "_vibration", CreateToggleRow(
                window.transform, SettingsVibrationName, TextKeys.SettingsVibration, new Vector2(SettingsVolumeX, vibrationY), SettingsVolumeWidth,
                SettingsVolumeLabelLeft, SettingsToggleLabelWidth, SettingsToggleX));

            // 타이틀로 (M10d R4, Game 만). 확인 창은 Game 의 빌더가 설정 창보다 뒤에 만들어 잇는다.
            var frames = new List<Object> { divider.rectTransform };
            if (hasTitleButton)
            {
                var titleSize = new Vector2(SettingsTitleButtonWidth, SettingsLanguageButtonHeight);
                Button titleButton = CreateLocalizedButton(window.transform, SettingsTitleButtonName, TextKeys.SettingsToTitle,
                    new Vector2(SettingsTitleButtonX, SettingsTitleButtonY + lift), titleSize);
                EnsureHitSize(titleButton.targetGraphic, titleSize);
                SetObject(panel, "_titleButton", titleButton);
                SetObject(panel, "_guide", CreateToggleRow(
                    window.transform, SettingsGuideName, TextKeys.SettingsGuide,
                    new Vector2(SettingsGuideLeft + SettingsGuideWidth * 0.5f, SettingsTitleButtonY + lift), SettingsGuideWidth,
                    -SettingsGuideWidth * 0.5f, SettingsLanguageLabelWidth, (SettingsGuideWidth - SettingsToggleWidth) * 0.5f));
            }
            else
            {
                HangFromTop(window.rectTransform);
                Transform shadow = contentObject.transform.Find(window.name + "Shadow");
                frames.Add(window.rectTransform);
                if (shadow != null)
                {
                    frames.Add(shadow);
                }
            }

            SetObjectArray(panel, "_vibrationFrames", frames);
            SetFloat(panel, "_vibrationRowHeight", handY - vibrationY);

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_closeButton", closeButton);
            SetObjectArray(panel, "_handButtons", handButtons);
            SetObjectArray(panel, "_handMarks", handMarks);
            SetObjectArray(panel, "_languageButtons", buttons);
            SetStringArray(panel, "_localeCodes", codes);
            SetObjectArray(panel, "_languageMarks", marks);
            SetColor(panel, "_plateColor", plateColor);
            SetColor(panel, "_pickedColor", pickedColor);

            contentObject.SetActive(false);
            return panel;
        }

        // 음량 줄 하나: 글자, 덜 단추, 칸 다섯, 더 단추. 움직임은 공통 패키지의 SettingVolume 이 맡는다.
        private static SettingVolume CreateVolumeRow(Transform window, string name, string key, float y)
        {
            UiStyle style = UiStyle.Current;
            var rowObject = new GameObject(name, typeof(RectTransform));
            rowObject.transform.SetParent(window, false);
            Place((RectTransform)rowObject.transform, new Vector2(SettingsVolumeX, y), new Vector2(SettingsVolumeWidth, MinHitSize));
            var volume = rowObject.AddComponent<SettingVolume>();

            CreateRowLabel(rowObject.transform, key, SettingsVolumeLabelLeft, SettingsVolumeLabelWidth);
            Button less = CreateVolumeButton(rowObject.transform, "LessButton", SettingsVolumeLessX, false);
            Button more = CreateVolumeButton(rowObject.transform, "MoreButton", SettingsVolumeMoreX, true);
            var pips = new List<Object>();
            for (int i = 0; i < SettingsVolumeSteps; i++)
            {
                Image pip = CreatePlateImage(rowObject.transform, "Pip" + i);
                pip.raycastTarget = false;
                pip.pixelsPerUnitMultiplier = SettingsVolumePipBorderScale;
                pip.color = style.Accent;
                float x = SettingsVolumePipX + (i - (SettingsVolumeSteps - 1) * 0.5f) * SettingsVolumePipPitch;
                Place(pip.rectTransform, new Vector2(x, 0f), new Vector2(SettingsVolumePipWidth, SettingsVolumePipHeight));
                pips.Add(pip);
            }

            SetObject(volume, "_lessButton", less);
            SetObject(volume, "_moreButton", more);
            SetObjectArray(volume, "_pips", pips);
            SetColor(volume, "_onColor", style.Accent);
            SetColor(volume, "_offColor", style.SlotLine);
            return volume;
        }

        // 켜고 끄는 줄 하나: 글자와 스위치. 줄 전체가 단추이고 눌림은 스위치가 어두워져 보인다. 움직임은 공통 패키지의 SettingToggle 이 맡는다.
        private static SettingToggle CreateToggleRow(
            Transform window, string name, string key, Vector2 position, float width, float labelLeft, float labelWidth, float switchX)
        {
            UiStyle style = UiStyle.Current;
            Image row = CreateImage(window, name, new Color(1f, 1f, 1f, 0f));
            row.raycastTarget = true;
            Place(row.rectTransform, position, new Vector2(width, MinHitSize));
            CreateRowLabel(row.transform, key, labelLeft, labelWidth);

            // 버튼과 같은 갈색 테: 판의 테는 옅은 베이지라 바탕의 색과 함께 물든다. 테의 색으로 칠한 조금 큰 판을 밑에 깐다.
            var trackSize = new Vector2(SettingsToggleWidth, SettingsToggleHeight);
            Vector2 rimSize = trackSize + Vector2.one * (style.ButtonLine * 2f);
            Image rim = CreatePlateImage(row.transform, SettingsToggleRimName);
            rim.raycastTarget = false;
            rim.pixelsPerUnitMultiplier = style.SmallRadius / (rimSize.y * 0.5f);
            rim.color = style.Line;
            Place(rim.rectTransform, new Vector2(switchX, 0f), rimSize);

            Image track = CreatePlateImage(row.transform, "Track");
            track.raycastTarget = false;
            track.pixelsPerUnitMultiplier = style.SmallRadius / (SettingsToggleHeight * 0.5f);
            track.color = style.Accent;
            Place(track.rectTransform, new Vector2(switchX, 0f), trackSize);

            Image knob = CreateImage(track.transform, "Knob", Color.white);
            knob.sprite = UiKit.Load(UiKit.HudDisc);
            knob.raycastTarget = false;
            Place(knob.rectTransform, new Vector2(SettingsToggleKnobX, 0f), new Vector2(SettingsToggleHeight, SettingsToggleHeight));

            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = track;
            var toggle = row.gameObject.AddComponent<SettingToggle>();
            SetObject(toggle, "_track", track);
            SetObject(toggle, "_knob", knob.rectTransform);
            SetFloat(toggle, "_knobX", SettingsToggleKnobX);
            SetColor(toggle, "_onColor", style.Accent);
            SetColor(toggle, "_offColor", style.SlotLine);
            return toggle;
        }

        // 줄 하나의 이름. 폭이 달라도 왼변이 같다.
        private static void CreateRowLabel(Transform row, string key, float left, float width)
        {
            CreateLocalizedText(row, "Label", key, SettingsLanguageLabelFontSize, UiStyle.Current.Text,
                new Vector2(left + width * 0.5f, 0f), new Vector2(width, SettingsHeaderHeight)).alignment = TextAlignmentOptions.Left;
        }

        // 창의 내용을 창의 가운데 대신 윗변에 매단다. 보이는 자리는 그대로이고, 창의 높이가 바뀌어도 윗변에서의 거리가 같다.
        private static void HangFromTop(RectTransform window)
        {
            float half = window.sizeDelta.y * 0.5f;
            foreach (RectTransform child in window)
            {
                child.anchorMin = child.anchorMax = new Vector2(0.5f, 1f);
                child.anchoredPosition -= new Vector2(0f, half);
            }
        }

        // 음량 줄의 단추: 글자 대신 꺾쇠가 왼쪽(덜)이나 오른쪽(더)을 가리킨다. 꺾쇠의 그림은 위를 본다.
        private static Button CreateVolumeButton(Transform row, string name, float x, bool isMore)
        {
            var size = new Vector2(SettingsVolumeButtonWidth, SettingsLanguageButtonHeight);
            Button button = CreateButton(row, name, string.Empty, new Vector2(x, 0f), size);
            EnsureHitSize(button.targetGraphic, size);
            Image chevron = CreateImage(button.transform, "Icon", Color.white);
            chevron.sprite = UiKit.Load(UiKit.Chevron);
            chevron.raycastTarget = false;
            Place(chevron.rectTransform, new Vector2(0f, UiStyle.Current.ButtonLip * 0.5f), new Vector2(UiKit.ChevronWidth, UiKit.ChevronHeight));
            chevron.rectTransform.localRotation = Quaternion.Euler(0f, 0f, isMore ? -90f : 90f);
            return button;
        }

        // 화면 아래 가운데에 잠깐 뜨는 안내. Notice 는 늘 켜져 버스를 듣고, 글자가 든 Plate 만 꺼진 채로 저장한다. 어느 것도 탭을 가리지 않는다.
        // 축제의 설정은 전날 안내의 글자(축제의 이름)를 읽는 데 쓴다.
        private static NoticeHud CreateNotice(
            Transform parent, GameSettings gameSettings, FestivalSettings festivalSettings, GuideSettings guideSettings)
        {
            var noticeObject = new GameObject("Notice", typeof(RectTransform));
            noticeObject.transform.SetParent(parent, false);
            PlaceAt(
                (RectTransform)noticeObject.transform, new Vector2(0.5f, 0f), new Vector2(-NoticeLeftShift, NoticeBottomMargin),
                new Vector2(NoticeWidth, NoticeHeight));
            var hud = noticeObject.AddComponent<NoticeHud>();

            // 대사 창이 이 묶음의 알파로 안내를 숨긴다 (HideWhileShown). 탭은 원래 받지 않는다.
            var group = noticeObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            Image plate = CreatePillImage(noticeObject.transform, "Plate");
            Stretch(plate.rectTransform);
            plate.raycastTarget = false;

            TextMeshProUGUI label = CreateText(plate.transform, "Label", BagFullText, 44f, UiStyle.Current.Text,
                Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);

            SetObject(hud, "_plate", plate.gameObject);
            SetObject(hud, "_label", label);
            SetObject(hud, "_settings", gameSettings);
            SetObject(hud, "_festival", festivalSettings);
            SetObject(hud, "_guide", guideSettings);

            plate.gameObject.SetActive(false);
            return hud;
        }

        // 새 게임의 털 고르기. 카드마다 그 털의 선 자세 그림과 이름이 있고, 고른 카드에 핫바의 선택 표시와 같은 굵은 테가 켜진다.
        // 탭을 받는 것은 Blocker, 카드 셋, Back, Start 뿐이다. 씬에는 꺼진 채로 저장하고 카드의 테도 모두 꺼 둔다 (띄울 때 기본 털을 고른다).
        private static FurPickerPanel CreateFurPicker(Transform parent)
        {
            UiStyle style = UiStyle.Current;
            PlayerFurSettings settings = LoadRequiredAsset<PlayerFurSettings>(PaintedCats.FurSettingsPath);

            var pickerObject = new GameObject(FurPickerName, typeof(RectTransform));
            pickerObject.transform.SetParent(parent, false);
            Stretch((RectTransform)pickerObject.transform);
            var panel = pickerObject.AddComponent<FurPickerPanel>();

            Image blocker = CreateImage(pickerObject.transform, "Blocker", style.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(pickerObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            Place(window.rectTransform, Vector2.zero, new Vector2(FurWindowWidth, FurWindowHeight));
            StyleWindow(window);

            CreateLocalizedText(window.transform, "Title", TextKeys.FurTitle, FurTitleFontSize, style.TitleText,
                new Vector2(0f, FurTitleY), new Vector2(FurTitleWidth, FurTitleHeight));

            var cards = new List<Object>();
            var selections = new List<Object>();
            float half = style.ButtonLip * 0.5f;
            for (int i = 0; i < settings.Count; i++)
            {
                string furId = settings.GetFurId(i);
                float x = (i - (settings.Count - 1) * 0.5f) * FurCardPitch;
                Button card = CreateLocalizedButton(
                    window.transform, FurCardNamePrefix + i, TextKeys.FurName(furId),
                    new Vector2(x, FurCardY), new Vector2(FurCardWidth, FurCardHeight));

                // 선택 표시는 첫째 자식이라 그림과 이름 아래에 깔린다 (핫바의 칸과 같다).
                Image selection = CreateSlicedImage(card.transform, "Selection", UiKit.SlotSelected);
                selection.transform.SetAsFirstSibling();
                Stretch(selection.rectTransform);
                selection.raycastTarget = false;
                selection.gameObject.SetActive(false);

                Image cat = CreateImage(card.transform, "Cat", Color.white);
                cat.sprite = LoadRequiredAsset<Sprite>(PaintedCats.HeroSpritePath(furId, CatPose.Stand));
                cat.preserveAspect = true;
                cat.raycastTarget = false;
                Place(cat.rectTransform, new Vector2(0f, FurCatY), new Vector2(FurCatSize, FurCatSize));

                // 이름은 카드의 아래쪽이다. 눌리면 카드의 몸과 함께 내려간다.
                TextMeshProUGUI name = card.GetComponentInChildren<TextMeshProUGUI>(true);
                Place(name.rectTransform, new Vector2(0f, FurNameY + half), new Vector2(FurNameWidth, FurNameHeight));
                SetFloat(card, "_raisedY", FurNameY + half);
                SetFloat(card, "_pressedY", FurNameY - half);

                cards.Add(card);
                selections.Add(selection.gameObject);
            }

            Button back = CreateLocalizedButton(window.transform, "BackButton", TextKeys.CommonBack,
                new Vector2(-FurButtonX, FurButtonY), new Vector2(FurButtonWidth, FurButtonHeight));
            Button confirm = CreateLocalizedButton(window.transform, "ConfirmButton", TextKeys.TitleStart,
                new Vector2(FurButtonX, FurButtonY), new Vector2(FurButtonWidth, FurButtonHeight));
            MakePrimary(confirm);

            SetObject(panel, "_settings", settings);
            SetObjectArray(panel, "_cardButtons", cards);
            SetObjectArray(panel, "_cardSelections", selections);
            SetObject(panel, "_confirmButton", confirm);
            SetObject(panel, "_backButton", back);

            pickerObject.SetActive(false);
            return panel;
        }

        // 예/아니오를 묻는 패널. 떠 있는 동안 Blocker 가 뒤의 월드 탭을 막는다. 씬에는 꺼진 채로 저장한다.
        // centerY 는 창의 가운데 (화면 가운데가 0). 밑에 깔린 창의 버튼을 피해야 하는 확인 창만 준다.
        private static ModalPanel CreateConfirmPanel(Transform parent, string name, string bodyKey, float centerY = 0f)
        {
            var panelObject = new GameObject(name, typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);
            Stretch((RectTransform)panelObject.transform);
            var panel = panelObject.AddComponent<ModalPanel>();

            Image blocker = CreateImage(panelObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(panelObject.transform, "Window", Color.white);
            Place(window.rectTransform, new Vector2(0f, centerY), new Vector2(900f, ConfirmWindowHeight));
            StyleWindow(window);

            TextMeshProUGUI body = CreateLocalizedText(window.transform, "Body", bodyKey, 56f, UiStyle.Current.Text,
                new Vector2(0f, 90f), new Vector2(800f, 160f));
            body.textWrappingMode = TextWrappingModes.Normal;

            Button primaryButton = CreateLocalizedButton(window.transform, "PrimaryButton", TextKeys.CommonYes,
                new Vector2(-190f, -110f), new Vector2(320f, 110f));
            MakePrimary(primaryButton);
            Button secondaryButton = CreateLocalizedButton(window.transform, "SecondaryButton", TextKeys.CommonNo,
                new Vector2(190f, -110f), new Vector2(320f, 110f));

            SetObject(panel, "_body", body);
            SetObject(panel, "_primaryButton", primaryButton);
            SetObject(panel, "_secondaryButton", secondaryButton);

            panelObject.SetActive(false);
            return panel;
        }

        // 넓히기 확인 창 (M11 S3, R1): 제목, 무엇이 열리는지 한 줄, 값 (동전 그림과 숫자. HUD·가게와 같은 모양), 모자란 수 한 줄, "넓히기"와 "나중에".
        // 글자는 띄우는 쪽이 채우므로 (ExpansionOffer) 현지화 묶음을 붙이지 않는다. 씬에 든 글자는 밭의 영어 문구와 값이다 (크기를 재는 본보기).
        // 첫 버튼의 글자도 띄우는 쪽이 쓴다 (M11b: 공방을 처음 지을 때만 "짓기"). 그래서 그 라벨에도 묶음이 없다. "나중에"는 묶여 있다.
        // 재화가 모자라면 띄우는 쪽이 첫 버튼을 끈다. 떠 있는 동안 Blocker 가 뒤의 월드 탭을 막는다. 씬에는 꺼진 채로 저장한다.
        private static ModalPanel CreateExpandPanel(Transform parent, string name, Sprite coinSprite)
        {
            var panelObject = new GameObject(name, typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);
            Stretch((RectTransform)panelObject.transform);
            var panel = panelObject.AddComponent<ModalPanel>();

            Image blocker = CreateImage(panelObject.transform, "Blocker", UiStyle.Current.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(panelObject.transform, "Window", Color.white);
            Place(window.rectTransform, Vector2.zero, new Vector2(900f, ExpandWindowHeight));
            StyleWindow(window);

            TextMeshProUGUI title = CreateText(
                window.transform, "Title", PlaceholderStrings.English(TextKeys.ExpandFarmTitle), 56f, UiStyle.Current.Text,
                new Vector2(0f, ExpandTitleY), new Vector2(800f, 80f));
            string sampleBody = string.Format(CultureInfo.InvariantCulture, PlaceholderStrings.English(TextKeys.ExpandFarmOpens), 12)
                + "\n" + string.Format(
                    CultureInfo.InvariantCulture, PlaceholderStrings.English(TextKeys.ExpandFarmBonus),
                    PlaceholderStrings.English(TextKeys.ItemName(PlaceholderFarming.CreateItemSpecs()[0].Id)), 12);
            TextMeshProUGUI body = CreateText(window.transform, "Body", sampleBody, ExpandBodyFontSize, UiStyle.Current.Text,
                new Vector2(0f, ExpandBodyY), new Vector2(800f, ExpandBodyHeight));
            body.textWrappingMode = TextWrappingModes.Normal;

            // 값: 동전 그림과 숫자. 네 자리 숫자일 때 그림과 숫자의 묶음이 창의 가운데에 오게 놓는다.
            var costObject = new GameObject("Cost", typeof(RectTransform));
            costObject.transform.SetParent(window.transform, false);
            Place(
                (RectTransform)costObject.transform, new Vector2(ExpandCostX, ExpandCostY), new Vector2(CoinsWidth, HudPlateHeight));
            TextMeshProUGUI cost = CreateCoinsContent(costObject.transform, coinSprite, UiStyle.Current.Text);
            cost.text = PlaceholderExpansion.CreateFarmPrices()[0].ToString(CultureInfo.InvariantCulture);

            TextMeshProUGUI costNote = CreateText(window.transform, "CostNote", string.Empty, ExpandNoteFontSize, UiStyle.Current.Text,
                new Vector2(0f, ExpandNoteY), new Vector2(800f, ExpandNoteHeight));

            // 버튼의 그림은 110 높이고 누르는 영역은 위아래로 넓혀 MinHitSize 다 (R2). 두 버튼 사이 60 은 그대로다.
            var buttonSize = new Vector2(ExpandButtonWidth, ExpandButtonHeight);
            Button primaryButton = CreateButton(window.transform, "PrimaryButton", PlaceholderStrings.English(TextKeys.ExpandConfirm),
                new Vector2(-190f, ExpandButtonY), buttonSize);
            MakePrimary(primaryButton);
            EnsureHitSize(primaryButton.targetGraphic, buttonSize);
            Button secondaryButton = CreateLocalizedButton(window.transform, "SecondaryButton", TextKeys.ExpandLater,
                new Vector2(190f, ExpandButtonY), buttonSize);
            EnsureHitSize(secondaryButton.targetGraphic, buttonSize);

            SetObject(panel, "_title", title);
            SetObject(panel, "_body", body);
            SetObject(panel, "_cost", cost);
            SetObject(panel, "_costNote", costNote);
            SetObject(panel, "_primaryButton", primaryButton);
            SetObject(panel, "_primaryLabel", primaryButton.GetComponentInChildren<TextMeshProUGUI>(true));
            SetObject(panel, "_secondaryButton", secondaryButton);

            panelObject.SetActive(false);
            return panel;
        }

        // 정산 판의 바탕 (M10h S4): 방에 곱하는 밤의 색과 HUD 끄기. 검은 막의 바로 앞 형제라 그 아래에 그려지고, 꺼진 채로 저장한다. 색은 켜질 때 DaySettings 에서 온다.
        // 달빛을 침대에 겨눌 때 쓰는 월드의 카메라를 함께 받는다.
        // 앞서 만든 형제마다 묶음을 하나씩 달아 끈다. 제 묶음이 이미 있는 셋 가운데 안내는 함께 끄고, 가리킴과 동작 버튼은 조작이 잠긴 동안 스스로 숨으므로 건드리지 않는다.
        private static NightBackdrop CreateNightBackdrop(Transform parent, DaySettings settings, CanvasGroup noticeGroup, Camera camera)
        {
            var hudGroups = new List<Object> { noticeGroup };
            for (int i = 0; i < parent.childCount; i++)
            {
                GameObject element = parent.GetChild(i).gameObject;
                if (!element.TryGetComponent(out CanvasGroup _))
                {
                    hudGroups.Add(element.AddComponent<CanvasGroup>());
                }
            }

            // 그림은 흰색이고 색은 머티리얼이 곱한다 (M10h S8c). 씬이 그 머티리얼을 가리키므로 셰이더가 빌드에 실린다.
            Material material = BuildNightMaterial(settings);
            Image tint = CreateImage(parent, "NightBackdrop", Color.white);
            tint.material = material;
            Stretch(tint.rectTransform);
            var group = tint.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            var night = tint.gameObject.AddComponent<NightBackdrop>();
            SetObject(night, "_settings", settings);
            SetObject(night, "_group", group);
            SetObject(night, "_tint", tint);
            SetObject(night, "_material", material);
            SetObject(night, "_camera", camera);
            SetObjectArray(night, "_hud", hudGroups);
            tint.gameObject.SetActive(false);
            return night;
        }

        // 밤을 곱하는 머티리얼 (M10h S8c). 색과 반지름은 DaySettings 의 것을 옮겨 둔다 (에디터에서 보이는 모습일 뿐이고, 실행 중에는 NightBackdrop 이 제 복사본에 다시 넣는다).
        // 달빛의 자리는 실행 중에만 안다: 에셋에는 달빛이 꺼져 있다. 있으면 고쳐 쓴다 (GUID 가 그대로라 씬의 참조가 남는다).
        private static Material BuildNightMaterial(DaySettings settings)
        {
            Shader shader = LoadRequiredAsset<Shader>(NightShaderPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(NightMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, NightMaterialPath);
            }

            material.shader = shader;
            material.SetColor("_NightColor", settings.NightColor);
            material.SetColor("_MoonColor", settings.MoonColor);
            material.SetVector("_Moon", new Vector4(0.5f, 0.5f, 1f, 1f));
            material.SetVector("_MoonRadii", new Vector4(settings.MoonInnerCells, settings.MoonOuterCells, 0f, 0f));
            material.SetFloat("_MoonLight", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // 하루의 정산과 "그동안" 의 크림 판 (M10h S4): 제목, 첫 줄, 번 재화(동전 그림과 수), 가름줄, 줄들, 받은 선물(그림과 문장), 닫는 법. 어두운 방의 오른쪽에 뜨고 아무 데나 누르면 닫힌다. 씬에는 꺼진 채로 저장한다.
        // 글자는 닫는 법만 표에 묶여 있고 나머지는 DaySummaryPanel 이 쓴다. 세로 자리와 판의 높이도 띄울 때 그 컴포넌트가 정한다.
        // Sheet 는 자리만 갖는 빈 틀이다: SafeAreaFitter 는 자기 대상의 크기를 씬의 값으로 되돌리므로, 높이가 바뀌는 판은 그 아래에 둔다.
        private static DaySummaryPanel CreateSummaryPanel(Transform parent, string name, Sprite coinSprite)
        {
            UiStyle style = UiStyle.Current;
            var panelObject = new GameObject(name, typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);
            Stretch((RectTransform)panelObject.transform);
            var modal = panelObject.AddComponent<ModalPanel>();

            // 화면 전체가 버튼이다. 첫 자식으로 두어 판이 그 위에 그려지게 한다.
            Image buttonImage = CreateImage(panelObject.transform, "PrimaryButton", new Color(1f, 1f, 1f, 0f));
            Stretch(buttonImage.rectTransform);
            buttonImage.raycastTarget = true;
            var primaryButton = buttonImage.gameObject.AddComponent<Button>();
            primaryButton.transition = Selectable.Transition.None;
            primaryButton.targetGraphic = buttonImage;

            var sheet = new GameObject(SummarySheetName, typeof(RectTransform));
            sheet.transform.SetParent(panelObject.transform, false);
            PlaceAt(
                (RectTransform)sheet.transform, new Vector2(1f, 0.5f), new Vector2(-SummaryMargin, 0f), new Vector2(SummaryWidth, SummarySampleHeight));

            // 판은 누름을 받지 않고, 그 뒤의 화면 전체 버튼이 받는다.
            Image window = CreateImage(sheet.transform, "Window", Color.white);
            window.raycastTarget = false;
            Place(window.rectTransform, Vector2.zero, new Vector2(SummaryWidth, SummarySampleHeight));
            StyleWindow(window);

            TextMeshProUGUI title = CreateText(window.transform, "Title", "Spring 1, Year 1", SummaryTitleFontSize, style.TitleText,
                Vector2.zero, Vector2.zero);
            HangSummaryRow(title.rectTransform, SummaryContentWidth, SummaryTitleHeight);

            TextMeshProUGUI lead = CreateText(window.transform, "Lead", "Fell asleep at 22:00.", SummaryLeadFontSize, style.Text,
                Vector2.zero, Vector2.zero);
            lead.textWrappingMode = TextWrappingModes.Normal;
            lead.alignment = TextAlignmentOptions.Top;
            HangSummaryRow(lead.rectTransform, SummaryContentWidth, SummaryHintHeight);

            var coins = new GameObject(SummaryCoinsName, typeof(RectTransform));
            coins.transform.SetParent(window.transform, false);
            HangSummaryRow((RectTransform)coins.transform, SummaryContentWidth, SummaryCoinsHeight);
            var middleLeft = new Vector2(0f, 0.5f);
            Image coin = CreateImage(coins.transform, "Icon", Color.white);
            coin.sprite = coinSprite;
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            PlaceAt(coin.rectTransform, middleLeft, Vector2.zero, new Vector2(SummaryCoinSize, SummaryCoinSize));
            TextMeshProUGUI coinsLabel = CreateText(coins.transform, "Label", "+100", SummaryCoinsFontSize, style.TitleText,
                Vector2.zero, Vector2.zero);
            PlaceAt(
                coinsLabel.rectTransform, middleLeft, new Vector2(SummaryCoinSize + SummaryCoinGap, 0f),
                new Vector2(SummaryContentWidth - SummaryCoinSize - SummaryCoinGap, SummaryCoinsHeight));
            coinsLabel.alignment = TextAlignmentOptions.MidlineLeft;

            Image divider = CreateImage(window.transform, "Divider", style.PlateLine);
            divider.raycastTarget = false;
            HangSummaryRow(divider.rectTransform, SummaryContentWidth, SummaryDividerHeight);

            TextMeshProUGUI lines = CreateText(window.transform, "Body", "Harvested: 1", SummaryLinesFontSize, style.Text,
                Vector2.zero, Vector2.zero);
            lines.textWrappingMode = TextWrappingModes.Normal;
            lines.alignment = TextAlignmentOptions.TopLeft;
            HangSummaryRow(lines.rectTransform, SummaryContentWidth, SummaryHintHeight);

            // 받은 선물의 줄: 그림과 문장. 폭과 높이는 문장에 맞춰 띄울 때 정해지고, 받지 않은 밤에는 꺼진다.
            var gift = new GameObject(SummaryGiftName, typeof(RectTransform));
            gift.transform.SetParent(window.transform, false);
            HangSummaryRow((RectTransform)gift.transform, SummaryContentWidth, SummaryGiftIconSize);
            Image giftIcon = CreateImage(gift.transform, "Icon", Color.white);
            giftIcon.preserveAspect = true;
            giftIcon.raycastTarget = false;
            PlaceAt(giftIcon.rectTransform, middleLeft, Vector2.zero, new Vector2(SummaryGiftIconSize, SummaryGiftIconSize));
            TextMeshProUGUI giftLabel = CreateText(gift.transform, "Label", "A neighbor left you a welcome rug.", SummaryLinesFontSize, style.Text,
                Vector2.zero, Vector2.zero);
            PlaceAt(
                giftLabel.rectTransform, middleLeft, new Vector2(SummaryGiftIconSize + SummaryGiftGap, 0f),
                new Vector2(SummaryContentWidth - SummaryGiftIconSize - SummaryGiftGap, SummaryGiftIconSize));
            giftLabel.textWrappingMode = TextWrappingModes.Normal;
            giftLabel.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI hint = CreateLocalizedText(window.transform, "Hint", TextKeys.SummaryHint, SummaryHintFontSize, style.HintText,
                Vector2.zero, Vector2.zero);
            HangSummaryRow(hint.rectTransform, SummaryContentWidth, SummaryHintHeight);

            SetObject(modal, "_title", title);
            SetObject(modal, "_body", lines);
            SetObject(modal, "_primaryButton", primaryButton);

            var panel = panelObject.AddComponent<DaySummaryPanel>();
            SetObject(panel, "_panel", modal);
            SetObject(panel, "_window", window.rectTransform);
            SetObject(panel, "_shadow", (RectTransform)sheet.transform.Find("WindowShadow"));
            SetObject(panel, "_title", title.rectTransform);
            SetObject(panel, "_lead", lead);
            SetObject(panel, "_coins", (RectTransform)coins.transform);
            SetObject(panel, "_coinsLabel", coinsLabel);
            SetObject(panel, "_divider", divider.rectTransform);
            SetObject(panel, "_lines", lines);
            SetObject(panel, "_gift", (RectTransform)gift.transform);
            SetObject(panel, "_giftIcon", giftIcon);
            SetObject(panel, "_giftLabel", giftLabel);
            SetObject(panel, "_hint", hint.rectTransform);
            SetFloat(panel, "_screenMargin", SummaryScreenMargin);
            SetFloat(panel, "_topPadding", SummaryTopPadding);
            SetFloat(panel, "_bottomPadding", SummaryBottomPadding);
            SetFloat(panel, "_gap", SummaryRowGap);
            SetFloat(panel, "_minGap", SummaryMinRowGap);
            SetFloat(panel, "_linesMaxFontSize", SummaryLinesFontSize);
            SetFloat(panel, "_linesMinFontSize", SummaryLinesMinFontSize);

            panelObject.SetActive(false);
            return panel;
        }

        // 정산 판의 한 줄: 판의 윗변 가운데에 매단다. 세로 자리는 DaySummaryPanel 이 띄울 때 정한다.
        private static void HangSummaryRow(RectTransform row, float width, float height)
        {
            var topCenter = new Vector2(0.5f, 1f);
            PlaceAt(row, topCenter, Vector2.zero, new Vector2(width, height));
        }

        // 대사 창. 화면 아래의 판에 주민의 이름과 대사, 호감도를 띄우고 아무 데나 탭하면 닫힌다. 씬에는 꺼진 채로 저장한다.
        // 판은 탭을 받지 않고, 그 뒤의 화면 전체 버튼이 받는다. 떠 있는 동안 핫바와 월드 탭이 막힌다.
        private static ModalPanel CreateDialoguePanel(Transform parent, string name)
        {
            var textColor = UiStyle.Current.Text;

            var panelObject = new GameObject(name, typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);
            Stretch((RectTransform)panelObject.transform);
            var panel = panelObject.AddComponent<ModalPanel>();

            // 화면 전체가 버튼이다. 첫 자식으로 두어 판과 글자가 그 위에 그려지게 한다. 지도·가게 창의 Blocker 와 같은 색으로 월드를 살짝 어둡게 해
            // 대화가 열린 것을 보인다 (M10c R2). 판보다 아래, 핫바와 안내보다 위에 그려진다.
            Image buttonImage = CreateImage(panelObject.transform, "PrimaryButton", UiStyle.Current.Blocker);
            Stretch(buttonImage.rectTransform);
            buttonImage.raycastTarget = true;
            var primaryButton = buttonImage.gameObject.AddComponent<Button>();
            primaryButton.transition = Selectable.Transition.None;
            primaryButton.targetGraphic = buttonImage;

            // 판은 화면 아래에 앵커를 두어 어느 화면비에서도 오른쪽 아래 HUD 줄 바로 위, 화면 가운데의 고양이들 아래에 놓인다.
            Image window = CreateImage(panelObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceAt(
                window.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, DialogueWindowBottom),
                new Vector2(DialogueWindowWidth, DialogueWindowHeight));
            StyleWindow(window);

            TextMeshProUGUI title = CreateText(
                window.transform, "Title", DialogueSampleTitle, DialogueTitleFontSize, textColor,
                new Vector2(DialogueTitleX, DialogueTitleY), new Vector2(DialogueTitleWidth, DialogueTitleHeight));
            title.alignment = TextAlignmentOptions.MidlineLeft;

            // 본문은 이름 줄(주기 버튼 포함)의 아랫변 아래에서 창의 아랫단까지이고 글자는 위에 붙인다.
            float bodyTop = DialogueGiveY - DialogueGiveHeight * 0.5f - DialogueBodyGap;
            float bodyBottom = -DialogueWindowHeight * 0.5f + DialogueBodyBottomInset;
            TextMeshProUGUI body = CreateText(
                window.transform, "Body", DialogueSampleBody, DialogueBodyFontSize, textColor,
                new Vector2(0f, (bodyTop + bodyBottom) * 0.5f), new Vector2(DialogueBodyWidth, bodyTop - bodyBottom));
            body.textWrappingMode = TextWrappingModes.Normal;
            body.alignment = TextAlignmentOptions.Top;

            // "주기" 버튼: 선물할 수 있는 것을 들고 말을 걸었을 때만 ResidentController 가 켠다. 꺼진 채로 저장한다.
            // 누르는 영역은 MinHitSize 까지 넓힌다 (창 위의 빈자리로 넘는 것은 그 뒤의 화면 전체 버튼보다 앞이다).
            var giveSize = new Vector2(DialogueGiveWidth, DialogueGiveHeight);
            Button giveButton = CreateLocalizedButton(
                window.transform, DialogueGiveName, TextKeys.DialogueGive,
                new Vector2(DialogueWindowWidth * 0.5f - DialogueGiveInset - DialogueGiveWidth * 0.5f, DialogueGiveY), giveSize);
            MakePrimary(giveButton);
            EnsureHitSize(giveButton.targetGraphic, giveSize);

            // 그림은 버튼의 왼쪽, 글자는 그 오른쪽의 나머지 칸 가운데.
            Image giveIcon = CreateImage(giveButton.transform, "Icon", Color.white);
            giveIcon.preserveAspect = true;
            giveIcon.raycastTarget = false;
            PlaceAt(giveIcon.rectTransform, new Vector2(0f, 0.5f),
                new Vector2(DialogueGiveIconInset + DialogueGiveIconSize * 0.5f, UiStyle.Current.ButtonLip * 0.5f),
                new Vector2(DialogueGiveIconSize, DialogueGiveIconSize));
            var giveLabel = giveButton.GetComponentInChildren<TextMeshProUGUI>(true).rectTransform;
            giveLabel.offsetMin = new Vector2(DialogueGiveIconInset + DialogueGiveIconSize, giveLabel.offsetMin.y);
            giveButton.gameObject.SetActive(false);

            SetObject(panel, "_title", title);
            SetObject(panel, "_body", body);
            SetObject(panel, "_primaryButton", primaryButton);
            SetObject(panel, "_secondaryButton", giveButton);
            SetObject(panel, "_secondaryIcon", giveIcon);

            panelObject.SetActive(false);
            return panel;
        }

        // 탭한 프레임에 열리는 창의 켜지고 꺼지는 오브젝트(창의 Content, 대사 창의 뿌리)에 막을 단다. 막은 마지막 자식이라 창의 모든 버튼 위에 놓이고
        // 화면 전체를 덮는다. 처음에는 꺼진 채로 저장하고 WindowTapGuard 가 창이 켜질 때 잠깐 켠다.
        private static WindowTapGuard AddWindowTapGuard(GameObject target, GameSettings settings)
        {
            Image shield = CreateImage(target.transform, "TapGuard", new Color(1f, 1f, 1f, 0f));
            Stretch(shield.rectTransform);
            // 쉬는 동안은 그림도 탭 받기도 끈다. WindowTapGuard 가 창이 켜질 때 둘을 함께 켠다.
            shield.raycastTarget = false;
            shield.enabled = false;
            var guard = target.AddComponent<WindowTapGuard>();
            SetObject(guard, "_shield", shield);
            SetObject(guard, "_settings", settings);
            return guard;
        }

        // 패널 아래의 창 내용(Content). 없으면 빌더의 실수다.
        private static GameObject FindContent(Component panel)
        {
            Transform content = panel.transform.Find("Content");
            if (content == null)
            {
                throw new System.InvalidOperationException("[Scenes] 창에 Content 가 없다: " + panel.name);
            }

            return content.gameObject;
        }

        // UI 키트의 보조 버튼 (크림 바탕, 갈색 선, 아래 입술). 강조 버튼은 만든 뒤 MakePrimary 로 바꾼다.
        // 상태는 그림 바꾸기다: 켜짐·눌림(몸이 입술만큼 내려감)·꺼짐(회색). 라벨의 색과 높이는 KitButton 이 상태에 맞춘다.
        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
        {
            UiStyle style = UiStyle.Current;
            Image image = CreateSlicedImage(parent, name, UiKit.SecondaryNormal);
            Place(image.rectTransform, position, size);
            var button = image.gameObject.AddComponent<KitButton>();
            button.targetGraphic = image;
            SetButtonSprites(button, UiKit.SecondaryPressed);

            TextMeshProUGUI text = CreateText(image.transform, "Label", label, 52f, style.Text,
                Vector2.zero, Vector2.zero);
            Stretch(text.rectTransform);

            // 켜진 몸은 입술 위에 있어 가운데가 입술의 반만큼 높고, 눌린 몸은 그만큼 낮다.
            float half = style.ButtonLip * 0.5f;
            text.rectTransform.anchoredPosition = new Vector2(0f, half);
            SetObject(button, "_label", text);
            SetColor(button, "_labelColor", style.Text);
            SetColor(button, "_disabledLabelColor", style.DisabledText);
            SetFloat(button, "_raisedY", half);
            SetFloat(button, "_pressedY", -half);
            return button;
        }

        // 강조 버튼 (민트 바탕). 보조 버튼과 같은 꺼짐 그림을 쓴다.
        private static void MakePrimary(Button button)
        {
            UiStyle style = UiStyle.Current;
            var image = (Image)button.targetGraphic;
            image.sprite = UiKit.Load(UiKit.PrimaryNormal);
            SetButtonSprites(button, UiKit.PrimaryPressed);
            SetColor(button, "_labelColor", style.AccentText);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = style.AccentText;
            }
        }

        // 그림 바꾸기 전환: 눌림은 pressed, 꺼짐은 공통의 꺼짐 그림. 올려놓음·고름은 켜짐 그대로다 (터치 화면).
        private static void SetButtonSprites(Button button, string pressed)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.pressedSprite = UiKit.Load(pressed);
            state.disabledSprite = UiKit.Load(UiKit.Disabled);
            state.highlightedSprite = null;
            state.selectedSprite = null;
            button.spriteState = state;
        }

        // 9-slice 틀 그림 하나를 그리는 이미지. 색은 흰색이다 (틀의 색은 그림에 구워져 있고, 고른 표시만 곱한다).
        private static Image CreateSlicedImage(Transform parent, string name, string spriteName)
        {
            Image image = CreateImage(parent, name, Color.white);
            image.sprite = UiKit.Load(spriteName);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            return image;
        }

        // 창 안의 판 (줄, 칸).
        private static Image CreatePlateImage(Transform parent, string name)
        {
            return CreateSlicedImage(parent, name, UiKit.Plate);
        }

        // HUD 의 알약 (시계, 재화, 날씨, 먹은 표시, 축제 깃발, 안내).
        private static Image CreatePillImage(Transform parent, string name)
        {
            return CreateSlicedImage(parent, name, UiKit.Pill);
        }

        // 창의 틀과 그림자. 그림자는 창 바로 앞의 형제(이름 + "Shadow")라 창 아래에 그려지고, 창의 크기는 그대로다.
        // 창의 자리가 정해진 뒤에 부른다. 그림자가 없는 스타일(C)이면 틀만 바꾼다.
        private static void StyleWindow(Image window)
        {
            UiStyle style = UiStyle.Current;
            window.sprite = UiKit.Load(UiKit.Window);
            window.type = Image.Type.Sliced;
            window.color = Color.white;
            if (style.ShadowOffset <= 0)
            {
                return;
            }

            Image shadow = CreateSlicedImage(window.transform.parent, window.name + "Shadow", UiKit.WindowShadow);
            shadow.raycastTarget = false;
            shadow.transform.SetSiblingIndex(window.transform.GetSiblingIndex());

            RectTransform from = window.rectTransform;
            RectTransform to = shadow.rectTransform;
            float margin = UiKit.ShadowMargin(style);
            Vector2 size = from.sizeDelta + new Vector2(margin * 2f, margin * 2f);
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.sizeDelta = size;

            // 가운데를 창과 맞추고 아래로 ShadowOffset 만큼 내린다.
            to.anchoredPosition = from.anchoredPosition
                + Vector2.Scale(from.pivot - new Vector2(0.5f, 0.5f), size - from.sizeDelta)
                + new Vector2(0f, -style.ShadowOffset);
        }

        // 글자가 표의 키로 정해진 라벨. 영어 글자를 구워 두고 LocalizeStringEvent 가 실행 중에 그 언어의 글자로 덮는다.
        // 굽는 글자는 표의 영어와 같으므로 씬의 m_text 는 바인딩이 없을 때와 같다. 글자를 주인(런타임 컴포넌트)이 쓰는 라벨에는 쓰지 않는다.
        private static TextMeshProUGUI CreateLocalizedText(
            Transform parent, string name, string key, float fontSize, Color color, Vector2 position, Vector2 size)
        {
            TextMeshProUGUI text = CreateText(parent, name, PlaceholderStrings.English(key), fontSize, color, position, size);
            BindLocalized(text, key);
            return text;
        }

        // CreateButton 과 같고 라벨(Label)이 표의 키에 묶인다.
        private static Button CreateLocalizedButton(
            Transform parent, string name, string key, Vector2 position, Vector2 size)
        {
            Button button = CreateButton(parent, name, PlaceholderStrings.English(key), position, size);
            BindLocalized(button.GetComponentInChildren<TextMeshProUGUI>(true), key);

            // 창의 Close 는 모두 같은 이름이다. 그림(높이 96)보다 누르는 영역을 MinHitSize 까지 넓힌다.
            if (name == CloseButtonName)
            {
                EnsureHitSize(button.targetGraphic, size);
            }

            return button;
        }

        // 그림의 크기(size)는 그대로 두고 누르는 영역이 한 변 MinHitSize 이상이 되도록 모자란 만큼 사방으로 고르게 넓힌다 (raycastPadding 은 음수가 바깥).
        private static void EnsureHitSize(Graphic graphic, Vector2 size)
        {
            float padX = Mathf.Max(0f, (MinHitSize - size.x) * 0.5f);
            float padY = Mathf.Max(0f, (MinHitSize - size.y) * 0.5f);
            graphic.raycastPadding = new Vector4(-padX, -padY, -padX, -padY);
        }

        // EnsureHitSize 와 같되 모자란 높이를 전부 위로 넓힌다 (raycastPadding 은 왼쪽, 아래, 오른쪽, 위). 바로 아래에 다른 버튼이 있는 Close 가 쓴다.
        private static void EnsureHitHeightUpward(Graphic graphic, Vector2 size)
        {
            float padX = Mathf.Max(0f, (MinHitSize - size.x) * 0.5f);
            float padY = Mathf.Max(0f, MinHitSize - size.y);
            graphic.raycastPadding = new Vector4(-padX, 0f, -padX, -padY);
        }

        // EnsureHitHeightUpward 의 반대: 모자란 높이를 전부 아래로 넓힌다. 바로 위에 다른 버튼이 있는 발치 줄의 버튼이 쓴다.
        private static void EnsureHitHeightDownward(Graphic graphic, Vector2 size)
        {
            float padX = Mathf.Max(0f, (MinHitSize - size.x) * 0.5f);
            float padY = Mathf.Max(0f, MinHitSize - size.y);
            graphic.raycastPadding = new Vector4(-padX, -padY, -padX, 0f);
        }

        // 라벨에 LocalizeStringEvent 를 붙이고 OnUpdateString 을 그 TMP_Text 의 text 에 잇는다. 편집 중에도 켜 둔다.
        private static void BindLocalized(TextMeshProUGUI text, string key)
        {
            LocalizeStringEvent localized = text.gameObject.AddComponent<LocalizeStringEvent>();
            localized.StringReference.SetReference(GameText.TableName, key);

            // set_text 는 메서드 그룹 이름이 없어 이름으로 델리게이트를 만든다. 공개 멤버라 반사로 읽어도 된다.
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(localized.OnUpdateString, setText);
            localized.OnUpdateString.SetPersistentListenerState(
                localized.OnUpdateString.GetPersistentEventCount() - 1, UnityEventCallState.EditorAndRuntime);
        }

        // 언어 버튼을 뺀 모든 TMP_Text 에 LocalizedFontAsset 을 붙인다. 씬은 글꼴 에셋을 직접 가리키지 않는다:
        // 라벨은 TMP 기본 글꼴(Resources, 영어 사본과 같은 글리프·수치)로 저장되고 켜질 때 그 언어의 글꼴로 바뀐다 (그리기 전에, 같은 프레임).
        // 글꼴 컴포넌트는 글자를 런타임이 쓰는 견본에도 붙는다 (글꼴은 어느 라벨이든 언어를 따라야 한다). 글자와 달리 주인과 서로 덮어쓰지 않는다.
        private static void ApplyLocalizedFonts(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (IsLanguageButtonLabel(text))
                    {
                        continue;
                    }

                    var localizedFont = text.GetComponent<LocalizedFontAsset>();
                    if (localizedFont == null)
                    {
                        localizedFont = text.gameObject.AddComponent<LocalizedFontAsset>();
                    }

                    localizedFont.AssetReference.SetReference(GameText.AssetTableName, GameText.FontKey);
                }
            }
        }

        // 소리의 뿌리 (M10e S4). 재생기는 씬의 진입점이 만들고, 여기 있는 것은 사건을 듣고 고르는 쪽이다.
        // seasons 는 Game 만 준다: 게임의 사건을 듣는 EventSounds 와 EventVoices 는 Game 에만 있다. Title 은 단추와 창의 소리, 그리고 타이틀 곡뿐이다.
        private static SoundBoard CreateAudio(SeasonSettings seasons)
        {
            var audioObject = new GameObject(AudioRootName);
            var board = audioObject.AddComponent<SoundBoard>();
            SetObject(board, "_audio", LoadRequiredAsset<AudioSetAsset>(VillageAudioBuilder.AudioSetPath));
            audioObject.AddComponent<UiSounds>();
            audioObject.AddComponent<BackdropYield>();
            if (seasons == null)
            {
                audioObject.AddComponent<TitleMusic>();
            }
            else
            {
                SetObject(audioObject.AddComponent<EventSounds>(), "_seasons", seasons);
                SetString(audioObject.AddComponent<EventVoices>(), "_heroId", VillageAudioBuilder.HeroId);
            }

            return board;
        }

        // 월드를 보고 내는 소리들: 곡과 환경음 (M10e S6), 그리고 사건 없는 작은 소리 (S5) — 가까이 온 고양이에게 하는 인사, 화면 안 동물의 가끔 소리, 주인공의 걸음.
        private static void CreateWorldAudio(
            SoundBoard board,
            WorldController world,
            WorldDefinition worldDefinition,
            SeasonSettings seasons,
            GameObject player,
            Camera view,
            RanchSettings ranch,
            List<Object> residents,
            List<Object> animals)
        {
            var audioObject = new GameObject(WorldAudioRootName);

            var music = audioObject.AddComponent<MusicDirector>();
            SetObject(music, "_board", board);
            SetObject(music, "_world", world);
            SetObject(music, "_worldDefinition", worldDefinition);
            SetObject(music, "_player", player.transform);
            SetObject(music, "_seasons", seasons);

            var greetings = audioObject.AddComponent<NeighborGreetings>();
            SetObject(greetings, "_board", board);
            SetObject(greetings, "_world", world);
            SetObject(greetings, "_player", player.transform);
            SetObject(greetings, "_feel", LoadRequiredAsset<CreatureFeelSettings>(PaintedCreatures.FeelSettingsPath));
            SetObjectArray(greetings, "_residents", residents);

            var calls = audioObject.AddComponent<AnimalCalls>();
            SetObject(calls, "_board", board);
            SetObject(calls, "_view", view);
            SetObject(calls, "_settings", ranch);
            SetObjectArray(calls, "_animals", animals);

            var steps = audioObject.AddComponent<Footsteps>();
            SetObject(steps, "_board", board);
            SetObject(steps, "_world", world);
            SetObject(steps, "_cat", player.GetComponent<CatAnimator>());
        }

        // 씬의 모든 단추가 눌림을 알리게 한다. 만들 때 갈래를 정해 붙인 단추(탭)는 그대로 둔다. 씬을 다 만든 뒤 한 번 돈다.
        private static void ApplyButtonSounds(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    if (button.GetComponent<ButtonSound>() == null)
                    {
                        button.gameObject.AddComponent<ButtonSound>();
                    }
                }
            }
        }

        // 설정 창의 언어 버튼 (이름이 LanguageButton 으로 시작하는 버튼의 글자)은 어느 언어에서도 자기 언어의 글자와 글꼴로 남는다.
        // 글꼴은 CreateSettings 가 그 언어의 것으로 굽는다. 영어 사본으로도, 글꼴 컴포넌트로도 바꾸지 않는다.
        private static bool IsLanguageButtonLabel(TMP_Text text)
        {
            Transform parent = text.transform.parent;
            return parent != null && parent.name.StartsWith(LanguageButtonNamePrefix, StringComparison.Ordinal);
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            var image = imageObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        // 한 줄짜리 글자를 만든다. 여러 줄이 필요한 본문은 호출한 쪽이 줄바꿈을 켠다. 글자는 탭을 가리지 않는다.
        private static TextMeshProUGUI CreateText(
            Transform parent, string name, string content, float fontSize, Color color, Vector2 position, Vector2 size)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Place(text.rectTransform, position, size);
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            PlaceAt(rect, new Vector2(0.5f, 0.5f), position, size);
        }

        // 부모의 anchor 지점에 자기의 같은 지점을 맞추고 거기서 position 만큼 옮긴다.
        // 가운데 창 하나를 화면 세로 가운데(WindowCenterY)에 놓는다. 높이는 따로 주지 않으면 가운데 창의 높이다.
        private static void PlaceCenterWindow(RectTransform window, float width, float height = ShopWindowHeight)
        {
            PlaceAt(window, new Vector2(0.5f, 0.5f), new Vector2(0f, WindowCenterY), new Vector2(width, height));
        }

        private static void PlaceAt(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // 핫바 칸 하나의 속 (CreateSlotParts).
        private readonly struct SlotParts
        {
            internal SlotParts(Image selection, Image icon, TextMeshProUGUI count)
            {
                Selection = selection;
                Icon = icon;
                Count = count;
            }

            internal Image Selection { get; }
            internal Image Icon { get; }
            internal TextMeshProUGUI Count { get; }
        }
    }
}
