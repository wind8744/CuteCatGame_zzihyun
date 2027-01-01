using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatPool.Audio
{
    /// <summary>당구대의 진동 (허브 §13): 세기의 띠 한 칸마다 짧게, 바로 넣으면 중간, 툭에 가볍게. 그 밖에는 없다. 설정을 끄면 없다.</summary>
    public sealed class TableHaptics : MonoBehaviour
    {
        private const float LeastGap = 0.04f;

        [SerializeField] private GameTable _table;

        private PacedHaptics _haptics;
        private int _cell;

        private void Start()
        {
            _haptics = new PacedHaptics(Services.Get<IHaptics>(), Services.Get<DeviceSettings>(), LeastGap);
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        private void LateUpdate()
        {
            int cell = _table.PullCell;
            if (cell != _cell && _table.Hand.IsPulling) Play(HapticKind.Light);
            _cell = cell;
        }

        private void OnHappened(PlayMoment moment)
        {
            if (moment.Kind == PlayMomentKind.Pocketed) Play(HapticKind.Medium);
            else if (moment.Kind == PlayMomentKind.Tapped) Play(HapticKind.Light);
        }

        private void Play(HapticKind kind) => _haptics?.Play(kind, Time.realtimeSinceStartupAsDouble);
    }
}
