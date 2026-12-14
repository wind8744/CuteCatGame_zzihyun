using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 동작 버튼의 대상 표시(꺾쇠)와 버튼 그림 (M10d S2) 을 PNG 로 남긴다: 흙 칸, 가게 앞의 주민, 가게(좌판), 버튼 그림 여섯.
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class ActionOfferCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string SoilFileName = "m10d-s2-soil.png";
        private const string ResidentFileName = "m10d-s2-resident.png";
        private const string StallFileName = "m10d-s2-stall.png";
        private const string ButtonFilePrefix = "m10d-s2-button-";
        private const string PngExtension = ".png";

        // 버튼 그림 여섯: 말걸기, 갈기, 물, 드리우기, 열기(발바닥), 할 일 없음(흐린 발바닥).
        private static readonly ActionKind[] ButtonKinds =
        {
            ActionKind.Talk, ActionKind.Till, ActionKind.Water, ActionKind.Cast, ActionKind.Open, ActionKind.None,
        };

        private readonly Vector2Int _soilMiddle = new Vector2Int(7, 11);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _belowShop = new Vector2Int(5, 12);
        private readonly Vector2Int _belowResident = new Vector2Int(5, 11);
        private readonly Vector2Int _rightOfShop = new Vector2Int(6, 13);

        [UnityTest]
        public IEnumerator Capture_SoilCellResidentAndStall_WithBrackets()
        {
            string directory = RequireCaptureDirectory();

            yield return LoadWild(
                true, FarmRegionId, _soilMiddle, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(Inventory.NoSelection));
            SetTwoThumbControlsActive(true);
            yield return Face(_soilMiddle, Vector2Int.right);
            Assert.AreEqual(ActionKind.Till, Player.Offer.Kind, "전제: 흙 칸의 갈기");
            PlayModeTestHelpers.Capture(Path.Combine(directory, SoilFileName), true);

            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            SetTwoThumbControlsActive(true);
            Resident resident = AnyResident();
            resident.GetComponent<CatMover>().Teleport(World.CurrentRegion.CellToWorld(_belowShop));
            yield return Face(_belowResident, Vector2Int.up);
            Assert.AreSame(resident, Player.Offer.Target, "전제: 주민의 말걸기");
            PlayModeTestHelpers.Capture(Path.Combine(directory, ResidentFileName), true);

            resident.GetComponent<CatMover>().Teleport(World.CurrentRegion.CellToWorld(_villageStart));
            yield return Face(_rightOfShop, Vector2Int.left);
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "전제: 가게의 열기");
            PlayModeTestHelpers.Capture(Path.Combine(directory, StallFileName), true);
        }

        [UnityTest]
        public IEnumerator Capture_ButtonIcons_SixKinds()
        {
            string directory = RequireCaptureDirectory();
            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            SetTwoThumbControlsActive(true);

            // 플레이어를 끄면 제안이 None 으로 고정된다. 버튼에는 버스로 종류를 직접 준다.
            Player.enabled = false;
            var bus = Services.Get<EventBus>();
            for (int i = 0; i < ButtonKinds.Length; i++)
            {
                bus.Publish(new ActionOfferChanged(ButtonKinds[i]));
                yield return null;
                string fileName = ButtonFilePrefix + ButtonKinds[i].ToString().ToLowerInvariant() + PngExtension;
                PlayModeTestHelpers.Capture(Path.Combine(directory, fileName), true);
            }

            Player.enabled = true;
        }

        private IEnumerator Face(Vector2Int stand, Vector2Int facing)
        {
            StandAt(stand);
            Player.Steer(Vector2.zero);
            Player.Steer(facing);
            Player.Steer(Vector2.zero);
            StandAt(stand);
            yield return null;
            yield return null;
        }

        private static Resident AnyResident()
        {
            Resident[] residents = Object.FindObjectsByType<Resident>();
            for (int i = 0; i < residents.Length; i++)
            {
                if (residents[i].isActiveAndEnabled)
                {
                    return residents[i];
                }
            }

            Assert.Fail("이 지역에 주민이 없다");
            return null;
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
