using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Audio
{
    /// <summary>Title 씬의 곡 (M10e §3.1). 게임을 시작하는 순간부터 줄어, 씬을 읽는 동안 사라진다. 환경음은 없다.</summary>
    [RequireComponent(typeof(SoundBoard))]
    public sealed class TitleMusic : MonoBehaviour
    {
        private EventBus _bus;
        private SoundPlayer _sounds;
        private MusicSettings _music;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _sounds = Services.Get<SoundPlayer>();
            _music = GetComponent<SoundBoard>().Audio.Music;
        }

        private void OnEnable()
        {
            _bus.Subscribe<GameStarting>(OnGameStarting);
        }

        private void Start()
        {
            _sounds.PlayMusic(_music.GetSong(SongId.Title), _music.SongVolume, true, _music.SongInSeconds);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<GameStarting>(OnGameStarting);
            if (_sounds != null)
            {
                _sounds.StopMusic(_music.LeaveSeconds);
            }
        }

        private void OnGameStarting(GameStarting message)
        {
            _sounds.StopMusic(_music.LeaveSeconds);
        }
    }
}
