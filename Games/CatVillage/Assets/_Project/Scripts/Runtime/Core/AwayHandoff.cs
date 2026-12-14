using CatGames.Core.Save;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// Game 을 떠나 Title 로 갈 때 DayCycle 이 남기는 것 (M10d R5): 마지막으로 본 실제 시각과 아직 넘기지 않은 "그동안"의 날.
    /// 앱 수명 동안 Services 에 있고, 다시 연 Game 의 DayCycle 이 깨어날 때 한 번 읽고 내린다. 그 저장을 메모리에 든 SaveSystem 의 것일 때만 잇는다.
    /// 새 게임은 TitleScreen 이 저장을 비우며 함께 내린다. 파일에는 쓰지 않는다 (앱을 끄면 저장 시각부터 다시 센다).
    /// </summary>
    public sealed class AwayHandoff
    {
        private readonly SaveSystem _saves;

        /// <summary>saves 는 떠나는 Game 이 쓰던 SaveSystem, lastSeenUnix 는 마지막으로 본 시각 (UTC 유닉스 초), pendingDays 는 아직 넘기지 않은 날 수.</summary>
        public AwayHandoff(SaveSystem saves, long lastSeenUnix, int pendingDays)
        {
            _saves = saves;
            LastSeenUnix = lastSeenUnix;
            PendingDays = pendingDays;
        }

        /// <summary>떠날 때 마지막으로 본 시각 (UTC 유닉스 초).</summary>
        public long LastSeenUnix { get; }

        /// <summary>떠날 때 아직 넘기지 않은 날 수.</summary>
        public int PendingDays { get; }

        /// <summary>이것을 남긴 Game 이 쓰던 SaveSystem 이 saves 와 같은 객체면 true.</summary>
        public bool IsFor(SaveSystem saves)
        {
            return saves != null && ReferenceEquals(_saves, saves);
        }
    }
}
