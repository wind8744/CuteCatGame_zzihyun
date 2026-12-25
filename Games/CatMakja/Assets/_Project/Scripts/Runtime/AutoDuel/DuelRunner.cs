using System;
using UnityEngine;
using CatGames.CatMakja.Net;
using CatGames.Core;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전을 앱 안에서 돌리는 컴포넌트 (M2 S5a). DuelEntry 가 실행 인자를 보고 만든다: 씬을 넘어 살며 프레임마다 한 기기 (DuelPeer) 를 실제 시간으로 걷게 하고,
    /// 끝나면 판정을 종료 코드로 앱을 끝낸다. 재기 (probe) 면 판이 준비되는 대로 재고 끝낸다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class DuelRunner : MonoBehaviour
    {
        // 경기의 컴포넌트보다 먼저 돈다: 새 Game 씬의 경기를 그것의 첫 Update 전에 끈다
        private const int ExecutionOrder = -1000;

        // 끝난 뒤 소켓이 마지막 말을 내보낼 틈 (프레임)
        private const int QuitAfterFrames = 10;

        // 개발 빌드의 번호. 판에는 닿지 않는다: 방장이 버전이 다른 손님에게 알려 주는 값이다.
        private const int BuildNumber = 1;

        private DuelArgs _args;
        private DuelReport _report;
        private SceneBoard _board;
        private DuelPeer _peer;
        private int _quitIn = -1;
        private double _startedAt;

        private void OnEnable()
        {
            Application.logMessageReceived += OnLogMessageReceived;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
        }

        private void Update()
        {
            if (_args == null) return;
            if (_quitIn >= 0)
            {
                if (_quitIn-- == 0) Application.Quit((int)_report.Verdict);
                return;
            }

            double now = Time.realtimeSinceStartupAsDouble;
            try
            {
                if (_peer != null)
                {
                    _peer.Update(now, Time.deltaTime);
                    if (_peer.IsDone) Quit();
                }
                else
                {
                    Probe(now);
                }
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
                if (_peer != null) _peer.Stop(DuelVerdict.Error, exception.GetType().Name + " " + exception.Message);
                else _report.Close(DuelVerdict.Error, exception.GetType().Name + " " + exception.Message, now - _startedAt);
                Quit();
            }
        }

        /// <summary>인자와 결과 글을 받아 시작한다. 한 번만 부른다.</summary>
        public void Begin(DuelArgs args, DuelReport report)
        {
            if (_args != null) throw new InvalidOperationException("이미 시작했다");
            _args = args ?? throw new ArgumentNullException(nameof(args));
            _report = report ?? throw new ArgumentNullException(nameof(report));
            _startedAt = Time.realtimeSinceStartupAsDouble;
            _board = new SceneBoard(BuildNumber);
            _report.Begin("platform").Add("is", Application.platform.ToString()).Add("unity", Application.unityVersion).Add("debug", Debug.isDebugBuild)
                .Add("il2cpp", IsIl2Cpp).Add("device", SystemInfo.deviceModel).Add("cpu", SystemInfo.processorType).End();
            if (args.Role == DuelRole.Probe) return;

            var service = new LoopbackRoomService { HostPort = args.Role == DuelRole.Host ? args.Port : 0 };
            if (args.DelayMs > 0 || args.JitterMs > 0 || args.LossPercent > 0)
            {
                service.Sim = TransportLinkSim.Lossy(args.DelayMs, args.JitterMs, args.LossPercent);
            }

            if (!service.IsAvailable) throw new InvalidOperationException("이 빌드에는 개발용 방이 없다 (Development 빌드로 뽑는다)");
            _peer = new DuelPeer(args, _board, service, report);
        }

#if ENABLE_IL2CPP
        private static bool IsIl2Cpp => true;
#else
        private static bool IsIl2Cpp => false;
#endif

        private void Probe(double now)
        {
            _board.Poll();
            if (!_board.IsReady) return;
            RoomIdentity identity = _board.Identity;
            _report.Begin("identity").AddHex("sim", identity.SimPrint).AddHex("class", identity.FloatClass).Add("build", identity.Build).End();
            DuelVerdict verdict = DuelProbe.Run(_board.BuildConfig(), _report);
            _report.Close(verdict, "probe", now - _startedAt);
            Quit();
        }

        private void Quit()
        {
            if (_quitIn < 0) _quitIn = QuitAfterFrames;
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception) _peer?.NoteException(condition);
        }
    }
}
