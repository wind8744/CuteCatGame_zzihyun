using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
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
        private TMP_Text _text;

        /// <summary>글꼴이 없거나 지금 글꼴과 같으면 아무것도 하지 않는다. 아니면 라벨의 글꼴을 바꾼다 (공유 머티리얼이 함께 바뀐다).</summary>
        protected override void UpdateAsset(TMP_FontAsset localizedAsset)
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
