using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatPool.Audio
{
    /// <summary>옆 당구대의 진동 (TableHaptics 와 같은 짜임): 띠 한 칸마다와 당점이 가운데에 붙을 때 짧게, 점수에 중간, 앞발과 세는 쿠션에 가볍게. 설정을 끄면 없다.</summary>
    public sealed class CaromHaptics : MonoBehaviour
    {
        private const float LeastGap = 0.04f;

        [SerializeField] private CaromScene _table;

        private PacedHaptics _haptics;
        private int _cell;

        private void Start()
        {
            _haptics = new PacedHaptics(Services.Get<IHaptics>(), Services.Get<DeviceSettings>(), LeastGap);
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
            _table.TipCentred += OnTipCentred;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
            _table.TipCentred -= OnTipCentred;
        }

        private void LateUpdate()
        {
            int cell = _table.PullCell;
            if (cell != _cell && _table.Hand.IsPulling) Play(HapticKind.Light);
            _cell = cell;
        }

        private void OnHappened(CaromMoment moment)
        {
            if (moment.Kind == CaromMomentKind.Scored) Play(HapticKind.Medium);
            else if (moment.Kind == CaromMomentKind.Pawed || moment.Kind == CaromMomentKind.CushionCounted) Play(HapticKind.Light);
        }

        private void OnTipCentred() => Play(HapticKind.Light);

        private void Play(HapticKind kind) => _haptics?.Play(kind, Time.realtimeSinceStartupAsDouble);
    }
}
