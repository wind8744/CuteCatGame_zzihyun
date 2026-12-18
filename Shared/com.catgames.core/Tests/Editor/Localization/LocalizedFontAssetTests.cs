using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace CatGames.Core.Localization.Editor.Tests
{
    /// <summary>
    /// 언어가 고정된 라벨은 편집 중에 아무 일도 하지 않는다. 기반 클래스가 [ExecuteAlways] 라 씬을 열 때도 Awake 가 도는데,
    /// 그때는 Locale 목록이 아직 없을 수 있어 빌더를 돌릴 때마다 [Font] LocaleMissing 오류가 났다.
    /// </summary>
    public sealed class LocalizedFontAssetTests
    {
        private const string NoSuchLocale = "zz-none";
        private const string Table = "NoSuchTable";
        private const string Entry = "no.such.entry";

        private GameObject _label;

        [TearDown]
        public void TearDown()
        {
            if (_label != null) Object.DestroyImmediate(_label);
        }

        [Test]
        public void Awake_InEditMode_LeavesFixedLabelAloneWithoutLogging()
        {
            // TMP 는 깨어날 때 기본 글꼴을 고른다. 그 뒤의 글꼴과 비교한다.
            _label = new GameObject("Label");
            var text = _label.AddComponent<TextMeshPro>();
            TMP_FontAsset before = text.font;
            _label.SetActive(false);
            var font = _label.AddComponent<LocalizedFontAsset>();
            font.AssetReference.SetReference(Table, Entry);
            var serialized = new SerializedObject(font);
            serialized.FindProperty("_fixedLocaleCode").stringValue = NoSuchLocale;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // 오류 로그가 나오면 테스트 러너가 실패로 친다
            _label.SetActive(true);

            Assert.IsFalse(Application.isPlaying, "전제: 편집 모드의 테스트다");
            Assert.AreSame(before, text.font);
            Assert.IsNull(font.AssetReference.LocaleOverride, "편집 중에는 고정 언어를 걸지 않는다");
        }
    }
}
