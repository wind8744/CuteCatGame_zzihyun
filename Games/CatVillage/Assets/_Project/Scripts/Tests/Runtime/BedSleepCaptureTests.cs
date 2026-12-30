using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 침대 안에서 자는 고양이 (M10h S3) 를 가장 작은 폰 화면(SE)으로 남긴다: 스스로 잠 (세 털색 × 두 선 자리, 내려앉는 틀과 깨어나는 틀),
    /// 24:00 의 억지 잠, 그동안, 넓힌 집, 침대 앞 칸의 애완동물.
    /// 정산이 뜬 동안의 방은 검은 막에 가려 있다 (정산 판은 S4 의 일이다). 그때의 침대는 막과 정산의 글을 잠깐 걷고 찍는다 (이름에 -lifted).
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class BedSleepCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10h-s3-";
        private const string PngExtension = ".png";
        private const string FurSectionId = "fur";
        private const int ExpandedLevel = 1;
        private const int Bond = 6;
        private const int SecondDay = 2;
        private const int OneAwayDay = 1;

        // 내려앉는 0.18 초와 깨어나 통 튀는 0.26 초를 나눠 찍는 때 (초). 어두워지는 0.6 초의 앞머리다.
        private static readonly float[] s_settleTimes = { 0.05f, 0.1f, 0.15f, 0.22f, 0.35f };
        private static readonly float[] s_wakeTimes = { 0.07f, 0.13f, 0.2f, 0.3f };

        // 다시 밝아지는 0.6 초 가운데 침대의 고양이가 보이는 때 (초).
        private const float BrighteningShotSeconds = 0.4f;

        // 24:00 에 쓰러진 고양이가 검어지는 도중 (초).
        private const float ForcedDarkeningShotSeconds = 0.25f;

        private readonly Vector2Int _bedCell = new Vector2Int(1, 5);
        private readonly Vector2Int _below = new Vector2Int(1, 4);
        private readonly Vector2Int _right = new Vector2Int(2, 5);
        private readonly Vector2Int _elsewhere = new Vector2Int(5, 3);

        [UnityTest]
        public IEnumerator Capture_SelfSleep(
            [Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur, [Values(false, true)] bool fromRight)
        {
            string directory = RequireDirectory();
            Vector2Int stand = fromRight ? _right : _below;
            yield return LoadHome(false, stand, null, FurSectionId, FurJson(fur));
            string name = "self-" + fur + (fromRight ? "-right" : "-below");
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                StandFacing(stand, _bedCell - stand);
                yield return null;
                Save(view, directory, name + "-0-before");

                Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
                yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                BedSleepSpot spot = FindSpot();
                PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => spot.IsShown, "자는 자리가 켜짐");
                yield return ShootAt(view, directory, name + "-1-settle", s_settleTimes);

                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");
                yield return SaveLifted(view, directory, name + "-2-summary-lifted");
                yield return WakeShots(view, directory, name);
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_ForcedSleep([Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur)
        {
            string directory = RequireDirectory();
            yield return LoadHome(false, _elsewhere, null, FurSectionId, FurJson(fur));
            string name = "forced-" + fur;
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                RequestSleep(true);
                yield return ShootAt(view, directory, name + "-1-darkening", new[] { ForcedDarkeningShotSeconds });
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");
                yield return SaveLifted(view, directory, name + "-2-summary-lifted");
                yield return WakeShots(view, directory, name);
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_Away([Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur)
        {
            string directory = RequireDirectory();
            yield return LoadHome(false, _elsewhere, null, FurSectionId, FurJson(fur));
            string name = "away-" + fur;
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                Assert.IsTrue(Cycle.SkipAhead(OneAwayDay, true), "그동안의 흐름이 시작되지 않았다");
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "그동안의 정산 패널이 열림");
                yield return SaveLifted(view, directory, name + "-2-summary-lifted");
                yield return WakeShots(view, directory, name);
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_ExpandedHome([Values(false, true)] bool isWide)
        {
            string directory = RequireDirectory();
            yield return LoadHome(
                false, _below, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "전제: 넓힌 집이다");
            string name = "large" + (isWide ? "-wide" : "-se");
            PhoneView view = isWide
                ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(isWide);
                StandFacing(_below, Vector2Int.up);
                yield return null;
                Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
                yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                BedSleepSpot spot = FindSpot();
                PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => spot.IsShown, "자는 자리가 켜짐");
                yield return ShootAt(view, directory, name + "-1-settle", new[] { s_settleTimes[s_settleTimes.Length - 1] });
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");
                yield return SaveLifted(view, directory, name + "-2-summary-lifted");
                yield return DismissSummary();
                Save(view, directory, name + "-4-awake");
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_PetInFrontOfBed()
        {
            string directory = RequireDirectory();
            yield return LoadPets(
                false,
                PlayModeTestHelpers.HomeRegionId,
                _right,
                SecondDay,
                null,
                PlayModeTestHelpers.PetsJson(
                    PlayModeTestHelpers.SparrowPetId,
                    PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, Bond, SecondDay)));
            Pet pet = PetObject(Pets.IndexOf(PlayModeTestHelpers.SparrowPetId));
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                StandFacing(_right, Vector2Int.left);
                yield return null;
                Assert.IsTrue(Act(), "침대를 본 동작이 거절됐다");
                yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠 확인 창이 열림");
                PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");

                // 동반이 침대 앞 칸의 가운데와, 그 칸에서 침대에 가장 가까운 자리 (윗변에서 몸의 반지름) 에 선 모습. 자는 자리보다 앞이어야 한다.
                Region region = World.CurrentRegion;
                pet.transform.position = region.CellToWorld(_below);
                yield return SaveLifted(view, directory, "pet-front-center-lifted");
                pet.transform.position = region.CellToWorld(_below) + new Vector3(0f, 0.2f, 0f);
                yield return SaveLifted(view, directory, "pet-front-near-lifted");
                yield return DismissSummary();
            }
            finally
            {
                view.End();
            }

            // 24:00 에 쓰러진 뒤 동반이 스스로 선 자리.
            RequestSleep(true);
            view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 열림");
                yield return SaveLifted(view, directory, "pet-forced-lifted");
                yield return DismissSummary();
                Save(view, directory, "pet-forced-awake");
            }
            finally
            {
                view.End();
            }
        }

        private static string FurJson(string furId)
        {
            return "{\"_furId\":\"" + furId + "\"}";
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

        private BedSleepSpot FindSpot()
        {
            Assert.IsTrue(World.CurrentRegion.TryFindInteractable(out Bed bed), "집에 침대가 없다");
            Assert.IsNotNull(bed.SleepSpot, "침대에 자는 자리가 없다");
            return bed.SleepSpot;
        }

        private static void Save(PhoneView view, string directory, string name)
        {
            view.Save(Path.Combine(directory, FilePrefix + name + PngExtension));
        }

        // 지금부터 그 때들 (초, 실제 시간) 에 한 장씩 남긴다. 이름 끝에 밀리초를 붙인다.
        private static IEnumerator ShootAt(PhoneView view, string directory, string name, float[] times)
        {
            float start = Time.realtimeSinceStartup;
            foreach (float time in times)
            {
                while (Time.realtimeSinceStartup - start < time)
                {
                    yield return null;
                }

                Save(view, directory, name + "-" + Mathf.RoundToInt(time * 1000f).ToString("000"));
            }
        }

        // 정산이 뜬 동안의 방: 검은 막과 정산의 글을 잠깐 걷고 찍은 뒤 되돌린다.
        private IEnumerator SaveLifted(PhoneView view, string directory, string name)
        {
            CanvasGroup fader = Object.FindAnyObjectByType<ScreenFader>().GetComponent<CanvasGroup>();
            float alpha = fader.alpha;
            fader.alpha = 0f;
            SummaryPanel.gameObject.SetActive(false);
            yield return null;
            Save(view, directory, name);
            SummaryPanel.gameObject.SetActive(true);
            fader.alpha = alpha;
        }

        // 정산을 닫고, 밝아지는 도중의 침대와 깨어나 통 튀는 틀을 남긴다.
        private IEnumerator WakeShots(PhoneView view, string directory, string name)
        {
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return ShootAt(view, directory, name + "-3-brightening", new[] { BrighteningShotSeconds });
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "정산을 닫은 뒤 흐름이 끝남");
            yield return ShootAt(view, directory, name + "-4-awake", s_wakeTimes);
        }
    }
}
