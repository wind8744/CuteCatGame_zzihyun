namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 창 하나가 떴거나 닫혔다 (M10e S3). 모든 창이 같은 값을 낸다 (가게, 게시판, 부엌, 일꾼, 가구, 도감, 축제, 지도, 설정, 털 고르기, 확인·정산·대사 창).
    /// 창이 뜰 때 한 번, 닫힐 때 한 번 온다. 창 위에 뜬 확인 창도 따로 낸다. 씬이 내려가며 사라진 창은 닫힘을 내지 않는다.
    /// ControlsLockChanged 는 흐름의 잠금이라 창과 하나씩 맞지 않는다.
    /// </summary>
    public readonly struct WindowToggled
    {
        public WindowToggled(bool isOpen)
        {
            IsOpen = isOpen;
        }

        /// <summary>떴으면 true, 닫혔으면 false.</summary>
        public bool IsOpen { get; }
    }
}
