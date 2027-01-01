#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Cats;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>진짜 당구대의 약속 (허브 §12): 고양이의 자리와 크기, 그리는 차례, 쓰지 않는 그림, 그린 구멍의 크기, 발자국의 수.</summary>
    public sealed class TableLookTests : MatchTestBase
    {
        private const float Tolerance = 1e-4f;

        /// <summary>구멍 속의 잘린 줄에서 귀 끝까지. 이만한 고양이가 여섯 화면비에서 다 보이는지는 MatchTouchTests 가 본다.</summary>
        internal const float TallestCat = 0.16f;

        private static readonly string[] s_cats = { "Me", "Mochi", "Nabi", "Kkami", "Reflection", "MeTuxedo", "MeGrey", "ReflectionTuxedo", "ReflectionGrey" };

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator WholeMatch_OnEveryTable_KeepsThePromisesOfThePicture([Values(9, 2, 3, 5, 6)] int hour)
        {
            yield return OpenMatch(hour, 21);
            PoolBot mind = MindOf(Play);
            SpriteRenderer[] all = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            SpriteRenderer[] cats = all.Where(IsCat).ToArray();
            int firstBall = all.Where(x => x.name.StartsWith("Ball", StringComparison.Ordinal) && !x.name.StartsWith("BallShadow", StringComparison.Ordinal)).Min(x => x.sortingOrder);
            HashSet<Sprite> banned = Banned();
            Assert.GreaterOrEqual(cats.Length, 4);
            int frames = 0;
            while (Play.Stage != PlayStage.Over && Play.Match.ShotCount < 12)
            {
                if (Play.Stage == PlayStage.Seat) Play.Sit(mind.ChooseSeat(Play.Match));
                else if (Play.Stage == PlayStage.Aim)
                {
                    BotShot shot = mind.ChooseShot(Play.Match);
                    Play.Aim(shot.Shot.DirectionX, shot.Shot.DirectionY);
                    Play.Shoot(shot.Shot.Speed / Play.Setup.Tuning.MaxSpeed);
                }

                yield return null;
                frames++;
                foreach (SpriteRenderer cat in cats)
                {
                    Vector3 scale = cat.transform.localScale;
                    Assert.AreEqual(scale.x, scale.y, Tolerance, cat.name + " 의 그림이 늘었다");
                    Assert.Less(cat.sortingOrder, firstBall, cat.name);
                    if (cat.sprite != null) Assert.IsFalse(banned.Contains(cat.sprite), cat.sprite.name);
                }
            }

            Assert.Greater(frames, 100);
        }

        [UnityTest]
        public IEnumerator SeatedCats_FitThePocketsOfEveryTable()
        {
            // 쥐구멍까지 있는 대
            yield return OpenMatch(3);
            PoolTable table = Play.Setup.Table;
            var looks = AssetDatabase.LoadAssetAtPath<CatLooksAsset>("Assets/_Project/Data/SO_CatLooks_Main.asset");
            foreach (string cat in s_cats)
            {
                CatLooksAsset.Look look = looks.Find(cat);
                float width = look.Calm.Half * 2f * look.SeatScale;
                float glad = look.Glad.Half * 2f * look.SeatScale;
                float height = look.Calm.Height * look.SeatScale;
                Assert.LessOrEqual(Mathf.Max(width, glad), SeatSpot.CatWidth, look.Cat);
                Assert.LessOrEqual(height, TallestCat, look.Cat);
                for (int i = 0; i < table.PocketCount; i++)
                {
                    // 난간의 안쪽에서 천으로 0.06 까지만
                    Pocket hole = table.PocketAt(i);
                    Rect window = SeatSpot.Window(table, i, height);
                    float outward = SeatSpot.Outward(table, i);
                    if (outward < 0f) Assert.LessOrEqual(window.xMax - (float)hole.X, SeatSpot.Overhang + Tolerance);
                    if (outward > 0f) Assert.LessOrEqual((float)hole.X - window.xMin, SeatSpot.Overhang + Tolerance);
                    if (outward == 0f) Assert.LessOrEqual((float)hole.Y - window.yMin, SeatSpot.Overhang + Tolerance);
                }
            }
        }

        /// <summary>
        /// 가만히 앉은 고양이는 어느 자리에서나 귀와 볼이 테 밖으로 나온다 (넓은 창). 들썩이거나 기뻐해도 그렇다. 옮겨 앉는 한가운데와 진 뒤에만 구멍 안쪽만 보인다 (좁은 창).
        /// </summary>
        [UnityTest]
        public IEnumerator SeatedCats_ShowWholeWhileTheySit_AndOnlyInsideTheHoleWhileTheyAreDown()
        {
            yield return OpenMatch(3);
            PoolTable table = Play.Setup.Table;
            Assert.IsTrue(Enumerable.Range(0, table.PocketCount).Any(i => table.PocketAt(i).FacesY), "쥐구멍이 있는 대");
            var shapes = AssetDatabase.LoadAssetAtPath<PoolShapesAsset>("Assets/_Project/Data/SO_PoolShapes_Main.asset");
            var looks = AssetDatabase.LoadAssetAtPath<CatLooksAsset>("Assets/_Project/Data/SO_CatLooks_Main.asset");
            const float Frame = 1f / 60f;
            const float HopSeconds = 0.4f;
            foreach (string name in s_cats)
            {
                for (int seat = 0; seat < table.PocketCount; seat++)
                {
                    string place = name + " " + seat;
                    var pen = new SpritePen(null, shapes.Material, "SeatTest");
                    var cat = new SeatedCat(pen, shapes, table, looks.Find(name), MatchPlay.Me);
                    for (int i = 0; i < 90; i++)
                    {
                        if (i == 60) cat.Cheer(1f);
                        cat.Draw(seat, i >= 30, false, default, false, Frame, HopSeconds);
                        Assert.IsFalse(cat.IsDeep, place + " 가만히 앉았다 " + i);
                    }

                    cat.HopFrom((seat + 1) % table.PocketCount);
                    cat.Draw(seat, false, false, default, false, HopSeconds * 0.5f, HopSeconds);
                    Assert.IsTrue(cat.IsDeep, place + " 옮겨 앉는 한가운데");
                    cat.Draw(seat, false, false, default, false, HopSeconds, HopSeconds);
                    Assert.IsFalse(cat.IsDeep, place + " 다 옮겨 앉았다");
                    cat.Sink();
                    cat.Draw(seat, false, false, default, false, 1f, HopSeconds);
                    Assert.IsTrue(cat.IsDeep, place + " 졌다");
                    cat.Release();
                    UnityEngine.Object.Destroy(pen.Root.gameObject);
                }
            }
        }

        /// <summary>모든 고양이를 모든 자리에 앉히고, 앞발을 여러 쪽으로 뻗은 그림을 남긴다. CATPOOL_CAPTURE_DIR 이 없으면 건너뛴다.</summary>
        [UnityTest]
        public IEnumerator Capture_EveryCatInEveryPocket()
        {
            string folder = Environment.GetEnvironmentVariable(MatchCaptureTests.DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(MatchCaptureTests.DirVariable + " 이 없다");
            yield return OpenMatch(3);
            yield return WaitForStage(PlayStage.Aim);
            PoolTable table = Play.Setup.Table;
            var shapes = AssetDatabase.LoadAssetAtPath<PoolShapesAsset>("Assets/_Project/Data/SO_PoolShapes_Main.asset");
            var looks = AssetDatabase.LoadAssetAtPath<CatLooksAsset>("Assets/_Project/Data/SO_CatLooks_Main.asset");
            GameObject.Find("MatchView/Table/Cat0").SetActive(false);
            foreach (Renderer hidden in GameObject.Find("MatchView/Table").GetComponentsInChildren<Renderer>())
            {
                bool isTable = hidden.name == "Table" || hidden.name == "MouseHole" || hidden.name.StartsWith("Hole", StringComparison.Ordinal) && !hidden.name.StartsWith("HoleRim", StringComparison.Ordinal);
                if (!isTable) hidden.enabled = false;
            }

            foreach (string name in s_cats)
            {
                // 한 번은 가만히, 다음은 앞발을 돌려 가며
                for (int turn = -1; turn < 4; turn++)
                {
                    var pen = new SpritePen(null, shapes.Material, "Seats");
                    var cats = new SeatedCat[table.PocketCount];
                    for (int seat = 0; seat < cats.Length; seat++)
                    {
                        // 편마다 창이 하나다. 여기서는 자리마다 고양이가 있으니 차례를 벌린다.
                        var one = new SpritePen(pen.Root, shapes.Material, "Seat" + seat);
                        cats[seat] = new SeatedCat(one, shapes, table, looks.Find(name), MatchPlay.Me);
                        cats[seat].Draw(seat, false, false, default, false, 1f, 0.4f);
                        foreach (Renderer part in one.Root.GetComponentsInChildren<Renderer>(true))
                        {
                            if (part is SpriteMask mask)
                            {
                                mask.frontSortingOrder += seat * 3;
                                mask.backSortingOrder += seat * 3;
                            }
                            else
                            {
                                part.sortingOrder += seat * 3;
                            }
                        }

                        if (turn < 0) continue;
                        var middle = new Vector2((float)table.Width * 0.5f, (float)table.Length * 0.5f);
                        Vector2 hole = new Vector2((float)table.PocketAt(seat).X, (float)table.PocketAt(seat).Y);
                        Vector2 toward = Quaternion.Euler(0f, 0f, -60f + 40f * turn) * (middle - hole).normalized;
                        cats[seat].Reach(hole + toward * (float)Play.Setup.ReachOf(MatchPlay.Me), turn == 3 ? 0.4f : 1f);
                    }

                    Phone.SavePng(Path.Combine(folder, "Seats_" + name + "_" + (turn + 1) + ".png"));
                    foreach (SeatedCat cat in cats) cat.Release();
                    UnityEngine.Object.DestroyImmediate(pen.Root.gameObject);
                }
            }
        }

        [UnityTest]
        public IEnumerator Holes_AreDrawnAsWideAsTheRuleSwallows([Values(9, 3)] int hour)
        {
            yield return OpenMatch(hour);
            PoolTable table = Play.Setup.Table;
            for (int i = 0; i < table.PocketCount; i++)
            {
                SpriteRenderer hole = Find("Hole" + i);
                Assert.AreEqual(table.PocketAt(i).Radius * 2.0, hole.bounds.size.x, 0.002, hole.name);
                Assert.AreEqual(table.PocketAt(i).X, hole.transform.localPosition.x, Tolerance);
                Assert.AreEqual(table.PocketAt(i).Y, hole.transform.localPosition.y, Tolerance);
            }
        }

        /// <summary>
        /// 흰 공이 어디에 있고 상대 고양이가 어디에 앉았든, 치러 나온 고양이는 당기기 전에도 다 당겨서도 머리부터 꼬리까지 화면 안에 서고, 먼 난간을 넘지 않고,
        /// 앉은 고양이와 자는 고양이에 포개지지 않는다. 앞발은 늘 흰 공의 바로 뒤다.
        /// </summary>
        [UnityTest]
        public IEnumerator CueStance_WhereverTheCueIs_KeepsOnTheTableAndOffTheOtherCats([Values(9, 5)] int hour)
        {
            yield return OpenMatch(hour);
            PoolTable table = Play.Setup.Table;
            TablePlan plan = TablePlan.Of(table);
            const float Radius = 0.045f;
            const float Side = 0.125f;
            const float End = 0.15f;
            const float CatHeight = 0.16f;
            const float Slack = 0.002f;
            const int Ways = 24;
            int all = 0;
            var crowded = new Dictionary<string, int> { ["화면 밖"] = 0, ["창가"] = 0, ["앉은 고양이"] = 0, ["자는 고양이"] = 0, ["흰 공"] = 0, ["겨눔선"] = 0 };
            for (int pocket = 0; pocket < table.PocketCount; pocket++)
            {
                Rect other = SeatSpot.Body(table, pocket, CatHeight);
                foreach (float x in new[] { Radius, 0.25f, 0.5f, 0.75f, 1f - Radius })
                {
                    foreach (float y in new[] { Radius, 0.3f, 0.6f, 0.9f, 1.3f, 1.65f - Radius })
                    {
                        // 구멍이 삼키는 데와 앉은 고양이와 자는 고양이의 몸에는 흰 공이 설 수 없다
                        var cue = new Vector2(x, y);
                        if (Enumerable.Range(0, table.PocketCount).Any(i => table.PocketAt(i).IsWithin(x, y, table.PocketAt(i).Radius))) continue;
                        if (table.PocketAt(pocket).IsWithin(x, y, Play.Setup.Tuning.CatRadius + Radius)) continue;
                        if (Enumerable.Range(0, table.SleeperCount).Any(i => (cue - PlaceOf(table.SleeperAt(i))).magnitude < table.SleeperAt(i).Radius + Radius)) continue;
                        for (int i = 0; i < Ways; i++)
                        {
                            float angle = i * 2f * Mathf.PI / Ways;
                            var toward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                            CueStance found = CueStance.Find(plan, cue, toward, other);
                            foreach (float power in new[] { 0f, 1f })
                            {
                                CueStance stance = found.PulledTo(cue, power);
                                string place = pocket + " " + cue + " " + (angle * Mathf.Rad2Deg).ToString("F0") + " " + power + " " + stance.Pose;
                                Assert.Less(Vector2.Angle(cue - stance.Paw, toward), 0.1f, place + " 앞발은 흰 공의 바로 뒤다");
                                Assert.Greater((cue - stance.Paw).magnitude, Radius, place);
                                all++;
                                var wrongs = new HashSet<string>();
                                for (int k = 0; k < CueStance.Circles; k++)
                                {
                                    Vector2 middle = stance.CircleAt(k, out float radius);
                                    float reach = radius - Slack;
                                    if (middle.x - reach < -Side || middle.x + reach > 1f + Side || middle.y - reach < -End || middle.y + reach > 1.65f + End) wrongs.Add("화면 밖");
                                    if (k == 1 && middle.y > 1.65f) wrongs.Add("창가");
                                    if ((new Vector2(Mathf.Clamp(middle.x, other.xMin, other.xMax), Mathf.Clamp(middle.y, other.yMin, other.yMax)) - middle).magnitude < reach) wrongs.Add("앉은 고양이");
                                    if (Enumerable.Range(0, table.SleeperCount).Any(n => (middle - PlaceOf(table.SleeperAt(n))).magnitude < reach + table.SleeperAt(n).Radius)) wrongs.Add("자는 고양이");
                                    if ((middle - cue).magnitude < reach) wrongs.Add("흰 공");
                                    if (Vector2.Dot(middle - cue, toward) > 0f && Mathf.Abs(Vector2.Dot(middle - cue, new Vector2(-toward.y, toward.x))) < reach) wrongs.Add("겨눔선");
                                }

                                foreach (string wrong in wrongs) crowded[wrong]++;
                                if (wrongs.Count > 0) TestContext.WriteLine(place + ": " + string.Join(", ", wrongs));
                            }
                        }
                    }
                }
            }

            string sum = string.Join(", ", crowded.Select(x => x.Key + " " + x.Value)) + " / " + all;
            TestContext.WriteLine(sum);
            foreach (string never in new[] { "화면 밖", "창가", "앉은 고양이", "자는 고양이" }) Assert.AreEqual(0, crowded[never], sum);

            // 난간과 두 고양이 사이에 낀 흰 공에서는 고개가 공이나 선의 밑에 든다. 공과 선이 고양이보다 앞이라 가려지지는 않는다.
            const float Seldom = 0.03f;
            Assert.Less(ViewOrder.CueHead, ViewOrder.Line);
            Assert.Less(ViewOrder.CueHead, ViewOrder.Ball);
            Assert.LessOrEqual(crowded["흰 공"], all * Seldom, sum);
            Assert.LessOrEqual(crowded["겨눔선"], all * Seldom, sum);
        }

        private static Vector2 PlaceOf(SoftBody body) => new Vector2((float)body.X, (float)body.Y);

        [UnityTest]
        public IEnumerator Prints_KeepOnlyTheLastRunAndStepBackWhileIDecide()
        {
            yield return OpenMatch(9);
            var shapes = AssetDatabase.LoadAssetAtPath<PoolShapesAsset>("Assets/_Project/Data/SO_PoolShapes_Main.asset");
            var pen = new SpritePen(null, shapes.Material, "PrintTest");
            var prints = new PrintView(pen, shapes, StyleOf(default), TablePlan.Of(Play.Setup.Table));
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                prints.Begin(side);
                for (int i = 0; i < 50; i++) prints.Step(side, new Vector2(0.5f, 0.2f + i * 0.01f), Vector2.up);
            }

            Assert.AreEqual(PrintView.Most * 2, Shown(pen).Length);
            prints.Begin(0);
            for (int i = 0; i < 3; i++) prints.Step(0, new Vector2(0.5f, 0.2f + i * 0.05f), Vector2.up);
            Assert.AreEqual(PrintView.Most + 3, Shown(pen).Length, "앞의 길은 지워진다");
            prints.Draw(true, 1f);
            Assert.AreEqual(PrintView.Quiet, Shown(pen).Max(x => x.color.a), 0.01f);
            prints.Draw(false, 1f);
            Assert.AreEqual(PrintView.Loud, Shown(pen).Max(x => x.color.a), 0.01f);
            UnityEngine.Object.Destroy(pen.Root.gameObject);
        }

        [Test]
        public void Chalks_WhateverIChoose_AreNeverTheSameOnBothSides([Values] ChalkChoice chalk)
        {
            TableStyle style = StyleOf(new WornLooks(FurChoice.Cheese, chalk, ClothChoice.Green));
            Assert.AreEqual(PoolPalette.ChalkOf(chalk), style.ChalkOf(MatchPlay.Me));
            Assert.AreNotEqual(style.ChalkOf(MatchPlay.Me), style.ChalkOf(MatchPlay.Rival));
        }

        private static TableStyle StyleOf(WornLooks worn)
        {
            return new TableStyle(AssetDatabase.LoadAssetAtPath<TableArtAsset>("Assets/_Project/Data/SO_TableArt_Main.asset"), AssetDatabase.LoadAssetAtPath<CatLooksAsset>("Assets/_Project/Data/SO_CatLooks_Main.asset"), worn, false);
        }

        private static SpriteRenderer[] Shown(SpritePen pen) => pen.Root.GetComponentsInChildren<SpriteRenderer>().Where(x => x.enabled).ToArray();

        private static bool IsCat(SpriteRenderer renderer)
        {
            string name = renderer.name;
            return name == "Cat0" || name == "Cat1" || name.StartsWith("CueCat", StringComparison.Ordinal) || name.StartsWith("Sleeper", StringComparison.Ordinal);
        }

        private static SpriteRenderer Find(string name) => UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include).Single(x => x.name == name);

        // 걷기와 시무룩은 쓰지 않는다 (M1 S4)
        private static HashSet<Sprite> Banned()
        {
            var banned = new HashSet<Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:CatPoseSet", new[] { "Packages/com.catgames.cats" }))
            {
                var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (CatPose pose in Enum.GetValues(typeof(CatPose)))
                {
                    if (pose == CatPose.Walk || pose == CatPose.Sad) banned.Add(poses.GetSprite(pose));
                }
            }

            Assert.IsNotEmpty(banned);
            return banned;
        }
    }
}
#endif
