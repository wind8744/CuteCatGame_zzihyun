#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.Cats;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 고양이마다(플레이어는 털마다) 표준 상태 열 10개를 한 장에 그려 PNG 로 남긴다 (M10b S3). 열은 상태(Idle Walk Run Jump Fall Land Happy Sad Sleep Hurt),
    /// 행은 그 상태에 들어간 뒤 0.06·0.12·0.2 초다. 가는 가로줄이 발바닥(뿌리)의 높이다.
    /// 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class CatStateCaptureTests : SceneTestBase
    {
        private const string PoseSetsFolder = "Packages/com.catgames.cats/Runtime/PoseSets/";
        private const string MotionPath = "Packages/com.catgames.cats/Runtime/Animation/SO_CatMotion_Standard.asset";
        private const string FileName = "cat_states_{0}.png";
        private const float CellWidth = 1.7f;
        private const float CellHeight = 2.1f;
        private const float FeetMargin = 0.25f;
        private const float LineThickness = 0.02f;
        private const int PixelsPerUnit = 100;

        private static readonly string[] s_poseSets =
        {
            "SO_CatPoseSet_HeroCheeseTabby", "SO_CatPoseSet_HeroTuxedo", "SO_CatPoseSet_HeroGreyTabby",
            "SO_CatPoseSet_Mochi", "SO_CatPoseSet_Nabi", "SO_CatPoseSet_Kkami",
        };

        private static readonly float[] s_sampleSeconds = { 0.06f, 0.12f, 0.2f };
        private static readonly Color s_background = new Color(0.80f, 0.88f, 0.80f, 1f);
        private static readonly Color32 s_lineColor = new Color32(90, 110, 90, 255);

        [UnityTest]
        public IEnumerator Capture_SavesStateSheetPerCatWhenRequested([ValueSource(nameof(s_poseSets))] string poseSetName)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            RenderRig.Require();
            Directory.CreateDirectory(directory);

            // 프레임이 돌아도 Update 가 시간을 흘리지 않게 한다. 찍을 순간은 Tick 으로 정한다.
            FreezeTime();
            var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(PoseSetsFolder + poseSetName + ".asset");
            var motion = AssetDatabase.LoadAssetAtPath<CatMotion>(MotionPath);
            Assert.IsNotNull(poses, poseSetName);
            Assert.IsNotNull(motion, MotionPath);

            int columns = CatMotion.StateCount;
            int rows = s_sampleSeconds.Length;
            int width = Mathf.RoundToInt(columns * CellWidth * PixelsPerUnit);
            int height = Mathf.RoundToInt(rows * CellHeight * PixelsPerUnit);
            var center = new Vector2(columns * CellWidth * 0.5f, rows * CellHeight * 0.5f);
            using (var rig = new RenderRig(width, height, rows * CellHeight * 0.5f, center, s_background))
            {
                for (int row = 0; row < rows; row++)
                {
                    // 위 행이 먼저(짧은 시간)다.
                    float feetY = (rows - 1 - row) * CellHeight + FeetMargin;
                    Line(rig, new Vector2(center.x, feetY), columns * CellWidth);
                    for (int column = 0; column < columns; column++)
                    {
                        var state = (CatAnimState)column;
                        CatAnimator animator = CreateCat(rig, poses, motion, new Vector2((column + 0.5f) * CellWidth, feetY));
                        if (motion.Get(state).OnceSeconds > 0f && state != CatAnimState.Happy)
                        {
                            animator.PlayOnce(state);
                        }
                        else
                        {
                            animator.SetState(state);
                        }

                        animator.Tick(s_sampleSeconds[row]);
                    }
                }

                yield return null;

                string path = Path.Combine(directory, string.Format(FileName, poseSetName.Replace("SO_CatPoseSet_", string.Empty)));
                rig.Save(path);
                Assert.IsTrue(File.Exists(path), path);
            }
        }

        private static CatAnimator CreateCat(RenderRig rig, CatPoseSet poses, CatMotion motion, Vector2 feet)
        {
            var root = rig.Own(new GameObject(poses.name));
            root.SetActive(false);
            root.transform.position = feet;
            var body = new GameObject("Sprite");
            body.transform.SetParent(root.transform, false);
            var renderer = body.AddComponent<SpriteRenderer>();
            var animator = root.AddComponent<CatAnimator>();
            var serialized = new SerializedObject(animator);
            serialized.FindProperty("_renderer").objectReferenceValue = renderer;
            serialized.FindProperty("_poses").objectReferenceValue = poses;
            serialized.FindProperty("_motion").objectReferenceValue = motion;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(true);
            return animator;
        }

        private static void Line(RenderRig rig, Vector2 center, float length)
        {
            var line = rig.Own(new GameObject("Feet"));
            line.transform.position = center;
            var renderer = line.AddComponent<SpriteRenderer>();
            renderer.sprite = rig.SolidSprite(
                Mathf.RoundToInt(length * PixelsPerUnit), Mathf.Max(1, Mathf.RoundToInt(LineThickness * PixelsPerUnit)),
                s_lineColor, new Vector2(0.5f, 0.5f), PixelsPerUnit);
            renderer.sortingOrder = -1;
        }
    }
}
#endif
