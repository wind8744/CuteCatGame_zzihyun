using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 사람이 모는 고양이를 중계가 부르는 이름 (M2 S4c, T1 의 두 시안): 털의 이름과 관점의 이름, 털이 겹칠 때의 번호,
    /// 그 이름들의 글이 표에 있는가. 그리고 이모트의 수가 링크가 아는 수와 같은가.
    /// </summary>
    public sealed class CastNamesTests
    {
        private const string CatPrefix = "cat.";
        private const int Me = 0;
        private const int Other = 1;

        [Test]
        public void FurNames_WhenTheTwoFursDiffer_AreTheFurs_AndTheAiKeepsItsOwnName()
        {
            OnlineCast cast = Cast("Tuxedo", 0, "CheeseTabby");

            Assert.AreEqual(CastNames.FurKeyPrefix + "Tuxedo", Key(cast, OnlineCast.MyIndex, HumanNaming.Fur));
            Assert.AreEqual(CastNames.FurKeyPrefix + "CheeseTabby", Key(cast, OnlineCast.RivalIndex, HumanNaming.Fur));
            for (int i = 0; i < cast.Count; i++)
            {
                if (i == OnlineCast.MyIndex || i == OnlineCast.RivalIndex) continue;
                Assert.AreEqual(CastSide.Ai, cast.NameOf(i).Side);
                Assert.IsNull(CastNames.HumanKey(cast.NameOf(i), HumanNaming.Fur));
                Assert.AreEqual(CatPrefix + cast.Get(i).PersonaName, Key(cast, i, HumanNaming.Fur), "AI 는 제 이름이다");
                Assert.AreEqual(CatPrefix + cast.Get(i).PersonaName, Key(cast, i, HumanNaming.Seat));
            }
        }

        [Test]
        public void FurNames_WhenTheTwoFursCollide_AreNumberedByTeam_TheSameOnBothDevices()
        {
            // 두 기기가 같은 경기를 본다: 팀 0 의 사람과 팀 1 의 사람
            OnlineCast first = Cast("Tuxedo", 0, "Tuxedo");
            OnlineCast second = Cast("Tuxedo", 1, "Tuxedo");

            string teamZero = Key(first, OnlineCast.MyIndex, HumanNaming.Fur);
            string teamOne = Key(first, OnlineCast.RivalIndex, HumanNaming.Fur);
            Assert.AreEqual(CastNames.FurKeyPrefix + "Tuxedo.1", teamZero);
            Assert.AreEqual(CastNames.FurKeyPrefix + "Tuxedo.2", teamOne);
            Assert.AreEqual(teamZero, Key(second, OnlineCast.RivalIndex, HumanNaming.Fur), "두 기기가 같은 고양이를 다른 번호로 부른다");
            Assert.AreEqual(teamOne, Key(second, OnlineCast.MyIndex, HumanNaming.Fur), "두 기기가 같은 고양이를 다른 번호로 부른다");
        }

        [Test]
        public void FurNames_WhenTeammatesPickTheSameFur_AreStillToldApart_TheSameOnEveryDevice()
        {
            // 2:2 에서 넷이 모두 같은 털이다 (M2 S7a): 같은 편의 두 사람도 다른 번호로 불린다. 번호는 방의 자리 차례라 어느 기기에서나 같다.
            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            int tuxedo = furs.IndexOf("Tuxedo");
            var plan = new OnlinePlan();
            for (int place = 0; place < OnlinePlan.PlaceCount; place++) plan.SetHuman(place, place, tuxedo, ItemKind.Yarn);

            var seen = new Dictionary<int, string>();
            for (int peer = 0; peer < OnlinePlan.PlaceCount; peer++)
            {
                OnlineCast cast = CastOf(plan, peer);
                var mine = new HashSet<string>();
                for (int i = 0; i < cast.Count; i++)
                {
                    string key = Key(cast, i, HumanNaming.Fur);
                    Assert.IsTrue(mine.Add(key), "기기 " + peer + " 에서 두 사람이 같은 이름이다: " + key);
                }

                Assert.AreEqual(CastNames.FurKeyPrefix + "Tuxedo." + (peer + 1), Key(cast, OnlineCast.MyIndex, HumanNaming.Fur), "번호는 방의 자리 차례다");
                Assert.AreEqual(CastSide.Ally, cast.NameOf(OnlineCast.AllyIndex).Side);
                Assert.AreEqual(CastNames.FurKeyPrefix + "Tuxedo." + ((peer ^ 1) + 1), Key(cast, OnlineCast.AllyIndex, HumanNaming.Fur), "같은 편의 사람");
                seen[peer] = Key(cast, OnlineCast.MyIndex, HumanNaming.Fur);
            }

            Assert.AreEqual(OnlinePlan.PlaceCount, new HashSet<string>(seen.Values).Count);
            Assert.AreEqual(OnlinePlan.PlaceCount, CastNames.MaxNumber, "번호의 글이 사람 수만큼 있다");
        }

        [Test]
        public void FurNames_NumberOnlyTheFursThatCollide_AndCoopHasNoRival()
        {
            // 협동: 팀 0 에 사람 둘 (같은 털), 팀 1 은 AI 둘. 겹친 털만 번호가 붙고, 상대 편의 둘은 제 이름이다.
            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            var plan = new OnlinePlan();
            plan.SetHuman(0, Me, furs.IndexOf("CheeseTabby"), ItemKind.Yarn);
            plan.SetHuman(1, Other, furs.IndexOf("CheeseTabby"), ItemKind.Yarn);
            plan.SetAi(2, 0, ItemKind.None);
            plan.SetAi(3, 1, ItemKind.None);
            plan.SetRunner(0, 1);

            OnlineCast cast = CastOf(plan, Other);

            Assert.AreEqual(CastNames.FurKeyPrefix + "CheeseTabby.2", Key(cast, OnlineCast.MyIndex, HumanNaming.Fur));
            Assert.AreEqual(CastNames.FurKeyPrefix + "CheeseTabby.1", Key(cast, OnlineCast.AllyIndex, HumanNaming.Fur));
            Assert.AreEqual(CastNames.AllyKey, Key(cast, OnlineCast.AllyIndex, HumanNaming.Seat));
            Assert.AreEqual(CastSide.Ai, cast.NameOf(OnlineCast.RivalIndex).Side);
            Assert.AreEqual(CastSide.Ai, cast.NameOf(OnlineCast.RivalMateIndex).Side);
            Assert.IsFalse(cast.IsHumanAt(OnlineCast.RivalIndex));
            Assert.AreNotSame(cast.Get(OnlineCast.RivalIndex), cast.Get(OnlineCast.RivalMateIndex));

            plan.SetHuman(1, Other, furs.IndexOf("Tuxedo"), ItemKind.Yarn);
            cast = CastOf(plan, Other);
            Assert.AreEqual(CastNames.FurKeyPrefix + "Tuxedo", Key(cast, OnlineCast.MyIndex, HumanNaming.Fur), "혼자 고른 털에는 번호가 없다");
            Assert.AreEqual(CastNames.FurKeyPrefix + "CheeseTabby", Key(cast, OnlineCast.AllyIndex, HumanNaming.Fur));
        }

        [Test]
        public void SeatNames_AreMeTheRivalAndTheAlly_WhateverTheFurs([Values("Tuxedo", "CheeseTabby")] string rivalFur)
        {
            OnlineCast cast = Cast("Tuxedo", 1, rivalFur);

            Assert.AreEqual(CatPrefix + BalanceReport.Hero, Key(cast, OnlineCast.MyIndex, HumanNaming.Seat), "나는 주인공이다");
            Assert.AreEqual(CastNames.RivalKey, Key(cast, OnlineCast.RivalIndex, HumanNaming.Seat));
            Assert.AreEqual(CastNames.AllyKey, CastNames.HumanKey(new CastName(CastSide.Ally, "Tuxedo", 0), HumanNaming.Seat));
            Assert.IsNull(CastNames.HumanKey(cast.NameOf(OnlineCast.MyIndex), HumanNaming.Seat), "라인업 카드의 내 이름은 그대로다");
        }

        [Test]
        public void Names_OfEveryFurAndNumber_HaveTextInEveryLanguage()
        {
            List<string> keys = HumanNameKeys();
            Assert.Greater(keys.Count, 2 + (1 + CastNames.MaxNumber), "전제: 털이 여럿이다");
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                var table = (StringTable)collection.GetTable(new LocaleIdentifier(code));
                var seen = new HashSet<string>();
                foreach (string key in keys)
                {
                    string text = table.GetEntry(key)?.Value;
                    Assert.IsFalse(string.IsNullOrWhiteSpace(text), code + " 표에 이름이 없다: " + key);
                    Assert.IsTrue(seen.Add(text), code + ": 다른 고양이를 같은 이름으로 부른다: " + text);
                }
            }
        }

        // 사람의 이름은 AI 의 이름보다 길다. 그래도 두 줄에 들어가고, 말 덩어리의 가운데가 아니라 문장 사이나 쉼표 뒤에서 끊긴다.
        [Test]
        public void Commentary_WithEveryHumanName_BreaksWhereASpeakerWould()
        {
            var set = MakjaDataBuilder.LoadRequired<CommentarySetAsset>(MakjaPaths.CommentarySet);
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            foreach (string code in MakjaStrings.LocaleCodes())
            {
                var table = (StringTable)collection.GetTable(new LocaleIdentifier(code));
                var awkward = new HashSet<string>();
                int seen = 0;
                foreach (string nameKey in HumanNameKeys())
                {
                    string name = table.GetEntry(nameKey).Value;
                    foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
                    {
                        foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
                        {
                            for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                            {
                                string key = CommentarySetAsset.KeyOf(kind, i, tone);
                                string raw = table.GetEntry(key).Value;
                                if (!raw.Contains("{0}")) continue;
                                string written = string.Format(raw, name, "37.50");
                                string[] rows = CommentaryTexts.BreakRows(written, true).Split('\n');
                                string where = code + " " + key + ": " + string.Join(" / ", rows);
                                Assert.LessOrEqual(rows.Length, 2, where);
                                seen++;
                                if (rows.Length == 1 || written.Contains("\n")) continue;
                                char last = rows[0][rows[0].Length - 1];
                                if (last != '.' && last != '!' && last != '?' && last != ',') awkward.Add(key);
                            }
                        }
                    }
                }

                Assert.Greater(seen, 300, "전제: 이름이 들어가는 줄을 다 보았다");

                // 영어는 여섯 글자가 넘는 이름에서 세 줄이 낱말 사이에서 끊긴다: 세 문장인 줄 (문장 사이로는 두 줄에 들지 않는다) 하나와
                // 쉼표 없는 한 문장인 줄 둘. 한국어에는 없다.
                int allowed = code == MakjaStrings.EnglishCode ? 3 : 0;
                Assert.LessOrEqual(awkward.Count, allowed, code + ": 말 덩어리의 가운데에서 끊기는 줄: " + string.Join(", ", awkward));
            }
        }

        [Test]
        public void EmoteKinds_AreTheOnesTheLinkCarries()
        {
            Assert.AreEqual(EmoteLine.Count, Enum.GetValues(typeof(EmoteKind)).Length, "화면의 이모트와 링크가 받는 값의 수가 다르다");
            Assert.AreEqual(0, (int)EmoteKind.Meow);
        }

        [Test]
        public void ScreenKeys_OfEveryFoldCauseAndResultNote_Exist()
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameText.TableName);
            string[] folds = MakjaStrings.FoldKeys();
            string[] notes = MakjaStrings.ResultNoteKeys();
            Assert.AreEqual(Enum.GetValues(typeof(FoldCause)).Length, folds.Length);
            Assert.AreEqual(Enum.GetValues(typeof(ResultNote)).Length, notes.Length);
            foreach (FoldCause cause in Enum.GetValues(typeof(FoldCause)))
            {
                Assert.AreEqual(MakjaStrings.FoldPrefix + cause, folds[(int)cause], "화면이 까닭의 번호로 글을 고른다");
                Assert.IsTrue(collection.SharedData.Contains(folds[(int)cause]), "글이 없다: " + folds[(int)cause]);
            }

            foreach (ResultNote note in Enum.GetValues(typeof(ResultNote)))
            {
                if (note == ResultNote.None) continue;
                Assert.AreEqual(MakjaStrings.ResultNotePrefix + note, notes[(int)note]);
                Assert.IsTrue(collection.SharedData.Contains(notes[(int)note]), "글이 없다: " + notes[(int)note]);
            }
        }

        private static List<string> HumanNameKeys()
        {
            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            var keys = new List<string> { CastNames.RivalKey, CastNames.AllyKey };
            for (int i = 0; i < furs.Count; i++)
            {
                keys.Add(CastNames.FurKeyPrefix + furs.GetId(i));
                for (int n = 1; n <= CastNames.MaxNumber; n++) keys.Add(CastNames.FurKeyPrefix + furs.GetId(i) + "." + n);
            }

            return keys;
        }

        private static string Key(OnlineCast cast, int index, HumanNaming scheme)
        {
            return CastNames.KeyOf(cast.NameOf(index), cast.Get(index), CatPrefix, scheme);
        }

        // 1:1 의 배역: 나는 myTeam 의 사람이고 상대는 다른 팀의 사람이다 (팀마다 AI 짝꿍 하나)
        private static OnlineCast Cast(string myFur, int myTeam, string rivalFur)
        {
            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            var plan = new OnlinePlan();
            plan.SetTeam(myTeam, Me, furs.IndexOf(myFur), 0, ItemKind.Yarn, ItemKind.None);
            plan.SetTeam(1 - myTeam, Other, furs.IndexOf(rivalFur), 1, ItemKind.Yarn, ItemKind.None);
            return CastOf(plan, Me);
        }

        private static OnlineCast CastOf(OnlinePlan plan, int peer)
        {
            var furs = MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs);
            var menu = MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu);
            return new OnlineCast(plan, plan.PlaceOf(peer), Load(BalanceReport.Hero), menu, furs);
        }

        private static PersonaAsset Load(string name)
        {
            return MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(name));
        }
    }
}
