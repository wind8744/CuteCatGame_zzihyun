using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.UI.Tests
{
    /// <summary>단추의 소리: 누를 때마다 한 번, 꺼진 단추와 재생기가 없는 때에는 조용하다.</summary>
    public sealed class ButtonCueTests
    {
        private GameObject _root;
        private SoundPlayer _player;
        private SoundCueAsset _sound;
        private Button _button;
        private int _heard;

        [SetUp]
        public void SetUp()
        {
            Services.Clear();
            _player = SoundPlayer.Create(DeviceSettings.CreateVolatile());
            _player.Played += (cue, clip, volume, pitch) => _heard++;
            _heard = 0;
            _sound = ScriptableObject.CreateInstance<SoundCueAsset>();
            JsonUtility.FromJsonOverwrite("{\"_cue\":{\"_volume\":1,\"_maxVoices\":2,\"_minInterval\":0}}", _sound);
            typeof(SoundCue).GetField("_clips", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(_sound.Cue, new[] { AudioClip.Create("Tap", 441, 1, 44100, false) });
            _root = new GameObject("Button", typeof(RectTransform), typeof(Button));
            _root.AddComponent<ButtonCue>().Sound = _sound;
            _button = _root.GetComponent<Button>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_sound.Cue.GetClip(0));
            Object.DestroyImmediate(_sound);
            _player.Release();
            Services.Clear();
        }

        [Test]
        public void Click_WithAPlayer_SoundsOnce()
        {
            Services.Register(_player);
            _button.onClick.Invoke();

            Assert.AreEqual(1, _heard);
        }

        [Test]
        public void Click_AfterOffAndOn_StillSoundsOnce()
        {
            Services.Register(_player);
            _root.SetActive(false);
            _root.SetActive(true);
            _button.onClick.Invoke();

            Assert.AreEqual(1, _heard);
        }

        [Test]
        public void Click_WithoutAPlayerOrSound_IsSilent()
        {
            _button.onClick.Invoke();
            Services.Register(_player);
            _root.GetComponent<ButtonCue>().Sound = null;
            _button.onClick.Invoke();

            Assert.AreEqual(0, _heard);
        }
    }
}
