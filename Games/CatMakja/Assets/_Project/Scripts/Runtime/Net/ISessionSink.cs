using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 세션이 내보내는 것을 듣는다 (M2 §3.5). 흐름이 둘이다. 기록 흐름은 확정 세계의 사건 전부 (중계, 테이프, 하이라이트, 판정),
    /// 느낌 흐름은 사건 장부를 지난 예측 세계의 사건 (효과음, 진동, 부딪힘 효과: 한 번만 나고, 틀렸으면 물린다).
    /// </summary>
    public interface ISessionSink
    {
        /// <summary>확정 세계가 프레임 하나를 지났다 (그 프레임의 사건을 낸 뒤). 테이프와 프레임마다의 검사가 듣는다.</summary>
        void OnConfirmedFrame(int frame);

        /// <summary>확정 세계의 사건. 빠짐없이 한 번씩, 차례대로 온다.</summary>
        void OnConfirmedEvent(in SimEvent e, int tick, int frame);

        /// <summary>
        /// 느껴야 할 사건. 예측에서 먼저 나거나, 예측에 없던 확정 사건이 뒤늦게 난다 (frame 이 지금보다 앞이다).
        /// 판정 (Finish, TimeUp, Decided) 은 확정된 것만 온다.
        /// </summary>
        void OnFeltEvent(in SimEvent e, int tick, int frame);

        /// <summary>앞서 느낀 사건이 일어나지 않은 것으로 확정됐다. 긴 효과를 거둔다 (이미 난 소리는 둔다).</summary>
        void OnRetractedEvent(in SimEvent e, int tick, int frame);
    }
}
