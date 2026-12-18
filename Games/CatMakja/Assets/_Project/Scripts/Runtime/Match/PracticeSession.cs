using System;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 연습 다섯 장면을 차례로 차린다 (허브 §11.1). 경기와 같은 세계와 그림에서 돈다.
    /// GameSession 이 연습을 청받았을 때만 켠다.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class PracticeSession : MonoBehaviour
    {
        // 경기가 판을 차린 뒤에 첫 장면을 연다
        private const int ExecutionOrder = 20;

        private const uint Seed = 11u;

        [SerializeField] private MatchRunner _match;
        [SerializeField] private PracticeAsset _practice;

        private readonly PracticeCoach _coach = new PracticeCoach();
        private EventBus _bus;
        private int _index;
        private int _tries;
        private float _rest;
        private PracticeHelp _help;

        // 장면이 끝났다: 해냈거나 (칭찬한다) 여러 번 놓쳐 그냥 넘어간다 (칭찬하지 않는다)
        private bool _isDone;
        private bool _isPassed;
        private bool _hasBlocked;
        private bool _wasArmored;
        private bool _isOver;

        /// <summary>다섯 장면을 다 했다.</summary>
        public event Action Finished;

        /// <summary>지금 장면의 번호 (테스트가 본다).</summary>
        public int Index => _index;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _match.SimEventRaised += OnSimEventRaised;
            _match.Advanced += OnAdvanced;
        }

        private void Start()
        {
            Open(0);
        }

        private void OnDisable()
        {
            _match.SimEventRaised -= OnSimEventRaised;
            _match.Advanced -= OnAdvanced;
        }

        /// <summary>지금 장면을 처음부터 다시 한다.</summary>
        public void Retry()
        {
            if (!_isOver) Open(_index);
        }

        /// <summary>그 장면을 연다. 배치 테스트가 장면마다 화면을 보는 데에도 쓴다.</summary>
        internal void Open(int index)
        {
            _index = index;
            _isDone = false;
            _isPassed = false;
            _wasArmored = false;
            PracticeScene scene = _practice.GetScene(index);
            _coach.Begin(scene.Goal, scene.GoalY);
            _match.PlayScene(scene, Seed + (uint)(index + _tries));
            _help = FindHelp();
            if (_match.Director != null) Publish();
        }

        private void Publish()
        {
            _bus.Publish(new PracticeStep(_index, _practice.SceneCount, _practice.GetScene(_index).Goal, _isDone, _coach.IsArmored, _isPassed, _help));
        }

        private void OnSimEventRaised(SimEvent e)
        {
            _coach.OnSimEvent(e);
        }

        private void OnAdvanced()
        {
            if (_isOver || _match.ResumeSecondsLeft > 0f) return;
            if (_isDone || _isPassed)
            {
                _rest -= Time.deltaTime;
                if (_rest <= 0f) Next();
                return;
            }

            _coach.Observe(_match.Director.World);
            PracticeHelp help = FindHelp();
            if (_coach.IsArmored != _wasArmored || help != _help)
            {
                _wasArmored = _coach.IsArmored;
                _help = help;
                Publish();
            }

            _hasBlocked |= _coach.HasBlocked;
            if (_coach.IsMissed && ++_tries < _practice.TriesBeforePass)
            {
                Open(_index);
            }
            else if (_coach.IsDone || _coach.IsMissed)
            {
                // 근성이 서는 것까지 보지 못했어도 한 번이라도 밀쳐 막았으면 해낸 것이다
                _isDone = _coach.IsDone || _hasBlocked;
                _isPassed = !_isDone;
                _rest = _isDone ? _practice.PraiseSeconds : _practice.PassSeconds;
                Publish();
            }
        }

        // 막기는 때를 맞추는 일이라 "밀쳐 막기" 만으로는 무엇이 틀렸는지 모른다. 한 번 놓치면 언제 누를지를 짚어 주고, 눌러도 소용없어지는 순간 거둔다.
        private PracticeHelp FindHelp()
        {
            if (_tries == 0 || _match.Director == null || _practice.GetScene(_index).Goal != PracticeGoal.Block) return PracticeHelp.None;
            CatBody me = _match.Director.World.GetCat(_match.Director.PlayerCat);
            CatBody runner = _match.Director.World.Runner;
            if (!PracticeCoach.CanBlock(me, runner)) return PracticeHelp.Wait;
            var apart = new Vector2(runner.X - me.X, runner.Y - me.Y);
            return apart.sqrMagnitude <= _practice.CueDistance * _practice.CueDistance ? PracticeHelp.Now : PracticeHelp.Wait;
        }

        private void Next()
        {
            _tries = 0;
            _hasBlocked = false;
            if (_index + 1 < _practice.SceneCount)
            {
                Open(_index + 1);
                return;
            }

            _isOver = true;
            Finished?.Invoke();
        }
    }
}
