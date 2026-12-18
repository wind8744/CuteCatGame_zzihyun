using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 축제의 표(원본), 검증, 그림, 설정 SO. 계절마다 축제 하나: 이름, 출품 목록(점수는 그 아이템의 파는 값), 경쟁자(주민)의 점수 범위, 가게의 가구 둘과 값.
    /// 에셋은 SO_FestivalSettings_Main 하나와 그림 둘(표, 깃발)이다. 축제 가구의 아이템·타일은 PlaceholderDecor 의 가구 표가,
    /// 부스의 타일과 마을의 부스는 PlaceholderArt 와 PlaceholderRegions 가 만든다. 표가 SO 에셋 값의 원본이다 (빌더는 실행할 때마다 모든 필드를 다시 쓴다).
    /// </summary>
    internal static class PlaceholderFestival
    {
        internal const int DayOfSeason = 20;
        internal const int OpenMinute = 600;
        internal const int CloseMinute = 1200;
        internal const int Seed = 4471;
        internal const int MaxTickets = 99;

        /// <summary>창의 출품 칸의 수.</summary>
        internal const int PanelEntryCount = 6;

        /// <summary>창의 가게 줄의 수.</summary>
        internal const int PanelPrizeCount = 2;

        /// <summary>창의 결과 줄의 수 (플레이어와 경쟁자 셋).</summary>
        internal const int PanelResultCount = 4;

        /// <summary>창의 제목 상자에 들어가는 글자 수.</summary>
        internal const int MaxTitleLength = 11;

        /// <summary>표의 가장 좋은 출품물이 1등이 되는 확률의 하한 (%).</summary>
        internal const int MinBestFirstPercent = 60;

        internal const string SettingsPath = PlaceholderWorldBuilder.DataFolder + "/SO_FestivalSettings_Main.asset";
        internal const string TicketIconPath = PlaceholderFarming.ItemIconsFolder + "/SPR_Icon_Ticket.png";
        internal const string FestivalIconPath = PlaceholderFarming.ItemIconsFolder + "/SPR_Icon_Festival.png";

        private const int PercentScale = 100;
        private const string ItemAssetPrefix = "/SO_Item_";
        private const string AssetExtension = ".asset";

        // 화면 글자는 영어와 숫자만이다 (폰트에 한글이 없다). 보이는 ASCII 의 범위.
        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        /// <summary>등수(1등부터)가 받는 표. 호출마다 새 배열.</summary>
        internal static int[] CreateRankTickets()
        {
            return new[] { 12, 9, 7, 5 };
        }

        /// <summary>
        /// 축제의 표: 계절의 순서(봄, 여름, 가을, 겨울)로 한 줄씩. 출품 목록은 창의 칸의 순서이고 점수(파는 값)의 오름차순이다.
        /// 경쟁자의 범위는 주민의 표(PlaceholderResidents.CreateSpecs)의 순서다: Mochi, Nabi, Kkami.
        /// 가게의 가구는 가구의 표의 축제 가구이고 값은 표의 수다.
        /// </summary>
        internal static FestivalSpec[] CreateFestivals()
        {
            return new[]
            {
                new FestivalSpec(
                    "Sprout Fair",
                    new[] { "Catnip", "Radish", "Carrot", "Tomato", "Pumpkin", "Cabbage" },
                    new[] { 20, 15, 30 }, new[] { 70, 55, 80 },
                    new[] { "TulipVase", "FlowerArch" }, new[] { 8, 16 }),
                new FestivalSpec(
                    "Fish Fair",
                    new[] { "Minnow", "Smelt", "Carp", "Trout", "Catfish" },
                    new[] { 2, 3, 5 }, new[] { 6, 8, 10 },
                    new[] { "ShellChime", "FishFlag" }, new[] { 8, 16 }),
                new FestivalSpec(
                    "Acorn Fair",
                    new[] { "Dandelion", "Clover", "Pinecone", "Acorn", "Berry", "Mushroom" },
                    new[] { 6, 10, 8 }, new[] { 14, 20, 16 },
                    new[] { "AcornBasket", "LeafLamp" }, new[] { 8, 16 }),
                new FestivalSpec(
                    "Snow Feast",
                    new[] { "HotPot", "CatnipCookie", "Pudding", "CheeseOmelet", "CarrotCake", "EggSalad" },
                    new[] { 90, 40, 60 }, new[] { 200, 130, 160 },
                    new[] { "IceLantern", "SnowCat" }, new[] { 8, 16 }),
            };
        }

        /// <summary>
        /// 축제의 표가 아이템·가구·주민의 표, 다른 빌더의 상수, 마을의 지도와 맞는지 확인한다. 처음 어긋난 것에서 InvalidOperationException 이다.
        /// 에셋을 건드리지 않는다. 아이템, 가구, 주민의 표가 맞은 뒤에 부른다.
        /// </summary>
        internal static void Validate(PlaceholderRegions.RegionSpec[] specs)
        {
            FestivalSpec[] festivals = CreateFestivals();
            int[] rankTickets = CreateRankTickets();
            PlaceholderFarming.ItemSpec[] items = PlaceholderFarming.CreateItemSpecs();
            int residentCount = PlaceholderResidents.CreateSpecs().Length;

            ValidateTitles(festivals);
            ValidateHours();
            ValidateSeed();
            for (int i = 0; i < festivals.Length; i++)
            {
                ValidateEntries(festivals[i], items);
                ValidateRivals(festivals[i], items, residentCount);
            }

            ValidatePrizes(festivals);
            ValidateTickets(festivals, rankTickets);
            ValidateArt();
            ValidateBooth(specs);
        }

        /// <summary>축제의 그림 가운데 타일도 아이템 아이콘도 아닌 것(표, 깃발)을 만든다.</summary>
        internal static void BuildArt()
        {
            PlaceholderArt.CreateSprite(TicketIconPath, PaintTicketIcon());
            PlaceholderArt.CreateSprite(FestivalIconPath, PaintFestivalIcon());
        }

        /// <summary>축제의 설정(SO_FestivalSettings_Main)을 표의 값으로 다시 쓴다. 아이템 에셋과 부스의 타일, 표의 그림이 먼저 있어야 한다.</summary>
        internal static void BuildDataAssets()
        {
            FestivalSpec[] specs = CreateFestivals();
            PlaceholderResidents.ResidentSpec[] residents = PlaceholderResidents.CreateSpecs();
            var rivalNames = new string[residents.Length];
            for (int i = 0; i < residents.Length; i++)
            {
                rivalNames[i] = residents[i].Id;
            }

            var settings = LoadOrCreateAsset<FestivalSettings>(SettingsPath);
            SetInt(settings, "_dayOfSeason", DayOfSeason);
            SetInt(settings, "_openMinute", OpenMinute);
            SetInt(settings, "_closeMinute", CloseMinute);
            SetInt(settings, "_seed", Seed);
            SetInt(settings, "_maxTickets", MaxTickets);
            SetObject(settings, "_ticketIcon", LoadRequiredAsset<Sprite>(TicketIconPath));
            SetObject(settings, "_closedTile", LoadRequiredAsset<TileBase>(PlaceholderArt.FestivalBoothClosedTilePath));
            SetObject(settings, "_openTile", LoadRequiredAsset<TileBase>(PlaceholderArt.FestivalBoothOpenTilePath));

            var serialized = new SerializedObject(settings);
            SerializedProperty rankTickets = RequireProperty(serialized, "_rankTickets");
            SerializedProperty names = RequireProperty(serialized, "_rivalNames");
            SerializedProperty festivals = RequireProperty(serialized, "_festivals");

            // 앞부분의 값이 같은 채로 길이만 줄이면 Unity 6.6 이 적용하지 않는다 (실측). 먼저 비우고 한 번 적용한다.
            rankTickets.ClearArray();
            names.ClearArray();
            festivals.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SetInts(rankTickets, CreateRankTickets());
            names.arraySize = rivalNames.Length;
            for (int i = 0; i < rivalNames.Length; i++)
            {
                names.GetArrayElementAtIndex(i).stringValue = rivalNames[i];
            }

            festivals.arraySize = specs.Length;
            for (int i = 0; i < specs.Length; i++)
            {
                FestivalSpec spec = specs[i];
                SerializedProperty festival = festivals.GetArrayElementAtIndex(i);
                RequireRelative(festival, "_title").stringValue = spec.Title;

                // 늘어난 원소는 앞 원소의 값을 베껴 온다. 목록을 비우고 다시 채운다.
                SetItems(RequireRelative(festival, "_entries"), spec.EntryIds, spec.Title);
                SetInts(RequireRelative(festival, "_rivalMin"), spec.RivalMin);
                SetInts(RequireRelative(festival, "_rivalMax"), spec.RivalMax);
                SetItems(RequireRelative(festival, "_prizes"), spec.PrizeIds, spec.Title);
                SetInts(RequireRelative(festival, "_prizeCosts"), spec.PrizeCosts);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>표의 그림 (16 × 16): 양옆이 파인 주황 표. 창의 머리와 가게의 값 옆에 놓인다.</summary>
        internal static Color32[] PaintTicketIcon()
        {
            string[] rows =
            {
                "................",
                "................",
                "................",
                ".oooooooooooooo.",
                ".oaaaaaaaaaaaao.",
                ".oawwwwwwwwwwao.",
                "ooawaaaaaaaawaoo",
                "o.awaawwwwaawa.o",
                "o.awaawwwwaawa.o",
                "ooawaaaaaaaawaoo",
                ".oawwwwwwwwwwao.",
                ".oaaaaaaaaaaaao.",
                ".oooooooooooooo.",
                "................",
                "................",
                "................",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_Ticket", rows, "oaw",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(246, 170, 90, 255),
                    new Color32(255, 250, 240, 255),
                });
        }

        /// <summary>축제 날 HUD 에 뜨는 깃발의 그림 (16 × 16): 장대에 걸린 세모 깃발 줄과 꽃 하나.</summary>
        internal static Color32[] PaintFestivalIcon()
        {
            string[] rows =
            {
                ".o..............",
                ".oo.............",
                ".odoooooooooooo.",
                ".odoawoawoawoao.",
                ".odoaaoaaoaaoao.",
                ".odo.aoo.aoo.ao.",
                ".odo..o...o...o.",
                ".odo............",
                ".odo...oooo.....",
                ".odo..oaaaao....",
                ".odo.oawaawao...",
                ".odo.oaawwaao...",
                ".odo.oawaawao...",
                ".odo..oaaaao....",
                ".odo...oooo.....",
                "oooo............",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_Festival", rows, "odaw",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(170, 120, 80, 255),
                    new Color32(255, 150, 170, 255), new Color32(255, 250, 240, 255),
                });
        }

        // ------------------------------------------------------------------ 검증

        // V1. 축제는 계절마다 하나다. 제목은 비지 않고 ASCII 이고 창의 제목 상자에 들어가고 서로 다르다.
        private static void ValidateTitles(FestivalSpec[] festivals)
        {
            if (festivals.Length != GameCalendar.SeasonCount)
            {
                throw Invalid("축제가 계절의 수 " + GameCalendar.SeasonCount + "개가 아니다: " + festivals.Length);
            }

            var titles = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < festivals.Length; i++)
            {
                string title = festivals[i].Title;
                if (string.IsNullOrEmpty(title))
                {
                    throw Invalid(i + "번째 축제에 제목이 없다");
                }

                if (title.Length > MaxTitleLength)
                {
                    throw Invalid("축제의 제목이 " + MaxTitleLength + "자보다 길다: " + title);
                }

                for (int c = 0; c < title.Length; c++)
                {
                    if (title[c] < FirstPrintableAscii || title[c] > LastPrintableAscii)
                    {
                        throw Invalid("축제의 제목에 영어 글자가 아닌 글자가 있다: " + title);
                    }
                }

                if (!titles.Add(title))
                {
                    throw Invalid("축제의 제목이 겹친다: " + title);
                }
            }
        }

        // V2. 축제의 날은 계절 안에 있고, 여는 시간은 깨어 있는 하루 안이고 시계의 걸음에 맞는다.
        private static void ValidateHours()
        {
            if (DayOfSeason < 1 || DayOfSeason > PlaceholderSeasons.DaysPerSeason)
            {
                throw Invalid(
                    "축제의 날이 1 이상 " + PlaceholderSeasons.DaysPerSeason + " 이하가 아니다: DayOfSeason = " + DayOfSeason);
            }

            if (OpenMinute < PlaceholderWorldBuilder.WakeMinute || OpenMinute >= CloseMinute
                || CloseMinute > PlaceholderWorldBuilder.BedtimeMinute)
            {
                throw Invalid(
                    "여는 시간이 하루(" + PlaceholderWorldBuilder.WakeMinute + "–" + PlaceholderWorldBuilder.BedtimeMinute
                    + ") 안에 순서대로 있지 않다: OpenMinute = " + OpenMinute + ", CloseMinute = " + CloseMinute);
            }

            if (OpenMinute % PlaceholderWorldBuilder.ClockStepMinutes != 0
                || CloseMinute % PlaceholderWorldBuilder.ClockStepMinutes != 0)
            {
                throw Invalid(
                    "여는 시간이 시계의 걸음 " + PlaceholderWorldBuilder.ClockStepMinutes + "분의 배수가 아니다: OpenMinute = "
                    + OpenMinute + ", CloseMinute = " + CloseMinute);
            }
        }

        // V3. 주사위의 씨앗은 다른 주사위의 씨앗과 다르다 (같으면 같은 날 같은 눈이 나온다).
        private static void ValidateSeed()
        {
            if (Seed == PlaceholderWilds.Seed || Seed == PlaceholderPets.Seed || Seed == PlaceholderSeasons.WeatherSeed)
            {
                throw Invalid("씨앗이 낚시·채집, 애완동물, 날씨의 씨앗과 같다: Seed = " + Seed);
            }
        }

        // V4. 출품 목록은 창의 칸에 들어가고, 서로 다르고, 전부 파는 값이 있는 수확물이고, 점수(파는 값)의 오름차순이다.
        private static void ValidateEntries(FestivalSpec festival, PlaceholderFarming.ItemSpec[] items)
        {
            if (festival.EntryIds.Length < 1 || festival.EntryIds.Length > PanelEntryCount)
            {
                throw Invalid(
                    festival.Title + " 의 출품 목록이 1개 이상 " + PanelEntryCount + "개 이하가 아니다: " + festival.EntryIds.Length);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            int previousScore = 0;
            for (int i = 0; i < festival.EntryIds.Length; i++)
            {
                string itemId = festival.EntryIds[i];
                PlaceholderFarming.ItemSpec item = string.IsNullOrEmpty(itemId) ? null : FindItem(items, itemId);
                if (item == null)
                {
                    throw Invalid(festival.Title + " 의 출품물이 아이템 표에 없다: " + itemId);
                }

                if (!seen.Add(itemId))
                {
                    throw Invalid(festival.Title + " 의 출품 목록 안에서 겹친다: " + itemId);
                }

                if (item.Kind != ItemKind.Produce || item.SellPrice < 1)
                {
                    throw Invalid(
                        festival.Title + " 의 출품물이 파는 값이 있는 수확물이 아니다: " + itemId + " (" + item.Kind + ", 파는 값 "
                        + item.SellPrice + ")");
                }

                if (item.SellPrice < previousScore)
                {
                    throw Invalid(
                        festival.Title + " 의 출품 목록이 점수의 오름차순이 아니다: " + itemId + " = " + item.SellPrice + " < "
                        + previousScore);
                }

                previousScore = item.SellPrice;
            }
        }

        // V5·V6·V7. 경쟁자는 주민의 수만큼이고 창의 결과 줄에 들어간다. 범위는 1 <= min <= max.
        // 가장 싼 출품물은 1등이 될 수 없고 (참가상), 가장 좋은 출품물은 정해진 확률 이상으로 1등이 된다.
        private static void ValidateRivals(FestivalSpec festival, PlaceholderFarming.ItemSpec[] items, int residentCount)
        {
            int rivalCount = festival.RivalMin.Length;
            if (rivalCount != residentCount || festival.RivalMax.Length != residentCount
                || rivalCount != PanelResultCount - 1)
            {
                throw Invalid(
                    festival.Title + " 의 경쟁자의 범위가 주민의 수 " + residentCount + " (결과 줄 " + PanelResultCount
                    + " - 1) 와 다르다: min " + festival.RivalMin.Length + ", max " + festival.RivalMax.Length);
            }

            for (int i = 0; i < rivalCount; i++)
            {
                if (festival.RivalMin[i] < 1 || festival.RivalMin[i] > festival.RivalMax[i])
                {
                    throw Invalid(
                        festival.Title + " 의 " + i + "번째 경쟁자의 범위가 1 <= min <= max 가 아니다: " + festival.RivalMin[i]
                        + "–" + festival.RivalMax[i]);
                }
            }

            // 출품 목록은 오름차순이다 (V4). 처음이 가장 싸고 끝이 가장 좋다.
            int cheapest = FindItem(items, festival.EntryIds[0]).SellPrice;
            int best = FindItem(items, festival.EntryIds[festival.EntryIds.Length - 1]).SellPrice;
            bool isCheapestBeaten = false;
            long firstCases = 1;
            long allCases = 1;
            for (int i = 0; i < rivalCount; i++)
            {
                if (festival.RivalMin[i] > cheapest)
                {
                    isCheapestBeaten = true;
                }

                // 동점은 플레이어의 편이다: 경쟁자의 점수가 best 이하인 경우가 내가 그 경쟁자를 이기는 경우다.
                int range = festival.RivalMax[i] - festival.RivalMin[i] + 1;
                firstCases *= Mathf.Clamp(best - festival.RivalMin[i] + 1, 0, range);
                allCases *= range;
            }

            if (!isCheapestBeaten)
            {
                throw Invalid(
                    festival.Title + " 의 가장 싼 출품물이 1등이 될 수 있다 (어느 경쟁자의 min 도 그 점수보다 크지 않다): "
                    + festival.EntryIds[0] + " = " + cheapest);
            }

            if (firstCases * PercentScale < MinBestFirstPercent * allCases)
            {
                throw Invalid(
                    festival.Title + " 의 가장 좋은 출품물의 1등 확률이 " + MinBestFirstPercent + "% 보다 낮다: "
                    + festival.EntryIds[festival.EntryIds.Length - 1] + " = " + best + " (" + firstCases + " / " + allCases
                    + ")");
            }
        }

        // V8. 가게는 축제마다 창의 줄의 수만큼이고 값의 오름차순이다. 전부 축제 가구이고, 축제 가구는 네 축제에 한 번씩 쓰인다.
        private static void ValidatePrizes(FestivalSpec[] festivals)
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < festivals.Length; i++)
            {
                FestivalSpec festival = festivals[i];
                if (festival.PrizeIds.Length != PanelPrizeCount || festival.PrizeCosts.Length != PanelPrizeCount)
                {
                    throw Invalid(
                        festival.Title + " 의 가게의 줄이 " + PanelPrizeCount + "개가 아니다: 가구 " + festival.PrizeIds.Length
                        + ", 값 " + festival.PrizeCosts.Length);
                }

                for (int row = 0; row < festival.PrizeIds.Length; row++)
                {
                    string itemId = festival.PrizeIds[row];
                    if (!PlaceholderDecor.IsFestival(itemId))
                    {
                        throw Invalid(festival.Title + " 의 가게의 가구가 가구의 표의 축제 가구가 아니다: " + itemId);
                    }

                    if (!used.Add(itemId))
                    {
                        throw Invalid(festival.Title + " 의 가게의 가구가 두 번 쓰인다: " + itemId);
                    }

                    if (row > 0 && festival.PrizeCosts[row] < festival.PrizeCosts[row - 1])
                    {
                        throw Invalid(
                            festival.Title + " 의 가게의 값이 오름차순이 아니다: " + itemId + " = " + festival.PrizeCosts[row]);
                    }
                }
            }

            PlaceholderDecor.FurnitureSpec[] furniture = PlaceholderDecor.CreateFurniture();
            for (int i = 0; i < furniture.Length; i++)
            {
                if (furniture[i].IsFestival && !used.Contains(furniture[i].Id))
                {
                    throw Invalid("축제 가구 " + furniture[i].Id + " 를 파는 축제가 없다");
                }
            }
        }

        // V9. 등수의 표는 결과 줄의 수만큼이고 엄밀히 내림차순이다. 가게의 값은 표의 상한 안이고,
        // 싼 것은 1등 한 번으로, 비싼 것은 1등 한 번과 꼴찌 한 번으로 살 수 있다.
        private static void ValidateTickets(FestivalSpec[] festivals, int[] rankTickets)
        {
            if (rankTickets.Length != PanelResultCount)
            {
                throw Invalid("등수의 표가 결과 줄 " + PanelResultCount + "개가 아니다: " + rankTickets.Length);
            }

            for (int i = 1; i < rankTickets.Length; i++)
            {
                if (rankTickets[i] >= rankTickets[i - 1])
                {
                    throw Invalid("등수의 표가 엄밀히 내림차순이 아니다: " + (i + 1) + "등 = " + rankTickets[i]);
                }
            }

            int first = rankTickets[0];
            int last = rankTickets[rankTickets.Length - 1];
            if (last < 1 || first > MaxTickets)
            {
                throw Invalid("등수의 표가 1 이상 " + MaxTickets + " 이하가 아니다: " + first + " … " + last);
            }

            for (int i = 0; i < festivals.Length; i++)
            {
                FestivalSpec festival = festivals[i];
                for (int row = 0; row < festival.PrizeCosts.Length; row++)
                {
                    int cost = festival.PrizeCosts[row];
                    if (cost < 1 || cost > MaxTickets)
                    {
                        throw Invalid(
                            festival.Title + " 의 가게의 값이 1 이상 " + MaxTickets + " 이하가 아니다: "
                            + festival.PrizeIds[row] + " = " + cost);
                    }
                }

                int cheap = festival.PrizeCosts[0];
                int dear = festival.PrizeCosts[festival.PrizeCosts.Length - 1];
                if (cheap > first || dear > first + last)
                {
                    throw Invalid(
                        festival.Title + " 의 가게의 값이 등수의 표로 닿지 않는다 (싼 값 <= " + first + ", 비싼 값 <= "
                        + (first + last) + "): " + cheap + ", " + dear);
                }
            }
        }

        // V10. 표와 깃발의 그림이 서로 다르다. 부스의 닫힌 그림과 열린 그림이 서로 다르고, 마을의 벽과 다른 시설의 그림과 다르다.
        private static void ValidateArt()
        {
            if (PlaceholderFarming.AreSamePixels(PaintTicketIcon(), PaintFestivalIcon()))
            {
                throw Invalid("표의 그림과 깃발의 그림이 같다: SPR_Icon_Ticket, SPR_Icon_Festival");
            }

            Color32[] closed = PlaceholderArt.PaintFestivalBoothClosed();
            Color32[] open = PlaceholderArt.PaintFestivalBoothOpen();
            RequireDiffers("FestivalBoothClosed", closed, open, "FestivalBoothOpen");
            RequireDiffersFromVillage("FestivalBoothClosed", closed);
            RequireDiffersFromVillage("FestivalBoothOpen", open);
        }

        private static void RequireDiffersFromVillage(string name, Color32[] painting)
        {
            RequireDiffers(name, painting, PlaceholderArt.PaintWall(), "Wall");
            RequireDiffers(name, painting, PlaceholderArt.PaintShopStall(), "ShopStall");
            RequireDiffers(name, painting, PlaceholderArt.PaintQuestBoard(), "QuestBoard");
            RequireDiffers(name, painting, PlaceholderArt.PaintFurnitureStall(), "FurnitureStall");
        }

        private static void RequireDiffers(string name, Color32[] painting, Color32[] other, string otherName)
        {
            if (PlaceholderFarming.AreSamePixels(painting, other))
            {
                throw Invalid("부스의 그림이 다른 그림과 같다: " + name + ", " + otherName);
            }
        }

        // V11. 마을에 부스가 정확히 하나다 (다른 지역에 없다는 것은 PlaceholderRegions.Validate 가 본다).
        // 주인은 닫힌 부스의 타일을 통째로 열린 그림과 맞바꾸므로, 그 타일이 놓이는 칸이 둘이면 둘 다 열린다.
        private static void ValidateBooth(PlaceholderRegions.RegionSpec[] specs)
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].Id != PlaceholderRegions.VillageId)
                {
                    continue;
                }

                int count = PlaceholderRegions.FindMarkerCells(specs[i], PlaceholderRegions.MarkerKind.FestivalBooth).Count;
                if (count != 1)
                {
                    throw Invalid("마을(" + specs[i].Id + ")의 축제 부스가 정확히 하나가 아니다: " + count);
                }

                return;
            }

            throw Invalid("마을의 지도가 없다: " + PlaceholderRegions.VillageId);
        }

        private static PlaceholderFarming.ItemSpec FindItem(PlaceholderFarming.ItemSpec[] items, string itemId)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Id == itemId)
                {
                    return items[i];
                }
            }

            return null;
        }

        private static InvalidOperationException Invalid(string problem)
        {
            return new InvalidOperationException("[Festival] " + problem);
        }

        // ------------------------------------------------------------------ 에셋

        private static ItemDefinition LoadItem(string itemId)
        {
            return LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + ItemAssetPrefix + itemId + AssetExtension);
        }

        private static void SetInts(SerializedProperty property, int[] values)
        {
            property.ClearArray();
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).intValue = values[i];
            }
        }

        private static void SetItems(SerializedProperty property, string[] itemIds, string owner)
        {
            property.ClearArray();
            property.arraySize = itemIds.Length;
            for (int i = 0; i < itemIds.Length; i++)
            {
                SetReference(property.GetArrayElementAtIndex(i), LoadItem(itemIds[i]), owner);
            }
        }

        private static SerializedProperty RequireProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }

        private static SerializedProperty RequireRelative(SerializedProperty parent, string propertyName)
        {
            SerializedProperty property = parent.FindPropertyRelative(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(parent.propertyPath + " 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }

        // 필드 타입과 맞지 않는 값은 예외 없이 비워진다. 들어갔는지 바로 확인한다.
        private static void SetReference(SerializedProperty property, Object value, string owner)
        {
            property.objectReferenceValue = value;
            if (property.objectReferenceValue != value)
            {
                throw new InvalidOperationException(
                    owner + " 의 " + property.propertyPath + " 에 값을 넣을 수 없다: " + value.name);
            }
        }

        // ------------------------------------------------------------------ 표의 타입

        /// <summary>축제의 표의 한 줄 (계절 하나).</summary>
        internal readonly struct FestivalSpec
        {
            internal FestivalSpec(
                string title, string[] entryIds, int[] rivalMin, int[] rivalMax, string[] prizeIds, int[] prizeCosts)
            {
                Title = title;
                EntryIds = entryIds;
                RivalMin = rivalMin;
                RivalMax = rivalMax;
                PrizeIds = prizeIds;
                PrizeCosts = prizeCosts;
            }

            /// <summary>창에 적히는 축제의 이름.</summary>
            internal string Title { get; }

            /// <summary>출품 목록의 아이템 id 들 (창의 칸의 순서).</summary>
            internal string[] EntryIds { get; }

            /// <summary>경쟁자의 가장 낮은 점수 (주민의 표의 순서).</summary>
            internal int[] RivalMin { get; }

            /// <summary>경쟁자의 가장 높은 점수 (주민의 표의 순서).</summary>
            internal int[] RivalMax { get; }

            /// <summary>가게의 가구의 id 들 (줄의 순서).</summary>
            internal string[] PrizeIds { get; }

            /// <summary>가게의 값 (표). 가구와 같은 순서.</summary>
            internal int[] PrizeCosts { get; }
        }
    }
}
