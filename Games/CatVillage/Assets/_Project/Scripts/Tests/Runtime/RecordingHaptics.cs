using System.Collections.Generic;
using CatGames.Haptics;

namespace CatGames.CatVillage.Tests
{
    /// <summary>울린 진동을 적어 두는 가짜. 자리를 미리 잡아 두어 할당 검사에 섞이지 않는다.</summary>
    internal sealed class RecordingHaptics : IHaptics
    {
        private const int Capacity = 256;

        internal RecordingHaptics(bool isSupported = true)
        {
            IsSupported = isSupported;
        }

        /// <summary>울린 순서대로의 종류.</summary>
        internal List<HapticKind> Kinds { get; } = new List<HapticKind>(Capacity);

        public bool IsSupported { get; }

        public void Play(HapticKind kind)
        {
            Kinds.Add(kind);
        }
    }
}
