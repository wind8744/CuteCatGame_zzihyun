#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 그 씬이 앱에서 쥐게 될 그림의 크기. 씬이 가리키는 그림을 모두 따라가 아틀라스 쪽마다 한 번씩 센다: 고르지 않은 천도 든다.
    /// 지금 메모리에 있는 것을 세면 에디터는 그린 아틀라스만 올려 적게 나온다 (지은 맥 앱과 견줬다, M2 S6). Addressables 의 글꼴과 로고, 엔진의 것은 들지 않는다.
    /// </summary>
    internal static class SceneTextures
    {
        private const int LongestSide = 2048;
        private const double Megabyte = 1024.0 * 1024.0;

        /// <summary>그림마다의 크기를 시험의 글에 적고, 모두 더한 MB 를 준다 (지금 빌드 대상의 형식). 한 변이 2048 을 넘는 것이 있으면 실패다.</summary>
        public static double Report(string scene)
        {
            string path = EditorBuildSettings.scenes.Single(one => one.path.EndsWith("/" + scene + ".unity")).path;
            Texture2D[] textures = AssetDatabase.GetDependencies(path, true).SelectMany(TexturesOf).Distinct().OrderByDescending(SizeOf).ToArray();
            foreach (Texture2D texture in textures) TestContext.WriteLine($"{texture.name} {texture.width}x{texture.height} {texture.graphicsFormat} {SizeOf(texture):F2} MB");
            double sum = textures.Sum(SizeOf);
            TestContext.WriteLine($"{scene}: 모두 {textures.Length}장, {sum:F1} MB (대상 {EditorUserBuildSettings.activeBuildTarget})");
            Assert.Greater(textures.Length, 0);
            foreach (Texture2D texture in textures) Assert.LessOrEqual(Mathf.Max(texture.width, texture.height), LongestSide, texture.name);
            return sum;
        }

        // 아틀라스에 든 스프라이트는 낱장이 아니라 그 아틀라스의 쪽을 준다
        private static IEnumerable<Texture2D> TexturesOf(string path)
        {
            if (AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(Texture2D)) return Enumerable.Empty<Texture2D>();
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            Sprite[] sprites = assets.OfType<Sprite>().ToArray();
            return sprites.Length > 0 ? sprites.Select(sprite => sprite.texture) : assets.OfType<Texture2D>();
        }

        private static double SizeOf(Texture2D texture) => GraphicsFormatUtility.ComputeMipChainSize(texture.width, texture.height, texture.graphicsFormat, texture.mipmapCount) / Megabyte;
    }
}
#endif
