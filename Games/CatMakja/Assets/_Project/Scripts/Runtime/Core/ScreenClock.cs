using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 화면이 읽는 시간 (카드가 튀어 오르고 미끄러지는 것, 앉은 고양이의 숨, 손가락 그림의 깜빡임, 화면이 자리 잡기를 기다리는 것).
    /// 앱에서는 Time.unscaledTime 과 Time.unscaledDeltaTime 그대로다: 판이 멈춰도 (timeScale) 흐른다.
    /// 캡처 시험만 이 시간을 쥔다 (Hold): 실제 시간은 실행마다 다르게 흘러, 그대로 두면 같은 코드의 두 실행이 다른 그림을 낸다.
    /// 소리와 진동의 틈은 여기서 읽지 않는다 (그림에 닿지 않는다).
    /// </summary>
    public static partial class ScreenClock
    {
        [AutoStaticsCleanup] private static bool s_isHeld;
        [AutoStaticsCleanup] private static float s_now;
        [AutoStaticsCleanup] private static float s_delta;

        /// <summary>지금의 시각 (초).</summary>
        public static float Now => s_isHeld ? s_now : Time.unscaledTime;

        /// <summary>이 프레임에 흐른 시간 (초).</summary>
        public static float Delta => s_isHeld ? s_delta : Time.unscaledDeltaTime;

        /// <summary>시간을 그 값에 세운다 (시험만 부른다). 다시 부를 때까지 그대로다.</summary>
        internal static void Hold(float now, float delta)
        {
            s_isHeld = true;
            s_now = now;
            s_delta = delta;
        }

        /// <summary>앱의 시간으로 돌아간다.</summary>
        internal static void Release()
        {
            s_isHeld = false;
            s_now = 0f;
            s_delta = 0f;
        }
    }
}
