using System;
using UnityEngine;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.Data
{
    /// <summary>스티커 스물네 장의 그림: 큰 그림과 귀퉁이의 작은 그림 (없을 수 있다). 자리는 StickerId 의 번호다. 에셋 `SO_StickerAlbum_Main` 은 빌더가 만든다.</summary>
    public sealed class StickerAlbumAsset : ScriptableObject
    {
        [SerializeField] private Sprite[] _pictures = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] _badges = Array.Empty<Sprite>();

        public int Count => _pictures.Length;

        public Sprite GetPicture(StickerId id)
        {
            return _pictures[(int)id];
        }

        /// <summary>귀퉁이의 작은 그림. 없으면 null.</summary>
        public Sprite GetBadge(StickerId id)
        {
            return _badges[(int)id];
        }

        public static StickerKind KindOf(StickerId id)
        {
            if (id >= StickerId.Champion) return StickerKind.Progress;
            return id >= StickerId.OwnGoal ? StickerKind.Mishap : StickerKind.Skill;
        }
    }
}
