using UnityEngine;

namespace CatGames.Core.Settings
{
    /// <summary>기기의 언어. Services 에 인터페이스로 오르고 테스트가 바꿔 끼운다.</summary>
    public interface ISystemLanguageSource
    {
        /// <summary>기기의 언어. 알 수 없으면 SystemLanguage.Unknown.</summary>
        SystemLanguage Language { get; }
    }
}
