using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 두 엄지 조작의 HUD 배치 (M10d S6a·S6b) 를 가장 작은 폰(SE 가로)과 가장 길쭉한 노치 폰(19.5:9)으로 PNG 로 남긴다:
    /// 마을의 오른쪽 아래 구석, 밭, 넓힌 집의 구석(조이스틱을 댄 순간), 펼친 가방, 대사 창, 키 표시.
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class HudCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10d-s6-";
        private const string PngExtension = ".png";
        private const string FarmRegionId = "Farm";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const float WorkBitMidSeconds = 0.07f;
        private const float StickCanvasHeight = 1080f;
        private const string PumpkinItemId = "Pumpkin";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const int CarriedCount = 3;
        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int ExpandedLevel = 1;
        private const int StickFinger = 1;

        // 조이스틱을 대는 자리 (화면 비율) 와 끄는 거리 (화면 높이 비율).
        private const float StickTouchX = 0.18f;
        private const float StickTouchY = 0.3f;
        private const float StickDragHeight = 0.08f;
        private const int StickDragFrames = 4;

        private readonly Vector2Int _villageCorner = new Vector2Int(38, 1);
        private readonly Vector2Int _villageTop = new Vector2Int(20, 20);
        private readonly Vector2Int _villageWestCorner = new Vector2Int(1, 1);
        private readonly Vector2Int _farmCorner = new Vector2Int(28, 1);
        private readonly Vector2Int _farmWorkStand = new Vector2Int(4, 11);
        private readonly Vector2Int _farmWorkSoil = new Vector2Int(5, 11);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _farmSoil = new Vector2Int(7, 11);
        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);
        private readonly Vector2Int _homeCorner = new Vector2Int(11, 1);
        private readonly Vector2Int _homeBedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _belowBookshelf = new Vector2Int(3, 5);

        private bool _stickHeld;
        private Vector2 _stickPoint;

        [UnityTest]
        public IEnumerator Capture_Phones_VillageFarmHomeBagDialogueAndKeys(
            [ValueSource(nameof(CapturePhones))] Vector3Int phone)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string suffix = phone.x == PhoneView.SmallWidth ? "-se" : "-wide";

            // 마을: 오른쪽 아래 구석에 선 고양이 (카메라가 뭉치 위로 올린다).
            yield return LoadWithBag(PlayModeTestHelpers.VillageRegionId, _villageStart);
            yield return Shoot(phone, Path.Combine(directory, FilePrefix + "village-corner" + suffix + PngExtension), () =>
            {
                StandAt(_villageCorner);
                return null;
            });

            // 펼친 가방.
            yield return Shoot(phone, Path.Combine(directory, FilePrefix + "bag" + suffix + PngExtension), () =>
            {
                StandAt(_villageStart);
                Hotbar.Expand();
                return null;
            });
            Hotbar.Collapse();

            // 대사 창 (호박을 들어 주기 버튼이 있다).
            SelectItem(PumpkinItemId);
            RequestTalk(MochiId);
            Assert.IsTrue(DialoguePanel.IsOpen, "전제: 대사 창이 열렸다");
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return Shoot(phone, Path.Combine(directory, FilePrefix + "dialogue" + suffix + PngExtension), null);
            yield return CloseDialogue();

            // 키 표시 (키보드를 쓴 뒤).
            HoldKeys(Key.LeftShift);
            yield return null;
            yield return null;
            HoldKeys();
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<KeyHints>().IsShown, "전제: 키 표시가 보인다");
            yield return Shoot(phone, Path.Combine(directory, FilePrefix + "keys" + suffix + PngExtension), null);

            // 밭.
            yield return LoadWithBag(FarmRegionId, _farmSoil);
            yield return Shoot(phone, Path.Combine(directory, FilePrefix + "farm" + suffix + PngExtension), null);

            // 넓힌 집의 오른쪽 아래 구석, 조이스틱을 댄 순간.
            yield return LoadHome(
                true, _homeEntry, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            yield return Shoot(phone, Path.Combine(directory, FilePrefix + "home-corner-stick" + suffix + PngExtension), () =>
            {
                StandAt(_homeCorner);
                return TouchStickIn(phone);
            });
        }

        [UnityTest]
        public IEnumerator Capture_Phones_MirroredFirstMeetingKoreanSettingsAndHomeNorthRow(
            [ValueSource(nameof(CapturePhones))] Vector3Int phone)
        {
            // M10d R2: 첫 만남의 쉬는 자리 원판, 좌우 반전(왼손 조작)의 화면과 그 펼친 가방·키 표시, 한국어 설정 창(조작 손 줄), 집 북쪽 줄의 꺾쇠.
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string suffix = phone.x == PhoneView.SmallWidth ? "-se" : "-wide";
            const string prefix = "m10d-r2-";

            yield return LoadWithBag(PlayModeTestHelpers.VillageRegionId, _villageStart);
            Assert.IsTrue(Object.FindAnyObjectByType<StickRestHint>().IsShown, "전제: 첫 걸음 전이다");
            yield return Shoot(phone, Path.Combine(directory, prefix + "first-meeting" + suffix + PngExtension), null);

            HudMirror mirror = Object.FindAnyObjectByType<HudMirror>();
            mirror.SetMirrored(true);
            yield return Shoot(phone, Path.Combine(directory, prefix + "mirrored" + suffix + PngExtension), () =>
            {
                StandAt(_villageCorner);
                return null;
            });
            yield return Shoot(phone, Path.Combine(directory, prefix + "mirrored-bag" + suffix + PngExtension), () =>
            {
                StandAt(_villageStart);
                Hotbar.Expand();
                return null;
            });
            Hotbar.Collapse();
            HoldKeys(Key.LeftShift);
            yield return null;
            yield return null;
            HoldKeys();
            yield return null;
            yield return Shoot(phone, Path.Combine(directory, prefix + "mirrored-keys" + suffix + PngExtension), null);
            mirror.SetMirrored(false);

            SelectLocale("ko");
            yield return null;
            Transform hud = GameObject.Find(HudCanvasName).transform;
            hud.Find("Settings").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return Shoot(phone, Path.Combine(directory, prefix + "settings-ko" + suffix + PngExtension), null);
            SelectLocale("en");

            yield return LoadHome(true, _homeBedSide, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(0));
            yield return Shoot(phone, Path.Combine(directory, prefix + "home-north-row" + suffix + PngExtension), () =>
            {
                StandFacing(_belowBookshelf, Vector2Int.up);
                return SnapCameraAfterMark();
            });
        }

        [UnityTest]
        public IEnumerator Capture_Phones_R3CornersStickOverCatAndWorkBit(
            [ValueSource(nameof(CapturePhones))] Vector3Int phone)
        {
            // M10d R3: 지역 바깥 테두리(마을의 오른쪽 아래·위 구석, 밭의 오른쪽 아래 구석), 좌우 반전 구석의 쉬는 자리 원판 밑 고양이, 진짜 원판 밑 고양이,
            // 밭일 칸의 흙·물 조각이 튀는 순간.
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string suffix = phone.x == PhoneView.SmallWidth ? "-se" : "-wide";
            const string prefix = "m10d-r3-";

            yield return LoadWithBag(PlayModeTestHelpers.VillageRegionId, _villageStart);
            yield return Shoot(phone, Path.Combine(directory, prefix + "village-corner" + suffix + PngExtension), () =>
            {
                StandAt(_villageCorner);
                return SnapCameraAfterMark();
            });
            HudMirror mirror = Object.FindAnyObjectByType<HudMirror>();
            mirror.SetMirrored(true);
            yield return Shoot(phone, Path.Combine(directory, prefix + "mirrored-corner" + suffix + PngExtension), () =>
            {
                StandAt(_villageCorner);
                return SnapCameraAfterMark();
            });
            mirror.SetMirrored(false);

            yield return Shoot(phone, Path.Combine(directory, prefix + "village-top" + suffix + PngExtension), () =>
            {
                StandAt(_villageTop);
                return SnapCameraAfterMark();
            });

            // 왼쪽 아래 구석에 선 고양이 위에 엄지를 댄 순간 (진짜 원판).
            yield return Shoot(phone, Path.Combine(directory, prefix + "stick-over-cat" + suffix + PngExtension), () =>
            {
                StandAt(_villageWestCorner);
                return TouchStickOnCat(phone);
            });

            yield return LoadWithBag(FarmRegionId, _farmCorner);
            yield return Shoot(phone, Path.Combine(directory, prefix + "farm-corner" + suffix + PngExtension), () =>
            {
                StandAt(_farmCorner);
                return SnapCameraAfterMark();
            });

            // 밭일 조각: 흙을 갈고 물을 준 바로 뒤 (조각은 0.2 초 떠오른다).
            yield return LoadWithBag(FarmRegionId, _farmWorkStand);
            yield return Shoot(phone, Path.Combine(directory, prefix + "work-bit-soil" + suffix + PngExtension), () => WorkAndWait(false));
            yield return Shoot(phone, Path.Combine(directory, prefix + "work-bit-water" + suffix + PngExtension), () => WorkAndWait(true));
        }

        [UnityTest]
        public IEnumerator Capture_Phones_R4SettingsToTitle(
            [ValueSource(nameof(CapturePhones))] Vector3Int phone)
        {
            // M10d R4: 설정 창의 타이틀로 줄 (영어·오른손, 한국어·왼손) 과 그 확인 창 (한국어·영어).
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            string suffix = phone.x == PhoneView.SmallWidth ? "-se" : "-wide";
            const string prefix = "m10d-r4-";

            yield return LoadWithBag(PlayModeTestHelpers.VillageRegionId, _villageStart);
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Transform panel = hud.Find("UI_Settings");
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(HudCanvasName, "UI_TitleConfirm");
            hud.Find("Settings").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return Shoot(phone, Path.Combine(directory, prefix + "settings-en-right" + suffix + PngExtension), null);

            PlayModeTestHelpers.Click(panel, "TitleButton");
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            yield return Shoot(phone, Path.Combine(directory, prefix + "confirm-en" + suffix + PngExtension), null);
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "아니오로 확인 창이 닫힘");

            // 한국어·왼손: 창의 버튼으로 바꾼다 (HUD 가 그 자리에서 좌우를 바꾼다).
            SelectLocale("ko");
            PlayModeTestHelpers.Click(panel, "HandButton1");
            yield return null;
            yield return Shoot(phone, Path.Combine(directory, prefix + "settings-ko-left" + suffix + PngExtension), null);

            PlayModeTestHelpers.Click(panel, "TitleButton");
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            yield return Shoot(phone, Path.Combine(directory, prefix + "confirm-ko-left" + suffix + PngExtension), null);
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "아니오로 확인 창이 닫힘");

            PlayModeTestHelpers.Click(panel, "HandButton0");
            SelectLocale("en");
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 로 설정 흐름이 끝남");
        }

        // 발밑 옆 흙 칸을 갈거나(처음) 씨앗을 심어 물을 주고 조각이 떠오르는 중간까지 기다린다.
        private IEnumerator WorkAndWait(bool isWater)
        {
            StandAt(_farmWorkStand);
            if (isWater)
            {
                // 물은 심은 칸에만 준다: 먼저 씨앗을 심는다.
                SelectItem(CatnipSeedsItemId);
                Assert.IsTrue(UseCell(_farmWorkSoil), "씨앗을 심지 못했다");
                SelectItem(WateringCanItemId);
            }

            Assert.IsTrue(UseCell(_farmWorkSoil), (isWater ? "물을 주지" : "흙을 갈지") + " 못했다");
            PlayerCues cues = Object.FindAnyObjectByType<PlayerCues>();
            yield return PlayModeTestHelpers.WaitUntil(() => cues.ActiveBitCount > 0, "밭일 조각");
            yield return new WaitForSecondsRealtime(WorkBitMidSeconds);
        }

        // 고양이의 화면 자리에 조이스틱 손가락을 댄다 (원판이 고양이를 덮는다).
        private IEnumerator TouchStickOnCat(Vector3Int phone)
        {
            // 앞 장면의 꺾쇠가 남아 카메라를 붙들지 않게 꺾쇠가 자리를 잡은 뒤 카메라를 맞춘다.
            yield return SnapCameraAfterMark();
            Camera camera = Camera.main;
            ControlSettings controls = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>();
            Vector3 screen = camera.WorldToScreenPoint(Player.transform.position + Vector3.up * controls.StickCoverHeight);

            // 손잡이(엄지 자리)가 고양이를 덮지 않게 원판 반지름의 반쯤 오른쪽 위에 댄다. 원판은 Safe Area 안으로 죄여 고양이를 덮는다.
            float offset = controls.StickRadius * 0.5f * phone.y / StickCanvasHeight;
            _stickPoint = new Vector2(screen.x + offset, screen.y + offset);
            PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, UnityEngine.InputSystem.TouchPhase.Began, _stickPoint);
            yield return null;
            yield return null;
            _stickHeld = true;
            Assert.IsTrue(Object.FindAnyObjectByType<FloatingStick>().IsHeld, "조이스틱이 손가락을 잡지 않았다");
        }

        /// <summary>캡처할 폰: SE 가로와 노치 19.5:9 (노치 없는 19.5:9 의 배치는 HudClearanceTests 가 본다).</summary>
        public static IEnumerable<Vector3Int> CapturePhones()
        {
            yield return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
        }

        // 폰 화면으로 바꾸고, before(있으면)를 한 뒤 남기고 되돌린다.
        private IEnumerator Shoot(Vector3Int phone, string path, Func<IEnumerator> before)
        {
            PhoneView view = PhoneView.Begin(phone.x, phone.y);
            try
            {
                yield return view.Settle(phone.z != 0);
                IEnumerator step = before?.Invoke();
                if (step != null)
                {
                    yield return step;
                }

                yield return null;
                view.Save(path);
                if (_stickHeld)
                {
                    PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, UnityEngine.InputSystem.TouchPhase.Ended, _stickPoint);
                    _stickHeld = false;
                    yield return null;
                }
            }
            finally
            {
                view.End();
            }
        }

        // 꺾쇠가 자리를 잡은 뒤 카메라를 곧바로 맞춘다 (시간이 멈춰 있어 카메라가 따라가지 않는다).
        private static IEnumerator SnapCameraAfterMark()
        {
            yield return null;
            yield return null;
            Object.FindAnyObjectByType<CatGames.CatVillage.Gameplay.CameraFollow>().SnapToTarget();
        }

        // 폰 화면의 픽셀로 왼쪽 아래 조이스틱 구역에 손가락을 대고 조금 끈다 (카메라 캔버스의 누름은 그 카메라의 픽셀로 잰다).
        private IEnumerator TouchStickIn(Vector3Int phone)
        {
            var origin = new Vector2(phone.x * StickTouchX, phone.y * StickTouchY);
            PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, UnityEngine.InputSystem.TouchPhase.Began, origin);
            yield return null;
            yield return null;
            for (int step = 1; step <= StickDragFrames; step++)
            {
                _stickPoint = origin + new Vector2(0f, phone.y * StickDragHeight * step / StickDragFrames);
                PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, UnityEngine.InputSystem.TouchPhase.Moved, _stickPoint);
                yield return null;
            }

            _stickHeld = true;
            Assert.IsTrue(Object.FindAnyObjectByType<FloatingStick>().IsHeld, "조이스틱이 손가락을 잡지 않았다");
        }

        private IEnumerator LoadWithBag(string regionId, Vector2Int cell)
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PumpkinItemId, CarriedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCount));
            return LoadGameWithResidents(true, FirstDay, WakeMinute, regionId, cell, bag, null);
        }
    }
}
