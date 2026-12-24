namespace CatGames.CatMakja.Net
{
    /// <summary>턴을 접은 까닭. 셋 다 "기기들의 확정 세계가 같다고 볼 수 없다" 이고 같은 방식으로 접는다.</summary>
    public enum DesyncCause : byte
    {
        None = 0,

        /// <summary>같은 프레임의 확정 해시가 다르다.</summary>
        Hash,

        /// <summary>턴의 끝이 다르다: 한쪽이 끝난 프레임을 다른 쪽이 끝나지 않고 지났거나, 끝 프레임이나 끝 해시가 다르다.</summary>
        End,

        /// <summary>링크는 살아 있는데 진전이 없는 채로 기한이 지났다 (마지막 그물).</summary>
        Stalled,
    }
}
