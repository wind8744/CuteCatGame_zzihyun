using System;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>오래 걸리는 내구 시험을 제 길이로 돌리는가. 평소에는 같은 시험을 짧게 돈다. 켜기: 환경 변수 CATMAKJA_SOAK=1.</summary>
    internal static class SoakSettings
    {
        public static bool IsOn => Environment.GetEnvironmentVariable("CATMAKJA_SOAK") == "1";
    }
}
