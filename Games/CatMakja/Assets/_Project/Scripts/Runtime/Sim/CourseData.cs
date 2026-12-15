namespace CatGames.CatMakja.Sim
{
    /// <summary>코스 하나 (허브 §9). SO_Course_* 에서 복사해 온다.</summary>
    public sealed class CourseData
    {
        public float Width { get; set; }
        public float Length { get; set; }
        public float ChokeThickness { get; set; }
        public ChokeData[] Chokes { get; set; }
    }
}
