namespace CatGames.Core.Audio
{
    /// <summary>튼 소리 하나를 가리킨다. 그 소리가 끝나거나 다른 소리에 자리를 내주면 저절로 낡아, 낡은 손잡이로 부른 것은 아무 일도 하지 않는다.</summary>
    public readonly struct SoundHandle
    {
        internal SoundHandle(int voice, int generation)
        {
            Voice = voice;
            Generation = generation;
        }

        /// <summary>소리가 나기는 했으면 true (수 제한에 걸려 틀지 않았으면 false).</summary>
        public bool IsValid => Generation > 0;

        internal int Voice { get; }
        internal int Generation { get; }
    }
}
