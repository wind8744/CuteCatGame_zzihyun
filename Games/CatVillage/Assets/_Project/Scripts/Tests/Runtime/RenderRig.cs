using System.Collections.Generic;
using UnityEngine;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 씬 없이 직교 카메라 하나로 그려 픽셀을 읽는 테스트 도구. 프로젝트의 URP 2D 렌더러(정렬 축 포함)로 그린다.
    /// 만든 오브젝트와 텍스처는 Dispose 가 모두 파괴한다. 그래픽 장치가 없으면(-nographics) Require 가 테스트를 건너뛴다.
    /// </summary>
    internal sealed class RenderRig : System.IDisposable
    {
        private const float CameraDistance = 10f;

        private readonly List<Object> _owned = new List<Object>();
        private readonly Camera _camera;
        private readonly RenderTexture _target;

        /// <summary>width×height 픽셀, 화면 세로가 orthographicSize×2 유닛인 카메라를 center 에 둔다.</summary>
        public RenderRig(int width, int height, float orthographicSize, Vector2 center, Color background)
        {
            Width = width;
            Height = height;
            var cameraObject = new GameObject("RenderRigCamera");
            _owned.Add(cameraObject);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = orthographicSize;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = background;
            _camera.enabled = false;
            _target = new RenderTexture(width, height, 24);
            _owned.Add(_target);
            _camera.targetTexture = _target;
            MoveTo(center);
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>그래픽 장치가 없으면 테스트를 건너뛴다.</summary>
        public static void Require()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }
        }

        /// <summary>카메라의 가운데를 옮긴다.</summary>
        public void MoveTo(Vector2 center)
        {
            _camera.transform.position = new Vector3(center.x, center.y, -CameraDistance);
        }

        /// <summary>그림이 없는 곳에 칠하는 바탕색을 바꾼다.</summary>
        public void SetBackground(Color background)
        {
            _camera.backgroundColor = background;
        }

        /// <summary>화면 세로의 절반(유닛)을 바꾼다.</summary>
        public void Zoom(float orthographicSize)
        {
            _camera.orthographicSize = orthographicSize;
        }

        /// <summary>한 번 그려 픽셀을 읽는다 (왼쪽 아래가 0, 0).</summary>
        public Color32[] Render()
        {
            _camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _target;
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            Color32[] pixels = texture.GetPixels32();
            Object.Destroy(texture);
            return pixels;
        }

        /// <summary>한 번 그려 PNG 로 쓴다.</summary>
        public void Save(string path)
        {
            Color32[] pixels = Render();
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        /// <summary>그 월드 좌표가 찍히는 픽셀의 색.</summary>
        public Color32 At(Color32[] pixels, Vector2 world)
        {
            Vector2Int pixel = ToPixel(world);
            return pixels[pixel.y * Width + pixel.x];
        }

        /// <summary>그 월드 좌표가 찍히는 픽셀.</summary>
        public Vector2Int ToPixel(Vector2 world)
        {
            float unitsPerPixel = _camera.orthographicSize * 2f / Height;
            Vector3 center = _camera.transform.position;
            int x = Mathf.FloorToInt((world.x - center.x) / unitsPerPixel + Width * 0.5f);
            int y = Mathf.FloorToInt((world.y - center.y) / unitsPerPixel + Height * 0.5f);
            return new Vector2Int(x, y);
        }

        /// <summary>그 픽셀의 가운데의 월드 좌표.</summary>
        public Vector2 ToWorld(int x, int y)
        {
            float unitsPerPixel = _camera.orthographicSize * 2f / Height;
            Vector3 center = _camera.transform.position;
            return new Vector2(center.x + (x + 0.5f - Width * 0.5f) * unitsPerPixel, center.y + (y + 0.5f - Height * 0.5f) * unitsPerPixel);
        }

        /// <summary>한 색으로 칠한 width×height 픽셀의 스프라이트. pivot 은 0..1 이다.</summary>
        public Sprite SolidSprite(int width, int height, Color32 color, Vector2 pivot, float pixelsPerUnit)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            _owned.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            _owned.Add(sprite);
            return sprite;
        }

        /// <summary>이 도구가 파괴할 오브젝트로 등록한다.</summary>
        public T Own<T>(T owned) where T : Object
        {
            _owned.Add(owned);
            return owned;
        }

        public void Dispose()
        {
            _camera.targetTexture = null;
            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                if (_owned[i] != null)
                {
                    Object.Destroy(_owned[i]);
                }
            }

            _owned.Clear();
        }
    }
}
