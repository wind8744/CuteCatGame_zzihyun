using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization.Settings;
using CatGames.Core.Settings;

namespace CatGames.Core.Localization
{
    /// <summary>
    /// 기기 언어를 따르는 시작 언어 선택기. 패키지의 SystemLocaleSelector 그대로이되 두 가지만 바꾼다.
    /// 서비스를 등록하지 않는다 (TryGet 만). 서비스가 없으면 언어를 알 수 없어 null 이고 다음 선택기로 넘어간다.
    /// </summary>
    [Serializable]
    public sealed class DeviceLanguageSelector : SystemLocaleSelector
    {
        /// <summary>
        /// 에디터(macOS)의 CurrentUICulture 는 시스템 언어와 무관하게 en-US 라서 문화권 갈래를 건너뛴다.
        /// 기기 언어는 ISystemLanguageSource 가 정한다.
        /// </summary>
        protected override CultureInfo GetSystemCulture()
        {
            return CultureInfo.InvariantCulture;
        }

        /// <summary>등록된 ISystemLanguageSource 의 언어. 없으면 SystemLanguage.Unknown.</summary>
        protected override SystemLanguage GetApplicationSystemLanguage()
        {
            return Services.TryGet(out ISystemLanguageSource source) ? source.Language : SystemLanguage.Unknown;
        }
    }
}
