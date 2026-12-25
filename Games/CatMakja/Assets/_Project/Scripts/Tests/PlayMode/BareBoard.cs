using System;
using CatGames.CatMakja.AutoDuel;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 화면 없는 판: 자동 대전의 한 기기를 씬 없이 돌린다. 시험이 한 프로세스 안에서 씬의 기기 (SceneBoard) 와 맞붙인다.
    /// 데이터는 씬의 경기가 쓰는 것과 같은 에셋에서 따로 만든다 (두 기기가 한 벌을 나눠 쥐지 않는다).
    /// </summary>
    internal sealed class BareBoard : IDuelBoard
    {
        private readonly Func<SimConfig> _config;
        private readonly FeelSettingsAsset _feel;
        private OnlineDirector _match;
        private Func<double> _clock;

        public BareBoard(RoomLimits limits, RoomIdentity identity, Func<SimConfig> config, FeelSettingsAsset feel)
        {
            Limits = limits;
            Identity = identity;
            _config = config;
            _feel = feel;
        }

        public bool IsReady => true;
        public RoomLimits Limits { get; }
        public RoomIdentity Identity { get; }
        public bool IsOpen => _match != null;
        public OnlineDirector Match => _match;

        public void Poll()
        {
        }

        public void Open(OnlinePlan plan, NetLink link, RollbackTuning tuning, Func<double> clock)
        {
            _match?.Release();
            tuning.StartLeadSeconds = _feel.SweepSeconds;
            _match = new OnlineDirector(new OnlineTicket(plan, link, tuning, clock), _config(), _feel);
            _clock = clock;
        }

        public void Begin()
        {
            _match.Begin(_clock());
        }

        public void Step(float deltaTime, double now)
        {
            if (_match == null) return;
            SimInput input = DuelHand.Think(_match, out bool pressShove, out bool pressItem);
            if (pressShove) _match.QueuePress();
            if (pressItem) _match.QueueItem();
            _match.Tick(deltaTime, now, input);
        }

        public void Release()
        {
            _match?.Release();
            _match = null;
        }
    }
}
