using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 새 그림을 iOS 의 ASTC 4×4 와 6×6 으로 눌러 게임의 화면 비율로 그린 것을 압축 안 한 것과 비교한다 (M10b S2 의 압축 결정).
    /// 그림마다 확대 캡처(PNG)와 오차 수치(compression.txt)를 남긴다. 사람이 볼 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class PaintedCompressionCaptureTests
    {
        private const string CaptureDirectoryVariable = "CATVILLAGE_CAPTURE_DIR";
        private const string ReportFileName = "compression.txt";
        private const string CropSpritePrefix = "SPR_Tile_Crop";
        private const int ScratchTextureSize = 2;

        // 가로로 든 iPhone 에서 한 칸(100 px 그림)이 차지하는 화면 픽셀 (세로 750 / 1290 px 에 11칸).
        private static readonly int[] ScreenPixelsPerUnit = { 68, 117 };

        // 캡처에서 한 화면 픽셀을 키우는 배수 (최근접).
        private const int Magnify = 4;

        // 선으로 보는 픽셀: 원본 그림에서 밝기가 이 값 아래이고 불투명하다.
        private const float LineLuminance = 0.25f;
        private const float OpaqueAlpha = 0.9f;

        private static readonly TextureFormat[] Formats = { TextureFormat.ASTC_4x4, TextureFormat.ASTC_6x6 };

        [Test]
        public void Compression_SavesAstcComparisonWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(CaptureDirectoryVariable + " 환경 변수가 없어 압축 비교를 건너뛴다");
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }

            Directory.CreateDirectory(directory);
            var report = new StringBuilder();
            report.AppendLine("GPU ASTC 지원 4x4 " + SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) + ", 6x6 " + SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_6x6));
            report.AppendLine("그림, 화면 px/유닛, 형식, 평균 오차(전체 0..255), 선 픽셀의 평균 오차, 선 픽셀의 최대 오차, 메모리(KB, 256² 한 장)");

            foreach (PaintedArtBuilder.ResolvedEntry entry in PaintedArtBuilder.Resolve(PaintedArtManifest.Load(PaintedArtBuilder.ManifestPath)))
            {
                // 바닥 타일은 겉선이 없어 보지 않는다. 작물은 타일이지만 겉선이 있다 (M10f).
                if (entry.Kind == PaintedArtKind.Tile && !entry.Name.StartsWith(CropSpritePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                Compare(entry, directory, report);
            }

            File.WriteAllText(Path.Combine(directory, ReportFileName), report.ToString());
            TestContext.WriteLine(report.ToString());
        }

        private static void Compare(PaintedArtBuilder.ResolvedEntry entry, string directory, StringBuilder report)
        {
            Texture2D source = ReadPng(entry.Path);
            var variants = new List<Texture2D> { source };
            foreach (TextureFormat format in Formats)
            {
                Texture2D compressed = Object.Instantiate(source);
                EditorUtility.CompressTexture(compressed, format, TextureCompressionQuality.Normal);
                compressed.filterMode = FilterMode.Bilinear;
                compressed.wrapMode = TextureWrapMode.Clamp;
                variants.Add(compressed);
            }

            foreach (int pixelsPerUnit in ScreenPixelsPerUnit)
            {
                int width = Mathf.RoundToInt(source.width * pixelsPerUnit / (float)PaintedArtRules.PixelsPerUnit);
                int height = Mathf.RoundToInt(source.height * pixelsPerUnit / (float)PaintedArtRules.PixelsPerUnit);
                Color[] reference = Draw(source, width, height);
                for (int i = 1; i < variants.Count; i++)
                {
                    Color[] drawn = Draw(variants[i], width, height);
                    AppendError(report, entry.Name, pixelsPerUnit, Formats[i - 1], reference, drawn, variants[i]);
                }

                for (int i = 0; i < variants.Count; i++)
                {
                    string label = i == 0 ? "src" : Formats[i - 1].ToString();
                    SaveMagnified(Draw(variants[i], width, height), width, height, Path.Combine(directory, entry.Name + "_" + pixelsPerUnit + "_" + label + ".png"));
                }
            }

            for (int i = 0; i < variants.Count; i++)
            {
                Object.DestroyImmediate(variants[i]);
            }

        }

        // 게임처럼 Bilinear 로 줄이거나 늘려 그린 픽셀 (알파를 검은 바탕 대신 흰 바탕에 얹는다).
        private static Color[] Draw(Texture2D texture, int width, int height)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(texture, target);
            RenderTexture.active = target;
            var read = new Texture2D(width, height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Color[] pixels = read.GetPixels();
            Object.DestroyImmediate(read);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                pixels[i] = new Color(c.r * c.a + (1f - c.a), c.g * c.a + (1f - c.a), c.b * c.a + (1f - c.a), c.a);
            }

            return pixels;
        }

        private static void AppendError(StringBuilder report, string name, int pixelsPerUnit, TextureFormat format, Color[] reference, Color[] drawn, Texture2D compressed)
        {
            double sum = 0d;
            double lineSum = 0d;
            float lineMax = 0f;
            int lineCount = 0;
            for (int i = 0; i < reference.Length; i++)
            {
                float error = (Mathf.Abs(reference[i].r - drawn[i].r) + Mathf.Abs(reference[i].g - drawn[i].g) + Mathf.Abs(reference[i].b - drawn[i].b)) / 3f;
                sum += error;
                Color mask = reference[i];
                float luminance = 0.299f * mask.r + 0.587f * mask.g + 0.114f * mask.b;
                if (luminance < LineLuminance && mask.a > OpaqueAlpha)
                {
                    lineSum += error;
                    lineMax = Mathf.Max(lineMax, error);
                    lineCount++;
                }
            }

            const float scale = byte.MaxValue;
            long bytes = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(compressed);
            report.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}, {1}, {2}, {3:F2}, {4:F2}, {5:F1}, {6}",
                name, pixelsPerUnit, format, sum / reference.Length * scale, lineCount == 0 ? 0d : lineSum / lineCount * scale, lineMax * scale, bytes / 1024));
        }

        private static void SaveMagnified(Color[] pixels, int width, int height, string path)
        {
            var output = new Texture2D(width * Magnify, height * Magnify, TextureFormat.RGBA32, false);
            var big = new Color[width * Magnify * height * Magnify];
            for (int y = 0; y < height * Magnify; y++)
            {
                for (int x = 0; x < width * Magnify; x++)
                {
                    Color c = pixels[(y / Magnify) * width + x / Magnify];
                    big[y * width * Magnify + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            output.SetPixels(big);
            output.Apply();
            File.WriteAllBytes(path, output.EncodeToPNG());
            Object.DestroyImmediate(output);
        }

        private static Texture2D ReadPng(string assetPath)
        {
            var texture = new Texture2D(ScratchTextureSize, ScratchTextureSize, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(assetPath)), assetPath);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }
    }
}
