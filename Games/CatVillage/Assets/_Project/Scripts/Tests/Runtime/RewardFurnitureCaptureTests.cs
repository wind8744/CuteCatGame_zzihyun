using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 축제 가구와 기념 가구 (M10i) 가 보이는 곳을 폰 화면 셋(SE, 노치 19.5:9, 4:3)으로 남긴다: 넓힌 집에 가구 스물다섯을 전부 놓은 방 (낮과 푸른 밤),
    /// 축제 창 넷, 도감의 여덟 탭의 보상 (받을 수 있는 것과 잠긴 실루엣), 펼친 핫바와 얻을 때의 "+N", HUD 의 깃발과 먹은 표시.
    /// 플레이로는 한 해가 걸려야 닿으므로 저장을 심는다. 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class RewardFurnitureCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10i-";
        private const string PngExtension = ".png";
        private const string CookingSectionId = "cooking";
        private const string HudCanvasName = "UI_Hud";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const int TabletWidth = 2048;
        private const int ExpandedLevel = 1;
        private const int Tickets = 20;
        private const int RewardColumns = 4;
        private const int TabCount = PlayModeTestHelpers.NeighborsTab + 1;

        // 버튼과 판의 색이 바뀌는 시간 (실제 시간) 보다 길게.
        private const float SettleSeconds = 0.3f;

        private static readonly string[] s_festivalIds =
        {
            "TulipVase", "FlowerArch", "ShellChime", "FishFlag", "AcornBasket", "LeafLamp", "IceLantern", "SnowCat",
        };

        private static readonly (string Name, int Day)[] s_fairs =
        {
            ("spring", PlayModeTestHelpers.SpringFairDay),
            ("summer", PlayModeTestHelpers.SummerFairDay),
            ("autumn", PlayModeTestHelpers.AutumnFairDay),
            ("winter", PlayModeTestHelpers.WinterFairDay),
        };

        // 기본 여덟과 집들이 깔개는 서쪽, 기념 가구 여덟과 축제 가구 여덟은 동쪽의 네 줄에. 문과 시설의 앞은 비운다.
        private static readonly (string Id, Vector2Int Cell)[] s_basics =
        {
            (PlayModeTestHelpers.ChairItemId, new Vector2Int(2, 3)),
            (PlayModeTestHelpers.TableItemId, new Vector2Int(3, 3)),
            (PlayModeTestHelpers.RugItemId, new Vector2Int(4, 3)),
            (PlayModeTestHelpers.WelcomeRugItemId, new Vector2Int(5, 3)),
            (PlayModeTestHelpers.PlantPotItemId, new Vector2Int(1, 2)),
            (PlayModeTestHelpers.CatnipPillowItemId, new Vector2Int(3, 2)),
            (PlayModeTestHelpers.FishTankItemId, new Vector2Int(5, 1)),
            (PlayModeTestHelpers.PumpkinLampItemId, new Vector2Int(1, 1)),
            (PlayModeTestHelpers.PineTreeItemId, new Vector2Int(2, 1)),
        };

        private static readonly Vector2Int s_rewardOrigin = new Vector2Int(7, 5);

        private readonly Vector2Int _catCell = new Vector2Int(6, 3);
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 2);
        private readonly Vector2Int _belowBooth = new Vector2Int(33, 15);

        [UnityTest]
        public IEnumerator Capture_RoomWithAllTwentyFive_DayAndNight([ValueSource(typeof(FurnitureCaptureTests), nameof(FurnitureCaptureTests.Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            string[] pieces = EveryPieceJson();
            yield return LoadHome(
                true, _catCell, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel, pieces));
            Assert.AreEqual(pieces.Length, Decor.PieceCount, "찍을 방에 가구가 다 놓이지 않았다");
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            Canvas hud = FindHud();
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return null;
                Save(view, directory, "room-hud", screen);
                hud.enabled = false;
                yield return null;
                Save(view, directory, "room-day", screen);
                hud.enabled = true;

                // 푸른 밤은 정산 때의 방이다. 판이 방을 덮으므로 판이 있는 것과 판만 감춘 것을 함께 남긴다.
                yield return SleepToSummary();
                yield return new WaitForSecondsRealtime(SettleSeconds);
                Assert.IsTrue(Night.IsShown, "찍을 방이 밤이 아니다");
                Save(view, directory, "room-night-summary", screen);
                SummaryPanel.transform.localScale = Vector3.zero;
                yield return null;
                Save(view, directory, "room-night", screen);
                SummaryPanel.transform.localScale = Vector3.one;
                yield return DismissSummary();
            }
            finally
            {
                hud.enabled = true;
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_FestivalWindows([ValueSource(typeof(FurnitureCaptureTests), nameof(FurnitureCaptureTests.Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            foreach ((string name, int day) in s_fairs)
            {
                yield return LoadFestivalAtBooth(
                    true, day, PlayModeTestHelpers.FairOpenMinute, null, PlayModeTestHelpers.FestivalJson(Tickets, 0, 0));
                PhoneView view = PhoneView.Begin(screen.x, screen.y);
                try
                {
                    yield return view.Settle(screen.z != 0);
                    foreach (string language in new[] { KoreanCode, EnglishCode })
                    {
                        SelectLocale(language);
                        yield return null;
                        yield return OpenFestival();
                        yield return new WaitForSecondsRealtime(SettleSeconds);
                        Save(view, directory, "fair-" + name + "-" + language, screen);
                        yield return CloseFestival();
                    }
                }
                finally
                {
                    view.End();
                }
            }
        }

        [UnityTest]
        public IEnumerator Capture_AlmanacRewards(
            [ValueSource(typeof(FurnitureCaptureTests), nameof(FurnitureCaptureTests.Screens))] Vector3Int screen,
            [Values(false, true)] bool isEarned)
        {
            string directory = RequireDirectory();
            var earned = new string[isEarned ? TabCount : 0];
            for (int tab = 0; tab < earned.Length; tab++)
            {
                earned[tab] = PlayModeTestHelpers.TrophyItemIdOf(tab);
            }

            yield return LoadHome(
                true, _homeFloor, null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJsonWithEarned(PlayModeTestHelpers.AlmanacJson(new string[0]), earned));
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                SelectLocale(KoreanCode);
                yield return null;
                yield return OpenAlmanac();
                for (int tab = 0; tab < TabCount; tab++)
                {
                    RequestAlmanacTab(tab);
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    Assert.AreEqual(tab, AlmanacWindow.SelectedTab, "찍을 탭");
                    Assert.AreEqual(isEarned, AlmanacWindow.IsTrophyKnown, "찍을 보상이 드러났는가: " + PlayModeTestHelpers.TrophyItemIdOf(tab));
                    Save(view, directory, "almanac-" + (isEarned ? "ready-" : "locked-") + tab, screen);
                }

                yield return CloseAlmanac();
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_Hotbar([ValueSource(typeof(FurnitureCaptureTests), nameof(FurnitureCaptureTests.Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            foreach ((string name, string[] ids) in new[] { ("trophies", TrophyIds()), ("festival", s_festivalIds) })
            {
                yield return LoadHome(true, _homeFloor, PlayModeTestHelpers.InventoryJson(0, Slots(ids)));
                PhoneView view = PhoneView.Begin(screen.x, screen.y);
                try
                {
                    yield return view.Settle(screen.z != 0);
                    ExpandHotbar();
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    Save(view, directory, "hotbar-" + name, screen);
                    Hotbar.Collapse();
                }
                finally
                {
                    view.End();
                }
            }
        }

        [UnityTest]
        public IEnumerator Capture_GainPopup_SmallestPhone()
        {
            // 얻을 때의 "+N" 은 그림이 가장 작게 보이는 곳이다 (56 단위). 가장 작은 폰에서만 하나씩 찍는다.
            string directory = RequireDirectory();
            var screen = new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            foreach (string[] ids in new[] { TrophyIds(), s_festivalIds })
            {
                yield return LoadHome(true, _homeFloor, PlayModeTestHelpers.InventoryJson(0));
                ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
                PhoneView view = PhoneView.Begin(screen.x, screen.y);
                try
                {
                    yield return view.Settle(false);
                    foreach (string id in ids)
                    {
                        Assert.IsTrue(catalog.TryGetItem(id, out ItemDefinition item), "카탈로그에 없다: " + id);
                        Assert.IsTrue(Bag.TryAdd(item, 1), "가방에 넣지 못했다: " + id);
                        yield return new WaitForSecondsRealtime(SettleSeconds);
                        Assert.IsTrue(Hotbar.IsGainShown, "얻은 것이 뜨지 않았다: " + id);
                        Save(view, directory, "gain-" + id, screen);
                    }
                }
                finally
                {
                    view.End();
                }
            }
        }

        [UnityTest]
        public IEnumerator Capture_HudFlagAndFedMark([ValueSource(typeof(FurnitureCaptureTests), nameof(FurnitureCaptureTests.Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            int day = PlayModeTestHelpers.SpringFairDay;
            yield return LoadFestival(
                true, day, PlayModeTestHelpers.FairOpenMinute, PlayModeTestHelpers.VillageRegionId, _belowBooth, null, null,
                CookingSectionId, PlayModeTestHelpers.CookingJson(day));
            Assert.IsTrue(FestivalFlag.IsShown, "찍을 HUD 에 깃발이 없다");
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                yield return null;
                Save(view, directory, "hud-fair", screen);
            }
            finally
            {
                view.End();
            }
        }

        /// <summary>넓힌 집에 가구 스물다섯을 전부 놓는 조각의 JSON. 드로우콜을 재는 쪽도 같은 방을 쓴다.</summary>
        internal static string[] EveryPieceJson()
        {
            var pieces = new List<string>();
            foreach ((string id, Vector2Int cell) in s_basics)
            {
                pieces.Add(PlayModeTestHelpers.PieceJson(id, cell.x, cell.y));
            }

            string[] rewards = RewardIds();
            for (int i = 0; i < rewards.Length; i++)
            {
                pieces.Add(PlayModeTestHelpers.PieceJson(
                    rewards[i], s_rewardOrigin.x + i % RewardColumns, s_rewardOrigin.y - i / RewardColumns));
            }

            return pieces.ToArray();
        }

        /// <summary>기념 가구 여덟과 축제 가구 여덟의 id.</summary>
        internal static string[] RewardIds()
        {
            var ids = new List<string>(TrophyIds());
            ids.AddRange(s_festivalIds);
            return ids.ToArray();
        }

        /// <summary>그 아이템이 하나씩 든 가방의 칸들.</summary>
        internal static string[] Slots(string[] itemIds)
        {
            return Array.ConvertAll(itemIds, id => PlayModeTestHelpers.SlotJson(id, 1));
        }

        private static string[] TrophyIds()
        {
            var ids = new string[TabCount];
            for (int tab = 0; tab < TabCount; tab++)
            {
                ids[tab] = PlayModeTestHelpers.TrophyItemIdOf(tab);
            }

            return ids;
        }

        private static Canvas FindHud()
        {
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                if (canvas.name == HudCanvasName)
                {
                    return canvas;
                }
            }

            Assert.Fail("HUD 캔버스가 없다");
            return null;
        }

        private static string RequireDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void Save(PhoneView view, string directory, string name, Vector3Int screen)
        {
            string size = screen.x == PhoneView.SmallWidth ? "-se" : screen.x == TabletWidth ? "-tablet" : "-wide";
            view.Save(Path.Combine(directory, FilePrefix + name + size + PngExtension));
        }
    }
}
