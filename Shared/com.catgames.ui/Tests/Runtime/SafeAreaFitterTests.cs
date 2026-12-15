using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.UI.Tests
{
    /// <summary>SafeAreaFitter 가 앵커마다 여백을 옮기고, 다시 맞춰도 쌓이지 않는지 본다. 오버레이 캔버스(배율 1)에 노치 기기의 값을 넣는다.</summary>
    public sealed class SafeAreaFitterTests
    {
        private const float Left = 40f;
        private const float Bottom = 30f;
        private const float Right = 10f;
        private const float Top = 60f;
        private const float Tolerance = 0.001f;

        private GameObject _canvasObject;
        private SafeAreaFitter _fitter;
        private RectTransform _bottomLeft;
        private RectTransform _center;
        private RectTransform _topRight;

        [SetUp]
        public void SetUp()
        {
            _canvasObject = new GameObject("SafeAreaCanvas", typeof(RectTransform));
            _canvasObject.SetActive(false);
            var canvas = _canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _bottomLeft = CreateTarget("BottomLeft", Vector2.zero);
            _center = CreateTarget("Center", new Vector2(0.5f, 0.5f));
            _topRight = CreateTarget("TopRight", Vector2.one);
            _fitter = _canvasObject.AddComponent<SafeAreaFitter>();
            _fitter.SetTargets(new[] { _bottomLeft, _center, _topRight });
            _canvasObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_canvasObject);
        }

        [UnityTest]
        public IEnumerator Apply_WithNotch_MovesEachAnchorByItsInsets()
        {
            yield return null;

            _fitter.Apply(NotchSafeArea());

            AssertOffset(new Vector2(Left, Bottom), _bottomLeft, "왼쪽 아래에 붙은 것은 왼쪽·아래 여백만큼");
            AssertOffset(new Vector2((Left - Right) * 0.5f, (Bottom - Top) * 0.5f), _center, "가운데는 두 여백의 차의 반만큼");
            AssertOffset(new Vector2(-Right, -Top), _topRight, "오른쪽 위에 붙은 것은 오른쪽·위 여백만큼");
            Assert.AreEqual(new Vector4(Left, Bottom, Right, Top), _fitter.AppliedInsets);
        }

        [UnityTest]
        public IEnumerator Apply_Twice_DoesNotStackInsets()
        {
            yield return null;

            _fitter.Apply(NotchSafeArea());
            _fitter.Apply(NotchSafeArea());

            AssertOffset(new Vector2(Left, Bottom), _bottomLeft, "두 번 맞춰도 한 번 옮긴 자리다");
        }

        [UnityTest]
        public IEnumerator Rebase_MovesBaseAndReappliesLastSafeArea()
        {
            yield return null;
            _fitter.Apply(NotchSafeArea());
            var moved = new Vector2(100f, 0f);

            _fitter.Rebase(() =>
            {
                _bottomLeft.offsetMin += moved;
                _bottomLeft.offsetMax += moved;
            });

            AssertOffset(moved + new Vector2(Left, Bottom), _bottomLeft, "새 자리에서 같은 여백만큼 옮긴다");
        }

        [UnityTest]
        public IEnumerator SetTargets_AfterApply_FitsNewTargetsAtOnce()
        {
            yield return null;
            _fitter.Apply(NotchSafeArea());
            RectTransform added = CreateTarget("Added", Vector2.zero);

            _fitter.SetTargets(new[] { added });

            AssertOffset(new Vector2(Left, Bottom), added, "받은 자리에서 곧바로 맞춘다");
        }

        private static Rect NotchSafeArea()
        {
            return new Rect(Left, Bottom, Screen.width - Left - Right, Screen.height - Bottom - Top);
        }

        private static void AssertOffset(Vector2 expected, RectTransform target, string message)
        {
            Assert.AreEqual(expected.x, target.offsetMin.x, Tolerance, message + " (x)");
            Assert.AreEqual(expected.y, target.offsetMin.y, Tolerance, message + " (y)");
        }

        // 크기 0 의 상자를 앵커 한 점에 둔다. 처음 자리(offset)는 0 이다.
        private RectTransform CreateTarget(string name, Vector2 anchor)
        {
            var target = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            target.SetParent(_canvasObject.transform, false);
            target.anchorMin = anchor;
            target.anchorMax = anchor;
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
            return target;
        }
    }
}
