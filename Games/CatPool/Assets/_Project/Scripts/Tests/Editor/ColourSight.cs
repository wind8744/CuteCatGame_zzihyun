using System;
using UnityEngine;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>색각이 다른 눈의 흉내 (Machado 2009 의 가장 센 행렬, 선형 sRGB 에서) 와 두 색의 거리 (CIEDE2000).</summary>
    internal static class ColourSight
    {
        public static Color Through(ColourEye eye, Color color)
        {
            Color c = color.linear;
            Vector3[] rows = RowsOf(eye);
            var seen = new Color(Dot(rows[0], c), Dot(rows[1], c), Dot(rows[2], c));
            return new Color(Mathf.Clamp01(seen.r), Mathf.Clamp01(seen.g), Mathf.Clamp01(seen.b)).gamma;
        }

        public static float Difference(Color one, Color other)
        {
            Vector3 p = LabOf(one);
            Vector3 q = LabOf(other);
            double chroma = (Length(p.y, p.z) + Length(q.y, q.z)) / 2.0;
            double g = 0.5 * (1.0 - Math.Sqrt(Weight(chroma)));
            double a1 = p.y * (1.0 + g);
            double a2 = q.y * (1.0 + g);
            double c1 = Length(a1, p.z);
            double c2 = Length(a2, q.z);
            double h1 = Degrees(a1, p.z);
            double h2 = Degrees(a2, q.z);
            double turn = h2 - h1;
            if (turn > 180.0) turn -= 360.0;
            if (turn < -180.0) turn += 360.0;
            double hue = 2.0 * Math.Sqrt(c1 * c2) * Sin(turn / 2.0);
            double light = (p.x + q.x) / 2.0;
            double c = (c1 + c2) / 2.0;
            double h = Math.Abs(h1 - h2) <= 180.0 ? (h1 + h2) / 2.0 : (h1 + h2 + 360.0) / 2.0;
            double t = 1.0 - 0.17 * Cos(h - 30.0) + 0.24 * Cos(2.0 * h) + 0.32 * Cos(3.0 * h + 6.0) - 0.2 * Cos(4.0 * h - 63.0);
            double off = (light - 50.0) * (light - 50.0);
            double l = (q.x - p.x) / (1.0 + 0.015 * off / Math.Sqrt(20.0 + off));
            double s = (c2 - c1) / (1.0 + 0.045 * c);
            double w = hue / (1.0 + 0.015 * c * t);
            double bend = -2.0 * Math.Sqrt(Weight(c)) * Sin(60.0 * Math.Exp(-Math.Pow((h - 275.0) / 25.0, 2.0)));
            return (float)Math.Sqrt(l * l + s * s + w * w + bend * s * w);
        }

        private static Vector3[] RowsOf(ColourEye eye)
        {
            switch (eye)
            {
                case ColourEye.Protan: return new[] { new Vector3(0.152286f, 1.052583f, -0.204868f), new Vector3(0.114503f, 0.786281f, 0.099216f), new Vector3(-0.003882f, -0.048116f, 1.051998f) };
                case ColourEye.Deutan: return new[] { new Vector3(0.367322f, 0.860646f, -0.227968f), new Vector3(0.280085f, 0.672501f, 0.047413f), new Vector3(-0.011820f, 0.042940f, 0.968881f) };
                case ColourEye.Tritan: return new[] { new Vector3(1.255528f, -0.076749f, -0.178779f), new Vector3(-0.078411f, 0.930809f, 0.147602f), new Vector3(0.004733f, 0.691367f, 0.303900f) };
                default: return new[] { Vector3.right, Vector3.up, Vector3.forward };
            }
        }

        private static Vector3 LabOf(Color color)
        {
            Color c = color.linear;
            double x = Curve((0.4124 * c.r + 0.3576 * c.g + 0.1805 * c.b) / 0.95047);
            double y = Curve(0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b);
            double z = Curve((0.0193 * c.r + 0.1192 * c.g + 0.9505 * c.b) / 1.08883);
            return new Vector3((float)(116.0 * y - 16.0), (float)(500.0 * (x - y)), (float)(200.0 * (y - z)));
        }

        private static double Curve(double value) => value > 0.008856 ? Math.Pow(value, 1.0 / 3.0) : 7.787 * value + 16.0 / 116.0;

        private static double Weight(double chroma) => Math.Pow(chroma, 7.0) / (Math.Pow(chroma, 7.0) + Math.Pow(25.0, 7.0));

        private static double Length(double a, double b) => Math.Sqrt(a * a + b * b);

        private static double Degrees(double a, double b) => (Math.Atan2(b, a) * Mathf.Rad2Deg + 360.0) % 360.0;

        private static double Sin(double degrees) => Math.Sin(degrees * Mathf.Deg2Rad);

        private static double Cos(double degrees) => Math.Cos(degrees * Mathf.Deg2Rad);

        private static float Dot(Vector3 row, Color c) => row.x * c.r + row.y * c.g + row.z * c.b;
    }
}
