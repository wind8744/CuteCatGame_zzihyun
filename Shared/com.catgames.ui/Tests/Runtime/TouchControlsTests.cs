using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.UI.Tests
{
    /// <summary>화면의 스틱과 단추: 손가락 하나만 따라가고, 값이 가상 게임패드에 닿고, 놓아야 할 때 놓는지 본다. 포인터 이벤트를 직접 넘긴다.</summary>
    public sealed class TouchControlsTests
    {
        private const int Thumb = 1;
        private const int Other = 2;
        private const float Tolerance = 0.02f;

        private readonly List<InputDevice> _before = new List<InputDevice>();
        private GameObject _canvas;
        private TouchStick _stick;
        private TouchButton _button;
        private RectTransform _base;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editor;

        [SetUp]
        public void SetUp()
        {
            // 배치 모드에는 포커스를 가진 창이 없다
            _background = InputSystem.settings.backgroundBehavior;
            _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _before.AddRange(InputSystem.devices);

            _canvas = new GameObject("TouchCanvas", typeof(RectTransform), typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.SetActive(false);
            RectTransform zone = Rect("Zone", _canvas.transform, new Vector2(1000f, 1000f));
            zone.gameObject.AddComponent<Image>();
            _base = Rect("Base", zone, new Vector2(300f, 300f));
            RectTransform knob = Rect("Knob", zone, new Vector2(100f, 100f));
            _stick = zone.gameObject.AddComponent<TouchStick>();
            Set(_stick, "_base", _base);
            Set(_stick, "_knob", knob);
            _button = Rect("Button", _canvas.transform, new Vector2(100f, 100f)).gameObject.AddComponent<TouchButton>();
            _canvas.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas);
            for (int i = InputSystem.devices.Count - 1; i >= 0; i--)
            {
                if (!_before.Contains(InputSystem.devices[i])) InputSystem.RemoveDevice(InputSystem.devices[i]);
            }

            _before.Clear();
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
        }

        [UnityTest]
        public IEnumerator Stick_TouchedAnywhereThenDragged_SendsTiltFromThatPoint()
        {
            yield return null;
            Assert.IsFalse(_base.gameObject.activeSelf, "대기 전에는 보이지 않는다");

            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            yield return Settle();
            Assert.IsTrue(_base.gameObject.activeSelf);
            Assert.AreEqual(Vector2.zero, Gamepad.current.leftStick.ReadValue(), "댄 자리가 중심이다");

            _stick.OnDrag(At(Thumb, 400f, 450f));
            yield return Settle();
            Vector2 up = Gamepad.current.leftStick.ReadValue();
            Assert.AreEqual(1f, up.y, Tolerance, "반지름만큼 끌면 끝까지다");
            Assert.AreEqual(_stick.Value.y, up.y, Tolerance, "읽는 쪽이 스틱의 값을 그대로 받는다");

            _stick.OnPointerUp(At(Thumb, 400f, 450f));
            yield return Settle();
            Assert.AreEqual(Vector2.zero, Gamepad.current.leftStick.ReadValue());
            Assert.IsFalse(_base.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Stick_Tapped_OnlyWhenLiftedWithoutTilting()
        {
            yield return null;
            int taps = 0;
            _stick.Tapped += () => taps++;

            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnPointerUp(At(Other, 400f, 300f));
            Assert.AreEqual(0, taps, "다른 손가락을 뗀 것은 아니다");
            _stick.OnPointerUp(At(Thumb, 400f, 300f));
            Assert.AreEqual(1, taps);

            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnDrag(At(Thumb, 400f, 450f));
            _stick.OnDrag(At(Thumb, 400f, 300f));
            _stick.OnPointerUp(At(Thumb, 400f, 300f));
            Assert.AreEqual(1, taps, "기울였다 돌아온 것은 톡 누른 것이 아니다");

            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.SetLocked(true);
            _stick.OnPointerUp(At(Thumb, 400f, 300f));
            Assert.AreEqual(1, taps, "잠겨서 놓은 것도 아니다");
        }

        [UnityTest]
        public IEnumerator Stick_DraggedFarThenBack_TurnsAtOnce()
        {
            yield return null;
            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnDrag(At(Thumb, 400f, 900f));
            _stick.OnDrag(At(Thumb, 400f, 700f));

            Assert.Less(_stick.Value.y, 0f, "중심이 따라와, 되돌리면 바로 반대로 기운다");
        }

        [UnityTest]
        public IEnumerator Stick_FingerHeldFromBefore_TiltsFromWhereItFirstTouched()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            yield return null;
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = Thumb, phase = TouchPhase.Began, position = new Vector2(400f, 300f) });
            yield return null;
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = Thumb, phase = TouchPhase.Moved, position = new Vector2(400f, 420f) });
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = Other, phase = TouchPhase.Began, position = new Vector2(1600f, 300f) });
            yield return null;
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = Other, phase = TouchPhase.Moved, position = new Vector2(500f, 300f) });
            yield return null;

            // 새 씬의 UI 는 끌린 자리에서 닿았다고 알린다
            _stick.OnPointerDown(Held(screen, Thumb, 400f, 420f));
            Assert.Greater(_stick.Value.y, 0.5f, "끌고 있던 만큼 기운 채로 시작한다");
            Assert.AreEqual(0f, _stick.Value.x, Tolerance);
            _stick.OnPointerUp(Held(screen, Thumb, 400f, 420f));

            _stick.OnPointerDown(Held(screen, Other, 500f, 300f));
            Assert.AreEqual(Vector2.zero, _stick.Value, "구역 밖에서 온 손가락은 지금 자리가 중심이다");
        }

        [UnityTest]
        public IEnumerator Stick_RadiusUntouched_IsTheSceneValue()
        {
            yield return null;
            Assert.AreEqual(150f, _stick.Radius, "부르지 않으면 씬에 적힌 값 그대로다");
            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnDrag(At(Thumb, 400f, 375f));
            Assert.Less(_stick.Value.y, 0.6f, "반지름의 절반은 끝이 아니다");
        }

        [UnityTest]
        public IEnumerator Stick_RadiusHalved_ReachesFullTiltAtHalfTheTravel()
        {
            yield return null;
            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnDrag(At(Thumb, 400f, 375f));
            Assert.IsTrue(_stick.IsHeld);

            _stick.SetRadius(75f);
            Assert.AreEqual(75f, _stick.Radius);
            Assert.IsFalse(_stick.IsHeld, "쥐고 있던 손가락은 놓는다");
            Assert.AreEqual(Vector2.zero, _stick.Value);

            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnDrag(At(Thumb, 400f, 375f));
            Assert.AreEqual(1f, _stick.Value.y, Tolerance, "줄인 반지름만큼 끌면 끝까지다");

            _stick.SetRadius(75f);
            Assert.IsTrue(_stick.IsHeld, "같은 값이면 아무 일도 없다");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _stick.SetRadius(0f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _stick.SetRadius(float.NaN));
        }

        [UnityTest]
        public IEnumerator Stick_SecondFinger_IsIgnoredAndLockReleases()
        {
            yield return null;
            _stick.OnPointerDown(At(Thumb, 400f, 300f));
            _stick.OnDrag(At(Thumb, 500f, 300f));
            Vector2 held = _stick.Value;

            _stick.OnPointerDown(At(Other, 100f, 100f));
            _stick.OnDrag(At(Other, 100f, 400f));
            _stick.OnPointerUp(At(Other, 100f, 400f));
            Assert.AreEqual(held, _stick.Value);

            _stick.SetLocked(true);
            Assert.IsFalse(_stick.IsHeld);
            Assert.AreEqual(Vector2.zero, _stick.Value);
            _stick.OnPointerDown(At(Other, 100f, 100f));
            Assert.IsFalse(_stick.IsHeld, "잠긴 동안 받지 않는다");
            _stick.SetLocked(false);
            _stick.OnPointerDown(At(Other, 100f, 100f));
            Assert.IsTrue(_stick.IsHeld);
        }

        [UnityTest]
        public IEnumerator Button_Pressed_TellsAtOnceAndHoldsGamepadUntilReleased()
        {
            yield return null;
            int pressed = 0;
            _button.Pressed += () => pressed++;

            _button.OnPointerDown(At(Thumb, 10f, 10f));
            Assert.AreEqual(1, pressed, "닿은 그 자리에서 알린다");
            _button.OnPointerDown(At(Other, 10f, 10f));
            Assert.AreEqual(1, pressed);
            yield return Settle();
            Assert.IsTrue(Gamepad.current.buttonSouth.isPressed);

            _button.OnPointerUp(At(Other, 10f, 10f));
            Assert.IsTrue(_button.IsPressed, "다른 손가락이 떼도 눌린 채다");
            _button.ReleaseHeld();
            yield return Settle();
            Assert.IsFalse(Gamepad.current.buttonSouth.isPressed);
        }

        [Test]
        public void Shape_InsideDeadZone_IsZeroAndGrowsFromItsEdge()
        {
            Assert.AreEqual(Vector2.zero, TouchStickShape.Shape(new Vector2(9f, 0f), 100f, 0.1f));
            Assert.AreEqual(0.5f, TouchStickShape.Shape(new Vector2(55f, 0f), 100f, 0.1f).x, 0.001f);
            Assert.AreEqual(1f, TouchStickShape.Shape(new Vector2(0f, 250f), 100f, 0.1f).y, 0.001f);
        }

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        private static PointerEventData At(int id, float x, float y)
        {
            return new PointerEventData(null) { pointerId = id, position = new Vector2(x, y) };
        }

        private static PointerEventData Held(Touchscreen screen, int id, float x, float y)
        {
            return new ExtendedPointerEventData(null) { pointerId = id, touchId = id, device = screen, position = new Vector2(x, y) };
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = size;
            return rect;
        }

        // 게임은 빌더가 직렬화 필드로 넣는다
        private static void Set(object target, string field, object value)
        {
            target.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
