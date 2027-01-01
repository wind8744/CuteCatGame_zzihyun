namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 경로와 에셋 이름. 빌더와 에디터 테스트가 함께 쓴다.</summary>
    internal static class CaromPaths
    {
        public const string DataFolder = PoolPaths.DataFolder + "/" + CaromData.Folder;
        public const string Tuning = DataFolder + "/SO_CaromTuning_Main.asset";
        public const string Table = DataFolder + "/SO_CaromTable_Main.asset";
        public const string Hall = DataFolder + "/SO_CaromHall_Main.asset";

        public const string Feel = DataFolder + "/SO_CaromFeel_Main.asset";
        public const string Art = DataFolder + "/SO_CaromArt_Main.asset";

        public static string HandAsset(string name) => DataFolder + "/" + CaromData.Hands + "/SO_CaromHand_" + name + ".asset";

        public static string RivalAsset(string name) => DataFolder + "/" + CaromData.Rivals + "/SO_CaromRival_" + name + ".asset";

        public static string LessonAsset(string name) => DataFolder + "/" + CaromData.Lessons + "/SO_CaromLesson_" + name + ".asset";
    }
}
