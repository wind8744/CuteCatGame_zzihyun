#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
            foreach (string cat in new[] { "Me", "Mochi", "Nabi", "Kkami", "Reflection", "MeTuxedo", "MeGrey", "ReflectionTuxedo", "ReflectionGrey" })
            {
                CatLooksAsset.Look look = looks.Find(cat);
                float width = look.Calm.Half * 2f * look.SeatScale;
                float glad = look.Glad.Half * 2f * look.SeatScale;
                float height = look.Calm.Height * look.SeatScale;
                Assert.LessOrEqual(Mathf.Max(width, glad), SeatSpot.CatWidth, look.Cat);
                Assert.LessOrEqual(height, 0.14f, look.Cat);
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

        /// <summary>흰 공이 어디에 있고 상대 고양이가 어디에 앉았든, 치러 나온 고양이는 화면 안에 서고 먼 난간을 넘지 않고 앉은 고양이에 포개지지 않는다.</summary>
        [UnityTest]
        public IEnumerator CueStance_WhereverTheCueIs_KeepsOnTheTableAndOffTheSeatedCat()
        {
            yield return OpenMatch(9);
            PoolTable table = Play.Setup.Table;
            const float Radius = 0.045f;
            const float Margin = 0.12f;
            const float CatHeight = 0.13f;
            const int Ways = 24;
            int all = 0;
            int crowded = 0;
            for (int pocket = 0; pocket < table.PocketCount; pocket++)
            {
                Rect other = SeatSpot.Body(table, pocket, CatHeight);
                foreach (float x in new[] { Radius, 0.25f, 0.5f, 0.75f, 1f - Radius })
                {
                    foreach (float y in new[] { Radius, 0.3f, 0.6f, 0.9f, 1.3f, 1.65f - Radius })
                    {
                        // 구멍이 삼키는 데에는 흰 공이 설 수 없다
                        var cue = new Vector2(x, y);
                        if (Enumerable.Range(0, table.PocketCount).Any(i => table.PocketAt(i).IsWithin(x, y, table.PocketAt(i).Radius))) continue;
                        for (int i = 0; i < Ways * 2; i++)
                        {
                            float angle = (i / 2) * 2f * Mathf.PI / Ways;
                            var toward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                            CueStance stance = CueStance.Find(table, cue, toward, i % 2, other);
                            string place = pocket + " " + cue + " " + angle;
                            Assert.That(stance.Root.x, Is.InRange(-Margin, 1f + Margin), place);
                            Assert.That(stance.Root.y, Is.InRange(-Margin, 1.65f + Margin), place);
                            Assert.LessOrEqual(stance.Body.y, 1.65f, place + " 창가에 선다");
                            Assert.Greater(Vector2.Dot(cue - stance.Tip, toward), 0f, place + " 발끝은 흰 공의 뒤다");

                            // 옆으로 돌아 서도 발은 치는 쪽을 가리킨다. 흰 공 앞에 선 것(반대쪽)만 팔이 다 못 꺾인다.
                            float turned = Vector2.Angle(stance.Way, toward);
                            Assert.LessOrEqual(Vector2.Angle(stance.Paw, toward), Mathf.Max(10f, turned - 80f) + 0.1f, place + " 발이 딴 데를 본다");
                            all++;
                            if (CueStance.BodyAt(stance.Body).Overlaps(other))
                            {
                                crowded++;
                                TestContext.WriteLine(place);
                            }
                        }
                    }
                }
            }

            TestContext.WriteLine($"포개짐 {crowded} / {all}");
            Assert.AreEqual(0, crowded, "앉은 고양이에 포개진다");
        }

        [UnityTest]
        public IEnumerator Prints_KeepOnlyTheLastRunAndStepBackWhileIDecide()
        {
            yield return OpenMatch(9);
            var shapes = AssetDatabase.LoadAssetAtPath<PoolShapesAsset>("Assets/_Project/Data/SO_PoolShapes_Main.asset");
            var pen = new SpritePen(null, shapes.Material, "PrintTest");
            var prints = new PrintView(pen, shapes, StyleOf(default), Play.Setup.Table);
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
