using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using Random = System.Random;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 화면 안의 목장 동물 가운데 하나가 가끔 작게 운다 (M10e §2.6, 25–40초에 한 번. 마리마다가 아니라 목장에 하나다).
    /// 보이는 동물이 없거나 조작이 잠긴 동안에는 시간이 흐르지 않는다. 자리를 읽기만 한다. 할당이 없다.
    /// </summary>
    public sealed class AnimalCalls : MonoBehaviour
    {
        [SerializeField] private SoundBoard _board;
        [SerializeField] private Camera _view;
        [SerializeField] private RanchSettings _settings;
        [SerializeField] private Animal[] _animals = new Animal[0];

        private readonly Random _dice = new Random();

        private EventBus _bus;
        private float _untilCall;
        private bool _isLocked;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _untilCall = NextPause();
        }

        private void OnEnable()
        {
            _bus.Subscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        private void Update()
        {
            Advance(Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ControlsLockChanged>(OnControlsLockChanged);
        }

        /// <summary>실제 시간을 흘린다. Update 와 같은 길이고 시험이 시간을 넘길 때도 쓴다.</summary>
        public void Advance(float seconds)
        {
            if (_isLocked)
            {
                return;
            }

            Animal animal = PickVisible();
            if (animal == null)
            {
                return;
            }

            _untilCall -= seconds;
            if (_untilCall > 0f)
            {
                return;
            }

            _untilCall = NextPause();
            AudioSetAsset audio = _board.Audio;
            if (audio.TryGetCreatureVoice(_settings.GetAnimal(animal.Index).Id, out CreatureVoiceEntry voice))
            {
                _board.Say(new VoiceLine(
                    new VoiceMouth(voice.Id, animal.transform.position), audio.Get(voice.Happy).GetCue(0), audio.CallScale, VoiceRank.Call));
            }
        }

        // 보이는 것 가운데 고르게 하나: n 번째로 본 것을 1/n 의 확률로 바꿔 든다
        private Animal PickVisible()
        {
            Animal picked = null;
            int seen = 0;
            for (int i = 0; i < _animals.Length; i++)
            {
                if (_animals[i].isActiveAndEnabled && IsInView(_animals[i].transform.position) && _dice.Next(++seen) == 0)
                {
                    picked = _animals[i];
                }
            }

            return picked;
        }

        private bool IsInView(Vector3 position)
        {
            Vector2 offset = position - _view.transform.position;
            return Mathf.Abs(offset.y) <= _view.orthographicSize && Mathf.Abs(offset.x) <= _view.orthographicSize * _view.aspect;
        }

        private float NextPause()
        {
            return Mathf.Lerp(_board.Audio.CallMinSeconds, _board.Audio.CallMaxSeconds, (float)_dice.NextDouble());
        }

        private void OnControlsLockChanged(ControlsLockChanged message)
        {
            _isLocked = message.IsLocked;
        }
    }
}
