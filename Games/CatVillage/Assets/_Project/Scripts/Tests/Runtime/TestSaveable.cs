using CatGames.Core.Save;

namespace CatGames.CatVillage.Tests
{
    /// <summary>테스트가 세이브 파일을 심거나 섹션을 읽어 낼 때 쓰는 가짜 섹션 주인.</summary>
    internal sealed class TestSaveable : ISaveable
    {
        public TestSaveable(string saveId, int saveVersion, string json)
        {
            SaveId = saveId;
            SaveVersion = saveVersion;
            Json = json;
        }

        public string SaveId { get; }

        public int SaveVersion { get; }

        /// <summary>CaptureState 가 돌려줄 값. null 이면 섹션을 건드리지 않는다.</summary>
        public string Json { get; set; }

        /// <summary>RestoreState 로 받은 JSON. 받은 적이 없으면 null.</summary>
        public string RestoredJson { get; private set; }

        /// <summary>RestoreState 로 받은 섹션의 버전. 받은 적이 없으면 0.</summary>
        public int RestoredVersion { get; private set; }

        public string CaptureState()
        {
            return Json;
        }

        public void RestoreState(int version, string json)
        {
            RestoredJson = json;
            RestoredVersion = version;
        }
    }
}
