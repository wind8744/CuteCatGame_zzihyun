using System;
using System.Collections;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.InputSystem.LowLevel;
using TMPro;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>크레딧: 허브 §16 의 항목이 빠짐없이 화면에 있고, 글꼴마다 OFL 전문을 끝까지 읽을 수 있다.</summary>
    public sealed class CreditsTests : GameSceneTestBase
    {
        private const string HubPath = "../../../Docs/CatMakja.md";
        private const string LicensesButton = CreditsCanvas + "/Page2/LicensesButton";
        private const string LicenseCard = CreditsCanvas + "/Licenses/Card";
        private const string LicenseText = LicenseCard + "/View/Text";
        private const string KeyboardName = "MakjaTestKeyboard";
        private const int Pages = 3;

        private Keyboard _keyboard;

        [SetUp]
        public void AddKeyboard()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>(KeyboardName);
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(_keyboard);
        }

        [UnityTest]
        public IEnumerator Credits_ShowEveryRowOfTheHubTable()
        {
            yield return OpenCredits();
            var seen = new StringBuilder();
            for (int i = 0; i < Pages; i++)
            {
                foreach (TMP_Text text in Find(CreditsCanvas).GetComponentsInChildren<TMP_Text>()) seen.Append(text.text).Append('\n');
                if (i == Pages - 1) break;
                yield return new WaitForSecondsRealtime(0.7f);
                yield return Tap(CreditsCanvas + "/SkipArea");
            }

            string shown = seen.ToString();
            int rows = 0;
            foreach (System.Text.RegularExpressions.Match row in Regex.Matches(HubTable(), @"^\| ([^|]+) \|", RegexOptions.Multiline))
            {
                string item = row.Groups[1].Value;
                if (item == "항목" || item.StartsWith("(", StringComparison.Ordinal)) continue;
                StringAssert.Contains(NameOnScreen(item), shown, "크레딧에 없는 항목이다: " + item);
                rows++;
            }

            Assert.GreaterOrEqual(rows, 5, "전제: 허브의 표를 읽었다");
            foreach (string name in new[] { "Animagine XL 4.0", "CreativeML Open RAIL++-M", "ControlNet", "IP-Adapter", "Apache License 2.0", "Jua", "Fredoka One", "Liberation Sans", "SIL OFL 1.1" })
            {
                StringAssert.Contains(name, shown);
            }
        }

        [UnityTest]
        public IEnumerator Licenses_OpenFromTheCredits_ScrollToTheEnd_AndClose()
        {
            yield return OpenCredits();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Tap(CreditsCanvas + "/SkipArea");
            yield return Tap(LicensesButton);
            string text = Find(LicenseText).GetComponent<TMP_Text>().text;
            Assert.AreEqual(3, Regex.Matches(text, "SIL OPEN FONT LICENSE Version 1.1").Count, "글꼴 셋의 전문");
            foreach (string owner in new[] { "The Jua Project Authors", "The Fredoka Project Authors", "Reserved Font Name Liberation" }) StringAssert.Contains(owner, text);
            Assert.AreEqual(3, Regex.Matches(text, "PERMISSION & CONDITIONS").Count);
            Assert.AreEqual(3, Regex.Matches(text, "DEALINGS IN THE FONT SOFTWARE").Count, "끝까지 실려 있다");

            // 손가락으로 밀면 내려간다
            ScrollRect scroll = Find(LicenseCard + "/View").GetComponent<ScrollRect>();
            Assert.AreEqual(1f, scroll.verticalNormalizedPosition, 0.01f, "처음부터 보인다");
            Vector2 from = CenterOf(LicenseCard + "/View");
            Touch(1, TouchPhase.Began, from);
            yield return null;
            for (int i = 1; i <= 8; i++)
            {
                Touch(1, TouchPhase.Moved, from + Vector2.up * (Screen.height * 0.04f * i));
                yield return null;
            }

            Touch(1, TouchPhase.Ended, from + Vector2.up * (Screen.height * 0.32f));
            yield return null;
            yield return null;
            Assert.Less(scroll.verticalNormalizedPosition, 0.99f, "밀어도 내려가지 않는다");

            yield return Press(Key.Escape);
            Assert.IsFalse(IsShown(LicenseCard), "Esc 는 이 장만 닫는다");
            Assert.IsTrue(IsShown(LicensesButton), "크레딧은 남는다");
            yield return Tap(LicensesButton);
            yield return Tap(LicenseCard + "/CloseButton");
            Assert.IsFalse(IsShown(LicenseCard));
            Assert.IsTrue(IsShown(LicensesButton));
        }

        private IEnumerator Press(Key key)
        {
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator OpenCredits()
        {
            yield return Relaunch(SystemLanguage.Korean);
            yield return BootToTitle();
            yield return Tap(SettingsButton);
            yield return Tap(SettingsCard + "/CreditsButton");
        }

        // 받은 것은 제 이름으로, 우리가 만든 것은 크레딧의 말로 보인다
        private static string NameOnScreen(string item)
        {
            System.Text.RegularExpressions.Match product = Regex.Match(item, @"^[A-Za-z0-9][A-Za-z0-9 .\-+]*");
            if (product.Success) return product.Value.Trim();
            if (item.StartsWith("고양이 자세 그림", StringComparison.Ordinal)) return "고양이 그림";
            if (item.StartsWith("맵, 소품", StringComparison.Ordinal)) return "골목과 소품 그림";
            if (item.StartsWith("효과음", StringComparison.Ordinal)) return "소리와 음악";
            return item;
        }

        private static string HubTable()
        {
            string hub = File.ReadAllText(Path.Combine(Application.dataPath, HubPath));
            int start = hub.IndexOf("\n## 16.", StringComparison.Ordinal);
            int end = hub.IndexOf("\n## 17.", start, StringComparison.Ordinal);
            return hub.Substring(start, end - start);
        }
    }
}
