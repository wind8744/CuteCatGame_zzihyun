namespace CatGames.CatMakja.Sim
{
    /// <summary>한 턴의 기록: 완주했으면 틱 수, 아니면 가장 멀리 간 거리의 몫 (허브 §4.3).</summary>
    public readonly struct TurnRecord
    {
        public TurnRecord(bool finished, int ticks, float progress)
        {
            Finished = finished;
            Ticks = ticks;
            Progress = progress;
        }

        public bool Finished { get; }
        public int Ticks { get; }
        public float Progress { get; }
        public float Seconds => Ticks * SimTuning.Dt;
    }
}
