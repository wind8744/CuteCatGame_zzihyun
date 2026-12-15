namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>AI 가 저지르는 실수의 종류 (허브 §10.3).</summary>
    public enum MistakeKind
    {
        None = 0,

        /// <summary>늦은 반응: 잠깐 새로 밀치지 않는다.</summary>
        Late = 1,

        /// <summary>성급한 헛손질: 닿지 않는 거리에서 친다.</summary>
        Whiff = 2,

        /// <summary>속임에 넘어감: 보던 움직임을 지나치게 믿는다.</summary>
        Fooled = 3,

        /// <summary>자기 소품이 어디 있는지 깜빡한다.</summary>
        OwnItem = 4,

        /// <summary>자책 밀기: 깃발 고양이의 뒤에서 결승선 쪽으로 친다.</summary>
        OwnGoal = 5,

        /// <summary>성격의 버릇이 나온다.</summary>
        Habit = 6,
    }
}
