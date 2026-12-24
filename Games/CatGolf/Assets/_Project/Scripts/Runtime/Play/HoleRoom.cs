using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>한 홀에서 다시 만들지 않는 것: 규칙의 판과 고양이의 길 표. 길 표가 홀을 여는 시간의 거의 전부라 미리 만들어 둘 수 있게 떼어 놓았다 (RoomMaker). 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class HoleRoom
    {
        /// <summary>폰에서 0.2초까지 걸린다. Unity 를 부르지 않아 어느 스레드에서 만들어도 되고, 어디서 만들어도 같다.</summary>
        public HoleRoom(HoleData hole, ShotTuning tuning)
        {
            Field = new Field(hole, tuning);
            Map = new WalkMap(Field);
        }

        public Field Field { get; }
        public WalkMap Map { get; }
    }
}
