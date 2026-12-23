namespace CatGames.OtherAudio
{
    /// <summary>
    /// 다른 앱이 음악을 틀고 있나. 게임은 이것을 보고 곡과 환경음을 비켜 준다 (SoundPlayer.SetBackdropScale). 플랫폼의 구현은 OtherAudioFactory 가 고른다.
    /// </summary>
    public interface IOtherAudio
    {
        /// <summary>이 플랫폼이 알려 줄 수 있으면 true.</summary>
        bool IsSupported { get; }

        /// <summary>다른 앱의 소리가 나고 있어 우리 배경 소리가 비켜야 하면 true. 만들 때와 마지막 Refresh 때의 값이다.</summary>
        bool IsPlaying { get; }

        /// <summary>지금을 다시 본다. 앞에 본 것과 달라졌으면 true. 할당이 없고 가벼워 매 프레임 불러도 된다.</summary>
        bool Refresh();
    }
}
