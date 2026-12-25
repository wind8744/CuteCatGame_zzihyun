namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전 한 번의 판정. 값이 곧 프로세스의 종료 코드다 (0 만 통과). 두 프로세스의 확정 해시를 서로 견주는 것은 결과 파일을 읽는 쪽의 일이다:
    /// 프로세스 하나는 제 쪽에서 본 것만 말한다 (어긋남은 세션이 해시를 주고받아 스스로 잡으니 Desync 로 나온다).
    /// </summary>
    public enum DuelVerdict
    {
        /// <summary>정한 판을 모두 결과까지 했다: 접히지 않았고, 혼자 끝내지 않았고, 버린 말과 예외가 없다.</summary>
        Pass = 0,

        /// <summary>아직 끝나지 않았다 (결과 파일의 마지막 줄이 이것이면 프로세스가 도중에 죽은 것이다).</summary>
        Running = 1,

        /// <summary>두 기기의 확정 세계가 갈렸다 (세션이 접었다).</summary>
        Desync = 10,

        /// <summary>경기가 다른 까닭으로 접혔다.</summary>
        Folded = 11,

        /// <summary>상대를 잃었다: 혼자 끝냈거나, 방이 닫혔거나, 손님이 사라졌다. 남은 일은 기한 안에 마쳤다.</summary>
        PeerLost = 12,

        /// <summary>방장이 받지 않았다 (까닭은 결과 파일에: 버전, 결정성 부류, 방이 참, 경기 중).</summary>
        TurnedAway = 13,

        /// <summary>기한 안에 만나지 못했다.</summary>
        NoPeer = 14,

        /// <summary>만난 뒤의 어느 단계가 기한을 넘겼다.</summary>
        Timeout = 15,

        /// <summary>읽을 수 없거나 받을 수 없는 말을 버렸다 (진짜 전송에서는 없어야 한다).</summary>
        BadWords = 16,

        /// <summary>러너의 오류: 틀린 인자, 열리지 않은 방, 예외.</summary>
        Error = 17,

        /// <summary>재기 (DuelProbe) 에서 되돌린 세계가 다시 걸은 세계와 달랐다.</summary>
        ProbeMismatch = 18,
    }
}
