namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 지금 나야 할 것 (MusicPlan 이 낸다). 곡은 차례다: 그 차례에 아직 틀지 않았으면 튼다. 튼 곡은 차례가 지나도 제 끝까지 난다.
    /// 기본값은 모두 조용한 것이다 (잠든 동안).
    /// </summary>
    public readonly struct MusicRequest
    {
        public MusicRequest(SongTurn turn, SongId song, AmbienceId bed, AmbienceId place)
        {
            Turn = turn;
            Song = song;
            Bed = bed;
            Place = place;
        }

        /// <summary>None 이면 지금 시작할 곡이 없다.</summary>
        public SongTurn Turn { get; }

        public SongId Song { get; }

        /// <summary>바탕 환경음.</summary>
        public AmbienceId Bed { get; }

        /// <summary>그 곳에서만 나는 환경음 (축제의 웅성거림).</summary>
        public AmbienceId Place { get; }
    }
}
