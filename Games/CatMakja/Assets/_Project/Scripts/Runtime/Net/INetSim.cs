using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 롤백 세션이 돌리는 결정적 시뮬 하나 (확정 세계 C 나 예측 세계 P). 프레임 하나와 자리별 "입력 또는 AI" 를 받아 나아간다.
    /// 진짜는 NetStep (TurnRunner 를 감싼다) 이고, 시험은 장난감 시뮬로 세션의 규칙을 넓게 턴다 (M2 검토 5.3).
    /// 같은 차림으로 만든 둘 사이에서만 CopyFrom 을 쓴다. 엔진, 기기 설정, "나" 를 모른다.
    /// </summary>
    public interface INetSim
    {
        /// <summary>지금까지 지난 프레임 수 (다음에 지날 프레임의 번호).</summary>
        int Frame { get; }

        /// <summary>턴이 끝났는가. 끝난 세계는 더 걷지 않는다.</summary>
        bool IsDone { get; }

        /// <summary>마지막 Advance 가 세계를 한 틱 걸었는가 (히트스톱과 슬로모션이 건너뛴 프레임은 거짓).</summary>
        bool Walked { get; }

        /// <summary>세계가 걸은 틱 수.</summary>
        int Tick { get; }

        /// <summary>마지막 Advance 의 사건 수. 걷지 않은 프레임에는 0 이다.</summary>
        int EventCount { get; }

        SimEvent GetEvent(int index);

        /// <summary>지금의 턴 기록.</summary>
        TurnRecord Record { get; }

        /// <summary>
        /// 프레임 하나. handMask 의 비트가 선 자리는 inputs 의 입력을 쓰고, 나머지는 시뮬 안의 두뇌가 낸다.
        /// takeOverMask 의 비트가 선 자리는 이 프레임부터 두뇌가 맡는다 (이 프레임을 지나기 직전에 준비한다).
        /// </summary>
        void Advance(PackedInput[] inputs, int handMask, int takeOverMask);

        /// <summary>source 의 상태를 통째로 옮겨 받는다 (C → P).</summary>
        void CopyFrom(INetSim source);

        /// <summary>모든 상태를 접은 해시.</summary>
        uint Hash();
    }
}
