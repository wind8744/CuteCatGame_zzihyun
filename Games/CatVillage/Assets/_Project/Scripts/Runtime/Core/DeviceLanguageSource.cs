using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>Application.systemLanguage 를 읽는 저장소의 유일한 곳.</summary>
    public sealed class DeviceLanguageSource : ISystemLanguageSource
    {
        /// <inheritdoc />
        public SystemLanguage Language => Application.systemLanguage;
    }
}
