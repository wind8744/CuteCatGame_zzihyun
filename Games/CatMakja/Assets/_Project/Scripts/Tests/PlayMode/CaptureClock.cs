using System;
using System.Collections;
using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 그림을 남기는 실행 (CATMAKJA_CAPTURE_DIR) 의 시계: 같은 코드의 두 실행이 같은 그림을 내게 시간을 프레임 수에 묶는다.
    /// 프레임마다 판의 시간 (Time.deltaTime, captureDeltaTime 이 정한다) 과 화면의 시간 (ScreenClock) 이 1/60 초씩 흐른다.
    /// 씬을 읽는 동안에는 화면의 시간을 세운다 (Freeze): 읽는 데 드는 프레임 수는 실행마다 다르다. 다 읽으면 0 에서 다시 센다.
    /// Time.unscaledDeltaTime 은 captureDeltaTime 을 따르지 않는다 (실측 6000.6): 화면의 시간을 ScreenClock 으로 읽는 까닭이다.
    /// 그림을 남기지 않는 실행에서는 아무것도 하지 않는다: 시험이 보던 시간 그대로다.
    /// </summary>
    internal static class CaptureClock
    {
        public const string DirVariable = "CATMAKJA_CAPTURE_DIR";

        private const float Frame = 1f / 60f;

        /// <summary>그림을 남기는 실행인가.</summary>
        public static bool IsOn => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(DirVariable));

        /// <summary>시험 하나의 처음에 부른다.</summary>
        public static void Begin()
        {
            if (!IsOn) return;
            Time.captureDeltaTime = Frame;
            if (UnityEngine.Object.FindAnyObjectByType<Ticker>() == null)
            {
                var ticker = new GameObject("CaptureClock");
                UnityEngine.Object.DontDestroyOnLoad(ticker);
                ticker.AddComponent<Ticker>();
            }

            Freeze();
        }

        /// <summary>시험 하나의 끝에 부른다.</summary>
        public static void End()
        {
            if (!IsOn) return;
            Time.captureDeltaTime = 0f;
            ScreenClock.Release();
            Ticker ticker = UnityEngine.Object.FindAnyObjectByType<Ticker>();
            if (ticker != null) UnityEngine.Object.Destroy(ticker.gameObject);
        }

        /// <summary>화면의 시간을 0 에 세운다. 씬을 읽기 시작할 때 부른다.</summary>
        public static void Freeze()
        {
            Ticker ticker = IsOn ? UnityEngine.Object.FindAnyObjectByType<Ticker>() : null;
            if (ticker == null) return;
            ticker.IsFrozen = true;
            ScreenClock.Hold(0f, 0f);
        }

        /// <summary>화면의 시간이 다시 흐른다. 씬을 다 읽은 뒤에 부른다.</summary>
        public static void Thaw()
        {
            Ticker ticker = IsOn ? UnityEngine.Object.FindAnyObjectByType<Ticker>() : null;
            if (ticker != null) ticker.IsFrozen = false;
        }

        /// <summary>화면의 시간으로 그만큼 기다린다. 그림을 남기는 실행에서는 프레임 수로 세고, 아니면 실제 시간이다.</summary>
        public static IEnumerator Wait(float seconds)
        {
            if (!IsOn)
            {
                yield return new WaitForSecondsRealtime(seconds);
                yield break;
            }

            int frames = Mathf.CeilToInt(seconds / Frame);
            for (int i = 0; i < frames; i++) yield return null;
        }

        // 다른 컴포넌트보다 먼저 돈다: 그 프레임의 꾸밈이 모두 같은 시각을 읽는다
        [DefaultExecutionOrder(-30000)]
        private sealed class Ticker : MonoBehaviour
        {
            public bool IsFrozen { get; set; }

            private void Update()
            {
                if (!IsFrozen) ScreenClock.Hold(ScreenClock.Now + Frame, Frame);
            }
        }
    }
}
