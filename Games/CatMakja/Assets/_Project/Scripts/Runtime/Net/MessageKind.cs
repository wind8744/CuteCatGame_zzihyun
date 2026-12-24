namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 경기 층의 메시지 (M2 §3.6). 링크의 첫 바이트 (Wire) 아래 여섯 비트에 실려 1..63 이다. 모든 메시지가 턴 번호를 싣는다.
    /// (R) 은 신뢰 길, (U) 는 비신뢰 길 (링크가 시각 머리를 붙인다).
    /// </summary>
    internal enum MessageKind : byte
    {
        None = 0,

        /// <summary>(U) 장벽의 빈 묶음: 이 턴에 있다는 표시이고, 링크가 붙인 시각 머리로 시계를 잰다.</summary>
        Probe,

        /// <summary>(R) 방장 → 손님: 턴의 차림.</summary>
        TurnStart,

        /// <summary>(R) 손님 → 방장: 차렸다. 프레임 0 해시.</summary>
        Ready,

        /// <summary>(R) 방장 → 손님: 프레임 0 의 순간 (방장의 시계).</summary>
        StartAt,

        /// <summary>(R) 방장 → 손님: 이 턴을 시작하지 않는다 (차림이 다르다) 또는 너는 빠졌다. 차림을 받지 못한 손님도 읽을 수 있다.</summary>
        Abort,

        /// <summary>(U) 입력 묶음: 시각 머리, 방장의 시작 순간과 프레임, 해시 보고, 자리마다 (받은 끝, 이어지는 입력).</summary>
        Input,

        /// <summary>(R) 방장 → 손님: 그 자리는 프레임 F 부터 AI 다. 거기까지의 입력을 함께 싣는다.</summary>
        SeatToAi,

        /// <summary>(R) 나간다.</summary>
        Leave,

        /// <summary>(R) 손님 → 방장: 턴이 끝났다. 끝 프레임, 해시, 기록.</summary>
        TurnEnd,

        /// <summary>(R) 방장 → 손님: 방장이 확정한 끝 프레임, 해시, 기록. 판정은 이 값 하나다. 남은 손님 모두의 TurnEnd 가 맞은 뒤에 보낸다.</summary>
        TurnResult,

        /// <summary>(R) 방장 → 손님: 확정 세계가 어긋났다 (또는 기한이 지났다). 이 경기를 접는다.</summary>
        Desync,

        /// <summary>
        /// (R) 방장 → 손님: 방장의 확정 세계가 끝났다. 끝 프레임과 해시. 끝 알림이지 확정 결과가 아니다:
        /// 손님은 제 끝과 견주기만 하고, 턴이 끝난 것으로 보는 것은 TurnResult 를 받은 뒤다.
        /// </summary>
        HostEnd,

        /// <summary>(R) 손님 → 방장: 내 확정 세계가 방장의 끝과 맞지 않거나 기한이 지났다. 방장이 모두를 접는다.</summary>
        Mismatch,
    }
}
