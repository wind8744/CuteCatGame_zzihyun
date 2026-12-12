namespace CatGames.CatVillage.Editor
{
    /// <summary>새 그림(Art/Pipeline 이 만든 PNG)의 종류. 종류가 캔버스 크기, 피벗, 아틀라스의 압축을 정한다 (PaintedArtRules).</summary>
    internal enum PaintedArtKind
    {
        /// <summary>고양이와 동물. 256², 피벗은 발바닥 가운데.</summary>
        Character,

        /// <summary>키 큰 소품 (나무, 집). 256², 피벗은 발바닥 가운데.</summary>
        TallProp,

        /// <summary>바닥 타일. 100² (한 칸), 피벗은 가운데. TILE_ 에셋을 함께 만든다.</summary>
        Tile,

        /// <summary>아이콘과 UI. 128², 피벗은 가운데.</summary>
        Icon,
    }
}
