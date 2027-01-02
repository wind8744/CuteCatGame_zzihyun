#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>오래 돌린 앞뒤로 센 메모리와 오브젝트 (SoakTests, CaromSoakTests). 판이 닫혀 있을 때 센다.</summary>
    internal sealed class SceneCensus
    {
        private const float MostGrowth = 5f;
        private const float Megabyte = 1024f * 1024f;

        // 유니티의 GC 는 아무도 쥐지 않은 것도 한둘은 늦게 거둔다
        private const int MostLate = 2;

        /// <summary>다 셌는지.</summary>
        public bool IsDone { get; private set; }

        // 에디터만의 기즈모 버퍼를 뺀 것
        public float Engine { get; private set; }
        public float Gizmos { get; private set; }
        public float Managed { get; private set; }
        public int Objects { get; private set; }
        public int Sources { get; private set; }
        public int Meshes { get; private set; }
        public int Materials { get; private set; }
        public int Textures { get; private set; }
        public int Threads { get; private set; }

        /// <summary>안 쓰는 것을 거둔 뒤 센다.</summary>
        public IEnumerator Take()
        {
            for (int i = 0; i < 120; i++) yield return null;
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            yield return null;
            var memory = new NativeMemory();
            memory.Take();
            while (!memory.IsDone) yield return null;
            memory.Read();
            Gizmos = memory.Gizmos;
            Engine = Profiler.GetTotalAllocatedMemoryLong() / Megabyte - Gizmos;
            Managed = GC.GetTotalMemory(true) / Megabyte;
            Objects = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
            Sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).Length;
            Meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            Materials = Resources.FindObjectsOfTypeAll<Material>().Length;
            Textures = Resources.FindObjectsOfTypeAll<Texture>().Length;
            Threads = System.Diagnostics.Process.GetCurrentProcess().Threads.Count;
            IsDone = true;
        }

        /// <summary>그때부터 늘어난 것이 없다.</summary>
        public void AssertNoGrowthSince(SceneCensus start)
        {
            Assert.IsTrue(IsDone && start.IsDone, "전제: 둘 다 셌다");
            Assert.Less(Managed - start.Managed, MostGrowth, "C# 의 메모리가 늘었다");
            Assert.Less(Engine - start.Engine, MostGrowth, "엔진의 메모리가 늘었다");
            Assert.AreEqual(start.Objects, Objects, "오브젝트가 남는다");
            Assert.AreEqual(start.Sources, Sources, "소리의 재생기가 남는다");
            Assert.AreEqual(start.Meshes, Meshes, "메시가 남는다");
            Assert.AreEqual(start.Materials, Materials, "머티리얼이 남는다");
            Assert.AreEqual(start.Textures, Textures, "텍스처가 남는다");
            Assert.LessOrEqual(Threads, start.Threads + MostLate, "상대의 스레드가 남는다");
        }

        public override string ToString()
        {
            return $"엔진 {Engine:F1} MB (따로 에디터의 기즈모 {Gizmos:F1}), C# {Managed:F1} MB, 오브젝트 {Objects}, 재생기 {Sources}, 메시 {Meshes}, 머티리얼 {Materials}, 텍스처 {Textures}, 스레드 {Threads}";
        }
    }
}
#endif
