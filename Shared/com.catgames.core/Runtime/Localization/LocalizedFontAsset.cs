using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using TMPro;

namespace CatGames.Core.Localization
{
    /// <summary>
    /// 라벨의 글꼴을 지금 언어의 것으로 바꾼다. 글꼴은 Asset Table 의 한 항목(AssetReference)이 언어마다 가리키는 TMP 글꼴이다. 게임의 빌더가 라벨마다 붙이고 표와 항목을 이름으로 가리킨다.
    /// 글꼴은 플레이 중에만 바꾼다: 기반 클래스가 편집 중에도 도는데, 에디터의 미리 보기 언어가 한국어인 채 씬을 저장하면
    /// 바뀐 글꼴이 씬에 그대로 저장되기 때문이다 (글자는 패키지가 저장하지 않게 처리하지만 글꼴은 아니다. 첫 게임 P3 실측).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedFontAsset : LocalizedAssetBehaviour<TMP_FontAsset, LocalizedTmpFont>
    {
        [SerializeField] private string _fixedLocaleCode;

        private TMP_Text _text;

        private void Awake()
        {
            // 기반 클래스가 [ExecuteAlways] 라 편집 중에 씬을 열어도 온다. 그때는 글꼴을 바꾸지 않고, Locale 목록도 아직 없을 수 있다.
            if (!Application.isPlaying)
            {
                return;
            }

            // 언어 버튼처럼 지금 언어와 상관없이 한 언어의 글꼴만 쓰는 라벨. 글꼴은 그래도 글꼴 표에서 가져온다 (씬이 직접 가리키면 빌드에 두 번 실린다).
            if (string.IsNullOrEmpty(_fixedLocaleCode))
            {
                return;
            }

            if (AssetReference.IsEmpty)
            {
                CatLog.Error("[Font] FontEntryMissing: 언어가 고정된 라벨에 글꼴 표의 항목이 없다", this);
                return;
            }

            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(_fixedLocaleCode);
            if (locale == null)
            {
                CatLog.Error("[Font] LocaleMissing: 그 언어의 Locale 이 없다: " + _fixedLocaleCode, this);
                return;
            }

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
