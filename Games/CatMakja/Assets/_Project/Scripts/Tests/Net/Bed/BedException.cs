using System;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>판이 지켜보던 불변식이 깨졌다. 시험은 이 예외로 실패한다 (판은 NUnit 을 모른다: 에디터 밖에서도 돈다).</summary>
    internal sealed class BedException : Exception
    {
        public BedException(string message)
            : base(message)
        {
        }
    }
}
