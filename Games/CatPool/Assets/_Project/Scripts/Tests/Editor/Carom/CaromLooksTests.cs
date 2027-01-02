using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>옆 당구대의 그림이 네 천과 네 눈에서 갈린다 (M2 §5.10, §8 S5). 색은 그림에서 그대로 읽는다.</summary>
    public sealed class CaromLooksTests
    {
        // LooksTests 가 호의 테에 요구하는 만큼
        private const float Clear = 15f;

        private static readonly string[] s_balls = { "Mine", "Rival", "Red" };

        private static IEnumerable<ClothChoice> Cloths => (ClothChoice[])Enum.GetValues(typeof(ClothChoice));
        private static IEnumerable<ColourEye> Eyes => (ColourEye[])Enum.GetValues(typeof(ColourEye));

        [Test]
        public void Cloth_IsTheOneInThePicture_AndTheArtHasIt([Values] ClothChoice cloth)
        {
            string name = cloth == ClothChoice.Green ? "Carom/SPR_Carom_Table" : "CaromCloth" + cloth + "/SPR_Carom_Table" + cloth;
            Assert.AreEqual((Color32)PoolPalette.ClothOf(cloth), (Color32)At(name, 0.5f, 0.5f));
            Sprite sprite = AssetDatabase.LoadAssetAtPath<CaromArtAsset>(CaromPaths.Art).Table(cloth);
            Assert.AreEqual(PoolPaths.ArtFolder + "/" + name + ".png", AssetDatabase.GetAssetPath(sprite));
        }

        /// <summary>공은 안쪽부터 바탕, 먹선, 흰 테다. 어느 천의 어느 눈에도 먹선이나 테가 천에서 뚜렷하고, 바탕은 둘 다와 멀어 공이 제 모양으로 보인다.</summary>
        [Test]
        public void EveryBall_StandsOutOnEveryCloth_InEveryEye()
        {
            foreach (ColourEye eye in Eyes)
            {
                const float Edge = 30f;
                foreach (ClothChoice cloth in Cloths)
                {
                    Color under = PoolPalette.ClothOf(cloth);
                    foreach (string ball in s_balls)
                    {
                        Color face = At("Carom/SPR_Carom_Ball" + ball, 0.5f, 0.5f);
                        Color ink = At("Carom/SPR_Carom_Ball" + ball, 0.5f, 0.935f);
                        Color rim = At("Carom/SPR_Carom_Ball" + ball, 0.5f, 0.975f);
                        float bare = Apart(eye, face, under);
                        float edge = Mathf.Max(Apart(eye, ink, under), Apart(eye, rim, under));
                        TestContext.WriteLine($"{cloth} {eye} {ball}: 바탕 {bare:F0}, 먹선 {Apart(eye, ink, under):F0}, 테 {Apart(eye, rim, under):F0}");
                        Assert.Greater(edge, Edge, cloth + " " + ball);
                        Assert.Greater(Apart(eye, face, ink), Edge, cloth + " " + ball + " 의 바탕과 먹선");
                    }
                }
            }
        }

        /// <summary>세 공은 서로 멀고, 무늬는 제 공에서 멀다. 내 것과 상대의 것은 무늬의 모양도 다르다.</summary>
        [Test]
        public void Balls_AndTheirMarks_AreApart_InEveryEye()
        {
            foreach (ColourEye eye in Eyes)
            {
                const float Balls = 20f;
                const float Marks = 25f;
                for (int i = 0; i < s_balls.Length; i++)
                {
                    Color face = At("Carom/SPR_Carom_Ball" + s_balls[i], 0.5f, 0.5f);
                    float mark = Apart(eye, face, At("Carom/SPR_Carom_Dot" + s_balls[i], 0.5f, 0.5f));
                    string row = eye + " " + s_balls[i] + ": 무늬 " + mark.ToString("F0");
                    Assert.Greater(mark, Marks, row);
                    for (int k = 0; k < i; k++)
                    {
                        float apart = Apart(eye, face, At("Carom/SPR_Carom_Ball" + s_balls[k], 0.5f, 0.5f));
                        row += ", " + s_balls[k] + " " + apart.ToString("F0");
                        Assert.Greater(apart, Balls, row);
                    }

                    TestContext.WriteLine(row);
                }
            }
        }

        /// <summary>고리와 숫자는 먹 테를 두른 색이다: 색이나 먹 가운데 하나는 천에서 뚜렷하고, 색과 먹은 늘 멀다.</summary>
        [Test]
        public void RingsAndNumbers_StandOutOnEveryCloth_InEveryEye()
        {
            foreach (ColourEye eye in Eyes)
            {
                foreach (ClothChoice cloth in Cloths)
                {
                    Color under = PoolPalette.ClothOf(cloth);
                    foreach ((string what, Color color) in new[] { ("내 고리", PoolPalette.Of(CaromPlay.Me)), ("상대의 고리", PoolPalette.Of(CaromPlay.Rival)), ("숫자", Color.white), ("다 센 숫자", PoolPalette.Lamp) })
                    {
                        float plain = Apart(eye, color, under);
                        float inked = Apart(eye, PoolPalette.Ink, under);
                        TestContext.WriteLine($"{cloth} {eye} {what}: 색 {plain:F0}, 먹 {inked:F0}");
                        Assert.Greater(Mathf.Max(plain, inked), Clear, cloth + " " + what);
                        Assert.Greater(Apart(eye, color, PoolPalette.Ink), Clear, what + " 과 먹");
                    }

                    // 둘로 세는 난간의 불은 먹 테가 없다
                    Assert.Greater(Apart(eye, PoolPalette.Lamp, under), Clear, cloth + " 앞 난간의 불");
                }
            }
        }

        private static float Apart(ColourEye eye, Color one, Color other) => ColourSight.Difference(ColourSight.Through(eye, one), ColourSight.Through(eye, other));

        // 그림의 그 자리의 색 (왼아래가 0, 0)
        private static Color At(string name, float x, float y)
        {
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(PoolPaths.ArtFolder + "/" + name + ".png"));
            Color color = picture.GetPixel((int)(picture.width * x), (int)(picture.height * y));
            UnityEngine.Object.DestroyImmediate(picture);
            Assert.AreEqual(1f, color.a, name + ": 투명한 데를 쟀다");
            return color;
        }
    }
}
