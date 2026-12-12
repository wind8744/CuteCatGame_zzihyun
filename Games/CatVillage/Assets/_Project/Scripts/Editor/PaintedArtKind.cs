namespace CatGames.CatVillage.Editor
{
    /// <summary>새 그림(Art/Pipeline 이 만든 PNG)의 종류. 종류가 캔버스 크기, 피벗, 아틀라스의 압축을 정한다 (PaintedArtRules).</summary>
    internal enum PaintedArtKind
    {
        /// <summary>고양이와 동물. 256², 피벗은 발바닥 가운데.</summary>
        Character,

        /// <summary>키 큰 소품 (나무, 집, 좌판). 높이 256 이하, 폭 512 이하(집은 칸 넷을 덮는다), 피벗은 발바닥 가운데. 아래 4 px 줄이 발바닥이다.</summary>
        TallProp,

        /// <summary>
        /// 칸 경계에서 이웃 조각과 이어지는 울타리 조각. 폭 100 (한 칸), 높이 256 이하, 피벗은 아래 4 px 줄의 가운데.
        /// 기둥이 땅에 박힌 모양이라 그림은 그 줄 아래로 내려갈 수 있다 (Art/Pipeline 이 코드로 그린다).
        /// </summary>
        Fence,

        /// <summary>바닥 타일. 100² (한 칸), 피벗은 가운데. TILE_ 에셋을 함께 만든다.</summary>
        Tile,

        /// <summary>아이콘과 UI. 128², 피벗은 가운데.</summary>
        Icon,
    }
}
