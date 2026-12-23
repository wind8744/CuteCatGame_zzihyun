namespace CatGames.CatGolf.Sim
{
    /// <summary>한 타의 입력. 이것만 있으면 같은 판이 다시 나온다 (허브 §16.3).</summary>
    public readonly struct StrokeRecord
    {
        public StrokeRecord(ShotInput shot, int pounceTick, PounceInput pounce)
        {
            Shot = shot;
            PounceTick = pounceTick;
            Pounce = pounce;
        }

        public ShotInput Shot { get; }

        /// <summary>덮치기를 놓은 틱. 안 덮쳤으면 Pounce.Kind 가 None 이다.</summary>
        public int PounceTick { get; }
        public PounceInput Pounce { get; }
    }
}
