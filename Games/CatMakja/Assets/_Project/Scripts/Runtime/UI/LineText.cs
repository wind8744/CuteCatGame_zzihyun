using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.UI
{
    /// <summary>표의 글을 바꾸거나 수를 넣는다. 새 문자열이 생기므로 프레임마다 부르지 않는다.</summary>
    internal static class LineText
    {
        public static void Write(LocalizeStringEvent label, string key)
        {
            label.StringReference.Arguments = null;
            label.SetEntry(key);
        }

        public static void Write(LocalizeStringEvent label, string key, params object[] values)
        {
            label.StringReference.Arguments = values;
            label.SetEntry(key);
            label.RefreshString();
        }

        /// <summary>표의 글에 값을 넣어 읽는다 (라벨이 아닌 곳에 건넬 글: 공유 창의 초대 문장).</summary>
        public static string Read(string key, params object[] values)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key, arguments: values);
        }

        /// <summary>틱을 "17.42" 로. 화면의 다른 시간과 같은 자리까지 적는다.</summary>
        public static string Seconds(int ticks)
        {
            return NumberText.Seconds(NumberText.ToHundredths(ticks / (float)SimTuning.TicksPerSecond));
        }
    }
}
