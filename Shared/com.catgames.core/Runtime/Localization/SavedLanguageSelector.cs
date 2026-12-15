using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using CatGames.Core.Settings;

namespace CatGames.Core.Localization
{
    /// <summary>
    /// 설정 창에서 고른 언어가 기기 설정(DeviceSettings)에 저장돼 있으면 그것을 시작 언어로 고른다. 없으면 null 이라 다음 선택기로 넘어간다.
    /// 서비스를 등록하지 않는다 (TryGet 만). 서비스가 없으면 실제 폴더에 닿지 않고 null 이다.
    /// </summary>
    [Serializable]
    public sealed class SavedLanguageSelector : IStartupLocaleSelector
    {
        /// <inheritdoc />
        public Locale GetStartupLocale(ILocalesProvider availableLocales)
        {
            if (!Services.TryGet(out DeviceSettings settings))
            {
                return null;
            }

            string code = settings.LanguageCode;
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }

            // 이 빌드가 모르는 코드는 무시한다. 패키지가 가까운 문화권으로 어림하는 경우도 저장된 코드와 다르면 버린다.
            Locale locale = availableLocales.GetLocale(code);
            if (locale == null || locale.Identifier.Code != code)
            {
                return null;
            }

            return locale;
        }
    }
}
