using System.Collections.Generic;
using CatGames.Haptics;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>울린 진동을 적어 두는 가짜.</summary>
    internal sealed class RecordingHaptics : IHaptics
    {
        public List<HapticKind> Kinds { get; } = new List<HapticKind>();
        public bool IsSupported => true;

        public void Play(HapticKind kind)
        {
            Kinds.Add(kind);
        }
    }
}
