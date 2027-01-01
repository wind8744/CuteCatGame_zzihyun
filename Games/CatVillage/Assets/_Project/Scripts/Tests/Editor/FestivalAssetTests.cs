using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 축제의 에셋(축제의 설정, 축제 가구 여덟의 아이템과 그림, 부스의 타일과 마을의 부스, 표와 깃발의 그림)이 설계와 맞는지 확인한다.
    /// 값의 원본은 빌더의 표다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다. 설계의 표는 여기에 다시 적는다 (빌더의 표를 부르지 않는다).
    /// </summary>
    public sealed class FestivalAssetTests
    {
        private const string DataFolder = "Assets/_Project/Data";
        private const string SettingsAssetPath = DataFolder + "/SO_FestivalSettings_Main.asset";
        private const string CatalogAssetPath = DataFolder + "/SO_ItemCatalog_Main.asset";
        private const string DecorSettingsAssetPath = DataFolder + "/SO_DecorSettings_Main.asset";
        private const string CookingSettingsAssetPath = DataFolder + "/SO_CookingSettings_Main.asset";
        private const string AlmanacSettingsAssetPath = DataFolder + "/SO_AlmanacSettings_Main.asset";
        private const string WildSettingsAssetPath = DataFolder + "/SO_WildSettings_Main.asset";
        private const string PetSettingsAssetPath = DataFolder + "/SO_PetSettings_Main.asset";
        private const string SeasonSettingsAssetPath = DataFolder + "/SO_SeasonSettings_Main.asset";
        private const string ResidentAssetPrefix = DataFolder + "/SO_Resident_";
        private const string AssetExtension = ".asset";
        private const string RegionPrefabPrefix = "Assets/_Project/Prefabs/Environment/P_Region_";
        private const string PrefabExtension = ".prefab";
        private const string ItemIconsFolder = "Assets/_Project/Art/Sprites/Items";

        // Application.dataPath 아래의 그림 파일.
        private const string ItemIconFilesFolder = "_Project/Art/Sprites/Items";
        private const string TileSpriteFilesFolder = "_Project/Art/Sprites/Tiles";
        private const string PngExtension = ".png";
        private const string IconNamePrefix = "SPR_Icon_";
        private const string TileSpriteNamePrefix = "SPR_Tile_";
        private const string TileNamePrefix = "TILE_";
        private const string FurnitureTilePrefix = "Furniture";
        private const string TicketIconName = "SPR_Icon_Ticket";
        private const string FestivalIconName = "SPR_Icon_Festival";
        private const string ClosedTileName = "TILE_FestivalBoothClosed";
        private const string OpenTileName = "TILE_FestivalBoothOpen";
        private const string ClosedPictureName = "FestivalBoothClosed";
        private const string OpenPictureName = "FestivalBoothOpen";

        private const string SeedFieldName = "_seed";
        private const string WeatherSeedFieldName = "_weatherSeed";
        private const string ObstaclesPath = "Grid/Obstacles";
        private const string BoothPath = "Interactables/FestivalBooth";
        private const string FurnitureTitle = "Furniture";
        private const string BaseFurnitureId = "Chair";

        private const string VillageName = "Village";
        private const string FarmName = "Farm";
        private const string HomeName = "Home";
        private const string RanchName = "Ranch";
        private const string HomeLargeName = "HomeLarge";

        // 설계의 수 (명세 3.1–3.3, 3.6).
        private const int DayOfSeason = 20;
        private const int OpenMinute = 600;
        private const int CloseMinute = 1200;
        private const int DaysPerSeason = 28;
        private const int WakeMinute = 360;
        private const int BedtimeMinute = 1440;
        private const int ClockStepMinutes = 10;
        private const int Seed = 4471;
        private const int MaxTickets = 99;
        private const int RankCount = 4;
        private const int RivalCount = 3;
        private const int MaxTitleLength = 11;
        private const int PanelEntryCount = 6;
        private const int PanelPrizeCount = 2;
        private const int MinBestFirstPercent = 60;
        private const int FullPercent = 100;
        private const int CheapPrizeCost = 8;
        private const int DearPrizeCost = 16;

        private const int ItemCount = 62;

        // 카탈로그의 끝 여섯은 공방의 가공품 셋, 그것을 쓰는 요리 둘 (M11b), 집들이 깔개 (M10h) 다. 다른 가구 스물넷은 그 앞에서 끝난다.
        private const int TailCount = 6;
        private const int FurnitureCount = 25;
        private const int FestivalCount = 8;
        private const int FirstFestivalFurnitureIndex = 16;
        private const int ShopCount = 4;
        private const int BaseFurnitureCellCount = 8;
        private const int IconSize = 16;

        // 마을의 걷는 칸의 수. 빈 풀밭을 소품으로 채운 뒤(M10b S4h)에 잰 값이다. 부스는 원래 벽이던 칸이라 이 수가 부스와 상관없다.
        private const int VillageWalkableCount = 631;

        // 부스의 칸과 그 앞의 서는 칸. 칸 좌표는 빌더의 지도에서 왼쪽 아래를 (0, 0) 으로 센 값이다.
        private const int BoothCellX = 33;
        private const int BoothCellY = 17;
        private const int FrontCellY = 16;

        // 부스가 박힌 오른쪽 집: x 31~34, y 17~18.
        private const int HouseMinX = 31;
        private const int HouseMaxX = 34;
        private const int HouseMinY = 17;
        private const int HouseMaxY = 18;

        // PlayerController 와 같은 값: 막힌 칸을 탭했을 때 걸을 수 있는 칸을 찾는 최대 거리 (칸).
        private const int MaxSnapRadius = 4;

        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        [Test]
        public void Settings_DayAndHours_MatchDesign()
        {
            FestivalSettings settings = LoadSettings();

            Assert.AreEqual(DayOfSeason, settings.DayOfSeason, "계절 안의 날");
            Assert.AreEqual(OpenMinute, settings.OpenMinute, "여는 분");
            Assert.AreEqual(CloseMinute, settings.CloseMinute, "닫는 분");

            // 계절 안의 날이고, 깨어 있는 하루 안이고, 시계의 걸음에 맞는다.
            Assert.GreaterOrEqual(settings.DayOfSeason, 1, "계절 안의 날");
            Assert.LessOrEqual(settings.DayOfSeason, DaysPerSeason, "계절 안의 날");
            Assert.GreaterOrEqual(settings.OpenMinute, WakeMinute, "여는 분");
            Assert.Less(settings.OpenMinute, settings.CloseMinute, "여는 분이 닫는 분보다 앞이다");
            Assert.LessOrEqual(settings.CloseMinute, BedtimeMinute, "닫는 분");
            Assert.AreEqual(0, settings.OpenMinute % ClockStepMinutes, "여는 분이 시계의 걸음의 배수다");
            Assert.AreEqual(0, settings.CloseMinute % ClockStepMinutes, "닫는 분이 시계의 걸음의 배수다");
        }

        [Test]
        public void Settings_SeedAndTickets_MatchDesign()
        {
            FestivalSettings settings = LoadSettings();
            int[] rankTickets = { 12, 9, 7, 5 };

            // 다른 주사위와 씨앗이 같으면 같은 날 같은 눈이 나온다.
            Assert.AreEqual(Seed, settings.Seed, "씨앗");
            Assert.AreNotEqual(ReadInt(WildSettingsAssetPath, SeedFieldName), settings.Seed, "낚시·채집의 씨앗과 같다");
            Assert.AreNotEqual(ReadInt(PetSettingsAssetPath, SeedFieldName), settings.Seed, "애완동물의 씨앗과 같다");
            Assert.AreNotEqual(ReadInt(SeasonSettingsAssetPath, WeatherSeedFieldName), settings.Seed, "날씨의 씨앗과 같다");

            Assert.AreEqual(MaxTickets, settings.MaxTickets, "표의 상한");
            Assert.AreEqual(RankCount, rankTickets.Length, "전제: 등수의 수");
            for (int rank = 1; rank <= RankCount; rank++)
            {
                Assert.AreEqual(rankTickets[rank - 1], settings.GetRankTickets(rank), Text(rank) + "등의 표");
            }
        }

        [Test]
        public void Settings_RivalNames_AreResidentIdsInOrder()
        {
            FestivalSettings settings = LoadSettings();
            AlmanacSettings almanac = LoadAsset<AlmanacSettings>(AlmanacSettingsAssetPath);
            string[] names = RivalNames();

            // 경쟁자는 주민 셋이다. 이름은 주민의 id 이고 순서는 주민의 표의 순서다 (도감의 주민의 칸이 그 순서다).
            Assert.AreEqual(RivalCount, settings.RivalCount, "경쟁자의 수");
            Assert.AreEqual(RivalCount, almanac.ResidentCount, "전제: 주민의 수");
            for (int i = 0; i < RivalCount; i++)
            {
                var resident = LoadAsset<ResidentDefinition>(ResidentAssetPrefix + names[i] + AssetExtension);
                Assert.AreEqual(names[i], settings.GetRivalName(i), Text(i) + "번째 경쟁자의 이름");
                Assert.AreEqual(resident.Id, settings.GetRivalName(i), Text(i) + "번째 경쟁자의 이름이 주민의 id 가 아니다");
                Assert.AreEqual(almanac.GetResident(i).Id, settings.GetRivalName(i), Text(i) + "번째 경쟁자가 주민의 표의 순서가 아니다");
            }
        }

        [Test]
        public void Settings_Festivals_AreFourInSeasonOrderWithTitles()
        {
            FestivalSettings settings = LoadSettings();
            string[] titles = Titles();

            Assert.AreEqual(GameCalendar.SeasonCount, settings.FestivalCount, "축제의 수");
            Assert.AreEqual(GameCalendar.SeasonCount, titles.Length, "전제: 제목의 수");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                string title = festival.Title;
                Assert.AreEqual(titles[season], title, (Season)season + " 의 제목");
                Assert.IsTrue(seen.Add(title), "제목이 겹친다: " + title);
                Assert.LessOrEqual(title.Length, MaxTitleLength, "제목이 창의 상자보다 길다: " + title);
                foreach (char c in title)
                {
                    Assert.IsTrue(c >= FirstPrintableAscii && c <= LastPrintableAscii, "제목에 영어 글자가 아닌 글자가 있다: " + title);
                }
            }

            // 계절의 번호 밖에는 축제가 없다.
            Assert.IsTrue(settings.GetFestival((Season)(-1)) == null, "계절 -1");
            Assert.IsTrue(settings.GetFestival((Season)GameCalendar.SeasonCount) == null, "계절의 번호 밖");
        }

        [Test]
        public void Settings_Entries_MatchDesignTable()
        {
            FestivalSettings settings = LoadSettings();
            string[][] ids = EntryIds();
            int[] counts = { 6, 5, 6, 6 };

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.AreEqual(counts[season], ids[season].Length, "전제: " + (Season)season + " 의 출품 목록의 수");
                Assert.AreEqual(counts[season], festival.EntryCount, (Season)season + " 의 출품 목록의 수");
                for (int entry = 0; entry < festival.EntryCount; entry++)
                {
                    ItemDefinition item = festival.GetEntry(entry);
                    Assert.IsTrue(item != null, (Season)season + " 의 칸이 비어 있다: " + Text(entry));
                    Assert.AreEqual(ids[season][entry], item.Id, (Season)season + " 의 칸 " + Text(entry));
                }
            }
        }

        [Test]
        public void Settings_Entries_AreProduceWithAscendingSellPrices()
        {
            FestivalSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            int[][] scores = EntryScores();

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.AreEqual(scores[season].Length, festival.EntryCount, "전제: " + (Season)season + " 의 출품 목록의 수");
                int previous = 0;
                for (int entry = 0; entry < festival.EntryCount; entry++)
                {
                    ItemDefinition item = festival.GetEntry(entry);
                    Assert.IsTrue(item != null, (Season)season + " 의 칸이 비어 있다: " + Text(entry));
                    Assert.IsTrue(catalog.TryGetItem(item.Id, out ItemDefinition found), "카탈로그에 없다: " + item.Id);
                    Assert.AreSame(found, item, item.Id + " 가 카탈로그의 에셋이 아니다");

                    // 출하 상자가 가져가는 종류이고, 점수는 그 물건의 파는 값이다.
                    Assert.AreEqual(ItemKind.Produce, item.Kind, item.Id + " 의 종류");
                    Assert.GreaterOrEqual(item.SellPrice, 1, item.Id + " 의 파는 값");
                    Assert.AreEqual(scores[season][entry], item.SellPrice, item.Id + " 의 점수");
                    Assert.GreaterOrEqual(item.SellPrice, previous, (Season)season + " 의 칸이 점수의 오름차순이 아니다: " + item.Id);
                    previous = item.SellPrice;
                }
            }
        }

        [Test]
        public void Settings_Entries_FitPanelAndAreDistinct()
        {
            FestivalSettings settings = LoadSettings();

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.GreaterOrEqual(festival.EntryCount, 1, (Season)season + " 의 출품 목록이 비어 있다");
                Assert.LessOrEqual(festival.EntryCount, PanelEntryCount, (Season)season + " 의 출품 목록이 창의 칸보다 많다");

                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int entry = 0; entry < festival.EntryCount; entry++)
                {
                    ItemDefinition item = festival.GetEntry(entry);
                    Assert.IsTrue(item != null, (Season)season + " 의 칸이 비어 있다: " + Text(entry));
                    Assert.IsTrue(seen.Add(item.Id), (Season)season + " 의 출품 목록 안에서 겹친다: " + item.Id);
                }
            }
        }

        [Test]
        public void Settings_RivalRanges_MatchDesignTable()
        {
            FestivalSettings settings = LoadSettings();
            int[][] min = RivalMin();
            int[][] max = RivalMax();

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                for (int rival = 0; rival < RivalCount; rival++)
                {
                    string label = (Season)season + " 의 " + settings.GetRivalName(rival);
                    Assert.AreEqual(min[season][rival], festival.GetRivalMin(rival), label + " 의 가장 낮은 점수");
                    Assert.AreEqual(max[season][rival], festival.GetRivalMax(rival), label + " 의 가장 높은 점수");
                    Assert.GreaterOrEqual(festival.GetRivalMin(rival), 1, label + " 의 가장 낮은 점수");
                    Assert.LessOrEqual(festival.GetRivalMin(rival), festival.GetRivalMax(rival), label + " 의 범위가 뒤집혔다");
                }
            }
        }

        [Test]
        public void Settings_CheapestEntry_CanNeverBeFirst()
        {
            FestivalSettings settings = LoadSettings();

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.GreaterOrEqual(festival.EntryCount, 1, "전제: " + (Season)season + " 의 출품 목록");
                int cheapest = int.MaxValue;
                for (int entry = 0; entry < festival.EntryCount; entry++)
                {
                    cheapest = Mathf.Min(cheapest, festival.GetEntry(entry).SellPrice);
                }

                // 어느 주사위에서도 그 경쟁자가 엄밀히 높다 (동점은 플레이어의 편이라 min 이 같으면 안 된다).
                int beaters = 0;
                for (int rival = 0; rival < settings.RivalCount; rival++)
                {
                    if (festival.GetRivalMin(rival) > cheapest)
                    {
                        beaters++;
                    }
                }

                Assert.GreaterOrEqual(beaters, 1, (Season)season + " 의 가장 싼 출품물(" + Text(cheapest) + ")이 1등이 될 수 있다");
            }
        }

        [Test]
        public void Settings_BestEntry_IsFirstAtLeastSixtyPercent()
        {
            FestivalSettings settings = LoadSettings();
            bool[] isAlwaysFirst = { true, false, false, true };

            Assert.AreEqual(RivalCount, settings.RivalCount, "전제: 경쟁자의 수");
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                int best = 0;
                for (int entry = 0; entry < festival.EntryCount; entry++)
                {
                    best = Mathf.Max(best, festival.GetEntry(entry).SellPrice);
                }

                // 세 주사위의 모든 눈을 돈다. 1등 = 나보다 엄밀히 높은 경쟁자가 없다.
                long first = 0;
                long all = 0;
                for (int a = festival.GetRivalMin(0); a <= festival.GetRivalMax(0); a++)
                {
                    for (int b = festival.GetRivalMin(1); b <= festival.GetRivalMax(1); b++)
                    {
                        for (int c = festival.GetRivalMin(2); c <= festival.GetRivalMax(2); c++)
                        {
                            all++;
                            if (a <= best && b <= best && c <= best)
                            {
                                first++;
                            }
                        }
                    }
                }

                Assert.Greater(all, 0, "전제: " + (Season)season + " 의 주사위의 경우의 수");
                Assert.GreaterOrEqual(
                    first * FullPercent, MinBestFirstPercent * all,
                    (Season)season + " 의 가장 좋은 출품물의 1등 비율이 낮다: " + Text(first) + " / " + Text(all));
                Assert.AreEqual(isAlwaysFirst[season], first == all, (Season)season + " 의 가장 좋은 출품물이 늘 1등인가");
            }
        }

        [Test]
        public void Settings_Prizes_MatchDesignTable()
        {
            FestivalSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();
            string[] ids = FestivalFurnitureIds();
            int[] costs = { CheapPrizeCost, DearPrizeCost };

            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.AreEqual(PanelPrizeCount, festival.PrizeCount, (Season)season + " 의 가게의 줄의 수");
                for (int row = 0; row < PanelPrizeCount; row++)
                {
                    string id = ids[season * PanelPrizeCount + row];
                    ItemDefinition prize = festival.GetPrize(row);
                    Assert.IsTrue(prize != null, (Season)season + " 의 가게의 줄이 비어 있다: " + Text(row));
                    Assert.AreEqual(id, prize.Id, (Season)season + " 의 가게의 줄 " + Text(row));
                    Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition found), "카탈로그에 없다: " + id);
                    Assert.AreSame(found, prize, id + " 가 카탈로그의 에셋이 아니다");
                    Assert.AreEqual(costs[row], festival.GetPrizeCost(row), id + " 의 값");
                }
            }
        }

        [Test]
        public void Settings_Prizes_UseEveryFestivalFurnitureOnce()
        {
            FestivalSettings settings = LoadSettings();
            ItemCatalog catalog = LoadCatalog();

            // 카탈로그에 이어서 놓인 가구 스물넷의 끝 여덟이 축제 가구다 (그 뒤는 공방의 가공품 셋, 그 요리 둘, 집들이 깔개다).
            Assert.AreEqual(ItemCount, catalog.ItemCount, "전제: 카탈로그의 아이템 수");
            var remaining = new HashSet<string>(StringComparer.Ordinal);
            for (int i = ItemCount - TailCount - FestivalCount; i < ItemCount - TailCount; i++)
            {
                remaining.Add(catalog.GetItem(i).Id);
            }

            Assert.AreEqual(FestivalCount, remaining.Count, "전제: 축제 가구의 수");
            int rows = 0;
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                for (int row = 0; row < festival.PrizeCount; row++)
                {
                    string id = festival.GetPrize(row).Id;
                    Assert.IsTrue(remaining.Remove(id), "가게의 줄이 축제 가구가 아니거나 두 번 쓰인다: " + id);
                    rows++;
                }
            }

            Assert.AreEqual(FestivalCount, rows, "네 축제의 가게의 줄의 수");
            Assert.IsEmpty(remaining, "어느 축제도 팔지 않는 축제 가구가 있다");
        }

        [Test]
        public void Settings_PrizeCosts_AreReachableByRankTickets()
        {
            FestivalSettings settings = LoadSettings();
            int first = settings.GetRankTickets(1);
            int last = settings.GetRankTickets(RankCount);

            Assert.Greater(first, last, "전제: 1등의 표가 꼴찌의 표보다 많다");
            Assert.GreaterOrEqual(last, 1, "전제: 꼴찌도 표를 받는다");
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.AreEqual(PanelPrizeCount, festival.PrizeCount, "전제: " + (Season)season + " 의 가게의 줄의 수");
                for (int row = 0; row < festival.PrizeCount; row++)
                {
                    Assert.GreaterOrEqual(festival.GetPrizeCost(row), 1, (Season)season + " 의 값 " + Text(row));
                    Assert.LessOrEqual(festival.GetPrizeCost(row), settings.MaxTickets, (Season)season + " 의 값 " + Text(row));
                }

                // 1등 한 번이면 싼 것 하나, 1등 한 번과 참가 한 번이면 비싼 것 하나.
                Assert.LessOrEqual(festival.GetPrizeCost(0), first, (Season)season + " 의 싼 값");
                Assert.LessOrEqual(festival.GetPrizeCost(PanelPrizeCount - 1), first + last, (Season)season + " 의 비싼 값");
                Assert.LessOrEqual(festival.GetPrizeCost(0), festival.GetPrizeCost(PanelPrizeCount - 1), (Season)season + " 의 값의 순서");
            }
        }

        [Test]
        public void Settings_OutOfRangeGetters_ReturnNullOrZero()
        {
            FestivalSettings settings = LoadSettings();

            // 이 두 타입은 범위 밖에서 던지지 않는다 (주인이 창의 칸 수와 설정의 줄 수 가운데 작은 쪽으로 돈다).
            for (int season = 0; season < GameCalendar.SeasonCount; season++)
            {
                FestivalDefinition festival = RequireFestival(settings, (Season)season);
                Assert.IsTrue(festival.GetEntry(-1) == null, (Season)season + " 의 칸 -1");
                Assert.IsTrue(festival.GetEntry(festival.EntryCount) == null, (Season)season + " 의 칸의 수와 같은 번호");
                Assert.IsTrue(festival.GetEntry(99) == null, (Season)season + " 의 칸 99");
                Assert.IsTrue(festival.GetPrize(-1) == null, (Season)season + " 의 줄 -1");
                Assert.IsTrue(festival.GetPrize(PanelPrizeCount) == null, (Season)season + " 의 줄 2");
                Assert.AreEqual(0, festival.GetRivalMin(-1), (Season)season + " 의 경쟁자 -1 의 가장 낮은 점수");
                Assert.AreEqual(0, festival.GetRivalMin(RivalCount), (Season)season + " 의 경쟁자 3 의 가장 낮은 점수");
                Assert.AreEqual(0, festival.GetRivalMax(-1), (Season)season + " 의 경쟁자 -1 의 가장 높은 점수");
                Assert.AreEqual(0, festival.GetRivalMax(RivalCount), (Season)season + " 의 경쟁자 3 의 가장 높은 점수");
                Assert.AreEqual(0, festival.GetPrizeCost(-1), (Season)season + " 의 줄 -1 의 값");
                Assert.AreEqual(0, festival.GetPrizeCost(PanelPrizeCount), (Season)season + " 의 줄 2 의 값");
            }

            Assert.IsTrue(settings.GetRivalName(-1) == null, "경쟁자 -1 의 이름");
            Assert.IsTrue(settings.GetRivalName(RivalCount) == null, "경쟁자 3 의 이름");
            Assert.AreEqual(0, settings.GetRankTickets(0), "0등의 표");
            Assert.AreEqual(0, settings.GetRankTickets(RankCount + 1), "5등의 표");
            Assert.AreEqual(0, settings.GetRankTickets(-1), "-1등의 표");
        }

        [Test]
        public void Settings_TilesAndIcon_AreAssigned()
        {
            FestivalSettings settings = LoadSettings();

            Assert.IsTrue(settings.ClosedTile != null, "닫힌 부스의 타일이 없다");
            Assert.IsTrue(settings.OpenTile != null, "열린 부스의 타일이 없다");
            Assert.AreEqual(ClosedTileName, settings.ClosedTile.name, "닫힌 부스의 타일");
            Assert.AreEqual(OpenTileName, settings.OpenTile.name, "열린 부스의 타일");
            Assert.AreNotSame(settings.ClosedTile, settings.OpenTile, "닫힌 타일과 열린 타일이 같은 에셋이다");
            Assert.IsTrue(settings.TicketIcon != null, "표의 그림이 없다");
            Assert.AreEqual(TicketIconName, settings.TicketIcon.name, "표의 그림");
        }

        [Test]
        public void Catalog_FestivalFurniture_AreLastEightWithKindStackAndZeroPrices()
        {
            ItemCatalog catalog = LoadCatalog();
            string[] ids = FestivalFurnitureIds();

            Assert.AreEqual(ItemCount, catalog.ItemCount, "카탈로그의 아이템 수");
            Assert.AreEqual(FestivalCount, ids.Length, "전제: 축제 가구의 수");
            Assert.IsTrue(catalog.TryGetItem(BaseFurnitureId, out ItemDefinition baseFurniture), "카탈로그에 없다: " + BaseFurnitureId);
            for (int i = 0; i < FestivalCount; i++)
            {
                string id = ids[i];
                ItemDefinition item = catalog.GetItem(ItemCount - TailCount - FestivalCount + i);
                Assert.IsTrue(item != null, "카탈로그의 자리가 비어 있다: " + id);
                Assert.AreEqual(id, item.Id, "카탈로그의 끝의 순서: " + Text(i));
                Assert.AreEqual(ItemKind.Furniture, item.Kind, id + " 의 종류");
                Assert.AreEqual(baseFurniture.MaxStack, item.MaxStack, id + " 의 최대 묶음이 다른 가구와 다르다");
                Assert.AreEqual(0, item.StartingCount, id + " 의 시작 수량");

                // 표로만 얻는다: 씨앗 가게에도 없고, 출하해도 재화가 되지 않는다.
                Assert.AreEqual(0, item.BuyPrice, id + " 의 사는 값");
                Assert.AreEqual(0, item.SellPrice, id + " 의 파는 값");
                Assert.AreEqual(0, catalog.GetSellPrice(id), id + " 의 파는 값 (카탈로그)");
                Assert.IsTrue(item.Crop == null, id + " 가 작물을 가리킨다");
                Assert.IsTrue(item.Icon != null, id + " 에 아이콘이 없다");
                Assert.AreEqual(IconNamePrefix + id, item.Icon.name, id + " 의 아이콘의 이름");
            }
        }

        [Test]
        public void Decor_FestivalFurniture_ArePlaceableBlockedAndNotSold()
        {
            DecorSettings decor = LoadAsset<DecorSettings>(DecorSettingsAssetPath);
            string[] ids = FestivalFurnitureIds();
            var festivalIds = new HashSet<string>(ids, StringComparer.Ordinal);

            Assert.AreEqual(FurnitureCount, decor.FurnitureCount, "가구의 수");
            for (int i = 0; i < FestivalCount; i++)
            {
                string id = ids[i];
                int index = decor.IndexOf(id);
                Assert.AreEqual(FirstFestivalFurnitureIndex + i, index, id + " 의 번호");
                Assert.AreEqual(id, decor.GetFurniture(index).Id, id + " 의 번호의 아이템");
                Assert.AreEqual(DecorLayout.BlockingItem, decor.GetPlacement(id), id + " 의 놓임");
                Assert.IsTrue(decor.GetTile(index) != null, id + " 에 타일이 없다");
                Assert.AreEqual(TileNamePrefix + FurnitureTilePrefix + id, decor.GetTile(index).name, id + " 의 타일의 이름");
                Assert.IsFalse(decor.IsWalkable(index), id + " 를 밟을 수 있다");
                Assert.AreEqual(0, decor.GetPrice(index), id + " 의 가게 값");
            }

            // 가구 진열대의 줄은 그대로 넷이고 축제 가구는 어느 줄에도 없다.
            Assert.AreEqual(ShopCount, decor.ShopCount, "가게의 줄");
            for (int row = 0; row < ShopCount; row++)
            {
                string id = decor.GetFurniture(decor.GetShopFurniture(row)).Id;
                Assert.IsFalse(festivalIds.Contains(id), "가구 진열대의 줄에 축제 가구가 있다: " + id);
            }
        }

        [Test]
        public void Decor_FestivalFurniture_HaveNoRecipe()
        {
            DecorSettings decor = LoadAsset<DecorSettings>(DecorSettingsAssetPath);
            CookingSettings cooking = LoadAsset<CookingSettings>(CookingSettingsAssetPath);
            var festivalIds = new HashSet<string>(FestivalFurnitureIds(), StringComparer.Ordinal);

            int recipes = 0;
            for (int i = 0; i < decor.RecipeCount; i++)
            {
                AssertRecipeHasNone(decor.GetRecipe(i), festivalIds);
                recipes++;
            }

            for (int i = 0; i < cooking.RecipeCount; i++)
            {
                AssertRecipeHasNone(cooking.GetRecipe(i), festivalIds);
                recipes++;
            }

            // 하나도 안 돌고 통과하지 않게 센다.
            Assert.Greater(recipes, 0, "본 레시피가 없다");
        }

        [Test]
        public void Almanac_FestivalFurniture_AreInNoCategory()
        {
            AlmanacSettings almanac = LoadAsset<AlmanacSettings>(AlmanacSettingsAssetPath);
            var festivalIds = new HashSet<string>(FestivalFurnitureIds(), StringComparer.Ordinal);

            // 축제를 놓쳐도 도감을 채울 수 있다: 축제 가구는 어느 분류의 칸도, 기념 가구도 아니다.
            int furnitureCells = -1;
            int cells = 0;
            for (int i = 0; i < almanac.CategoryCount; i++)
            {
                AlmanacCategory category = almanac.GetCategory(i);
                for (int cell = 0; cell < category.ItemCount; cell++)
                {
                    string id = category.GetItem(cell).Id;
                    Assert.IsFalse(festivalIds.Contains(id), category.Title + " 분류의 칸에 축제 가구가 있다: " + id);
                    cells++;
                }

                if (category.Trophy != null)
                {
                    Assert.IsFalse(festivalIds.Contains(category.Trophy.Id), category.Title + " 분류의 기념 가구가 축제 가구다");
                }

                if (category.Title == FurnitureTitle)
                {
                    furnitureCells = category.ItemCount;
                }
            }

            Assert.Greater(cells, 0, "본 칸이 없다");
            Assert.AreEqual(BaseFurnitureCellCount, furnitureCells, FurnitureTitle + " 분류의 칸의 수");
        }

        [Test]
        public void Art_FestivalFurniturePictures_DifferFromAllFurniture()
        {
            DecorSettings decor = LoadAsset<DecorSettings>(DecorSettingsAssetPath);
            var festivalIds = new HashSet<string>(FestivalFurnitureIds(), StringComparer.Ordinal);

            // 같은 픽셀과 같은 임포트 설정이면 PNG 의 바이트가 같다. 같은 그림이 둘이면 가방과 집에서 구분할 수 없다.
            Assert.AreEqual(FurnitureCount, decor.FurnitureCount, "전제: 가구의 수");
            var tiles = new Dictionary<string, string>(StringComparer.Ordinal);
            var icons = new Dictionary<string, string>(StringComparer.Ordinal);
            int festivalSeen = 0;
            for (int i = 0; i < decor.FurnitureCount; i++)
            {
                string id = decor.GetFurniture(i).Id;
                // 그림의 자리는 에셋이 안다: 기본 가구는 화풍 그림, 기념 가구와 축제 가구는 임시 그림이다 (M10h).
                var tileAsset = decor.GetTile(i) as Tile;
                Assert.IsTrue(tileAsset != null, id + " 에 타일이 없다");
                string tile = Convert.ToBase64String(File.ReadAllBytes(FurnitureArtAssetTests.TilePicturePath(tileAsset.sprite)));
                Assert.IsFalse(tiles.TryGetValue(tile, out string sameTile), "가구의 타일 둘이 같다: " + sameTile + ", " + id);
                tiles.Add(tile, id);

                string icon = ReadSpriteFile(decor.GetFurniture(i).Icon, id + " 의 아이콘");
                Assert.IsFalse(icons.TryGetValue(icon, out string sameIcon), "가구의 아이콘 둘이 같다: " + sameIcon + ", " + id);
                icons.Add(icon, id);

                festivalSeen += festivalIds.Contains(id) ? 1 : 0;
            }

            Assert.AreEqual(FestivalCount, festivalSeen, "본 축제 가구의 수");
            Assert.AreEqual(FurnitureCount, tiles.Count, "서로 다른 타일의 수");
            Assert.AreEqual(FurnitureCount, icons.Count, "서로 다른 아이콘의 수");
        }

        [Test]
        public void Art_BoothTiles_DifferFromEachOtherAndNeighbours()
        {
            // 부스는 집의 벽에 박혀 있고 마을에는 다른 시설 셋이 있다. 닫힌 그림도 열린 그림도 그것들로 보이지 않는다.
            string[] names = { ClosedPictureName, OpenPictureName, "Wall", "ShopStall", "QuestBoard", "FurnitureStall" };
            var seen = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string name in names)
            {
                string content = ReadFile(TileSpriteFilesFolder + "/" + TileSpriteNamePrefix + name + PngExtension);
                Assert.IsFalse(seen.TryGetValue(content, out string same), "타일의 그림 둘이 같다: " + same + ", " + name);
                seen.Add(content, name);
            }

            Assert.AreEqual(names.Length, seen.Count, "서로 다른 그림의 수");
        }

        [Test]
        public void Art_TicketAndFlagIcons_ExistAndDiffer()
        {
            string[] names = { TicketIconName, FestivalIconName };
            var contents = new List<string>();
            foreach (string name in names)
            {
                var sprite = LoadAsset<Sprite>(ItemIconsFolder + "/" + name + PngExtension);
                Assert.AreEqual(name, sprite.name, "그림의 이름");
                Assert.AreEqual(IconSize, Mathf.RoundToInt(sprite.rect.width), name + " 의 너비");
                Assert.AreEqual(IconSize, Mathf.RoundToInt(sprite.rect.height), name + " 의 높이");
                contents.Add(ReadFile(ItemIconFilesFolder + "/" + name + PngExtension));
            }

            Assert.AreNotEqual(contents[0], contents[1], "표의 그림과 깃발의 그림이 같다");
        }

        [Test]
        public void Village_FestivalBooth_IsBlockedInteractableAtDesignCell()
        {
            Vector2Int boothCell = BoothCell();

            Region village = InstantiateRegionPrefab(VillageName);
            try
            {
                Transform booth = village.transform.Find(BoothPath);
                Assert.IsTrue(booth != null, "오브젝트가 없다: " + BoothPath);
                Assert.IsTrue(booth.GetComponent<FestivalBooth>() != null, "축제 부스의 컴포넌트가 없다");
                Assert.AreEqual(boothCell, village.WorldToCell(booth.position), "축제 부스의 칸");

                // 프리팹에는 닫힌 그림이 놓인다. 열린 그림은 주인이 열린 동안만 바꿔 놓는다.
                Assert.AreEqual(ClosedTileName, ObstacleTileNameAt(village, boothCell), "축제 부스의 칸의 장애물 타일");
                Assert.IsFalse(village.WalkGrid.IsWalkable(boothCell), "축제 부스의 칸을 걸을 수 있다");
                Assert.IsTrue(village.TryGetInteractableAt(boothCell, out Interactable found), "축제 부스의 칸에 상호작용 대상이 없다");
                Assert.AreSame(booth.GetComponent<FestivalBooth>(), found, "축제 부스의 칸에 있는 것이 그 부스가 아니다");
            }
            finally
            {
                Object.DestroyImmediate(village.gameObject);
            }
        }

        [Test]
        public void Village_BoothFront_IsWalkableAndUniqueNearest()
        {
            Vector2Int boothCell = BoothCell();
            var frontCell = new Vector2Int(BoothCellX, FrontCellY);
            Vector2Int[] starts = { new Vector2Int(7, 2), new Vector2Int(37, 10), new Vector2Int(33, 2) };

            Region village = InstantiateRegionPrefab(VillageName);
            try
            {
                Assert.IsTrue(village.WalkGrid.IsWalkable(frontCell), "부스의 앞 칸을 걸을 수 없다");

                // 어디에 서 있든 부스를 탭하면 앞 칸으로 간다 (탭한 칸에서 가장 가까운 걷는 칸이 하나뿐이다).
                foreach (Vector2Int start in starts)
                {
                    Assert.IsTrue(village.WalkGrid.IsWalkable(start), "전제: 출발 칸을 걸을 수 있다: " + start);
                    Assert.IsTrue(
                        GridPathfinder.TryFindNearestWalkable(village.WalkGrid, boothCell, start, MaxSnapRadius, out Vector2Int standing),
                        "부스 옆에 설 수 있는 칸이 없다: " + start);
                    Assert.AreEqual(frontCell, standing, "부스를 탭했을 때 서는 칸 (출발 " + start + ")");

                    var path = new List<Vector2Int>();
                    Assert.IsTrue(
                        new GridPathfinder().TryFindPath(village.WalkGrid, start, frontCell, path), "부스 앞까지 길이 없다: " + start);
                }
            }
            finally
            {
                Object.DestroyImmediate(village.gameObject);
            }
        }

        [Test]
        public void Regions_FestivalBooth_ExistsOnlyInVillage()
        {
            string[] prefabNames = { VillageName, FarmName, HomeName, RanchName, HomeLargeName };
            int[] boothCounts = { 1, 0, 0, 0, 0 };

            for (int i = 0; i < prefabNames.Length; i++)
            {
                Region region = InstantiateRegionPrefab(prefabNames[i]);
                try
                {
                    Assert.AreEqual(
                        boothCounts[i], region.GetComponentsInChildren<FestivalBooth>(true).Length, prefabNames[i] + " 의 축제 부스 수");

                    // 주인은 닫힌 타일을 그 지역에서 통째로 열린 타일과 맞바꾼다 (Region.SwapTerrainTile 은 그 타일의 모든 칸을 바꾼다).
                    // 그래서 닫힌 타일은 부스의 한 칸에만 놓이고, 열린 타일은 어느 프리팹에도 놓여 있지 않다 (닫을 때 되바꾸면 그 칸까지 닫힌다).
                    Assert.AreEqual(
                        boothCounts[i], CountTiles(region, ClosedTileName), prefabNames[i] + " 에 놓인 닫힌 부스의 타일의 수");
                    Assert.AreEqual(0, CountTiles(region, OpenTileName), prefabNames[i] + " 에 열린 부스의 타일이 놓여 있다");
                }
                finally
                {
                    Object.DestroyImmediate(region.gameObject);
                }
            }
        }

        [Test]
        public void Village_WalkableCells_AreSameCountAsBeforeBooth()
        {
            Region village = InstantiateRegionPrefab(VillageName);
            try
            {
                WalkGrid grid = village.WalkGrid;
                int walkable = 0;
                for (int i = 0; i < grid.CellCount; i++)
                {
                    walkable += grid.IsWalkable(grid.FromIndex(i)) ? 1 : 0;
                }

                // 부스는 원래 벽이던 칸이다. 걷는 칸이 하나도 늘거나 줄지 않는다.
                Assert.AreEqual(VillageWalkableCount, walkable, "마을의 걷는 칸의 수");
                for (int y = HouseMinY; y <= HouseMaxY; y++)
                {
                    for (int x = HouseMinX; x <= HouseMaxX; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        Assert.IsFalse(grid.IsWalkable(cell), "오른쪽 집의 칸을 걸을 수 있다: " + cell);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(village.gameObject);
            }
        }

        // 축제의 제목 (명세 3.2절). 계절의 순서다.
        private static string[] Titles()
        {
            return new[] { "Sprout Fair", "Fish Fair", "Acorn Fair", "Snow Feast" };
        }

        // 경쟁자의 이름 (주민의 표의 순서).
        private static string[] RivalNames()
        {
            return new[] { "Mochi", "Nabi", "Kkami" };
        }

        // 출품 목록 (명세 3.2절). 계절의 순서, 칸의 순서다.
        private static string[][] EntryIds()
        {
            return new[]
            {
                new[] { "Catnip", "Radish", "Carrot", "Tomato", "Pumpkin", "Cabbage" },
                new[] { "Minnow", "Smelt", "Carp", "Trout", "Catfish" },
                new[] { "Dandelion", "Clover", "Pinecone", "Acorn", "Berry", "Mushroom" },
                new[] { "HotPot", "CatnipCookie", "Pudding", "CheeseOmelet", "CarrotCake", "EggSalad" },
            };
        }

        // 출품물의 점수 (그 아이템의 파는 값). EntryIds 와 같은 자리다.
        private static int[][] EntryScores()
        {
            return new[]
            {
                new[] { 25, 35, 60, 100, 130, 170 },
                new[] { 3, 4, 7, 8, 9 },
                new[] { 8, 10, 10, 12, 15, 18 },
                new[] { 80, 120, 165, 315, 345, 360 },
            };
        }

        // 경쟁자의 가장 낮은 점수 (명세 3.2절). 계절의 순서, 주민의 순서다.
        private static int[][] RivalMin()
        {
            return new[]
            {
                new[] { 20, 15, 30 },
                new[] { 2, 3, 5 },
                new[] { 6, 10, 8 },
                new[] { 90, 40, 60 },
            };
        }

        // 경쟁자의 가장 높은 점수. RivalMin 과 같은 자리다.
        private static int[][] RivalMax()
        {
            return new[]
            {
                new[] { 70, 55, 80 },
                new[] { 6, 8, 10 },
                new[] { 14, 20, 16 },
                new[] { 200, 130, 160 },
            };
        }

        // 축제 가구 여덟 (명세 3.6절). 계절의 순서로 둘씩 (싼 것, 비싼 것). 카탈로그와 가구의 표의 끝 여덟의 순서다.
        private static string[] FestivalFurnitureIds()
        {
            return new[]
            {
                "TulipVase", "FlowerArch", "ShellChime", "FishFlag", "AcornBasket", "LeafLamp", "IceLantern", "SnowCat",
            };
        }

        private static Vector2Int BoothCell()
        {
            return new Vector2Int(BoothCellX, BoothCellY);
        }

        private static void AssertRecipeHasNone(RecipeDefinition recipe, HashSet<string> itemIds)
        {
            Assert.IsTrue(recipe != null, "레시피의 자리가 비어 있다");
            Assert.IsTrue(recipe.Result != null, "레시피에 결과가 없다: " + recipe.name);
            Assert.IsFalse(itemIds.Contains(recipe.Result.Id), "축제 가구를 만드는 레시피가 있다: " + recipe.name);
            for (int line = 0; line < recipe.IngredientCount; line++)
            {
                Assert.IsFalse(itemIds.Contains(recipe.GetIngredient(line).Id), "축제 가구가 재료인 레시피가 있다: " + recipe.name);
            }
        }

        // 그 지역의 모든 타일 층에서 그 이름의 타일이 놓인 칸의 수.
        private static int CountTiles(Region region, string tileName)
        {
            int count = 0;
            foreach (Tilemap tilemap in region.GetComponentsInChildren<Tilemap>(true))
            {
                tilemap.CompressBounds();
                foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
                {
                    TileBase tile = tilemap.GetTile(position);
                    if (tile != null && tile.name == tileName)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private static string ObstacleTileNameAt(Region region, Vector2Int cell)
        {
            Transform child = region.transform.Find(ObstaclesPath);
            Assert.IsTrue(child != null, region.name + " 에 오브젝트가 없다: " + ObstaclesPath);
            Tilemap obstacles = child.GetComponent<Tilemap>();
            Assert.IsTrue(obstacles != null, region.name + " 의 " + ObstaclesPath + " 에 Tilemap 이 없다");
            TileBase tile = obstacles.GetTile(new Vector3Int(cell.x, cell.y, 0));
            return tile != null ? tile.name : string.Empty;
        }

        private static string ReadSpriteFile(Sprite sprite, string label)
        {
            string path = AssetDatabase.GetAssetPath(sprite);
            Assert.IsTrue(File.Exists(path), label + " 의 그림 파일이 없다: " + path);
            return Convert.ToBase64String(File.ReadAllBytes(path));
        }

        // 파일의 내용. 같은 픽셀과 같은 임포트 설정이면 PNG 의 바이트가 같다.
        private static string ReadFile(string relativePath)
        {
            string path = Path.Combine(Application.dataPath, relativePath);
            Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + path);
            return Convert.ToBase64String(File.ReadAllBytes(path));
        }

        // 공개 프로퍼티가 없는 수치를 에셋의 직렬화 필드에서 읽는다.
        private static int ReadInt(string assetPath, string fieldName)
        {
            var asset = LoadAsset<ScriptableObject>(assetPath);
            SerializedProperty property = new SerializedObject(asset).FindProperty(fieldName);
            Assert.IsTrue(property != null, assetPath + " 에 직렬화 필드가 없다: " + fieldName);
            Assert.AreEqual(SerializedPropertyType.Integer, property.propertyType, assetPath + " 의 " + fieldName + " 의 타입");
            return property.intValue;
        }

        private static FestivalDefinition RequireFestival(FestivalSettings settings, Season season)
        {
            FestivalDefinition festival = settings.GetFestival(season);
            Assert.IsTrue(festival != null, "그 계절의 축제가 없다: " + season);
            return festival;
        }

        private static FestivalSettings LoadSettings()
        {
            return LoadAsset<FestivalSettings>(SettingsAssetPath);
        }

        private static ItemCatalog LoadCatalog()
        {
            return LoadAsset<ItemCatalog>(CatalogAssetPath);
        }

        private static T LoadAsset<T>(string path)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsTrue(asset != null, "에셋이 없다: " + path);
            return asset;
        }

        // 돌려준 지역은 부른 쪽이 finally 에서 지운다.
        private static Region InstantiateRegionPrefab(string name)
        {
            return Object.Instantiate(LoadAsset<Region>(RegionPrefabPrefix + name + PrefabExtension));
        }

        private static string Text(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
