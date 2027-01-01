#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatPool.Proto
{
    /// <summary>창구가 누를 단추를 화면에서 찾는다.</summary>
    internal static class TalkButtons
    {
        private const string BackName = "BackButton";

        /// <summary>보이는 단추 가운데 그 글이 적힌 것이나 그 이름의 것. BackButton 은 화면마다 이름이 다르니 (ShelfBackButton 들) 맨 위에 보이는 것이다. 없으면 null 이다.</summary>
        public static Button Find(string text)
        {
            Button[] buttons = UnityEngine.Object.FindObjectsByType<Button>().Where(shown => shown.IsInteractable()).ToArray();
            return text == BackName
                ? buttons.Where(shown => shown.name.EndsWith(BackName, StringComparison.Ordinal)).OrderByDescending(shown => shown.targetGraphic.canvas.sortingOrder).ThenByDescending(shown => shown.targetGraphic.depth).FirstOrDefault()
                : buttons.FirstOrDefault(shown => shown.name == text || shown.GetComponentsInChildren<TMP_Text>().Any(label => label.text == text));
        }
    }
}
#endif
