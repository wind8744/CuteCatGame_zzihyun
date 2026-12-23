using System;

namespace CatGames.Core.Editor
{
    /// <summary>한 언어에서 아이폰에 보이는 앱의 이름.</summary>
    public readonly struct IosAppName
    {
        /// <param name="localeCode">언어의 코드 ("ko", "en").</param>
        /// <param name="homeName">홈 화면의 아이콘 밑. 길면 잘린다.</param>
        /// <param name="fullName">설정 앱 등에 보이는 이름.</param>
        public IosAppName(string localeCode, string homeName, string fullName)
        {
            if (string.IsNullOrEmpty(localeCode) || string.IsNullOrEmpty(homeName) || string.IsNullOrEmpty(fullName))
            {
                throw new ArgumentException("언어의 코드와 이름은 비울 수 없다: " + localeCode);
            }

            LocaleCode = localeCode;
            HomeName = homeName;
            FullName = fullName;
        }

        /// <summary>언어의 코드.</summary>
        public string LocaleCode { get; }

        /// <summary>홈 화면의 이름.</summary>
        public string HomeName { get; }

        /// <summary>설정 앱 등의 이름.</summary>
        public string FullName { get; }
    }
}
