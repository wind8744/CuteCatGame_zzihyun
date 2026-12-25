using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 방의 까닭과 그 글 (M2 S6b): 서비스와 방이 말하는 모든 까닭이 사람이 읽을 한 줄과 다음 행동을 갖는다.
    /// 그리고 타이틀이 지문을 재는 재료 (SO_OnlineKit_Main) 가 Game 씬의 경기가 쥔 것과 같은 에셋이다.
    /// </summary>
    public sealed class RoomTroublesTests
    {
        [Test]
        public void EveryServiceFailure_HasItsOwnReason()
        {
            foreach (RoomFailure failure in Enum.GetValues(typeof(RoomFailure)))
            {
                // 스스로 그만둔 것 (Canceled) 은 까닭을 보이지 않는다: 주인이 곧바로 치운다
                if (failure == RoomFailure.None || failure == RoomFailure.Canceled) continue;
                foreach (bool isHost in new[] { false, true })
                {
                    foreach (bool wasOpen in new[] { false, true })
                    {
                        RoomTrouble trouble = RoomTroubles.Of(failure, isHost, wasOpen);
                        Assert.AreNotEqual(RoomTrouble.None, trouble, failure.ToString());
                        Assert.AreNotEqual(RoomTrouble.Broken, trouble, failure + ": 뭉뚱그린 까닭으로 떨어졌다");
                    }
                }
            }

            // 방장이 자리를 비운 사이 죽은 방은 다시 만들기로 간다. 손님이 잃은 방은 다시 들어가 본다.
            Assert.AreEqual(RoomTrouble.RoomDied, RoomTroubles.Of(RoomFailure.Lost, true, true));
            Assert.AreEqual(TroubleNext.Create, RoomTroubles.NextOf(RoomTrouble.RoomDied));
            Assert.AreEqual(RoomTrouble.Lost, RoomTroubles.Of(RoomFailure.Lost, false, true));
            Assert.AreEqual(TroubleNext.Retry, RoomTroubles.NextOf(RoomTrouble.Lost));
            Assert.AreEqual(RoomTrouble.Broken, RoomTroubles.Of((RoomFailure)200, false, false), "모르는 까닭은 빈 글이 아니라 뭉뚱그린 한 줄이다");
        }

        [Test]
        public void EveryRoomEnd_HasItsOwnReason_AndVersionSaysWhoUpdates()
        {
            foreach (RoomEnd end in Enum.GetValues(typeof(RoomEnd)))
            {
                // 스스로 나간 것 (Left) 은 까닭을 보이지 않는다
                if (end == RoomEnd.None || end == RoomEnd.Left) continue;
                RoomTrouble trouble = RoomTroubles.Of(end, 5, 5);
                Assert.AreNotEqual(RoomTrouble.None, trouble, end.ToString());
                Assert.AreNotEqual(RoomTrouble.Broken, trouble, end + ": 뭉뚱그린 까닭으로 떨어졌다");
            }

            Assert.AreEqual(RoomTrouble.UpdateMine, RoomTroubles.Of(RoomEnd.Version, 5, 6), "방장이 새 버전이면 내가 업데이트한다");
            Assert.AreEqual(RoomTrouble.UpdateHost, RoomTroubles.Of(RoomEnd.Version, 5, 4), "방장이 옛 버전이면 방장이 업데이트한다");
            Assert.AreEqual(RoomTrouble.UpdateBoth, RoomTroubles.Of(RoomEnd.Version, 5, 5), "모르면 둘 다");
            Assert.AreEqual(RoomTrouble.Broken, RoomTroubles.Of((RoomEnd)200, 5, 5));
        }

        [Test]
        public void EveryReason_HasALine_AndEveryNextAction_HasAButtonText()
        {
            var lines = new Dictionary<string, MakjaLine>();
            foreach (MakjaLine line in MakjaStrings.Lines()) lines[line.Key] = line;

            string[] troubles = MakjaStrings.TroubleKeys();
            string[] nexts = MakjaStrings.TroubleNextKeys();
            foreach (RoomTrouble trouble in Enum.GetValues(typeof(RoomTrouble)))
            {
                if (trouble == RoomTrouble.None) continue;
                AssertLine(lines, troubles[(int)trouble]);
                TroubleNext next = RoomTroubles.NextOf(trouble);
                if (next != TroubleNext.None) AssertLine(lines, nexts[(int)next]);
            }

            foreach (string key in MakjaStrings.RoomBlockKeys()) AssertLine(lines, key);
            string[] notices = MakjaStrings.RoomNoticeKeys();
            foreach (RoomNotice notice in Enum.GetValues(typeof(RoomNotice)))
            {
                if (notice != RoomNotice.None) AssertLine(lines, notices[(int)notice]);
            }

            // 버전이 다를 때의 글은 누가 업데이트하는지 서로 다르게 말한다
            string[] updates = { troubles[(int)RoomTrouble.UpdateMine], troubles[(int)RoomTrouble.UpdateHost], troubles[(int)RoomTrouble.UpdateBoth] };
            Assert.AreEqual(3, updates.Select(key => lines[key].Korean).Distinct().Count());
            Assert.AreEqual(3, updates.Select(key => lines[key].English).Distinct().Count());
        }

        [Test]
        public void OnlineKit_HoldsTheSameAssets_AsTheMatchInTheGameScene()
        {
            // 타이틀은 Game 씬을 열지 않고 이 에셋으로 지문을 잰다. 경기가 쥔 것과 한 벌이 아니면 같은 빌드끼리 지문은 맞는데 판이 다르다.
            string kit = File.ReadAllText(MakjaPaths.OnlineKit);
            string scene = File.ReadAllText(MakjaPaths.GameScene);
            string runner = Component(scene, "Runtime/Match/MatchRunner.cs");
            foreach (string field in new[] { "_tuning", "_items", "_hazards", "_ai", "_feel", "_player" })
            {
                Assert.AreEqual(Guid(runner, field), Guid(kit, field), "MatchRunner." + field);
            }

            string session = Component(scene, "Runtime/Match/GameSession.cs");
            foreach (string field in new[] { "_menu", "_furs" })
            {
                Assert.AreEqual(Guid(session, field), Guid(kit, field), "GameSession." + field);
            }
        }

        private static void AssertLine(Dictionary<string, MakjaLine> lines, string key)
        {
            Assert.IsTrue(lines.ContainsKey(key), "표에 없는 글: " + key);
            Assert.IsNotEmpty(lines[key].Korean, key);
            Assert.IsNotEmpty(lines[key].English, key);
        }

        // 씬의 YAML 에서 그 스크립트의 컴포넌트 하나를 찾는다
        private static string Component(string scene, string scriptPath)
        {
            string meta = File.ReadAllText(MakjaPaths.ProjectRoot + "/Scripts/" + scriptPath + ".meta");
            string guid = Regex.Match(meta, @"guid: ([0-9a-f]{32})").Groups[1].Value;
            Assert.IsNotEmpty(guid, scriptPath);
            string[] blocks = scene.Split(new[] { "\n--- " }, StringSplitOptions.None).Where(block => block.Contains("m_Script: {fileID: 11500000, guid: " + guid)).ToArray();
            Assert.AreEqual(1, blocks.Length, scriptPath + " 의 컴포넌트가 씬에 하나가 아니다");
            return blocks[0];
        }

        private static string Guid(string yaml, string field)
        {
            System.Text.RegularExpressions.Match match = Regex.Match(yaml, @"\n  " + field + @": \{fileID: \d+, guid: ([0-9a-f]{32}), type: 2\}");
            Assert.IsTrue(match.Success, field + " 가 비었거나 없다");
            return match.Groups[1].Value;
        }
    }
}
