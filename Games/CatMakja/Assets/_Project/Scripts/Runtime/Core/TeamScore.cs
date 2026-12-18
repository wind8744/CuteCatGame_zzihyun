namespace CatGames.CatMakja.Core
{
    /// <summary>한 팀의 기록: 아직 없거나, 완주한 시간이거나, 간 거리의 몫.</summary>
    public readonly struct TeamScore
    {
        public TeamScore(bool isFinished, float seconds, float progress)
        {
            Exists = true;
            IsFinished = isFinished;
            Seconds = seconds;
            Progress = progress;
        }

        /// <summary>이 팀이 달리고 있거나 달렸으면 true.</summary>
        public bool Exists { get; }
        public bool IsFinished { get; }
        public float Seconds { get; }

        /// <summary>간 거리 (0..1).</summary>
        public float Progress { get; }
    }
}
