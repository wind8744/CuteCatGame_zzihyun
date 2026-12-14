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
    /// 넓히기 확인 창을 채워 띄운다 (M11). 본문은 무엇이 열리는지 한 줄과 값 한 줄이고, 재화가 모자라면 모자란 수 한 줄이 붙고 첫 버튼("넓히기")이 꺼진다.
    /// 줄마다의 주인(밭, 뒤에는 축사와 공방)이 같은 창을 이 길로 쓴다. 재화와 단계는 건드리지 않고 답만 돌려준다.
    /// </summary>
    public static class ExpansionOffer
    {
        private const string LineBreak = "\n";

        /// <summary>가진 재화로 그 값을 치를 수 있으면 true.</summary>
        public static bool CanAfford(int price, int coins)
        {
            return coins >= price;
        }

        /// <summary>
        /// 확인 창의 본문. opens 는 무엇이 열리는지 한 줄 (이미 그 언어의 글자). 그 아래에 값, 모자라면 모자란 수가 온다.
        /// table 이 null 이면 ArgumentNullException, price 가 1 보다 작거나 coins 가 음수면 ArgumentOutOfRangeException.
        /// </summary>
        public static string FormatBody(StringTable table, string opens, int price, int coins)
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

            string body = opens + LineBreak
                + GameText.Format(table, TextKeys.ExpandPrice, price.ToString(CultureInfo.InvariantCulture));
            if (CanAfford(price, coins))
            {
                return body;
            }

            return body + LineBreak
                + GameText.Format(table, TextKeys.ExpandShort, (price - coins).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 창을 채워 띄우고 버튼을 기다린다. "넓히기"면 true, "나중에"면 false. 재화가 모자라면 "넓히기"가 꺼져 있어 false 로만 닫힌다.
        /// 창이 떠 있는 동안 재화가 바뀌지 않는다고 본다 (DayCycle 의 흐름이 시계와 입력을 잠근 뒤에 부른다).
        /// </summary>
        public static Awaitable<bool> ShowAsync(
            ModalPanel panel, string title, string opens, int price, int coins, CancellationToken cancellationToken)
        {
            if (panel == null)
            {
                throw new ArgumentNullException(nameof(panel));
            }

            string body = FormatBody(GameText.CurrentTable(), opens, price, coins);
            panel.SetPrimaryInteractable(CanAfford(price, coins));
            return panel.ShowAsync(title, body, cancellationToken);
        }
    }
}
