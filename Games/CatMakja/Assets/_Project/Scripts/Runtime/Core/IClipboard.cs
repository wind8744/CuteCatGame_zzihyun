namespace CatGames.CatMakja.Core
{
    /// <summary>기기의 복사한 글 (M2 S6b): 방 코드를 담고 꺼낸다. 시험은 가짜를 넣는다 (쓰는 사람의 복사한 글을 건드리지 않는다).</summary>
    public interface IClipboard
    {
        string Text { get; set; }
    }
}
