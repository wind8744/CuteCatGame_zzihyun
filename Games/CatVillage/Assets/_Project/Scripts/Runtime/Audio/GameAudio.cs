using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.OtherAudio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 소리 재생기와 다른 앱 소리의 알림을 올린다. 재생기는 씬을 넘어 사는 오브젝트라 GameServices (EditMode 시험도 부른다) 가 아니라 씬의 진입점이 부른다.
    /// 소리의 갈래는 Ambient 라 무음 스위치를 따르고 다른 앱의 음악을 끊지 않는다 (ProjectSettings 의 muteOtherAudioSources 가 꺼져 있다).
    /// </summary>
    public static class GameAudio
    {
        /// <summary>재생기가 없으면 만들어 등록한다. 기기 설정이 올라 있어야 하므로 GameServices 의 등록 다음에 부른다.</summary>
        public static SoundPlayer EnsureStarted()
        {
            if (!Services.IsRegistered<IOtherAudio>())
            {
                Services.Register(OtherAudioFactory.Create());
            }

            if (Services.TryGet(out SoundPlayer player))
            {
                return player;
            }

            player = SoundPlayer.Create(Services.Get<DeviceSettings>());
            Services.Register(player);
            return player;
        }
    }
}
