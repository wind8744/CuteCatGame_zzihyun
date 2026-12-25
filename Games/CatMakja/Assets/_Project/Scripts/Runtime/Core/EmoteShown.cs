using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Core
{
    /// <summary>이모트 하나를 화면에 보인다: 내가 보낸 것이거나 상대가 보낸 것 (상대의 것을 꺼 두면 오지 않는다).</summary>
    public readonly struct EmoteShown
    {
        public EmoteShown(bool isMine, EmoteKind emote, CatLookAsset look)
        {
            IsMine = isMine;
            Emote = emote;
            Look = look;
        }

        public bool IsMine { get; }
        public EmoteKind Emote { get; }

        /// <summary>보낸 고양이의 그림 (고른 털).</summary>
        public CatLookAsset Look { get; }
    }
}
