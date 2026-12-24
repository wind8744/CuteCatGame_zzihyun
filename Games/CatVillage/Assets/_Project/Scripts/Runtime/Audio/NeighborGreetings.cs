using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;
using Random = System.Random;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 이웃이 말 걸 거리에 처음 들어오면 통 튀며 작게 인사한다 (M10e §2.6). 몸짓은 목소리가 나지 않아도 한다 (소리를 끈 사람에게도 인사가 있다, S10b). 고양이마다 한 번 하면 90초(SO)를 쉬고, 말을 걸었어도 쉰다.
    /// 조작이 잠긴 동안(창, 대사, 지도, 전환)에는 하지 않는다. 자리를 읽기만 하고 옮기지 않는다. 할당이 없다.
    /// </summary>
    public sealed class NeighborGreetings : MonoBehaviour
    {
        [SerializeField] private SoundBoard _board;
        [SerializeField] private WorldController _world;
        [SerializeField] private Transform _player;
        [Tooltip("The hop: the same one a pet at home greets with.")]
        [SerializeField] private CreatureFeelSettings _feel;
        [SerializeField] private Resident[] _residents = new Resident[0];

        private readonly Random _dice = new Random();

        private EventBus _bus;
        private double[] _nextTimes;
        private bool[] _areNear;
        private double _now;
        private bool _isLocked;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _nextTimes = new double[_residents.Length];
            _areNear = new bool[_residents.Length];
        }

        private void OnEnable()
        {
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Subscribe<TalkRequested>(OnTalkRequested);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void Update()
        {
            Watch(Time.realtimeSinceStartupAsDouble);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
            _bus.Unsubscribe<TalkRequested>(OnTalkRequested);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
        }

        /// <summary>now(실제 시간, 초)에 이웃들과의 거리를 한 번 본다. Update 와 같은 길이고 시험이 쉬는 시간을 넘길 때도 쓴다.</summary>
        public void Watch(double now)
        {
            _now = now;
            if (_isLocked || _world.IsTransitioning)
            {
                return;
            }

            AudioSetAsset audio = _board.Audio;
            for (int i = 0; i < _residents.Length; i++)
            {
                bool wasNear = _areNear[i];
                float radius = wasNear ? audio.GreetLeaveRadius : audio.GreetRadius;
                Vector2 offset = _residents[i].transform.position - _player.position;
                _areNear[i] = _residents[i].isActiveAndEnabled && offset.sqrMagnitude <= radius * radius;
                if (_areNear[i] && !wasNear && now >= _nextTimes[i])
                {
                    Greet(i, audio);
                }
            }
        }

        private void Greet(int index, AudioSetAsset audio)
        {
            // 말수가 적은 고양이는 몸짓만 하기도 한다. 그래도 인사한 것으로 친다
            _nextTimes[index] = _now + audio.GreetRestSeconds;
            _residents[index].Greet(_feel.GreetLift, _feel.GreetSeconds);
            if (audio.TryGetCatVoice(_residents[index].Id, out CatVoiceEntry cat) && _dice.NextDouble() < cat.TalkChance)
            {
                _board.Say(new VoiceLine(
                    new VoiceMouth(cat.Id), cat.Voice.Get(CatVoiceId.Trill), audio.CatVoiceScale * audio.CallScale, VoiceRank.Call));
            }
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
        }

        private void OnTalkRequested(TalkRequested message)
        {
            for (int i = 0; i < _residents.Length; i++)
            {
                if (_residents[i].Id == message.ResidentId)
                {
                    _nextTimes[i] = _now + _board.Audio.GreetRestSeconds;
                }
            }
        }

        private void OnRegionEntered(RegionEntered message)
        {
            for (int i = 0; i < _areNear.Length; i++)
            {
                _areNear[i] = false;
            }
        }
    }
}
