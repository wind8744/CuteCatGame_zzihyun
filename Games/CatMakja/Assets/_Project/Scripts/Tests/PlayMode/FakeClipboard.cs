using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>시험의 복사한 글: 이 컴퓨터를 쓰는 사람의 복사한 글을 건드리지 않는다.</summary>
    internal sealed class FakeClipboard : IClipboard
    {
        public string Text { get; set; } = string.Empty;
    }
}
