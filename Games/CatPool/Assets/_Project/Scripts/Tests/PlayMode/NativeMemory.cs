#if UNITY_EDITOR
using System;
using System.IO;
using Unity.Profiling.Memory;
using UnityEditor.Profiling.Memory.Experimental;
using UnityEngine;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 엔진의 메모리를 주인별로 센다. 에디터에서만 있는 GizmoManager 의 버퍼는 화면 없이 도는 동안 비워지지 않고 두 배씩 커져서 (8 MB 까지 봤다) 따로 센다.
    /// 플레이어에는 없는 것이라 게임이 새는지를 볼 때는 뺀다.
    /// </summary>
    public sealed class NativeMemory
    {
        private const string EditorOnly = "GizmoManager";
        private const string FileName = "catpool-soak.snap";
        private const float Megabyte = 1024f * 1024f;

        private readonly string _path = Path.Combine(Application.temporaryCachePath, FileName);
        private bool _isWritten;

        /// <summary>찍기가 끝났는지.</summary>
        public bool IsDone { get; private set; }

        /// <summary>에디터만의 버퍼 (MB).</summary>
        public float Gizmos { get; private set; }

        /// <summary>찍기를 시작한다. <see cref="IsDone"/> 이 될 때까지 프레임을 보낸다.</summary>
        public void Take()
        {
            MemoryProfiler.TakeSnapshot(_path, OnTaken, CaptureFlags.NativeObjects | CaptureFlags.NativeAllocations);
        }

        /// <summary>찍은 파일을 읽어 센 뒤 지운다.</summary>
        public void Read()
        {
            if (!_isWritten) throw new InvalidOperationException("메모리를 찍지 못했다");
            try
            {
                Gizmos = SumEditorOnly() / Megabyte;
            }
            finally
            {
                File.Delete(_path);
            }
        }

        private void OnTaken(string path, bool isWritten)
        {
            _isWritten = isWritten;
            IsDone = true;
        }

        // 새 읽기 API 는 따로 까는 패키지에만 있다
#pragma warning disable 0618
        private float SumEditorOnly()
        {
            using (PackedMemorySnapshot snapshot = PackedMemorySnapshot.Load(_path))
            {
                uint rootCount = snapshot.nativeRootReferences.GetNumEntries();
                var ids = new long[rootCount];
                var names = new string[rootCount];
                snapshot.nativeRootReferences.id.GetEntries(0, rootCount, ref ids);
                snapshot.nativeRootReferences.objectName.GetEntries(0, rootCount, ref names);
                int root = Array.IndexOf(names, EditorOnly);
                if (root < 0) return 0f;

                uint count = snapshot.nativeAllocations.GetNumEntries();
                var owners = new long[count];
                var sizes = new ulong[count];
                snapshot.nativeAllocations.rootReferenceId.GetEntries(0, count, ref owners);
                snapshot.nativeAllocations.size.GetEntries(0, count, ref sizes);
                float sum = 0f;
                for (int i = 0; i < owners.Length; i++)
                {
                    if (owners[i] == ids[root]) sum += sizes[i];
                }

                return sum;
            }
        }
#pragma warning restore 0618
    }
}
#endif
