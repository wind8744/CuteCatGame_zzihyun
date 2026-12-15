using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using CatGames.Core.Settings;
using CatGames.Core;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.Core.Localization.Editor.Tests
{
    /// <summary>시작 언어 선택기. 메모리의 Locale 목록과 Services 로만 돌고, 실제 저장 폴더와 기기 언어에 닿지 않는다.</summary>
    public sealed class LanguageSelectorTests
    {
        private const string Korean = "ko";
        private const string English = "en";

        private readonly List<Object> _locales = new List<Object>();
        private bool _hasSource;
        private bool _hasSettings;
        private FakeLocales _provider;

        [SetUp]
        public void SetUp()
        {
            _hasSource = false;
            _hasSettings = false;
            _locales.Clear();
            _provider = new FakeLocales(CreateLocale(English), CreateLocale(Korean));
        }

        [TearDown]
        public void TearDown()
        {
            // 이 테스트가 올린 것만 내린다.
            if (_hasSource)
            {
                Services.Unregister<ISystemLanguageSource>();
            }

            if (_hasSettings)
            {
                Services.Unregister<DeviceSettings>();
            }

            for (int i = 0; i < _locales.Count; i++)
            {
                Object.DestroyImmediate(_locales[i]);
            }
        }

        [Test]
        public void SavedSelector_WithSavedKnownCode_ReturnsIt()
        {
            RegisterSettings(Korean);

            Locale locale = new SavedLanguageSelector().GetStartupLocale(_provider);

            Assert.IsNotNull(locale);
            Assert.AreEqual(Korean, locale.Identifier.Code);
        }

        [Test]
        public void SavedSelector_WithUnknownCode_ReturnsNull()
        {
            RegisterSettings("xx");

            Assert.IsNull(new SavedLanguageSelector().GetStartupLocale(_provider));
        }

        [Test]
        public void SavedSelector_WithoutSettings_ReturnsNull()
        {
            Assert.IsNull(new SavedLanguageSelector().GetStartupLocale(_provider));
        }

        [Test]
        public void DeviceSelector_OnKoreanDevice_ReturnsKorean()
        {
            RegisterSource(SystemLanguage.Korean);

            Locale locale = new DeviceLanguageSelector().GetStartupLocale(_provider);

            Assert.IsNotNull(locale);
            Assert.AreEqual(Korean, locale.Identifier.Code);
        }

        [Test]
        public void DeviceSelector_OnJapaneseDevice_ReturnsNull()
        {
            // 지원하지 않는 기기 언어는 null 이라 다음 선택기(en)로 넘어간다.
            RegisterSource(SystemLanguage.Japanese);

            Assert.IsNull(new DeviceLanguageSelector().GetStartupLocale(_provider));
        }

        [Test]
        public void DeviceSelector_WithoutSource_ReturnsNull()
        {
            Assert.IsNull(new DeviceLanguageSelector().GetStartupLocale(_provider));
        }

        private Locale CreateLocale(string code)
        {
            Locale locale = Locale.CreateLocale(code);
            _locales.Add(locale);
            return locale;
        }

        private void RegisterSettings(string code)
        {
            DeviceSettings settings = DeviceSettings.CreateVolatile();
            settings.SetLanguageCode(code);
            Services.Register(settings);
            _hasSettings = true;
        }

        private void RegisterSource(SystemLanguage language)
        {
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(language));
            _hasSource = true;
        }

        // 패키지의 LocalesProvider 는 초기화 작업이 있어야 목록을 읽는다. 코드가 같은 Locale 만 찾는 단순한 목록으로 갈음한다.
        private sealed class FakeLocales : ILocalesProvider
        {
            private readonly List<Locale> _list;

            public FakeLocales(params Locale[] locales)
            {
                _list = new List<Locale>(locales);
            }

            public List<Locale> Locales => _list;

            public Locale GetLocale(LocaleIdentifier id)
            {
                foreach (Locale locale in _list)
                {
                    if (locale.Identifier.Code == id.Code)
                    {
                        return locale;
                    }
                }

                return null;
            }

            public void AddLocale(Locale locale)
            {
                _list.Add(locale);
            }

            public bool RemoveLocale(Locale locale)
            {
                return _list.Remove(locale);
            }
        }
    }
}
