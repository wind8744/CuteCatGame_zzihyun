namespace CatGames.CatVillage.Gameplay
{
    /// <summary>낚시의 단계. 줄을 드리우지 않았거나, 입질을 기다리거나, 입질이 왔다.</summary>
    public enum FishingPhase
    {
        Idle = 0,
        Waiting = 1,
        Biting = 2,
    }
}
