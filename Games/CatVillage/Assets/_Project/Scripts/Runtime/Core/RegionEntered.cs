namespace CatGames.CatVillage.Core
{
    /// <summary>고양이가 새로 띄운 지역에 놓였다 (시작, 포털 전환, 순간 이동).</summary>
    public readonly struct RegionEntered
    {
        public RegionEntered(string regionId, bool isIndoor)
        {
            RegionId = regionId;
            IsIndoor = isIndoor;
        }

        public string RegionId { get; }

        /// <summary>실내 지역이면 true. 실내는 시간과 무관한 고정 조명을 쓴다.</summary>
        public bool IsIndoor { get; }
    }
}
