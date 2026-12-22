using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatGames.UI.Tests
{
    /// <summary>설정 창의 줄: 음량 줄은 단추로 한 칸씩, 칸을 누르거나 끌어 곧바로 바뀌고 끝에서 멈추며, 켜고 끄는 줄은 누를 때마다 바뀐다. 보이기만 할 때는 알리지 않는다.</summary>
    public sealed class SettingRowTests
    {
        private const int Steps = 5;
        private const float Tolerance = 0.0001f;
        private const float Pitch = 36f;

        private readonly List<float> _volumes = new List<float>();
        private readonly List<bool> _toggles = new List<bool>();
        private GameObject _root;
        private SettingVolume _volume;
        private SettingToggle _toggle;
        private Button _less;
        private Button _more;
        private Image[] _pips;
        private RectTransform _knob;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Rows", typeof(RectTransform));
            _root.SetActive(false);
            _less = EndButton("Less");
            _more = EndButton("More");
            _pips = new Image[Steps];
            for (int i = 0; i < Steps; i++)
            {
                _pips[i] = Child("Pip" + i).AddComponent<Image>();
                _pips[i].rectTransform.localPosition = new Vector3((i - (Steps - 1) * 0.5f) * Pitch, 0f, 0f);
            }

            _volume = Child("Volume").AddComponent<SettingVolume>();
            Set(_volume, "_lessButton", _less);
            Set(_volume, "_moreButton", _more);
            Set(_volume, "_pips", _pips);
            _volume.Changed += _volumes.Add;

            _knob = (RectTransform)Child("Knob").transform;
            _toggle = Child("Toggle").AddComponent<SettingToggle>();
            Set(_toggle, "_track", Child("Track").AddComponent<Image>());
            Set(_toggle, "_knob", _knob);
            _toggle.Changed += _toggles.Add;
            _root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            _volumes.Clear();
            _toggles.Clear();
        }

        [Test]
        public void Volume_Pressed_MovesOneStepAndTellsOnce()
        {
            _volume.Show(0.4f);
            Assert.IsEmpty(_volumes, "보이기만 할 때는 알리지 않는다");
            Assert.AreEqual(2, LitPips());

            _more.onClick.Invoke();
            Assert.AreEqual(3, LitPips());
            _less.onClick.Invoke();
            _less.onClick.Invoke();
            Assert.AreEqual(1, LitPips());
            Assert.That(_volumes, Is.EqualTo(new[] { 0.6f, 0.4f, 0.2f }).Within(Tolerance));
        }

        [Test]
        public void Volume_AtTheEnds_StaysAndSaysNothing()
        {
            _volume.Show(1f);
            _more.onClick.Invoke();
            Assert.AreEqual(Steps, LitPips());
            _volume.Show(0f);
            _less.onClick.Invoke();
            Assert.AreEqual(0, LitPips());

            Assert.IsEmpty(_volumes);
        }

        [Test]
        public void Volume_AtAnEnd_TurnsThatButtonOffAndFadesIt()
        {
            _volume.Show(1f);
            Assert.IsFalse(_more.interactable);
            Assert.IsTrue(_less.interactable);
            Assert.Less(_more.targetGraphic.color.a, 0.5f, "꺼진 그림이 따로 없는 단추도 꺼진 것이 보인다");

            _less.onClick.Invoke();
            Assert.IsTrue(_more.interactable);
            Assert.AreEqual(1f, _more.targetGraphic.color.a, Tolerance);

            _volume.Show(0f);
            Assert.IsFalse(_less.interactable);
            Assert.IsTrue(_more.interactable);
        }

        [Test]
        public void Volume_PipPressed_LightsUpToThatPipAndNeverMutes()
        {
            _volume.Show(1f);
            Press(PipX(2));
            Assert.AreEqual(3, LitPips());

            // 첫 칸을 두 번 눌러도, 그 칸의 왼쪽 끝을 눌러도 한 칸이다
            Press(PipX(0));
            Press(PipX(0));
            Press(PipX(0) - Pitch * 0.5f - 1f);
            Assert.AreEqual(1, LitPips());
            Assert.That(_volumes, Is.EqualTo(new[] { 0.6f, 0.2f }).Within(Tolerance), "바뀐 때에만 알린다");
        }

        [Test]
        public void Volume_Dragged_FollowsTheFingerDownToZeroAndPastTheTop()
        {
            _volume.Show(0.4f);
            PointerEventData finger = Down(PipX(1), 0);
            Move(finger, PipX(3));
            Move(finger, PipX(3) + 2f);
            Move(finger, PipX(4) + Pitch * 5f);
            Move(finger, PipX(0) - Pitch * 1.5f);
            Assert.AreEqual(0, LitPips());
            Assert.That(_volumes, Is.EqualTo(new[] { 0.8f, 1f, 0f }).Within(Tolerance));

            // 다른 손가락은 끼어들지 못하고, 뗀 손가락은 더 끌지 못한다
            PointerEventData other = Down(PipX(4), 1);
            Move(other, PipX(4));
            Assert.AreEqual(0, LitPips());
            Up(finger);
            Move(finger, PipX(2));
            Assert.AreEqual(0, LitPips());
        }

        [Test]
        public void Volume_PressThatSlips_KeepsItsPip()
        {
            _volume.Show(1f);
            PointerEventData finger = Down(PipX(0), 0);
            Move(finger, PipX(0) - Pitch * 0.9f);
            Assert.AreEqual(1, LitPips(), "첫 칸을 누르다 밀린 엄지가 소리를 껐다");
            Up(finger);

            // 칸의 경계에서 떨어도 단계가 오가지 않는다
            finger = Down(PipX(2) + Pitch * 0.45f, 0);
            Move(finger, PipX(2) + Pitch * 0.7f);
            Move(finger, PipX(2) + Pitch * 0.4f);
            Assert.AreEqual(3, LitPips());
            Move(finger, PipX(3));
            Move(finger, PipX(2) + Pitch * 0.4f);
            Assert.AreEqual(4, LitPips());
            Up(finger);
            Assert.That(_volumes, Is.EqualTo(new[] { 0.2f, 0.6f, 0.8f }).Within(Tolerance));
        }

        [TestCase("OnApplicationFocus", false)]
        [TestCase("OnApplicationPause", true)]
        public void Volume_AppInterrupted_TheNextFingerPicks(string message, bool value)
        {
            _volume.Show(0.4f);
            Down(PipX(1), 0);
            typeof(PipTouchArea).GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Area(), new object[] { value });
            Down(PipX(3), 1);
            Assert.AreEqual(4, LitPips(), "놓지 못한 손가락이 다음 누름을 막는다");
        }

        [Test]
        public void Volume_WhenDisabled_DoesNotListen()
        {
            _volume.Show(0.4f);
            _volume.enabled = false;
            _more.onClick.Invoke();
            Assert.IsEmpty(_volumes);

            _volume.enabled = true;
            _more.onClick.Invoke();
            Assert.AreEqual(1, _volumes.Count, "다시 켜도 한 번만 듣는다");
        }

        [Test]
        public void Toggle_Pressed_FlipsAndMovesTheKnob()
        {
            _toggle.Show(true);
            float on = _knob.anchoredPosition.x;
            Assert.IsTrue(_toggle.IsOn);
            Assert.IsEmpty(_toggles, "보이기만 할 때는 알리지 않는다");

            _toggle.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(_toggle.IsOn);
            Assert.AreEqual(-on, _knob.anchoredPosition.x, Tolerance);
            _toggle.GetComponent<Button>().onClick.Invoke();
            Assert.That(_toggles, Is.EqualTo(new[] { false, true }));
        }

        private static float PipX(int index)
        {
            return (index - (Steps - 1) * 0.5f) * Pitch;
        }

        private void Press(float x)
        {
            Up(Down(x, 0));
        }

        private PointerEventData Down(float x, int pointerId)
        {
            var data = new PointerEventData(null) { pointerId = pointerId, position = new Vector2(x, 0f) };
            Area().OnPointerDown(data);
            return data;
        }

        private void Move(PointerEventData data, float x)
        {
            data.position = new Vector2(x, 0f);
            Area().OnDrag(data);
        }

        private void Up(PointerEventData data)
        {
            Area().OnPointerUp(data);
        }

        private PipTouchArea Area()
        {
            return _root.GetComponentInChildren<PipTouchArea>();
        }

        // 켠 칸은 키로도 보인다
        private int LitPips()
        {
            int count = 0;
            foreach (Image pip in _pips)
            {
                if (pip.rectTransform.localScale.y >= 1f) count++;
            }

            return count;
        }

        private Button EndButton(string name)
        {
            Button button = Child(name).AddComponent<Button>();
            button.targetGraphic = button.gameObject.AddComponent<Image>();
            button.transition = Selectable.Transition.None;
            return button;
        }

        private GameObject Child(string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(_root.transform, false);
            return child;
        }

        private static void Set(Component target, string field, object value)
        {
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
