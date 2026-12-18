namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 개발 빌드에서만 바꾸는 견줄 값 (BuildFeatures.HasDevOptions). 앱을 켜 둔 동안만 살고 저장하지 않는다.
    /// 출시 빌드에는 바꾸는 단추가 없고 읽는 쪽도 BuildFeatures 로 막혀 있어 늘 기본값이다.
    /// </summary>
    public sealed class DevOptions
    {
        /// <summary>헛친 뒤의 굳음을 짧은 쪽(SimTuning.ShoveRecoverShort)으로 견주는가. 기본은 긴 쪽(ShoveRecover)이다.</summary>
        public bool IsWhiffShort { get; set; }
    }
}
