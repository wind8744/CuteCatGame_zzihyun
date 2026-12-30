using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가구 위에서 쉬는 고양이 (M10h S6) 를 가장 작은 폰 화면(SE)으로 남긴다: 밟는 가구 전부 × 세 털색으로 서 있기 → 옮겨 앉기 → 쉬기 → 깨기.
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class PlayerRestCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10h-s6-";
        private const string PngExtension = ".png";
        private const string FurSectionId = "fur";

        // 옮겨 앉는 0.25 초의 가운데, 다 앉은 뒤, 깬 프레임 뒤의 첫 걸음 (초).
        private const float SettlingShotSeconds = 0.12f;
        private const float RestingShotSeconds = 1f;
        private const float WalkingShotSeconds = 0.12f;

        private static readonly string[] s_furniture =
        {
            PlayModeTestHelpers.RugItemId, PlayModeTestHelpers.WelcomeRugItemId, PlayModeTestHelpers.CatnipPillowItemId,
        };

        private readonly Vector2Int _cell = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator Capture_StandRestWake(
            [ValueSource(nameof(s_furniture))] string id, [Values("CheeseTabby", "Tuxedo", "GreyTabby")] string fur)
        {
            string directory = RequireDirectory();
            yield return LoadHome(
                false,
                _cell,
                null,
                FurSectionId,
                "{\"_furId\":\"" + fur + "\"}",
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(0, PlayModeTestHelpers.PieceJson(id, _cell.x, _cell.y)));
            _ = Pad;
            PlayerRest rest = Object.FindAnyObjectByType<PlayerRest>();
            string name = id + "-" + fur;
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                StandFacing(_cell, Vector2Int.down);
                yield return null;
                Save(view, directory, name + "-0-stand");

                yield return PlayModeTestHelpers.WaitUntil(() => rest.IsResting, "쉬기 시작");
                yield return PlayModeTestHelpers.WaitForRealSeconds(SettlingShotSeconds);
                Save(view, directory, name + "-1-settling");
                yield return PlayModeTestHelpers.WaitForRealSeconds(RestingShotSeconds);
                Assert.IsTrue(rest.IsResting, "찍기 전에 깼다");
                Save(view, directory, name + "-2-rest");

                HoldStick(Vector2.right);
                yield return PlayModeTestHelpers.WaitUntil(() => !rest.IsResting, "스틱에 깸");
                Save(view, directory, name + "-3-wake");
                yield return PlayModeTestHelpers.WaitForRealSeconds(WalkingShotSeconds);
                Save(view, directory, name + "-4-walk");
                ReleaseStick();
                yield return null;
            }
            finally
            {
                view.End();
            }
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

        private static void Save(PhoneView view, string directory, string name)
        {
            view.Save(Path.Combine(directory, FilePrefix + name + PngExtension));
        }
    }
}
