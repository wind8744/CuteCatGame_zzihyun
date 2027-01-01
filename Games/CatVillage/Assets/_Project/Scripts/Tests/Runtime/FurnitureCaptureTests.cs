using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 기본 가구와 집들이 깔개 (M10h) 가 보이는 곳을 폰 화면 셋(SE, 노치 19.5:9, 4:3)과 두 언어로 남긴다:
    /// 전부 놓은 방, 가구 진열대의 창, 작업대의 창, 펼친 핫바, 도감의 가구 탭 (아는 칸과 실루엣).
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class FurnitureCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10h-";
        private const string PngExtension = ".png";
        private const string EconomySectionId = "economy";
        private const string CatnipItemId = "Catnip";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const int BaseLevel = 0;
        private const int FirstSlot = 0;

        // 가구 넷은 살 수 있고 넓히기는 모자란 재화. 켜진 줄과 꺼진 줄이 함께 보인다.
        private const int ShopCoins = 400;

        // 캣닙 쿠션만 만들 수 있는 재료.
        private const int CatnipCount = 6;
        private const int CloverCount = 4;
        private const int MinnowCount = 2;

        // 도감의 둘째 장에서 아는 가구의 수. 나머지는 실루엣이다.
        private const int KnownCount = 3;

        private static readonly string[] s_languages = { KoreanCode, EnglishCode };

        // 깔개들은 가운데 두 칸에 나란히. 선 가구는 그 둘레에 흩어 놓는다 (붙은 둘: 의자와 탁자).
        private static readonly (string Id, Vector2Int Cell)[] s_room =
        {
            (PlayModeTestHelpers.ChairItemId, new Vector2Int(2, 3)),
            (PlayModeTestHelpers.TableItemId, new Vector2Int(3, 3)),
            (PlayModeTestHelpers.RugItemId, new Vector2Int(4, 3)),
            (PlayModeTestHelpers.PlantPotItemId, new Vector2Int(6, 2)),
            (PlayModeTestHelpers.CatnipPillowItemId, new Vector2Int(2, 1)),
            (PlayModeTestHelpers.FishTankItemId, new Vector2Int(6, 4)),
            (PlayModeTestHelpers.PumpkinLampItemId, new Vector2Int(7, 1)),
            (PlayModeTestHelpers.PineTreeItemId, new Vector2Int(7, 5)),
            (PlayModeTestHelpers.WelcomeRugItemId, new Vector2Int(5, 3)),
        };

        private readonly Vector2Int _besideStall = new Vector2Int(7, 16);
        private readonly Vector2Int _tableFront = new Vector2Int(2, 5);
        private readonly Vector2Int _besideRugs = new Vector2Int(4, 2);
        private readonly Vector2Int _onRug = new Vector2Int(5, 3);

        [UnityTest]
        public IEnumerator Capture_RoomWithEveryPiece([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadHome(true, _besideRugs, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel, RoomPieces()));
            yield return Shoot(screen, directory, "room", null, null);
            yield return Shoot(screen, directory, "room-on-rug", () => StandAt(_onRug), null);
        }

        [UnityTest]
        public IEnumerator Capture_FurnitureShop([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadWild(
                true, PlayModeTestHelpers.VillageRegionId, _besideStall, SeededDay, SeededMinute, null,
                EconomySectionId, PlayModeTestHelpers.EconomyJson(ShopCoins));
            yield return Shoot(screen, directory, "shop", RequestFurnitureShop, CloseFurniture);
        }

        [UnityTest]
        public IEnumerator Capture_CraftTable([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadHome(
                true,
                _tableFront,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(CatnipItemId, CatnipCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CloverItemId, CloverCount),
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowCount)));
            yield return Shoot(screen, directory, "craft", RequestCraftTable, CloseFurniture);
        }

        [UnityTest]
        public IEnumerator Capture_Hotbar([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            var slots = new List<string>();
            foreach ((string id, Vector2Int _) in s_room)
            {
                slots.Add(PlayModeTestHelpers.SlotJson(id, slots.Count + 1));
            }

            yield return LoadHome(true, _besideRugs, PlayModeTestHelpers.InventoryJson(FirstSlot, slots.ToArray()));
            ExpandHotbar();
            yield return Shoot(screen, directory, "hotbar", null, null);
            Hotbar.Collapse();
        }

        [UnityTest]
        public IEnumerator Capture_AlmanacFurnitureTab([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            string[] all = PlayModeTestHelpers.AlmanacTabItemIds(PlayModeTestHelpers.FurnitureTab);
            var few = new string[KnownCount];
            Array.Copy(all, few, KnownCount);
            foreach ((string name, string[] known) in new[] { ("almanac", all), ("almanac-few", few) })
            {
                yield return LoadHome(true, _besideRugs, null, PlayModeTestHelpers.AlmanacSectionId, PlayModeTestHelpers.AlmanacJson(known));
                yield return Shoot(
                    screen,
                    directory,
                    name,
                    () =>
                    {
                        RequestBookshelf();
                        RequestAlmanacTab(PlayModeTestHelpers.FurnitureTab);
                    },
                    CloseAlmanac);
            }
        }

        /// <summary>찍는 화면 셋: SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        private static string[] RoomPieces()
        {
            var pieces = new List<string>();
            foreach ((string id, Vector2Int cell) in s_room)
            {
                pieces.Add(PlayModeTestHelpers.PieceJson(id, cell.x, cell.y));
            }

            return pieces.ToArray();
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

        // 폰 화면으로 바꾸고, 언어마다 말을 먼저 바꾼 뒤 open 을 하고 남기고 close 를 한다 (둘 다 없어도 된다). 창은 열 때 글자를 읽으므로 이 순서여야 그 말로 뜬다.
        private IEnumerator Shoot(Vector3Int screen, string directory, string name, Action open, Func<IEnumerator> close)
        {
            string size = screen.x == PhoneView.SmallWidth ? "-se" : screen.x == TabletWidth ? "-tablet" : "-wide";
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                foreach (string language in s_languages)
                {
                    SelectLocale(language);
                    yield return null;
                    open?.Invoke();
                    yield return null;
                    yield return null;
                    yield return null;
                    view.Save(Path.Combine(directory, FilePrefix + name + "-" + language + size + PngExtension));
                    if (close != null)
                    {
                        yield return close();
                    }
                }
            }
            finally
            {
                view.End();
            }
        }
    }
}
