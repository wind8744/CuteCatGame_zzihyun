using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>저장 섹션 `carom` (M2 §7): 구슬판의 셈과, 읽을 수 없는 값을 만났을 때 무엇을 버리고 무엇을 남기나. 실제 저장 폴더는 쓰지 않는다.</summary>
    public sealed class CaromBookTests
    {
        private const string BeforeCarom = "Assets/_Project/Scripts/Tests/Editor/Data/GoldenSaveM1.json";
        private CaromBed _bed;

        [SetUp]
        public void SetUp()
        {
            _bed = new CaromBed();
        }

        [TearDown]
        public void TearDown()
        {
            _bed.Dispose();
        }

        [Test]
        public void Fresh_OnlyTheFirstCellOfEachCatIsOpen([Values] CaromGame game)
        {
            int[] open = Enumerable.Range(0, CaromCell.Count).Where(i => _bed.Book.IsOpen(CaromCell.At(game, i))).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 3, 6 }, open);
            Assert.AreEqual(0, _bed.Book.FirstUnwonIn(game).Index);
            Assert.AreEqual((0, CaromPlay.Me, false), (_bed.Book.LongestIn(game), _bed.Book.FirstIn(game), _bed.Book.IsTaught(game)));
            Assert.AreEqual(new CaromDeal(game, 3, 3, 2), _bed.Book.DuoDealIn(game));
            Assert.IsNull(_bed.Book.Latest);
        }

        /// <summary>이긴 칸만 다음 칸을 열고, "다음 구슬" 은 늘 칠 수 있고 아직 못 얻은 칸이다.</summary>
        [Test]
        public void Beads_OpenTheNextCell_AndTheNextBeadIsAlwaysPlayable()
        {
            CaromCell cell = _bed.Book.FirstUnwonIn(CaromGame.Three);
            for (int won = 1; won <= CaromCell.Count; won++)
            {
                Win(cell);
                Assert.IsTrue(_bed.Book.HasBead(cell));
                bool hasNext = _bed.Book.TryFindNext(cell, out CaromCell next);
                Assert.AreEqual(won < CaromCell.Count, hasNext);
                if (!hasNext) break;
                Assert.IsTrue(_bed.Book.IsOpen(next) && !_bed.Book.HasBead(next));
                Assert.AreEqual(won, next.Index, "칸은 차례로 이어진다");
                cell = next;
            }

            Assert.AreEqual(CaromCell.Count - 1, _bed.Book.FirstUnwonIn(CaromGame.Three).Index, "다 얻었으면 마지막 칸이다");
            Assert.AreEqual(0, _bed.Book.FirstUnwonIn(CaromGame.Four).Index, "다른 놀이는 그대로다");
        }

        /// <summary>M1 이 만든 저장에는 이 섹션이 없다. 간 적이 없는 것으로 읽고, 다른 것은 글자까지 그대로다.</summary>
        [Test]
        public void Load_FileFromM1_OpensEmpty_AndKeepsTheRestThroughAWholeMatch()
        {
            SaveBed saved = _bed.Saved;
            Directory.CreateDirectory(saved.Folder);
            File.Copy(BeforeCarom, saved.MainFile);
            string old = saved.ReadMain();
            _bed.Restart();
            Assert.AreEqual(SaveLoadProblem.None, saved.Saves.LoadProblem);
            Assert.IsNull(_bed.Book.Latest);
            Assert.IsFalse(_bed.Book.IsTaught(CaromGame.Four));

            _bed.Open(new CaromCell(CaromGame.Four, 0, 0), 4, CaromPlay.Me);
            _bed.PlayToTheEnd();
            _bed.Restart();
            string now = saved.ReadMain();
            foreach (string id in new[] { NightBook.SectionId, MatchBook.SectionId, OneShotBook.SectionId, LooksChoice.SectionId, FirstTips.SectionId, DuoBook.SectionId })
            {
                Assert.AreEqual(Section(old, id), Section(now, id), id);
            }

            Assert.IsTrue(saved.TryResume(), "하던 포켓볼 판");
            Assert.IsTrue(saved.TryResumeDuo(), "하던 둘이서 판");
            Assert.AreEqual(11, saved.Night.Now);
        }

        // 구슬을 읽을 수 없으면 섹션을 통째로 물리고 원본 파일을 남긴다 (SaveSystem 이 한다)
        [TestCase("{}")]
        [TestCase("{\"_games\":[]}")]
        [TestCase("\"_beads\":[1,0,0,1,0,0,0,0,0],", "")]
        [TestCase("\"_beads\":[1,0,0,1,0,0,0,0,0],", "\"_beads\":[1,0,0],")]
        [TestCase("\"_beads\":[1,0,0,1,0,0,0,0,0],", "\"_beads\":[1,0,0,2,0,0,0,0,0],")]
        public void Restore_UnreadableBeads_ThrowsAndLeavesTheStateAlone(string good, string bad = null)
        {
            Fill();
            string json = _bed.Book.CaptureState();
            string broken = bad == null ? good : json.Replace(good, bad);
            Assert.AreNotEqual(json, broken, "전제: " + json);

            Assert.Throws<FormatException>(() => _bed.Book.RestoreState(CaromBook.Version, broken));

            Assert.AreEqual(json, _bed.Book.CaptureState());
        }

        // 구슬만 한 값이 아닌 것은 그것만 처음 값으로 돌아간다
        [TestCase("\"_longest\":2,", "")]
        [TestCase("\"_longest\":2,", "\"_longest\":-3,")]
        [TestCase("\"_longest\":2,", "\"_longest\":99,")]
        [TestCase("\"_first\":1,", "\"_first\":2,")]
        [TestCase("\"_taught\":1", "\"_taught\":5")]
        [TestCase("\"_threeTold\":1,", "")]
        [TestCase("\"_duoTargets\":[2,6],", "")]
        [TestCase("\"_duoTargets\":[2,6],", "\"_duoTargets\":[2,7],")]
        [TestCase("\"_duoTargets\":[2,6],", "\"_duoTargets\":[1,6],")]
        [TestCase("\"_duoCushions\":3,", "\"_duoCushions\":4,")]
        [TestCase("\"_duoFirst\":1,", "\"_duoFirst\":-1,")]
        [TestCase("\"_duoOpen\":1,", "\"_duoOpen\":3,")]
        public void Restore_SmallUnusableValue_GoesBackToTheFirstOne_AndTheRestStays(string good, string bad)
        {
            Fill();
            string json = _bed.Book.CaptureState();
            string broken = new Regex(Regex.Escape(good)).Replace(json, bad, 1);
            Assert.AreNotEqual(json, broken, "전제: " + json);
            LogAssert.Expect(LogType.Warning, new Regex("처음 값"));

            _bed.Book.RestoreState(CaromBook.Version, broken);

            AssertBeads();
            Assert.IsTrue(_bed.Book.Solo != null && _bed.Book.Duo != null, "하던 판 둘도 그대로다");
            Assert.IsFalse(_bed.Book.TakeLoss());

            // 처음 값으로 돌아간 것이 다시 적힌다
            _bed.Book.RestoreState(CaromBook.Version, _bed.Book.CaptureState());
        }

        // 하던 판 하나가 깨졌으면 그 판만 버린다: 글의 꼴이 틀린 것은 읽을 때
        [TestCase("\"_game\":0,", "")]
        [TestCase("\"_game\":0,", "\"_game\":2,")]
        [TestCase("\"_rival\":1,", "\"_rival\":3,")]
        [TestCase("\"_step\":0,", "\"_step\":3,")]
        [TestCase("\"_step\":0,", "")]
        [TestCase("\"_targets\":[3,4],", "\"_targets\":[3],")]
        [TestCase("\"_targets\":[3,4],", "\"_targets\":[0,4],")]
        [TestCase("\"_cushions\":3,", "\"_cushions\":9,")]
        [TestCase("\"_newBead\":0,", "\"_newBead\":4,")]
        [TestCase("\"_seed\":\"7\",", "\"_seed\":\"-7\",")]
        [TestCase("\"_seed\":\"7\",", "")]
        [TestCase("\"_phase\":0,", "")]
        [TestCase("\"_shooter\":0,", "")]
        [TestCase("\"_shots\":0,", "")]
        [TestCase("\"_run\":0,", "")]
        [TestCase("\"_winner\":-1,", "")]
        [TestCase("\"_scores\":[0,0],", "")]
        [TestCase("\"_xs\":[", "\"_xz\":[")]
        [TestCase("\"_ys\":[", "\"_ys\":[1,")]
        public void Restore_BrokenMatch_DropsOnlyThatMatch(string good, string bad)
        {
            Fill();
            string json = _bed.Book.CaptureState();
            int solo = json.IndexOf("\"_solo\":", StringComparison.Ordinal);
            string broken = json.Substring(0, solo) + new Regex(Regex.Escape(good)).Replace(json.Substring(solo), bad, 1);
            Assert.AreNotEqual(json, broken, "전제: " + json);
            LogAssert.Expect(LogType.Warning, new Regex("그 판만 버린다"));

            _bed.Book.RestoreState(CaromBook.Version, broken);

            AssertBeads();
            Assert.IsNull(_bed.Book.Solo);
            Assert.IsNotNull(_bed.Book.Duo);
            Assert.IsTrue(_bed.Book.TakeLoss());
            Assert.IsFalse(_bed.Book.TakeLoss(), "한 번만 말한다");
        }

        // 글은 읽히지만 나올 수 없는 판은 이으려 할 때 거절된다 (CaromState.Fits): 천 밖과 겹친 공, 같은 자리, 목표를 넘은 점수
        [Test]
        public void Resume_AMatchThatCannotBe_IsRefused_AndTheBeadsStay()
        {
            foreach (Action<CaromState> spoil in new Action<CaromState>[]
            {
                state => state.Xs[2] = 1.5,
                state => (state.Xs[1], state.Ys[1]) = (state.Xs[0], state.Ys[0]),
                state => state.Seats[0] = state.Seats[1],
                state => (state.Scores[1], state.ShotCount) = (5, 9),
                state => state.Phase = (CaromPhase)7,
            })
            {
                Fill();
                spoil(_bed.Book.Solo.State);
                _bed.Saved.Saves.Save();
                _bed.Restart();
                Assert.IsNotNull(_bed.Book.Solo, "글은 멀쩡하다");
                Assert.IsFalse(_bed.TryResume(_bed.Book.Solo));
                _bed.Keeper.Discard();
                _bed.Restart();
                Assert.IsNull(_bed.Book.Solo);
                AssertBeads();
                Assert.IsTrue(_bed.TryResume(_bed.Book.Duo), "다른 판은 이어진다");
            }
        }

        // 목표의 데이터가 바뀌어도 하던 판은 연 때의 약속으로 끝난다
        [Test]
        public void Resume_KeepsTheDealOfTheDayItWasOpened()
        {
            Fill();
            string json = _bed.Book.CaptureState().Replace("\"_targets\":[3,4]", "\"_targets\":[6,5]");
            _bed.Book.RestoreState(CaromBook.Version, json);
            Assert.IsTrue(_bed.TryResume(_bed.Book.Solo));
            Assert.AreEqual((6, 5), (_bed.Play.Setup.TargetOf(0), _bed.Play.Setup.TargetOf(1)));
        }

        // 혼자 하던 나비의 판, 둘이서 하던 삼구의 판, 구슬 둘, 처음 값이 아닌 작은 값들
        private void Fill()
        {
            string four = "{\"_beads\":[1,0,0,1,0,0,0,0,0],\"_longest\":2,\"_first\":1,\"_taught\":1}";
            string blank = "{\"_game\":-1}";
            _bed.Book.RestoreState(CaromBook.Version, "{\"_games\":[" + four + "," + four + "],\"_threeTold\":1,\"_duoTargets\":[2,6],\"_duoCushions\":3,\"_duoFirst\":1,\"_duoOpen\":0,\"_solo\":" + blank + ",\"_duo\":" + blank + "}");
            _bed.Open(new CaromCell(CaromGame.Four, 1, 0), 7, CaromPlay.Me);
            _bed.OpenDuo(new CaromDeal(CaromGame.Three, 2, 6, 3), 8, CaromPlay.Rival);
        }

        private void AssertBeads()
        {
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                int[] won = Enumerable.Range(0, CaromCell.Count).Where(i => _bed.Book.HasBead(CaromCell.At(game, i))).ToArray();
                CollectionAssert.AreEqual(new[] { 0, 3 }, won);
            }
        }

        // 그 칸의 구슬을 글에 적어 넣는다: 판을 치지 않는다
        private void Win(CaromCell cell)
        {
            string json = _bed.Book.CaptureState();
            int game = json.IndexOf("\"_beads\":[", json.IndexOf("\"_beads\":[", StringComparison.Ordinal) + (cell.Game == CaromGame.Three ? 1 : 0), StringComparison.Ordinal) + "\"_beads\":[".Length;
            _bed.Book.RestoreState(CaromBook.Version, json.Substring(0, game + cell.Index * 2) + "1" + json.Substring(game + cell.Index * 2 + 1));
        }

        private static string Section(string file, string id) => Regex.Match(file, "\\{\"_id\":\"" + id + "\",\"_version\":\\d+,\"_json\":\"(?:[^\"\\\\]|\\\\.)*\"\\}").Value;
    }
}
