using System;
using CatGames.Core.Save;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>세이브 테스트가 함께 쓰는 가짜 섹션 주인. 돌려줄 값과 받은 값을 기록하고, 요청하면 던진다.</summary>
    internal sealed class FakeSaveable : ISaveable
    {
        public FakeSaveable(string saveId, int saveVersion, string json)
        {
            SaveId = saveId;
            SaveVersion = saveVersion;
            Json = json;
        }

        public string SaveId { get; }

        public int SaveVersion { get; }

        /// <summary>CaptureState 가 돌려줄 값.</summary>
        public string Json { get; set; }

        public bool ThrowOnCapture { get; set; }

        public bool ThrowOnRestore { get; set; }

        /// <summary>CaptureState 가 불릴 때 먼저 실행된다 (재진입 테스트용).</summary>
        public Action OnCapture { get; set; }

        public int RestoreCount { get; private set; }

        public int RestoredVersion { get; private set; }

        public string RestoredJson { get; private set; }

        public string CaptureState()
        {
            OnCapture?.Invoke();
            if (ThrowOnCapture)
            {
                throw new InvalidOperationException("capture boom");
            }

            return Json;
        }

        public void RestoreState(int version, string json)
        {
            RestoreCount++;
            RestoredVersion = version;
            RestoredJson = json;
            if (ThrowOnRestore)
            {
                throw new InvalidOperationException("restore boom");
            }
        }
    }
}
