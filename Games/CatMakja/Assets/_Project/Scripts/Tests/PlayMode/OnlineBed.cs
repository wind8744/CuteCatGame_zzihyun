using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기 시험의 판: 가짜 채널 위의 기기 둘. 하나는 Game 씬의 내 기기이고, 다른 하나는 화면 없이 도는 상대 기기다
    /// (같은 감독 OnlineDirector 를 제 링크, 제 데이터 한 벌, 다른 데서 세는 시계로 돌린다).
    /// 시간은 가상이다: Step 한 번이 1/60 초이고, 두 기기와 채널이 그 시계를 함께 본다. 꾸준한 상태의 Step 은 할당하지 않는다.
    /// </summary>
    internal sealed class OnlineBed
    {
        public const float Frame = 1f / 60f;
        public const int HostId = 0;
        public const int GuestId = 1;

        // 상대 기기의 시계는 다른 데서 센다: 두 기기가 시각을 그대로 견주면 틀린다
        private const double RemoteClockOffset = 1000.25;
        private const double FrameSeconds = 1.0 / 60.0;

        private long _frames;

        public OnlineBed(OnlineBedOptions options)
        {
            Options = options;
            Net = new FakeNet(options.Seed);
            FakeNetChannel host = Net.AddPeer();
            FakeNetChannel guest = Net.AddPeer();
            Net.SetProfile(GuestId, new FakeLinkProfile { Delay = options.OneWaySeconds, Jitter = options.Jitter, Loss = options.Loss, Resend = 0.1 });
            Link = new NetLink(options.IsHost ? host : guest);
            RemoteLink = new NetLink(options.IsHost ? guest : host);
            Tuning = new RollbackTuning { AlwaysResimulate = options.AlwaysResimulates };
            RemoteTuning = new RollbackTuning();
            Ticket = new OnlineTicket(MakePlan(), Link, Tuning, () => Now);
        }

        public OnlineBedOptions Options { get; }
        public FakeNet Net { get; }
        public NetLink Link { get; }
        public NetLink RemoteLink { get; }
        public RollbackTuning Tuning { get; }
        public RollbackTuning RemoteTuning { get; }

        /// <summary>내 기기가 Game 씬에 들고 들어가는 표.</summary>
        public OnlineTicket Ticket { get; }

        /// <summary>상대 기기의 경기 (OpenRemote 뒤에 있다).</summary>
        public OnlineDirector Remote { get; private set; }

        /// <summary>가상 시각 (초).</summary>
        public double Now => _frames * FrameSeconds;
        public double RemoteNow => Now + RemoteClockOffset;
        public long Frames => _frames;
        public int MyId => Options.IsHost ? HostId : GuestId;
        public int RemoteId => Options.IsHost ? GuestId : HostId;

        /// <summary>상대 기기가 꺼졌는가 (더 돌지 않는다).</summary>
        public bool IsRemoteDead { get; private set; }

        /// <summary>상대 기기의 손. 없으면 ScriptedPlayer 가 한다.</summary>
        public System.Func<OnlineDirector, SimInput> RemoteHand { get; set; }

        /// <summary>상대 기기를 차리고 경기를 시작한다. config 는 그 기기의 데이터 한 벌이다 (내 기기와 같은 에셋에서 따로 만든 것).</summary>
        public void OpenRemote(SimConfig config, FeelSettingsAsset feel)
        {
            // 방장이 프레임 0 을 카메라 훑기만큼 뒤로 잡는다 (내 기기는 MatchRunner 가 맞춘다)
            RemoteTuning.StartLeadSeconds = feel.SweepSeconds;
            Remote = new OnlineDirector(new OnlineTicket(MakePlan(), RemoteLink, RemoteTuning), config, feel);
            Remote.Begin(RemoteNow);
        }

        /// <summary>한 프레임 (1/60 초): 시계, 상대 기기, 내 기기의 차례로 돈다.</summary>
        public void Step(MatchRunner match, SimInput mine)
        {
            _frames++;
            Net.AdvanceTo(Now);
            StepRemote();
            Pick(match.Online, Options.MyPick, Options.LockAt);
            match.Advance(Frame, mine);
        }

        /// <summary>상대 기기만 한 프레임 돈다 (내 기기가 서 있는 동안).</summary>
        public void StepRemoteOnly()
        {
            _frames++;
            Net.AdvanceTo(Now);
            StepRemote();
        }

        /// <summary>상대 기기가 꺼진다. notify 면 전송이 알아챈 것이다 (남은 쪽이 바로 안다).</summary>
        public void KillRemote(bool notify)
        {
            IsRemoteDead = true;
            Net.Kill(RemoteId, notify);
        }

        /// <summary>상대가 경기에서 나간다 (알리고 나간다. 링크는 살아 있다).</summary>
        public void RemoteLeaves()
        {
            Remote.Leave();
            IsRemoteDead = true;
        }

        private void StepRemote()
        {
            if (IsRemoteDead || Remote == null) return;
            Pick(Remote, Options.RemotePick, Options.RemoteLockAt);
            SimInput input;
            if (RemoteHand != null)
            {
                input = RemoteHand(Remote);
            }
            else
            {
                input = ScriptedPlayer.Think(Remote, out bool isPressing);
                if (isPressing) Remote.QueuePress();
            }

            Remote.Tick(Frame, RemoteNow, input);
        }

        // 대진 카드의 사람: 소품을 고르고 (정해 둔 것이 있으면) 때가 되면 "다 골랐다" 를 누른다
        private static void Pick(OnlineDirector device, ItemKind pick, float lockAt)
        {
            if (device == null || !device.IsPicking || device.IsPickLocked) return;
            if (pick != ItemKind.None && device.PlayerItem != pick) device.PickItem(pick);
            if (lockAt >= 0f && device.StageTime >= lockAt) device.LockPick();
        }

        // 두 기기가 같은 값을 따로 쥔다 (방이 나눠 준 것처럼)
        private OnlinePlan MakePlan()
        {
            OnlineBedOptions o = Options;
            var plan = new OnlinePlan
            {
                Seed = o.Seed,
                Course = o.Course,
                Level = o.Level,
                FirstTeam = o.RunsFirst ? MyId : RemoteId,
                Delay = new RollbackTuning().DelayFor(o.OneWaySeconds),
                FirstTurn = 0,
            };
            // 팀 번호는 기기 번호와 같게 둔다: 팀 0 이 방장의 팀이다
            plan.SetTeam(HostId, HostId, o.HostFur, 0, o.Item, ItemKind.None);
            plan.SetTeam(GuestId, GuestId, o.GuestFur, 1, o.Item, ItemKind.None);
            return plan;
        }
    }
}
