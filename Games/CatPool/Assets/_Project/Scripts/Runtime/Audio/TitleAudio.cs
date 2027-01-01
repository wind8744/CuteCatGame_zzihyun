using UnityEngine;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Audio
{
    /// <summary>Title 씬의 소리: 밤의 곡이 다 들린다. 판을 두고 나왔어도 같은 자리에서 이어진다.</summary>
    public sealed class TitleAudio : MonoBehaviour
    {
        private const int RainSlot = 0;

        [SerializeField] private SoundSetAsset _set;

        private void Start()
        {
            SoundPlayer player = GameAudio.EnsureStarted();
            _set.Prepare(player);
            if (player.GetAmbient(RainSlot) != null) player.StopAmbient(RainSlot, _set.ChangeSeconds);
            player.PlayMusic(_set.Night, _set.SongVolume, true, _set.ChangeSeconds);
            player.SetMusicVolume(_set.SongVolume, _set.ReturnSeconds);
        }
    }
}
