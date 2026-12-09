using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>정해 둔 언어를 돌려준다. 테스트가 기기 언어를 바꿔 끼울 때 쓴다.</summary>
    public sealed class FixedLanguageSource : ISystemLanguageSource
    {
        private readonly SystemLanguage _language;

        /// <summary>language 를 기기 언어로 돌려주는 소스를 만든다.</summary>
        public FixedLanguageSource(SystemLanguage language)
        {
            _language = language;
        }

        /// <inheritdoc />
        public SystemLanguage Language => _language;
    }
}
