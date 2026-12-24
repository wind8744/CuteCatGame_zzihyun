using UnityEngine;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.OtherAudio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 다른 앱의 음악이 나는 동안 곡과 환경음을 쉬게 한다 (M10e §4.5). 효과음과 목소리는 그대로다. 두 씬에 다 있다.
    /// 곡은 들리지 않는 채로 흐르므로 돌아오면 이어진다. 앱이 다시 앞에 설 때의 값도 Refresh 가 알려 준다.
    /// </summary>
    [RequireComponent(typeof(SoundBoard))]
    public sealed class BackdropYield : MonoBehaviour
    {
        private SoundPlayer _sounds;
        private IOtherAudio _other;
        private MusicSettings _music;

        private void Awake()
        {
            _sounds = Services.Get<SoundPlayer>();
            _other = Services.Get<IOtherAudio>();
            _music = GetComponent<SoundBoard>().Audio.Music;

            // 처음부터 다른 앱의 음악이 나고 있으면 첫 곡의 첫머리도 들리지 않는다
            _other.Refresh();
            Apply(_sounds.IsMusicPlaying ? _music.OtherAudioSeconds : 0f);
        }

        private void Update()
        {
            if (_other.Refresh())
            {
                Apply(_music.OtherAudioSeconds);
            }
        }

        private void Apply(float seconds)
        {
            _sounds.SetBackdropScale(_other.IsPlaying ? 0f : 1f, seconds);
        }
    }
}
