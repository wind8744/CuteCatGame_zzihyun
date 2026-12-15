namespace CatGames.CatMakja.Editor
{
    /// <summary>빌더와 에디터 테스트가 함께 쓰는 경로와 에셋 이름.</summary>
    internal static class MakjaPaths
    {
        public const string ProjectRoot = "Assets/_Project";
        public const string DataFolder = ProjectRoot + "/Data";
        public const string ScenesFolder = ProjectRoot + "/Scenes";
        public const string TemplateScene = "Assets/Scenes/SampleScene.unity";
        public const string ProtoScene = ScenesFolder + "/ProtoMatch.unity";

        // 시작값 글. Unity 밖의 묶음 실행이 읽는 것과 같은 형식이다 (SimConfigText).
        public const string StartValues = ProjectRoot + "/Scripts/Editor/Data/MakjaStartValues.ini";

        public const string SimTuning = DataFolder + "/SO_SimTuning_Main.asset";
        public const string AiTuning = DataFolder + "/SO_AiTuning_Main.asset";
        public const string FeelSettings = DataFolder + "/SO_FeelSettings_Main.asset";
        public const string CourseAlleyA = DataFolder + "/SO_Course_AlleyA.asset";

        public const string CatClassPrefix = DataFolder + "/SO_CatClass_";
        public const string PersonaPrefix = DataFolder + "/SO_Persona_";
        public const string AiLevelPrefix = DataFolder + "/SO_AiLevel_";
        public const string AssetExtension = ".asset";

        public static string CatClass(string name)
        {
            return CatClassPrefix + name + AssetExtension;
        }

        public static string Persona(string name)
        {
            return PersonaPrefix + name + AssetExtension;
        }

        public static string AiLevel(string name)
        {
            return AiLevelPrefix + name + AssetExtension;
        }
    }
}
