using UnityEditor;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// S1 의 에셋을 한 번에 다시 만든다: 수치 SO 와 임시 판의 씬. 배치 모드에서는
    /// `-executeMethod CatGames.CatMakja.Editor.ProtoWorldBuilder.Build` 로 부른다.
    /// </summary>
    public static class ProtoWorldBuilder
    {
        [MenuItem("CatGames/Makja/Rebuild Proto World (overwrites)")]
        public static void Build()
        {
            MakjaDataBuilder.Build();
            ProtoSceneBuilder.Build();
            AssetDatabase.SaveAssets();
        }
    }
}
