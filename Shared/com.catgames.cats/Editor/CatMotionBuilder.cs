using System;
using UnityEditor;
using UnityEngine;

namespace CatGames.Cats.Editor
{
    /// <summary>
    /// 표준 상태 열의 그리는 법(SO_CatMotion_Standard)을 만든다. 아래 표가 값의 원본이다: 고칠 때는 에셋이 아니라 표를 고치고 다시 실행한다.
    /// 같은 경로를 덮어쓰므로 두 번 돌려도 같은 에셋이다.
    /// </summary>
    public static class CatMotionBuilder
    {
        /// <summary>표준 표의 에셋 경로.</summary>
        public const string StandardMotionPath = "Packages/com.catgames.cats/Runtime/Animation/SO_CatMotion_Standard.asset";

        [MenuItem("CatGames/Cats/Rebuild Standard Motion (overwrites)")]
        public static void Build()
        {
            CatStateMotion[] states = CreateStandardStates();
            var motion = AssetDatabase.LoadAssetAtPath<CatMotion>(StandardMotionPath);
            if (motion == null)
            {
                motion = ScriptableObject.CreateInstance<CatMotion>();
                AssetDatabase.CreateAsset(motion, StandardMotionPath);
            }

            motion.SetStates(states);
            if (!motion.IsValid(out string error))
            {
                throw new InvalidOperationException("표준 표가 틀렸다: " + error);
            }

            EditorUtility.SetDirty(motion);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 표준 표. 상태의 번호 순서다. 고양이의 몸은 약 1.5 유닛, 걷기는 초당 2–4 칸이다.
        /// 화면을 보고 정한 출발값이고 캡처(상태 열 시트)를 보며 고친다.
        /// </summary>
        public static CatStateMotion[] CreateStandardStates()
        {
            return new[]
            {
                // 가만히: 앉아서 천천히 숨쉬기.
                new CatStateMotion(CatAnimState.Idle, CatPose.Stand, breath: 0.025f, breathsPerSecond: 0.5f),

                // 걷기: 옆모습으로 통통 튀고 발이 닿을 때 살짝 눌린다.
                new CatStateMotion(CatAnimState.Walk, CatPose.Walk, hopHeight: 0.07f, hopsPerSecond: 4f, squash: 0.06f),

                // 달리기: 더 높고 빠르게.
                new CatStateMotion(CatAnimState.Run, CatPose.Walk, hopHeight: 0.11f, hopsPerSecond: 6f, squash: 0.08f),

                // 뛰어오름: 위에 떠서 세로로 늘어난다.
                new CatStateMotion(CatAnimState.Jump, CatPose.Happy, lift: 0.3f, stretch: 0.08f),

                // 떨어짐: 조금 낮게, 덜 늘어난다.
                new CatStateMotion(CatAnimState.Fall, CatPose.Happy, lift: 0.15f, stretch: 0.04f),

                // 내려앉음: 눌렸다가 펴진다.
                new CatStateMotion(CatAnimState.Land, CatPose.Stand, stretch: -0.12f, onceSeconds: 0.25f, fadesOut: true),

                // 기쁨: 제자리에서 세 번 뛴다 (한 번만 그리면 세 번째 착지에서 끝난다).
                new CatStateMotion(CatAnimState.Happy, CatPose.Happy, hopHeight: 0.22f, hopsPerSecond: 2.5f, squash: 0.08f, onceSeconds: 1.2f),

                // 슬픔: 얕게 숨쉬고 천천히 흔들린다.
                new CatStateMotion(CatAnimState.Sad, CatPose.Sad, breath: 0.015f, breathsPerSecond: 0.3f, swayDegrees: 2f, swaysPerSecond: 0.25f),

                // 잠: 몸을 말고 깊고 느리게 숨쉰다.
                new CatStateMotion(CatAnimState.Sleep, CatPose.Sleep, breath: 0.035f, breathsPerSecond: 0.25f),

                // 아픔: 시무룩한 자세로 떨다가 잦아든다.
                new CatStateMotion(CatAnimState.Hurt, CatPose.Sad, shake: 0.05f, shakesPerSecond: 12f, onceSeconds: 0.4f, fadesOut: true),
            };
        }
    }
}
