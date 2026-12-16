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
        private float _praise;
        private bool _isPraising;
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
            _isPraising = false;
            _wasArmored = false;
            PracticeScene scene = _practice.GetScene(index);
            _coach.Begin(scene.Goal, scene.GoalY);
            _match.PlayScene(scene, Seed + (uint)(index + _tries));
            if (_match.Director != null) Publish();
        }

        private void Publish()
        {
            _bus.Publish(new PracticeStep(_index, _practice.SceneCount, _practice.GetScene(_index).Goal, _isPraising, _coach.IsArmored));
        }

        private void OnSimEventRaised(SimEvent e)
        {
            _coach.OnSimEvent(e);
        }

        private void OnAdvanced()
        {
            if (_isOver || _match.ResumeSecondsLeft > 0f) return;
            if (_isPraising)
            {
                _praise -= Time.deltaTime;
                if (_praise <= 0f) Next();
                return;
            }

            _coach.Observe(_match.Director.World);
            if (_coach.IsArmored != _wasArmored)
            {
                _wasArmored = _coach.IsArmored;
                Publish();
            }

            if (_coach.IsMissed && ++_tries < _practice.TriesBeforePass)
            {
                Open(_index);
            }
            else if (_coach.IsDone || _coach.IsMissed)
            {
                _isPraising = true;
                _praise = _practice.PraiseSeconds;
                Publish();
            }
        }

        private void Next()
        {
            _tries = 0;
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
