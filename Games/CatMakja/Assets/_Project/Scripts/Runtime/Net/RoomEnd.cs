namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방이 닫힌 (또는 방장이 손님을 받지 않은) 까닭. 방 화면이 까닭마다 한 줄을 보인다.
    /// Version 부터 SlowLoad 까지는 방장이 손님에게 알리는 값이라 번호를 바꾸지 않는다.
    /// </summary>
    public enum RoomEnd : byte
    {
        None = 0,

        /// <summary>이 기기가 스스로 나갔다.</summary>
        Left = 1,

        /// <summary>방장이 나갔거나 방장과의 연결이 끊겼다. 방장이 없으면 방도 없다.</summary>
        HostLeft = 2,

        /// <summary>연결은 있는데 방장이 오래 말이 없다.</summary>
        HostSilent = 3,

        /// <summary>인사에 답이 없다.</summary>
        NoAnswer = 4,

        /// <summary>
        /// 방장과 빌드가 다르다: 방 규약의 번호, 시뮬의 지문, 고를 수 있는 것의 목록 가운데 하나가 다르다.
        /// Room.HostBuild 가 내 빌드 번호보다 크면 내가 업데이트할 차례다 (M2 검토 7.3).
        /// </summary>
        Version = 5,

        /// <summary>빌드는 같은데 소수 계산의 부류가 다른 기기다: 같은 판이 나오지 않아 함께 하지 못한다 (M2 검토 3.1).</summary>
        DeviceClass = 6,

        /// <summary>방이 찼다.</summary>
        RoomFull = 7,

        /// <summary>경기가 도는 중이다 (결과 화면 포함). 방으로 돌아온 뒤에 들어갈 수 있다.</summary>
        MatchRunning = 8,

        /// <summary>오래 말이 없어 방장이 자리를 비웠다 (앱을 떠났다 돌아왔다).</summary>
        Dropped = 9,

        /// <summary>시작한 경기를 기한 (RoomSetup.LoadSeconds) 안에 열지 못해 방장이 자리를 비웠다. 그 경기는 열리지 않고 남은 사람은 방으로 돌아간다.</summary>
        SlowLoad = 10,
    }
}
