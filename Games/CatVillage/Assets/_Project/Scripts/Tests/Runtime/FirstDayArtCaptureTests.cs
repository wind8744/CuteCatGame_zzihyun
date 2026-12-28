using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 첫날의 길에 보이는 그림(M10g)을 폰 화면 셋(SE, 노치 19.5:9, 4:3)으로 남긴다: 집 안, 농장 집의 앞·문·뒤와 밤, 닫힌 목장 길, 날씨 셋.
    /// 밭의 둥근 테두리 (S3) 는 단계 셋 × 계절 넷과 마을의 밭을 월드만 남긴다 (한 장으로 붙여 본다).
    /// 새 게임의 첫 화면은 NewGameStartTests 가 남긴다. 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class FirstDayArtCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10g-";
        private const string PngExtension = ".png";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const int FirstDay = 1;
        private const int MorningMinute = 600;
        private const int NightMinute = 1260;
        private const int ExpandedLevel = 1;

        // 문턱의 줄 (문 칸의 아랫변) 바로 아래. 여기까지는 고양이가 집의 앞이다.
        private const float DoorLine = 3f;
        private const float BeforeDoor = 0.06f;

        // 문 칸에 든 뒤 이만큼 (실제 초) 뒤의 화면도 남긴다 (막이 내려오는 중).
        private const float InsideSeconds = 0.08f;

        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);
        private readonly Vector2Int _belowBookshelf = new Vector2Int(3, 5);
        private readonly Vector2Int _expandedCorner = new Vector2Int(11, 1);
        private readonly Vector2Int _besideGate = new Vector2Int(28, 8);
        private readonly Vector2Int _nearGate = new Vector2Int(26, 8);
        private readonly Vector2Int _houseFront = new Vector2Int(22, 2);
        private readonly Vector2Int _binFront = new Vector2Int(24, 3);
        private readonly Vector2Int _door = new Vector2Int(22, 3);

        // 밭의 왼쪽 풀 (밭의 둘레가 다 보인다), 처음의 밭의 오른쪽 아래 모서리 칸, 마을의 밭의 열린 쪽 앞.
        private readonly Vector2Int _besideField = new Vector2Int(4, 11);
        private readonly Vector2Int _fieldCorner = new Vector2Int(10, 10);
        private readonly Vector2Int _belowVillageField = new Vector2Int(17, 3);

        // 계절의 첫날들과, 단계마다 열린 밭 (6 × 3 → 10 × 3 → 10 × 4).
        private static readonly int[] s_seasonFirstDays = { 1, 29, 57, 85 };
        private static readonly RectInt[] s_openField = { new RectInt(5, 10, 6, 3), new RectInt(5, 10, 10, 3), new RectInt(5, 9, 10, 4) };

        [UnityTest]
        public IEnumerator Capture_Home_InEveryScreen([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadHome(true, _homeEntry, null);
            yield return Shoot(screen, directory, "home-entry", null);
            yield return Shoot(screen, directory, "home-bookshelf", () => StandFacing(_belowBookshelf, Vector2Int.up));

            yield return LoadHome(true, _homeEntry, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            yield return Shoot(screen, directory, "home-large", null);
            yield return Shoot(screen, directory, "home-large-corner", () => StandAt(_expandedCorner));
        }

        [UnityTest]
        public IEnumerator Capture_FarmHouseAndGate_InEveryScreen([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadWild(true, FarmId, _houseFront, FirstDay, MorningMinute, null);
            yield return Shoot(screen, directory, "house-front", null);
            yield return Shoot(screen, directory, "house-bin", () => StandFacing(_binFront, Vector2Int.up));
            yield return Shoot(screen, directory, "gate-beside", () => StandFacing(_besideGate, Vector2Int.right));
            yield return Shoot(screen, directory, "gate-near", () => StandAt(_nearGate));
            Cycle.SetTime(FirstDay, NightMinute);
            yield return Shoot(screen, directory, "house-night", () => StandAt(_houseFront));
        }

        [UnityTest]
        public IEnumerator Capture_SoilRim_AtEveryLevelAndSeason([Values(0, 1, 2)] int level)
        {
            string directory = RequireDirectory();
            string farm = RimFieldJson(level);
            for (int season = 0; season < s_seasonFirstDays.Length; season++)
            {
                yield return LoadGameOnDay(true, s_seasonFirstDays[season], MorningMinute, FarmId, _besideField, farm, null, null);
                yield return null;
                PlayModeTestHelpers.Capture(Path.Combine(directory, FilePrefix + "rim-L" + level + "-" + (Season)season + PngExtension), false);
            }
        }

        [UnityTest]
        public IEnumerator Capture_SoilRim_WithTheCatOnItAndTheVillageField()
        {
            string directory = RequireDirectory();
            yield return LoadGameOnDay(true, FirstDay, MorningMinute, FarmId, _fieldCorner, RimFieldJson(0), null, null);
            yield return Shoot(SmallScreen(), directory, "rim-cat-on-corner", null);

            yield return LoadWild(true, PlayModeTestHelpers.VillageRegionId, _belowVillageField, FirstDay, MorningMinute, null);
            yield return null;
            PlayModeTestHelpers.Capture(Path.Combine(directory, FilePrefix + "rim-village" + PngExtension), false);
        }

        [UnityTest]
        public IEnumerator Capture_FarmHouse_CatBehindIt()
        {
            string directory = RequireDirectory();
            Vector3Int screen = SmallScreen();
            yield return LoadWild(true, FarmId, _houseFront, FirstDay, MorningMinute, null);
            for (int x = 21; x <= 23; x++)
            {
                var cell = new Vector2Int(x, 5);
                yield return Shoot(screen, directory, "house-behind-" + x, () => StandAt(cell));
            }

            // 뒷벽에 붙어 선 자리 (몸의 반지름만큼만 떨어진다).
            float radius = PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.ControlSettings>().BodyRadius;
            yield return Shoot(screen, directory, "house-behind-wall", () =>
            {
                StandAt(new Vector2Int(22, 5));
                Player.transform.position = World.CurrentRegion.GridToWorld(new Vector2(22.5f, 5f + radius), Player.transform.position.z);
            });
        }

        [UnityTest]
        public IEnumerator Capture_FarmHouse_WalkingThroughTheDoor()
        {
            string directory = RequireDirectory();
            yield return LoadWild(false, FarmId, _houseFront, FirstDay, MorningMinute, null);
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                ReleaseStick();
                yield return null;
                HoldStick(Vector2.up);
                Region farm = World.CurrentRegion;
                yield return PlayModeTestHelpers.WaitUntil(
                    () => farm.WorldToGrid(Player.transform.position).y > DoorLine - BeforeDoor, "문턱 앞까지 걸음");
                view.SaveAsIs(PathOf(directory, "door-1-before", SmallScreen()));
                yield return PlayModeTestHelpers.WaitUntil(
                    () => World.CurrentRegion != farm || farm.WorldToCell(Player.transform.position) == _door, "문 칸에 듦");
                view.SaveAsIs(PathOf(directory, "door-2-inside", SmallScreen()));
                yield return PlayModeTestHelpers.WaitForRealSeconds(InsideSeconds);
                view.SaveAsIs(PathOf(directory, "door-3-fading", SmallScreen()));
                ReleaseStick();
                yield return PlayModeTestHelpers.WaitUntil(
                    () => World.CurrentRegion != null && World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId && !World.IsTransitioning, "집에 듦");
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_Weather_InTheSmallScreen()
        {
            string directory = RequireDirectory();
            foreach (KeyValuePair<string, int> day in new[]
            {
                new KeyValuePair<string, int>("weather-clear", FirstDay),
                new KeyValuePair<string, int>("weather-rain", PlayModeTestHelpers.FirstRainyDay),
                new KeyValuePair<string, int>("weather-snow", PlayModeTestHelpers.FirstSnowyDay),
            })
            {
                yield return LoadWild(true, FarmId, _houseFront, day.Value, MorningMinute, null);
                yield return Shoot(SmallScreen(), directory, day.Key, null);
            }
        }

        /// <summary>찍는 화면 셋: SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return SmallScreen();
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        private static Vector3Int SmallScreen()
        {
            return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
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

        // 테두리를 볼 밭: 열린 밭의 네 모서리와 네 변, 안쪽에 맨흙·갈린 흙·젖은 흙·작물이 섞여 있다 (모서리의 작물 포함).
        private static string RimFieldJson(int level)
        {
            RectInt open = s_openField[level];
            int left = open.xMin;
            int right = open.xMax - 1;
            int bottom = open.yMin;
            int top = open.yMax - 1;
            int middleX = left + open.width / 2;
            int middleY = bottom + 1;
            return PlayModeTestHelpers.FarmLevelJson(
                level,
                0,
                PlayModeTestHelpers.PlotJson(FarmId, left, top, string.Empty, 0, 0),
                PlayModeTestHelpers.PlotJson(FarmId, left + 1, top, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, middleX, top, "Catnip", 2, 1),
                PlayModeTestHelpers.PlotJson(FarmId, right, top, "Catnip", 5, 1),
                PlayModeTestHelpers.PlotJson(FarmId, left, middleY, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, middleX, middleY, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, right, middleY, "Carrot", 3, 0),
                PlayModeTestHelpers.PlotJson(FarmId, left, bottom, "Carrot", 5, 0),
                PlayModeTestHelpers.PlotJson(FarmId, left + 2, bottom, string.Empty, 0, 0),
                PlayModeTestHelpers.PlotJson(FarmId, middleX, bottom, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, right, bottom, string.Empty, 0, 1));
        }

        private static string PathOf(string directory, string name, Vector3Int screen)
        {
            string size = screen.x == PhoneView.SmallWidth ? "-se" : screen.x == TabletWidth ? "-tablet" : "-wide";
            return Path.Combine(directory, FilePrefix + name + size + PngExtension);
        }

        // 폰 화면으로 바꾸고 pose (있으면) 를 한 뒤, 꺾쇠가 자리를 잡으면 카메라를 맞춰 남긴다 (Save 가 카메라를 맞춘다).
        private static IEnumerator Shoot(Vector3Int screen, string directory, string name, Action pose)
        {
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                pose?.Invoke();
                yield return null;
                yield return null;
                yield return null;
                view.Save(PathOf(directory, name, screen));
            }
            finally
            {
                view.End();
            }
        }
    }
}
