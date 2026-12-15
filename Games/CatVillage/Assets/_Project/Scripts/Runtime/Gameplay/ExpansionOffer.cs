using System;
using System.Globalization;
using System.Threading;
using UnityEngine;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 넓히기 확인 창을 채워 띄운다 (M11). 본문은 무엇이 열리는지 한 줄이고, 그 아래에 값(동전 그림 옆의 숫자)이 오고, 재화가 모자라면 모자란 수 한 줄이 붙고
    /// 첫 버튼이 꺼진다. 첫 버튼의 글자는 띄울 때마다 쓴다: "넓히기"이고, 공방을 처음 지을 때만 "짓기"다 (M11b).
    /// 줄마다의 주인(밭, 축사, 공방)이 같은 창을 이 길로 쓴다. 재화와 단계는 건드리지 않고 답만 돌려준다.
    /// </summary>
    public static class ExpansionOffer
    {
        /// <summary>가진 재화로 그 값을 치를 수 있으면 true.</summary>
        public static bool CanAfford(int price, int coins)
        {
            return coins >= price;
        }

        /// <summary>값의 줄의 글자: 숫자만이다 (동전 그림이 옆에 있다). price 가 1 보다 작으면 ArgumentOutOfRangeException.</summary>
        public static string FormatPrice(int price)
        {
            if (price < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(price), price, "값이 1 보다 작다");
            }

            return price.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 값 아래의 줄: 재화가 모자라면 모자란 수, 넉넉하면 빈 문자열.
        /// table 이 null 이면 ArgumentNullException, price 가 1 보다 작거나 coins 가 음수면 ArgumentOutOfRangeException.
        /// </summary>
        public static string FormatShortfall(StringTable table, int price, int coins)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (price < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(price), price, "값이 1 보다 작다");
            }

            if (coins < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(coins), coins, "재화가 음수다");
            }

            return CanAfford(price, coins)
                ? string.Empty
                : GameText.Format(table, TextKeys.ExpandShort, (price - coins).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 창을 채워 띄우고 버튼을 기다린다. opens 는 무엇이 열리는지 한 줄 (이미 그 언어의 글자). "넓히기"면 true, "나중에"면 false.
        /// 재화가 모자라면 "넓히기"가 꺼져 있어 false 로만 닫힌다.
        /// 창이 떠 있는 동안 재화가 바뀌지 않는다고 본다 (DayCycle 의 흐름이 시계와 입력을 잠근 뒤에 부른다).
        /// </summary>
        public static Awaitable<bool> ShowAsync(
            ModalPanel panel, string title, string opens, int price, int coins, CancellationToken cancellationToken)
        {
            return ShowAsync(panel, title, opens, price, coins, string.Empty, cancellationToken);
        }

        /// <summary>
        /// 위와 같고, blocked 가 비어 있지 않으면 재화가 넉넉해도 살 수 없는 까닭이다 (이미 그 언어의 글자. 예: 덤이 가방에 들어가지 않는다):
        /// "넓히기"를 끄고 값 아래의 줄에 그 까닭을 적는다. 재화도 모자라면 모자란 수가 먼저다 (그 줄은 하나다).
        /// </summary>
        public static Awaitable<bool> ShowAsync(
            ModalPanel panel, string title, string opens, int price, int coins, string blocked, CancellationToken cancellationToken)
        {
            return ShowAsync(panel, title, opens, TextKeys.ExpandConfirm, price, coins, blocked, cancellationToken);
        }

        /// <summary>
        /// 위와 같고, 첫 버튼의 글자를 confirmKey 의 글자로 쓴다 (공방을 처음 지을 때의 "짓기"). confirmKey 가 비면 ArgumentException.
        /// </summary>
        public static Awaitable<bool> ShowAsync(
            ModalPanel panel, string title, string opens, string confirmKey, int price, int coins, string blocked,
            CancellationToken cancellationToken)
        {
            if (panel == null)
            {
                throw new ArgumentNullException(nameof(panel));
            }

            if (string.IsNullOrEmpty(confirmKey))
            {
                throw new ArgumentException("첫 버튼의 글자의 키가 비었다", nameof(confirmKey));
            }

            bool isBlocked = !string.IsNullOrEmpty(blocked);
            StringTable table = GameText.CurrentTable();
            string shortfall = FormatShortfall(table, price, coins);
            panel.SetPrimaryLabel(GameText.Get(table, confirmKey));
            panel.SetCost(FormatPrice(price), shortfall.Length > 0 || !isBlocked ? shortfall : blocked);
            panel.SetPrimaryInteractable(CanAfford(price, coins) && !isBlocked);
            return panel.ShowAsync(title, opens, cancellationToken);
        }
    }
}
