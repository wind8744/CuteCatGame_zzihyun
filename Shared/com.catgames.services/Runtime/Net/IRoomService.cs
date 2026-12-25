namespace CatGames.Net
{
    /// <summary>
    /// 방 서비스: 코드로 방을 만들고, 코드로 들어가 채널 (INetChannel) 을 얻는다 (M2 §3.6. 계약은 Documentation~/room-service.md).
    /// 서비스가 맡는 것은 "코드로 만나기, 들어오고 나감, 그 사이의 길" 뿐이다. 방 안의 일 (자리, 준비, 시작) 은 게임 규약이 채널 위에서 한다.
    /// 구현: 가짜 (시험, FakeRoomService), 개발용 루프백 (LoopbackRoomService, 이 컴퓨터 안. 배포 빌드에는 없다), 릴레이 (UGS, S8).
    /// 엔진도 시계도 모른다. 실패는 던지지 않고 IRoomEntry 의 Failure 로 알린다.
    /// </summary>
    public interface IRoomService
    {
        /// <summary>이 빌드와 기기에서 쓸 수 있는가. 거짓이면 Create·Join 이 닫힌 것 (Failure 가 Refused) 을 돌려준다.</summary>
        bool IsAvailable { get; }

        /// <summary>이 서비스의 방 코드의 모양.</summary>
        RoomCodeShape CodeShape { get; }

        /// <summary>방을 만든다. 돌려준 것이 Open 이 되면 Code 를 친구에게 알린다.</summary>
        IRoomEntry Create(RoomRequest request);

        /// <summary>코드의 방에 들어간다. 앞뒤 빈칸과 대소문자는 서비스가 고친다. 모양이 틀린 코드는 곧바로 닫힌 것 (BadCode) 이 나온다.</summary>
        IRoomEntry Join(string code, RoomRequest request);
    }
}
