using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 동작 버튼의 대상 표시(꺾쇠)와 버튼 그림 (M10d S2) 을 PNG 로 남긴다: 흙 칸, 가게 앞의 주민, 가게(좌판), 버튼 그림 여섯, 서서 서로 보는 플레이어와 주민 (S3b).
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
        private const string StandFacingFilePrefix = "m10d-s3b-stand-facing-";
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
        public IEnumerator Capture_StandingFacing_PlayerAndResidentFaceEachOther()
        {
            // 서 있는 고양이(선 자세)가 꺾쇠 쪽을 보는지 (M10d S3b): 선 그림은 꼬리가 오른쪽이라 오른쪽을 볼 때 뒤집어야 한다.
            // 주민은 말을 걸 때처럼 플레이어 쪽으로 돈다(TurnToward). 왼쪽·오른쪽 한 장씩.
            string directory = RequireCaptureDirectory();
            yield return LoadWild(true, VillageRegionId, _villageStart, SeededDay, SeededMinute, null);
            SetTwoThumbControlsActive(true);
            Resident resident = AnyResident();
            Vector2Int left = _belowResident;
            Vector2Int right = _belowResident + Vector2Int.right;
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(right), "전제: 오른쪽 칸에 설 수 있다");

            resident.GetComponent<CatMover>().Teleport(World.CurrentRegion.CellToWorld(left));
            yield return Face(right, Vector2Int.left);
            resident.TurnToward(Player.transform.position);
            yield return null;
            AssertStandingFacesLeft(Player.GetComponent<CatAnimator>(), true, "플레이어");
            AssertStandingFacesLeft(resident.GetComponent<CatAnimator>(), false, "주민");
            PlayModeTestHelpers.Capture(Path.Combine(directory, StandFacingFilePrefix + "left" + PngExtension), true);

            resident.GetComponent<CatMover>().Teleport(World.CurrentRegion.CellToWorld(right));
            yield return Face(left, Vector2Int.right);
            resident.TurnToward(Player.transform.position);
            yield return null;
            AssertStandingFacesLeft(Player.GetComponent<CatAnimator>(), false, "플레이어");
            AssertStandingFacesLeft(resident.GetComponent<CatAnimator>(), true, "주민");
            PlayModeTestHelpers.Capture(Path.Combine(directory, StandFacingFilePrefix + "right" + PngExtension), true);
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

        // 선 자세 그림을 그리고 있고, 그 그림이 원래 보는 쪽과 뒤집기를 합친 쪽이 기대한 쪽이다.
        private static void AssertStandingFacesLeft(CatAnimator cat, bool expectedLeft, string who)
        {
            Assert.AreSame(cat.Poses.GetSprite(CatPose.Stand), cat.Renderer.sprite, who + " 가 선 자세가 아니다");
            Assert.AreEqual(expectedLeft, cat.IsFacingLeft, who + " 가 보는 쪽");
            bool drawnLeft = (cat.Poses.GetFacing(CatPose.Stand) == CatFacing.Left) != cat.Renderer.flipX;
            Assert.AreEqual(expectedLeft, drawnLeft, who + " 의 그림이 보는 쪽");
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
