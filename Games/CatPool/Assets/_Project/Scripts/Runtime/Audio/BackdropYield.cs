using UnityEngine;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.OtherAudio;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// 다른 앱의 음악이 나는 동안 곡과 비를 쉬게 한다 (허브 §15). 효과음은 그대로다. 두 씬에 다 있다.
    /// 곡은 들리지 않는 채로 흐르므로 돌아오면 이어진다. 앱이 다시 앞에 설 때의 값도 Refresh 가 알려 준다.
    /// </summary>
    public sealed class BackdropYield : MonoBehaviour
    {
        private const float YieldSeconds = 0.8f;

        private SoundPlayer _player;
        private IOtherAudio _other;

        private void Start()
        {
            _player = GameAudio.EnsureStarted();
            _other = Services.Get<IOtherAudio>();

            // 처음부터 다른 앱의 음악이 나고 있으면 곡의 첫머리도 들리지 않는다
            _other.Refresh();
            Apply(0f);
        }

        private void Update()
        {
            if (_other.Refresh()) Apply(YieldSeconds);
        }

        private void Apply(float seconds)
        {
            _player.SetBackdropScale(_other.IsPlaying ? 0f : 1f, seconds);
        }
    }
}
