using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CatGames.UI.Tests
{
    /// <summary>설정 창의 줄: 음량 줄은 단추로 한 칸씩 바뀌고 끝에서 멈추며, 켜고 끄는 줄은 누를 때마다 바뀐다. 보이기만 할 때는 알리지 않는다.</summary>
    public sealed class SettingRowTests
    {
        private const int Steps = 5;
        private const float Tolerance = 0.0001f;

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
            _less = Child("Less").AddComponent<Button>();
            _more = Child("More").AddComponent<Button>();
            _pips = new Image[Steps];
            for (int i = 0; i < Steps; i++) _pips[i] = Child("Pip" + i).AddComponent<Image>();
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
