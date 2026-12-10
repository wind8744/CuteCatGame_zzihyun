using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using CatGames.CatVillage.Core;
using CatGames.Core;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// 라벨의 글꼴을 지금 언어의 것으로 바꾼다 (글꼴 표 GameAssets 의 font.ui). 빌더가 라벨마다 붙이고 표의 이름으로 가리킨다.
    /// 글꼴은 플레이 중에만 바꾼다: 기반 클래스가 편집 중에도 도는데, 에디터의 미리 보기 언어가 한국어인 채 씬을 저장하면
    /// 바뀐 글꼴이 씬에 그대로 저장되기 때문이다 (글자는 패키지가 저장하지 않게 처리하지만 글꼴은 아니다. P3 실측).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedFontAsset : LocalizedAssetBehaviour<TMP_FontAsset, LocalizedTmpFont>
    {
        [SerializeField] private string _fixedLocaleCode;

        private TMP_Text _text;

        private void Awake()
        {
            // 언어 버튼처럼 지금 언어와 상관없이 한 언어의 글꼴만 쓰는 라벨. 글꼴은 그래도 글꼴 표에서 가져온다 (씬이 직접 가리키면 빌드에 두 번 실린다).
            if (string.IsNullOrEmpty(_fixedLocaleCode))
            {
                return;
            }

            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(_fixedLocaleCode);
            if (locale == null)
            {
                CatLog.Error("[Font] LocaleMissing: 그 언어의 Locale 이 없다: " + _fixedLocaleCode, this);
                return;
            }

            AssetReference.SetReference(GameText.AssetTableName, GameText.FontKey);
            AssetReference.LocaleOverride = locale;

            // 기반 클래스의 갱신은 비동기라 켜진 프레임에는 기본 글꼴이 남을 수 있다. 고정 언어의 글꼴은 기다려서 바로 건다.
            ApplyFont(AssetReference.LoadAssetAsync().WaitForCompletion());
        }

        /// <summary>
        /// 글꼴이 없거나 지금 글꼴과 같으면 아무것도 하지 않는다. 아니면 라벨의 글꼴을 바꾼다 (공유 머티리얼이 함께 바뀐다).
        /// 언어가 고정된 라벨은 기반 클래스의 갱신(지금 언어를 따라 온다)을 받지 않는다.
        /// </summary>
        protected override void UpdateAsset(TMP_FontAsset localizedAsset)
        {
            if (!string.IsNullOrEmpty(_fixedLocaleCode))
            {
                return;
            }

            ApplyFont(localizedAsset);
        }

        private void ApplyFont(TMP_FontAsset localizedAsset)
        {
            if (!Application.isPlaying || localizedAsset == null)
            {
                return;
            }

            if (_text == null)
            {
                _text = GetComponent<TMP_Text>();
            }

            if (_text.font == localizedAsset)
            {
                return;
            }

            _text.font = localizedAsset;
        }
    }
}
