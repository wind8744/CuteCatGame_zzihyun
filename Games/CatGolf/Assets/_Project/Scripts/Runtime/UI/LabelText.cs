using UnityEngine.Localization.Components;

namespace CatGames.CatGolf.UI
{
    /// <summary>코드가 고르는 표의 글을 라벨에 거는 한 곳. 언어를 바꾸면 라벨이 스스로 다시 채운다. 할당이 있으니 바뀔 때만 부른다.</summary>
    internal static class LabelText
    {
        /// <summary>그 키의 글을 보인다. values 는 글 속의 {0}, {1} 자리에 든다.</summary>
        public static void Show(LocalizeStringEvent label, string key, params object[] values)
        {
            label.StringReference.Arguments = values.Length > 0 ? values : null;
            label.SetEntry(key);
            label.RefreshString();
        }
    }
}
