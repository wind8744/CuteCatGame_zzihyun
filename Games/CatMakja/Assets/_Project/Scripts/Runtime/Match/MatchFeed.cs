using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 듣는 쪽 (소리, 진동, 중계, HUD 의 프레임) 이 붙는 자리: 지금 도는 경기, 그 배역, 그 사건.
    /// 누가 어떻게 경기를 돌리는지는 모른다. 혼자 하는 경기는 MatchRunner 가 이 자리이고, 온라인 경기도 같은 자리를 채운다.
    /// 사건의 흐름은 둘이다 (M2 §3.5).
    /// - 느낌 (FeelRaised): 소리와 진동이 듣는다. 화면에 보이는 세계의 사건이다 (온라인에서는 예측이고, 되돌아갈 수 있다).
    /// - 기록 (RecordRaised): 중계와 연습의 코치가 듣는다. 확정된 사건이 빠짐없이 한 번씩 온다.
    ///   판정 (Finish, TimeUp, Decided) 의 소리도 여기서 듣는다: 예측이 먼저 끝났다가 되돌아와도 판정은 한 번이다.
    /// 혼자 하는 경기에서는 두 흐름이 같은 사건이다 (느낌이 먼저, 기록이 다음).
    /// </summary>
    public abstract class MatchFeed : MonoBehaviour
    {
        /// <summary>새 경기가 시작했다 (첫 경기, 다시 하기).</summary>
        public event Action MatchBegan;

        /// <summary>승패가 났다.</summary>
        public event Action MatchEnded;

        /// <summary>구간이 바뀌었다. 부를 때 State.Stage 는 이미 새 구간이다.</summary>
        public event Action StageChanged;

        /// <summary>느낌의 사건 하나.</summary>
        public event Action<SimEvent> FeelRaised;

        /// <summary>기록의 사건 하나.</summary>
        public event Action<SimEvent> RecordRaised;

        /// <summary>한 프레임을 나아가고 그렸다. 멈춰 있는 동안에는 오지 않는다.</summary>
        public event Action Advanced;

        /// <summary>달리는 중에 소품 단추를 눌렀는데 쓸 것이 없다.</summary>
        public event Action ItemRefused;

        /// <summary>온라인 경기에서 사람에게 일이 생겼다 (누가 자리를 비웠다, 방장을 잃었다).</summary>
        public event Action<MatchNotice> Noticed;

        /// <summary>
        /// 온라인 경기에서 마지막으로 자리를 비운 사람이 이번 턴에 섰을 판 위의 자리 (AI 가 이어받았다). 없거나 이번 턴의 판에 없는 자리면 −1 이다.
        /// </summary>
        public virtual int GoneCat => -1;

        /// <summary>온라인 경기에서 마지막으로 자리를 비운 사람이 같은 편인가 (중계가 상대가 나간 것과 다른 말로 알린다).</summary>
        public virtual bool IsGoneAlly => false;

        /// <summary>지금 도는 경기. 판을 차리기 전에는 null 이다.</summary>
        public abstract IMatchState State { get; }

        /// <summary>지금 도는 경기의 배역.</summary>
        public abstract IMatchCast Cast { get; }

        public abstract FeelSettingsAsset Feel { get; }

        /// <summary>연습인가. 연습에는 중계가 없다.</summary>
        public abstract bool IsPractice { get; }

        /// <summary>
        /// 이 경기의 중계가 줄을 뽑는 주머니의 씨앗. 0 이면 앱이 켜진 동안 이어지는 주머니를 쓴다 (혼자 하는 경기).
        /// 온라인 경기는 경기의 씨앗에서 낸 값을 준다: 같은 경기는 어느 기기에서나 같은 차례로 뽑는다.
        /// </summary>
        public virtual uint CommentarySeed => 0u;

        /// <summary>세게 맞은 고양이가 풍선처럼 날아가는 날인가 (변형).</summary>
        public abstract bool IsBouncy { get; }

        /// <summary>지금까지 흐른 화면의 시간 (초). 멈춰 있거나 이어 하기를 세는 동안에는 가지 않는다.</summary>
        public abstract float Elapsed { get; }

        /// <summary>멈췄다가 이어지기까지 남은 시간. 멈춤이 없는 경기는 늘 0 이다.</summary>
        public abstract float ResumeSecondsLeft { get; }

        /// <summary>그 고양이가 선 자리가 화면의 어디인가 (왼쪽 아래가 0, 오른쪽 위가 1).</summary>
        public abstract Vector2 ViewOf(int cat);

        /// <summary>판의 그 자리가 화면의 어디인가 (왼쪽 아래가 0, 오른쪽 위가 1).</summary>
        public abstract Vector2 ToView(Vector2 point);

        protected void RaiseMatchBegan()
        {
            MatchBegan?.Invoke();
        }

        protected void RaiseMatchEnded()
        {
            MatchEnded?.Invoke();
        }

        protected void RaiseStageChanged()
        {
            StageChanged?.Invoke();
        }

        protected void RaiseFeel(SimEvent e)
        {
            FeelRaised?.Invoke(e);
        }

        protected void RaiseRecord(SimEvent e)
        {
            RecordRaised?.Invoke(e);
        }

        protected void RaiseAdvanced()
        {
            Advanced?.Invoke();
        }

        protected void RaiseNoticed(MatchNotice notice)
        {
            Noticed?.Invoke(notice);
        }

        protected void RaiseItemRefused()
        {
            ItemRefused?.Invoke();
        }
    }
}
