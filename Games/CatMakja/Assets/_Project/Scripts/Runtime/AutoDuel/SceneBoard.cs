using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 진짜 씬 위의 판: 앱이 켜진 그대로 (Boot → Title) 두고, 온라인 경기를 사람이 들어갈 때와 같은 길로 연다 (표를 올리고 Game 씬을 연다).
    /// 경기의 컴포넌트 (MatchRunner) 는 꺼 두고 프레임마다 손의 입력으로 직접 걷는다: 그림, 소리, HUD, 중계는 평소대로 돈다.
    /// <para>
    /// 지문은 온라인 경기가 쓸 데이터 그대로 잰다. 그 데이터 (수치와 느낌 값) 는 Game 씬만 쥐고 있어, 방에 들어가기 전에 Game 씬을 한 번 열어 읽는다
    /// (혼자 하는 한 판이 차려진 채 멈춰 있다. 아무것도 적지 않는다). 방 화면 (S6b) 이 타이틀에서 재는 길을 내면 이 우회는 없앤다.
    /// </para>
    /// </summary>
    public sealed class SceneBoard : IDuelBoard
    {
        private const int FirstCourse = 0;

        private readonly int _build;
        private Stage _stage;
        private ISceneFlow _flow;
        private MapShelf _maps;
        private MatchMenuAsset _menu;
        private HeroFursAsset _furs;
        private MatchRunner _match;
        private MatchRunner _old;
        private OnlineTicket _ticket;

        // 씬에 건넨 표. 방의 모두가 판을 차리면 붙듦을 푼다.
        private OnlineTicket _held;

        /// <summary>build 는 인사에 싣는 이 빌드의 번호다 (판에는 닿지 않는다).</summary>
        public SceneBoard(int build)
        {
            _build = build;
        }

        private enum Stage
        {
            WaitTitle,
            WaitFirstMap,
            WaitFirstGame,
            Ready,
            WaitMap,
            WaitGame,
            Open,
        }

        public bool IsReady => _stage >= Stage.Ready;
        public RoomLimits Limits { get; private set; }
        public RoomIdentity Identity { get; private set; }
        public bool IsOpen => _stage == Stage.Open;
        public OnlineDirector Match => _stage == Stage.Open ? _match.Online : null;

        public void Poll()
        {
            switch (_stage)
            {
                case Stage.WaitTitle:
                    if (!Services.TryGet(out _flow) || !Services.TryGet(out _maps)) return;
                    if (_flow.IsLoading || _flow.CurrentScene != SceneNames.Title) return;
                    _menu = Only<MatchMenuAsset>();
                    _furs = Only<HeroFursAsset>();
                    _maps.Request(_menu.GetCourse(FirstCourse).Map);
                    _stage = Stage.WaitFirstMap;
                    break;
                case Stage.WaitFirstMap:
                    if (!_maps.IsSettled) return;
                    Load(SceneNames.Game);
                    _stage = Stage.WaitFirstGame;
                    break;
                case Stage.WaitFirstGame:
                    if (!FindNewMatch()) return;
                    _match.enabled = false;
                    var feel = new FeelTuning();
                    _match.Feel.CopyTo(feel);
                    Identity = RoomIdentity.Measure(_match.BuildOnlineConfig(_menu), feel, _build);
                    Limits = RoomPlans.LimitsOf(_menu, _furs, ItemKind.Yarn);
                    _stage = Stage.Ready;
                    break;
                case Stage.WaitMap:
                    if (!_maps.IsSettled) return;
                    Services.Register(_ticket);
                    _ticket = null;
                    _old = _match;
                    Load(SceneNames.Game);
                    _stage = Stage.WaitGame;
                    break;
                case Stage.WaitGame:
                    // 경기가 차려진 (Start 가 돈) 뒤에 끈다. 붙들린 경기라 그 사이에는 차려 둔 판만 그린다.
                    if (!FindNewMatch() || _match.Online == null) return;
                    _match.enabled = false;
                    _stage = Stage.Open;
                    break;
            }
        }

        public void Open(OnlinePlan plan, NetLink link, RollbackTuning tuning, Func<double> clock)
        {
            if (!IsReady) throw new InvalidOperationException("판이 준비되지 않았다");
            // 붙들어 둔 채로 올린다: 판이 차려져도 방의 모두가 차릴 때까지 시작하지 않는다 (Begin 이 푼다)
            _ticket = new OnlineTicket(plan, link, tuning, clock) { IsHeld = true };
            _held = _ticket;
            _maps.Request(_menu.GetCourse(plan.Course).Map);
            _stage = Stage.WaitMap;
        }

        public void Begin()
        {
            if (_held != null) _held.IsHeld = false;
        }

        /// <summary>온라인 경기가 쓸 데이터 한 벌을 새로 만든다 (재기가 쓴다). 준비된 뒤에만 부른다.</summary>
        public SimConfig BuildConfig()
        {
            if (!IsReady || _match == null) throw new InvalidOperationException("판이 준비되지 않았다");
            return _match.BuildOnlineConfig(_menu);
        }

        public void Step(float deltaTime, double now)
        {
            if (_stage != Stage.Open || _match == null) return;
            SimInput input = DuelHand.Think(_match.State, out bool pressShove, out bool pressItem);
            if (pressShove) _match.PressShove();
            if (pressItem) _match.PressItem();
            _match.Advance(deltaTime, input);
        }

        // 새로 열린 Game 씬의 경기를 찾는다 (앞 씬의 것은 아직 살아 있을 수 있다)
        private bool FindNewMatch()
        {
            if (_flow.IsLoading || _flow.CurrentScene != SceneNames.Game) return false;
            MatchRunner found = UnityEngine.Object.FindAnyObjectByType<MatchRunner>();
            if (found == null || found == _old) return false;
            _match = found;
            return true;
        }

        private async void Load(string scene)
        {
            try
            {
                await _flow.LoadAsync(scene);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }

        private static T Only<T>() where T : UnityEngine.Object
        {
            T[] all = Resources.FindObjectsOfTypeAll<T>();
            if (all.Length == 0) throw new InvalidOperationException(typeof(T).Name + " 이 읽히지 않았다 (타이틀이 쥐고 있어야 한다)");
            return all[0];
        }
    }
}
