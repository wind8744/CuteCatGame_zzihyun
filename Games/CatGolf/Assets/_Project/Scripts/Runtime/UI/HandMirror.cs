using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Settings;

namespace CatGames.CatGolf.UI
{
    /// <summary>왼손 설정이면 정해진 단추들의 자리를 좌우로 뒤집는다. 설정을 바꾸면 그 프레임에 옮긴다.</summary>
    public sealed class HandMirror : MonoBehaviour
    {
        [SerializeField] private RectTransform[] _targets = Array.Empty<RectTransform>();

        private DeviceSettings _settings;
        private bool _isMirrored;

        private void Start()
        {
            _settings = Services.Get<DeviceSettings>();
            Follow();
        }

        private void Update()
        {
            Follow();
        }

        private void Follow()
        {
            if (_settings.IsLeftHanded == _isMirrored) return;
            _isMirrored = _settings.IsLeftHanded;
            foreach (RectTransform target in _targets) HoleHud.Mirror(target);
        }
    }
}
