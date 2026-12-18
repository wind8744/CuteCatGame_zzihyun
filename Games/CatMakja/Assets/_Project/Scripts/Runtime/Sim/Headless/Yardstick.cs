namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 사람 자리에 앉히는 잣대 (허브 §14.4). 한 가지 두뇌의 승률은 그 두뇌의 난이도일 뿐이라, 서로 다른 손 셋으로 잰다.
    /// 몸은 모두 사람 흉내 성격(Human)의 것이고, 조준 보정은 기기 설정의 기본값대로 켠다.
    /// </summary>
    public enum Yardstick
    {
        /// <summary>두뇌 그대로 (조준 보정 없음). 사람 자리가 아닌 자리와, 옛 지표를 잴 때 쓴다.</summary>
        Brain = 0,

        /// <summary>때를 재는 손: 사람 흉내 두뇌에 조준 보정을 켠 것.</summary>
        Timed = 1,

        /// <summary>연타: 달릴 때도 막을 때도 쿨다운이 돌아올 때마다 누른다. 소품은 쓰지 않는다.</summary>
        Mash = 2,

        /// <summary>걷기만: 달릴 때 한 번도 밀치지 않는다. 막을 때는 틈에 서서 닿을 때 민다. 소품은 쓰지 않는다.</summary>
        Walk = 3,

        /// <summary>가장 소극적인 손: 걷기만 하고, 막을 때는 가만히 있는다.</summary>
        Still = 4,
    }
}
