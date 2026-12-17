using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>한 순간의 메모리: 엔진이 쓰는 것, C# 이 쓰는 것, 텍스처와 소리. 쓰지 않는 에셋을 내린 뒤에 잰다.</summary>
    internal readonly struct SoakMemory
    {
        private const float Megabyte = 1024f * 1024f;

        private readonly float _engine;
        private readonly float _managed;
        private readonly float _textures;
        private readonly float _sounds;

        private SoakMemory(float engine, float managed, float textures, float sounds)
        {
            _engine = engine;
            _managed = managed;
            _textures = textures;
            _sounds = sounds;
        }

        public static SoakMemory Read()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            return new SoakMemory(
                Profiler.GetTotalAllocatedMemoryLong() / Megabyte, GC.GetTotalMemory(false) / Megabyte, Size<Texture>(), Size<AudioClip>());
        }

        public string Since(SoakMemory start)
        {
            return $"엔진 {start._engine:F1} → {_engine:F1} MB, C# {start._managed:F1} → {_managed:F1} MB, 텍스처 {start._textures:F1} → {_textures:F1} MB, 소리 {start._sounds:F1} → {_sounds:F1} MB";
        }

        /// <summary>엔진의 메모리가 start 보다 megabytes 넘게 늘었는가.</summary>
        public bool EngineGrewOver(float megabytes, SoakMemory start)
        {
            return _engine - start._engine >= megabytes;
        }

        /// <summary>editorShare 는 에디터만 쥐고 있는 C# 메모리의 몫이다.</summary>
        public void AssertGrewLessThan(float megabytes, SoakMemory start, float editorShare = 0f)
        {
            AssertGrew(start, megabytes, megabytes + editorShare);
        }

        /// <summary>엔진과 C# 의 문턱을 따로 준다. 에디터에서 엔진의 값은 앞서 돈 테스트에 따라 ±10 MB 흔들리고 (실측), C# 의 값은 1 MB 안에서 흔들린다.</summary>
        public void AssertGrew(SoakMemory start, float engineLimit, float managedLimit)
        {
            Assert.Less(_engine - start._engine, engineLimit, "엔진의 메모리가 늘었다: " + Since(start));
            Assert.Less(_managed - start._managed, managedLimit, "C# 의 메모리가 늘었다: " + Since(start));
        }

        private static float Size<T>() where T : UnityEngine.Object
        {
            long sum = 0;
            foreach (T each in Resources.FindObjectsOfTypeAll<T>()) sum += Profiler.GetRuntimeMemorySizeLong(each);
            return sum / Megabyte;
        }
    }
}
