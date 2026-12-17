using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>중계 말투를 실제 화면에서 바꾼다: 일시정지의 설정에서 바꾸면 다음 자막부터 그 말투이고, 껐다 켜도 남는다.</summary>
    public sealed class CommentaryToneTests : GameSceneTestBase
    {
        private const int MaxSteps = 60 * 120;

        private readonly List<string> _told = new List<string>();

        [UnityTest]
        public IEnumerator Tone_ChangedFromThePause_SpeaksFromTheNextLine_AndSurvivesARelaunch()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Services.Get<EventBus>().Subscribe<CommentaryShown>(line => _told.Add(line.Text));
            yield return SkipTo(MatchStage.Run);
            AssertNext(CommentaryTone.Solemn);

            yield return Choose(CommentaryTone.Excited);
            AssertNext(CommentaryTone.Excited);

            // 다음 경기도, 앱을 다시 켜도 그대로다
            Match.Restart();
            AssertNext(CommentaryTone.Excited);
            yield return Relaunch(SystemLanguage.English);
            Assert.AreEqual(CommentaryTone.Excited, Services.Get<CommentarySettings>().Tone);
            yield return BootToTitle();
            yield return TouchStart();
            Services.Get<EventBus>().Subscribe<CommentaryShown>(line => _told.Add(line.Text));
            yield return SkipTo(MatchStage.Run);
            AssertNext(CommentaryTone.Excited);

            yield return Choose(CommentaryTone.Solemn);
            AssertNext(CommentaryTone.Solemn);
        }

        private IEnumerator Choose(CommentaryTone tone)
        {
            yield return Tap(PauseButton);
            yield return Tap(PauseCanvas + "/Content/Card/SettingsButton");
            yield return Tap(ToneButtonPrefix + tone);
            Assert.AreEqual(tone, Services.Get<CommentarySettings>().Tone);
            yield return Tap(SettingsCloseButton);
            yield return Tap(ResumeButton);
            yield return WaitUntil(() => Match.ResumeSecondsLeft <= 0f, "세기의 끝");
        }

        // 다음 자막이 뜰 때까지 경기를 손으로 돌리고, 그 글이 어느 말투의 대본인지 본다
        private void AssertNext(CommentaryTone expected)
        {
            MatchRunner match = Match;
            _told.Clear();
            for (int i = 0; i < MaxSteps && _told.Count == 0; i++)
            {
                if (match.Director.Stage == MatchStage.Result) match.Restart();
                match.Advance(Frame, ScriptedPlayer.Think(match.Director));
            }

            Assert.Greater(_told.Count, 0, "전제: 자막이 뜬다");
            string text = _told[0].Replace('\n', ' ');
            Assert.IsTrue(Speaks(text, expected), expected + " 의 대본이 아니다: " + text);
        }

        private static bool Speaks(string text, CommentaryTone tone)
        {
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
            {
                for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                {
                    string line = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, CommentarySetAsset.KeyOf(kind, i, tone));

                    // 글쓴이가 줄 바꿀 자리를 적은 줄도 있다: 들은 글과 같이 한 줄로 펴서 견준다
                    string pattern = Regex.Escape(line.Replace('\n', ' ')).Replace("\\{0}", ".+").Replace("\\{1}", "[0-9.]+");
                    if (Regex.IsMatch(text, "^" + pattern + "$")) return true;
                }
            }

            return false;
        }
    }
}
