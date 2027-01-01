namespace CatGames.CatPool.Editor
{
    /// <summary>Editor/Data 아래의 폴더 이름.</summary>
    internal static class PoolDataKind
    {
        public const string Tables = "Tables";
        public const string Racks = "Racks";
        public const string Hands = "Hands";
        public const string Rivals = "Rivals";

        /// <summary>한 수. 봇이 잰 숫자와 상관없어 도장의 지문에 들지 않는다.</summary>
        public const string OneShots = "OneShots";

        /// <summary>도장의 지문에 드는 것들.</summary>
        public static string[] All => new[] { Tables, Racks, Hands, Rivals };
    }
}
