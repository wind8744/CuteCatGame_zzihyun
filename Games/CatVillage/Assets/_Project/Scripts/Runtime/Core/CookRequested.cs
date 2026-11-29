namespace CatGames.CatVillage.Core
{
    /// <summary>요리 창의 줄 하나에서 Cook 이 눌렸다. 그 레시피로 하나를 만들어 달라는 요청이다.</summary>
    public readonly struct CookRequested
    {
        public CookRequested(int recipeIndex)
        {
            RecipeIndex = recipeIndex;
        }

        /// <summary>0 부터 세는 레시피 번호 (창의 줄 번호와 같다).</summary>
        public int RecipeIndex { get; }
    }
}
