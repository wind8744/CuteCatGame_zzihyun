namespace CatGames.CatMakja.Core
{
    /// <summary>화면이 이모트 하나를 보내기를 청한다.</summary>
    public readonly struct EmoteRequested
    {
        public EmoteRequested(EmoteKind emote)
        {
            Emote = emote;
        }

        public EmoteKind Emote { get; }
    }
}
