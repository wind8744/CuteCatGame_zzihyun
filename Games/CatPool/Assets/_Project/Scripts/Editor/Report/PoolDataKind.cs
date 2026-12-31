namespace CatGames.CatPool.Editor
{
    /// <summary>Editor/Data 아래의 폴더 이름.</summary>
    internal static class PoolDataKind
    {
        public const string Tables = "Tables";
        public const string Racks = "Racks";
        public const string Hands = "Hands";
        public const string Rivals = "Rivals";

        public static string[] All => new[] { Tables, Racks, Hands, Rivals };
    }
}
