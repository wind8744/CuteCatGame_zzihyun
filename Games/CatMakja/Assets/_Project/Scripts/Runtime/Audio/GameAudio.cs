using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.Audio
{
    /// <summary>
    /// 소리 재생기를 올린다. 재생기는 씬을 넘어 사는 오브젝트라 GameServices(EditMode 에서도 부른다)가 아니라 소리를 쓰는 씬의 진입점이 부른다.
    /// 앱을 떠나면 iOS 가 소리를 끊고 돌아오면 이어진다. 소리의 갈래는 Ambient 라 무음 스위치를 따르고 다른 앱의 음악을 끊지 않는다 (ProjectSettings 의 muteOtherAudioSources 가 꺼져 있다).
    /// </summary>
    public static class GameAudio
    {
        /// <summary>재생기가 없으면 만들어 등록한다. GameServices.EnsureRegistered 다음에 부른다.</summary>
        public static SoundPlayer EnsureStarted()
        {
            if (Services.TryGet(out SoundPlayer player)) return player;
            player = SoundPlayer.Create(Services.Get<DeviceSettings>());
            Services.Register(player);
            return player;
        }
    }
}
