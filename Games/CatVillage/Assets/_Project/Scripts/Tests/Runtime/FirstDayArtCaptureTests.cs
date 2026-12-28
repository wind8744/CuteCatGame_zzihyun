using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 첫날의 길에 보이는 그림(M10g)을 폰 화면 셋(SE, 노치 19.5:9, 4:3)으로 남긴다: 집 안, 농장 집의 앞·문·뒤와 밤, 닫힌 목장 길, 날씨 셋.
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
