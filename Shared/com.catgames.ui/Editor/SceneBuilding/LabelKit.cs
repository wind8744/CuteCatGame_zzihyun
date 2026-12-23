using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using CatGames.Core.Localization;
using TMPro;

namespace CatGames.UI.SceneBuilding
{
    /// <summary>
    /// 표에 묶인 글자를 씬에 만든다: 글은 문구 표의 키에, 글꼴은 글꼴 표의 항목에. 게임마다 표의 이름으로 하나 만들어 쓴다.
    /// 씬은 언어별 글꼴을 직접 가리키지 않는다 (가리키면 빌드에 두 번 실린다). 켜질 때 글꼴 표에서 바꾼다.
    /// </summary>
    public sealed class LabelKit
    {
        private readonly string _textTable;
        private readonly string _assetTable;
        private readonly string _fontKey;

        public LabelKit(string textTable, string assetTable, string fontKey)
        {
            _textTable = textTable;
            _assetTable = assetTable;
            _fontKey = fontKey;
        }

        /// <summary>
        /// 표의 글이 들어가는 한 줄 라벨. 글이 길면 minSize 까지 상자에 맞게 줄어든다. preview 는 에디터에서만 보이는 글이다.
        /// </summary>
        public TextMeshProUGUI AddLabel(RectTransform rect, string key, string preview, float size, float minSize, Color color)
        {
            TextMeshProUGUI text = AddText(rect, preview, size, color);
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = minSize;
            var localized = text.gameObject.AddComponent<LocalizeStringEvent>();
            localized.StringReference.SetReference(_textTable, key);

            // 프로퍼티의 set 은 메서드 그룹 이름이 없어 이름으로 델리게이트를 만든다
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(localized.OnUpdateString, setText);
            AddFont(text, null);
            return text;
        }

        /// <summary>코드가 채우는 숫자 라벨. 어느 언어에서나 fontLocale 의 글꼴이다.</summary>
        public TextMeshProUGUI AddNumber(RectTransform rect, string fontLocale, float size, Color color)
        {
            TextMeshProUGUI text = AddText(rect, "0", size, color);
            AddFont(text, fontLocale);
            return text;
        }

        private static TextMeshProUGUI AddText(RectTransform rect, string content, float size, Color color)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = size;
            text.color = color;

            // 대문자의 가운데를 상자의 가운데에 맞춘다: 밑줄이 언제나 같은 높이에 온다. 글자 모양의 가운데로 맞추면(Midline) g, y 가 있는 낱말만 위로 올라가고,
            // 줄 높이로 맞추면(Center) Jua 의 한글이 글자 크기의 0.07 배만큼 위로 뜬다.
            text.alignment = TextAlignmentOptions.Capline;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private void AddFont(TMP_Text text, string fixedLocale)
        {
            var font = text.gameObject.AddComponent<LocalizedFontAsset>();
            font.AssetReference.SetReference(_assetTable, _fontKey);
            if (fixedLocale == null) return;
            var serialized = new SerializedObject(font);
            SceneFields.Find(serialized, "_fixedLocaleCode").stringValue = fixedLocale;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
