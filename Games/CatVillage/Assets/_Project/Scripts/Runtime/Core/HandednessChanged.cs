namespace CatGames.CatVillage.Core
{
    /// <summary>설정 창에서 좌우 반전(왼손 조작)을 바꿨다 (M10d R2). 값은 이미 DeviceSettings 에 저장됐다. HUD 가 조작 배치를 바꾼다.</summary>
    public readonly struct HandednessChanged
    {
        public HandednessChanged(bool isLeftHanded)
        {
            IsLeftHanded = isLeftHanded;
        }

        /// <summary>왼손 조작이면 true.</summary>
        public bool IsLeftHanded { get; }
    }
}
