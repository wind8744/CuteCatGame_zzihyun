using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Profiling;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 한 순간의 메모리: 엔진이 쓰는 것, C# 이 쓰는 것, 텍스처와 소리. 쓰지 않는 에셋을 내린 뒤에 잰다.
    /// 에디터에서는 에디터만 쥐는 죽은 UnityEvent 의 기록을 먼저 걷는다: 게임이 쥔 것만 남는다.
    /// </summary>
    internal readonly struct SoakMemory
    {
        private const float Megabyte = 1024f * 1024f;
        private const string EditorEventList = "s_UnityEvents";

        private readonly float _engine;
        private readonly float _managed;
        private readonly float _textures;
        private readonly float _sounds;
        private readonly int _editorEvents;
        private readonly float _editorHeld;

        private SoakMemory(float engine, float managed, float textures, float sounds, int editorEvents, float editorHeld)
        {
            _engine = engine;
            _managed = managed;
            _textures = textures;
            _sounds = sounds;
            _editorEvents = editorEvents;
            _editorHeld = editorHeld;
        }

        public static SoakMemory Read()
        {
            Collect();
            float held = GC.GetTotalMemory(false) / Megabyte;
            int editorEvents = ForgetDeadEditorEvents();
            if (editorEvents > 0) Collect();
            float managed = GC.GetTotalMemory(false) / Megabyte;
            return new SoakMemory(
                Profiler.GetTotalAllocatedMemoryLong() / Megabyte, managed, Size<Texture>(), Size<AudioClip>(), editorEvents, held - managed);
        }

        public string Since(SoakMemory start)
        {
            return $"엔진 {start._engine:F1} → {_engine:F1} MB, C# {start._managed:F1} → {_managed:F1} MB, 텍스처 {start._textures:F1} → {_textures:F1} MB, 소리 {start._sounds:F1} → {_sounds:F1} MB"
                + $" (재기 전에 걷은 에디터의 UnityEvent 기록: 처음 {start._editorEvents} 개 {start._editorHeld:F1} MB, 끝 {_editorEvents} 개 {_editorHeld:F1} MB)";
        }

        /// <summary>엔진의 메모리가 start 보다 megabytes 넘게 늘었는가.</summary>
        public bool EngineGrewOver(float megabytes, SoakMemory start)
        {
            return _engine - start._engine >= megabytes;
        }

        /// <summary>엔진도 C# 도 start 보다 megabytes 넘게 늘지 않았다.</summary>
        public void AssertGrewLessThan(float megabytes, SoakMemory start)
        {
            AssertGrew(start, megabytes, megabytes);
        }

        /// <summary>엔진과 C# 의 문턱을 따로 준다. 에디터에서 엔진의 값은 앞서 돈 테스트에 따라 ±10 MB 흔들리고 (실측), C# 의 값은 1 MB 안에서 흔들린다.</summary>
        public void AssertGrew(SoakMemory start, float engineLimit, float managedLimit)
        {
            Assert.Less(_engine - start._engine, engineLimit, "엔진의 메모리가 늘었다: " + Since(start));
            Assert.Less(_managed - start._managed, managedLimit, "C# 의 메모리가 늘었다: " + Since(start));
        }

        private static void Collect()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        // 에디터의 UnityEventBase 는 역직렬화한 UnityEvent 마다 (씬을 열 때의 단추·토글·LocalizeStringEvent 하나하나) 약한 참조를 정적 목록에 적고,
        // 플레이 모드에 들어설 때만 비운다 (6000.6.3f1 의 에디터 UnityEngine.CoreModule. 플레이어의 dll 에는 이 목록이 없다).
        // 시험 실행은 통째로 한 번의 플레이라 끝없이 쌓인다: 기록 하나에 113 바이트, 맵 한 번 오가는 데 2,024 개 (0.22 MB), 전체 실행의 사백 번째 시험쯤에는 백만 개다.
        // 기록의 수가 2 의 거듭제곱을 넘을 때는 배열이 두 배가 되어 한 번에 뛴다: 2^20 앞뒤에서 +8.0 MB 가 두 번이다 (모두 2026-12-26 실측).
        // 죽은 기록은 에디터도 쓰지 않으니 (산 것만 훑고 통째로 비운다) 걷어도 달라지는 것이 없다. 걷은 수를 돌려준다.
        private static int ForgetDeadEditorEvents()
        {
#if UNITY_EDITOR
            FieldInfo field = typeof(UnityEventBase).GetField(EditorEventList, BindingFlags.Static | BindingFlags.NonPublic);
            var events = field?.GetValue(null) as List<WeakReference<UnityEventBase>>;
            Assert.IsNotNull(events, $"에디터가 UnityEvent 를 적어 두는 목록 (UnityEventBase.{EditorEventList}) 을 찾지 못했다. Unity 가 바뀌었다: 에디터만 쥐는 C# 메모리를 다시 재야 한다");
            int dead = events.RemoveAll(each => !each.TryGetTarget(out _));
            events.TrimExcess();
            return dead;
#else
            return 0;
#endif
        }

        private static float Size<T>() where T : UnityEngine.Object
        {
            long sum = 0;
            foreach (T each in Resources.FindObjectsOfTypeAll<T>()) sum += Profiler.GetRuntimeMemorySizeLong(each);
            return sum / Megabyte;
        }
    }
}
