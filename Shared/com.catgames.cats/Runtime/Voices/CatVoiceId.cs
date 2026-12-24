namespace CatGames.Cats
{
    /// <summary>고양이가 내는 소리. 번호가 CatVoice 의 자리이고 게임의 씬에도 저장되므로, 더할 때는 끝에 더한다.</summary>
    public enum CatVoiceId
    {
        Effort,
        Fling,
        Startle,
        Hiss,
        Meow,
        Happy,
        Sad,

        /// <summary>조는 동안의 고롱고롱 (고리).</summary>
        Purr,

        /// <summary>브릅. 입을 다문 채 목을 굴리는 짧은 인사.</summary>
        Trill,
        Yawn,
    }
}
