using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>꾸미기: 얻는 때, 못 얻은 것은 보이지 않는 것, 그리고 어느 천에서도 판이 읽히는 것 (허브 §10.3, §13).</summary>
    public sealed class LooksTests
    {
        [Test]
        public void EarnedChalk_ComesFromWinning_NotFromLeavingBehind()
        {
            using var bed = new SaveBed();
            foreach (int hour in Enumerable.Range(0, NightHours.Count).Select(NightHours.At))
            {
                if (hour == 1)
                {
                    for (int i = 0; i < NightBook.LossesToSkip; i++) bed.Night.Finish(hour, false, Array.Empty<Footprint>());
                    Assert.IsTrue(bed.Night.Skip());
                }
                else
                {
                    bed.Night.Finish(hour, true, Array.Empty<Footprint>());
                }
            }

            bed.Night.SeeEnding();
            Assert.IsFalse(EarnedLooks.Has(ChalkChoice.Pink, bed.Night), "두고 간 시각의 초크");
            foreach (ChalkChoice chalk in new[] { ChalkChoice.Blue, ChalkChoice.Orange, ChalkChoice.Yellow, ChalkChoice.White }) Assert.IsTrue(EarnedLooks.Has(chalk, bed.Night), chalk.ToString());
            bed.Night.FinishHard(1, true);
            Assert.IsTrue(EarnedLooks.Has(ChalkChoice.Pink, bed.Night));
        }

        [Test]
        public void WornLooks_NeverShowWhatIsNotEarned_AndKeepTheChoice()
        {
            using var bed = new SaveBed();
            (bed.Looks.Fur, bed.Looks.Chalk, bed.Looks.Cloth) = (FurChoice.Grey, ChalkChoice.White, ClothChoice.Navy);
            WornLooks worn = WornLooks.Of(bed.Looks, bed.Night, bed.OneShots);
            Assert.AreEqual((FurChoice.Grey, ChalkChoice.Blue, ClothChoice.Green), (worn.Fur, worn.Chalk, worn.Cloth));
            Assert.AreEqual(ClothChoice.Navy, bed.Looks.Cloth);
            bed.Night.SeeEnding();
            Assert.AreEqual(ClothChoice.Navy, WornLooks.Of(bed.Looks, bed.Night, bed.OneShots).Cloth);
        }

        [Test]
        public void ClothColours_AreTheOnesInThePictures([Values] ClothChoice cloth)
        {
            string name = cloth == ClothChoice.Green ? "Table/SPR_Table_Plain" : "Cloth" + cloth + "/SPR_Table_Plain" + cloth;
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(PoolPaths.ArtFolder + "/" + name + ".png"));
            Assert.AreEqual((Color32)PoolPalette.ClothOf(cloth), (Color32)picture.GetPixel(picture.width / 2, picture.height / 2));
            UnityEngine.Object.DestroyImmediate(picture);
        }

        /// <summary>
        /// 천 위에 서는 것들의 색 차이 (CIEDE2000) 를 네 눈 (보통, 적색약, 녹색약, 청색약의 가장 센 것) 으로 잰다. 다른 천의 가장 나쁜 눈이 처음의 초록에서 가장 나쁜 눈보다 못하지 않다.
        /// </summary>
        [Test]
        public void EveryCloth_ShowsBallsArcsAndLines_AtLeastAsWellAsGreen()
        {
            var worst = new System.Collections.Generic.Dictionary<string, float>();
            foreach (ClothChoice cloth in (ClothChoice[])Enum.GetValues(typeof(ClothChoice)))
            {
                foreach (ColourEye eye in (ColourEye[])Enum.GetValues(typeof(ColourEye)))
                {
                    Color under = PoolPalette.ClothOf(cloth);
                    Color mine = Over(PoolPalette.Of(MatchPlay.Me), MatchView.ArcRim, under);
                    Color theirs = Over(PoolPalette.Of(MatchPlay.Rival), MatchView.ArcRim, under);
                    string row = cloth + " " + eye + ":";

                    // 테는 편의 색과 가는 초크 선 둘이다. 어느 천의 어느 눈에도 둘 가운데 하나는 뚜렷하다.
                    const float Clear = 15f;
                    Color edge = Over(PoolPalette.Chalk, MatchView.ArcRim * PawArc.EdgeShare, under);
                    float edgeApart = ColourSight.Difference(ColourSight.Through(eye, edge), ColourSight.Through(eye, under));
                    foreach (Color arc in new[] { mine, theirs }) Assert.GreaterOrEqual(Mathf.Max(edgeApart, ColourSight.Difference(ColourSight.Through(eye, arc), ColourSight.Through(eye, under))), Clear, row);
                    foreach ((string what, Color one, Color other) in new[]
                    {
                        ("내 호", mine, under), ("상대의 호", theirs, under), ("두 호 사이", mine, theirs), ("조준선", PoolPalette.Line, under), ("꺾인 뒤의 선", Over(PoolPalette.Line, 0.6f, under), under),
                    }.Concat(Balls.Select(ball => ("공", ball, under))))
                    {
                        float apart = ColourSight.Difference(ColourSight.Through(eye, one), ColourSight.Through(eye, other));
                        string key = cloth + what;
                        if (!worst.TryGetValue(key, out float least) || apart < least) worst[key] = apart;
                        row += " " + what + " " + apart.ToString("F0");
                    }

                    TestContext.WriteLine(row);
                }
            }

            // 공은 먹선이 두르고 있어 바탕과의 차이는 거들기만 한다. 재는 오차만큼의 틈을 둔다.
            const float Slack = 1f;
            foreach (string key in worst.Keys.Where(key => !key.StartsWith("Green", StringComparison.Ordinal)))
            {
                if (key.EndsWith("두 호 사이", StringComparison.Ordinal))
                {
                    // 둘은 어느 천에서나 아주 멀다. 초록과 견줄 것 없이 넉넉한지만 본다.
                    const float FarApart = 40f;
                    Assert.Greater(worst[key], FarApart, key);
                    continue;
                }

                string what = key.Substring(Enum.GetNames(typeof(ClothChoice)).First(name => key.StartsWith(name, StringComparison.Ordinal)).Length);
                Assert.GreaterOrEqual(worst[key], worst["Green" + what] - Slack, key);
            }
        }

        // 공의 바탕색 (Art/Pipeline/pool/pool_balls.py)
        private static Color[] Balls => new[] { "FFE27D", "A9DAF7", "FF9D94", "CDB2F0", "FFCDA3", "B5EBC4", "D0A98A", "C3C7D2", "FFC3DC" }
            .Select(code => ColorUtility.TryParseHtmlString("#" + code, out Color color) ? color : throw new FormatException(code)).ToArray();

        // 화면은 선형 색 공간에서 섞는다 (ProjectSettings 의 색 공간)
        private static Color Over(Color color, float alpha, Color under) => Color.Lerp(under.linear, color.linear, alpha).gamma;
    }
}
