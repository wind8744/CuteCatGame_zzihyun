namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 방에 들어가지 못했거나 방이 닫힌 까닭 (M2 S6b). 서비스의 까닭 (RoomFailure) 과 방의 까닭 (RoomEnd) 을 사람이 읽을 한 줄의 단위로 모은 것이다:
    /// 까닭마다 글 하나와 다음 행동 하나가 있다 (RoomTroubles). 차례를 바꾸면 화면의 글 차례도 함께 바꾼다.
    /// </summary>
    public enum RoomTrouble
    {
        None,

        /// <summary>그런 코드의 방이 없다.</summary>
        BadCode,

        /// <summary>방이 찼다.</summary>
        RoomFull,

        /// <summary>인터넷에 닿지 않는다.</summary>
        NoConnection,

        /// <summary>기다리다 시간이 넘었다 (서비스의 답, 방장의 인사).</summary>
        TimedOut,

        /// <summary>서비스가 받지 않았다.</summary>
        Refused,

        /// <summary>방장의 게임이 더 새 버전이다: 내가 업데이트한다.</summary>
        UpdateMine,

        /// <summary>방장의 게임이 더 옛 버전이다: 방장이 업데이트한다.</summary>
        UpdateHost,

        /// <summary>두 기기의 게임이 다른데 어느 쪽이 옛것인지 모른다: 둘 다 최신으로.</summary>
        UpdateBoth,

        /// <summary>함께 할 수 없는 기기의 부류다 (소수 계산이 다르다).</summary>
        DeviceClass,

        /// <summary>방이 경기 중이다.</summary>
        MatchRunning,

        /// <summary>방장이 나가 방이 닫혔다.</summary>
        HostLeft,

        /// <summary>방장이 오래 말이 없어 방이 닫혔다.</summary>
        HostSilent,

        /// <summary>자리를 오래 비워 방장이 내 자리를 비웠다 (방은 살아 있다).</summary>
        Dropped,

        /// <summary>경기를 제때 열지 못해 방장이 내 자리를 비웠다.</summary>
        SlowLoad,

        /// <summary>내가 만든 방이 죽었다 (자리를 비운 사이, 연결이 끊겨): 다시 만든다.</summary>
        RoomDied,

        /// <summary>방과의 연결이 끊겼다 (손님).</summary>
        Lost,

        /// <summary>이 기기에서 온라인을 차리지 못했다 (지문을 재다 탈이 났다, 방 서비스가 없다).</summary>
        Broken,
    }
}
