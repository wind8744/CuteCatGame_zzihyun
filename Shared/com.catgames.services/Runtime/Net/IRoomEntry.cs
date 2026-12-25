namespace CatGames.Net
{
    /// <summary>
    /// 방 하나에 들어가는 일과, 들어간 뒤의 그 방 (계약은 Documentation~/room-service.md). IRoomService 의 Create·Join 이 곧바로 돌려주고,
    /// 답은 뒤에 온다: 서비스는 로그인하고 지역을 재고 방을 만드느라 몇 초가 걸릴 수 있다. 스레드도 비동기 작업 객체도 내놓지 않는다:
    /// 주인이 렌더 프레임마다 Update 를 부르고 State 를 본다 (채널의 Pump 와 같은 식).
    /// <para>
    /// 들어가는 중 (Entering) 에는 이것이 채널을 돌린다. 열리면 (Open) 채널을 주인에게 넘긴다: 그 뒤로 Channel 의 Pump·Poll·Send·Flush 는
    /// 주인 하나만 부르고 (INetChannel 의 약속), 이것의 Update 는 채널을 건드리지 않고 서비스 쪽의 일 (방이 살아 있는가) 만 본다.
    /// 그래서 열린 뒤에도 방이 사는 동안 프레임마다 Update 를 부른다.
    /// </para>
    /// <para>
    /// 방이 죽으면 (서비스가 닫았다, 이 기기가 빠졌다) State 가 Closed, Failure 가 Lost 가 되고 채널도 닫힌다. 앱이 뒤로 갔다 온 뒤의 첫 Update 가 그것을 알린다.
    /// </para>
    /// </summary>
    public interface IRoomEntry
    {
        RoomEntryState State { get; }

        /// <summary>닫힌 까닭. 들어가는 중이거나 열려 있으면 None 이다.</summary>
        RoomFailure Failure { get; }

        /// <summary>구현이 아는 더 자세한 오류 번호 (서비스의 오류 값, 전송의 까닭). 화면에 보이지 않고 기록에만 쓴다. 없으면 0.</summary>
        int Detail { get; }

        /// <summary>방을 만든 쪽인가.</summary>
        bool IsHost { get; }

        /// <summary>
        /// 방 코드. 만든 쪽은 열렸을 때 서비스가 준 것, 들어간 쪽은 넣은 코드를 서비스의 바른 모양으로 고친 것이다. 그 전에는 null 이다.
        /// </summary>
        string Code { get; }

        /// <summary>방의 채널. Open 일 때만 있고 (이미 열려 번호가 정해졌다) 그 밖에는 null 이다. 닫는 것은 Close 가 한다.</summary>
        INetChannel Channel { get; }

        /// <summary>
        /// 프레임마다 한 번. now 는 이 기기의 단조 시계 (초) 다: 기한 (RoomRequest.TimeoutSeconds) 을 이것으로 잰다.
        /// 들어가는 중에는 맺는 일을 나아가게 하고, 열린 뒤에는 방이 살아 있는지 본다.
        /// </summary>
        void Update(double now);

        /// <summary>
        /// 그만둔다. 들어가는 중이면 취소다 (Failure 가 Canceled. 뒤늦게 만들어진 방은 구현이 스스로 치운다). 열려 있으면 채널을 닫고 방에서 나간다
        /// (만든 쪽이면 방이 닫힌다). 기다리지 않고 곧바로 Closed 가 된다. 여러 번 불러도 된다.
        /// </summary>
        void Close();
    }
}
