namespace CatGames.CatVillage.Audio
{
    /// <summary>하루에서 곡이 시작할 수 있는 차례. 하루 안에서 번호 순서로만 온다. 축제는 차례와 상관없이 앞선다.</summary>
    public enum SongTurn
    {
        None = 0,

        /// <summary>그날의 곡. 아침부터 늦은 아침까지 시작할 수 있다.</summary>
        Day = 1,

        /// <summary>오후 자리. 기본은 꺼져 있다 (MusicSettings).</summary>
        Afternoon = 2,

        /// <summary>저녁 곡. 노을부터 초저녁까지 시작할 수 있다.</summary>
        Evening = 3,

        /// <summary>축제가 열린 마을에 있는 동안.</summary>
        Festival = 4,
    }
}
