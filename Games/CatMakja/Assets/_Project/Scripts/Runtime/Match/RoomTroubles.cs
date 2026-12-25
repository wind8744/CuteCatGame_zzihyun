using CatGames.CatMakja.Net;
using CatGames.Net;

namespace CatGames.CatMakja.Match
{
    /// <summary>서비스와 방이 말한 까닭을 사람이 읽을 까닭 (RoomTrouble) 으로 옮기고, 까닭마다의 다음 행동을 정한다.</summary>
    public static class RoomTroubles
    {
        /// <summary>방 서비스가 닫은 까닭. isHost 는 내가 만든 방인가, wasOpen 은 방이 한 번 열렸던가.</summary>
        public static RoomTrouble Of(RoomFailure failure, bool isHost, bool wasOpen)
        {
            switch (failure)
            {
                case RoomFailure.BadCode:
                    return RoomTrouble.BadCode;
                case RoomFailure.RoomFull:
                    return RoomTrouble.RoomFull;
                case RoomFailure.NoConnection:
                    return RoomTrouble.NoConnection;
                case RoomFailure.TimedOut:
                    return RoomTrouble.TimedOut;
                case RoomFailure.Refused:
                    return RoomTrouble.Refused;
                case RoomFailure.VersionMismatch:
                    return RoomTrouble.UpdateBoth;
                case RoomFailure.Lost:
                    if (isHost) return RoomTrouble.RoomDied;
                    return wasOpen ? RoomTrouble.Lost : RoomTrouble.NoConnection;
                default:
                    return RoomTrouble.Broken;
            }
        }

        /// <summary>방이 닫힌 까닭. 버전이 다르면 두 빌드 번호를 견줘 어느 쪽이 업데이트할지 가른다 (모르면 둘 다).</summary>
        public static RoomTrouble Of(RoomEnd end, int myBuild, int hostBuild)
        {
            switch (end)
            {
                case RoomEnd.HostLeft:
                    return RoomTrouble.HostLeft;
                case RoomEnd.HostSilent:
                    return RoomTrouble.HostSilent;
                case RoomEnd.NoAnswer:
                    return RoomTrouble.TimedOut;
                case RoomEnd.Version:
                    if (hostBuild > myBuild) return RoomTrouble.UpdateMine;
                    return hostBuild < myBuild ? RoomTrouble.UpdateHost : RoomTrouble.UpdateBoth;
                case RoomEnd.DeviceClass:
                    return RoomTrouble.DeviceClass;
                case RoomEnd.RoomFull:
                    return RoomTrouble.RoomFull;
                case RoomEnd.MatchRunning:
                    return RoomTrouble.MatchRunning;
                case RoomEnd.Dropped:
                    return RoomTrouble.Dropped;
                case RoomEnd.SlowLoad:
                    return RoomTrouble.SlowLoad;
                default:
                    return RoomTrouble.Broken;
            }
        }

        /// <summary>그 탈 뒤에 권하는 행동.</summary>
        public static TroubleNext NextOf(RoomTrouble trouble)
        {
            switch (trouble)
            {
                case RoomTrouble.BadCode:
                case RoomTrouble.RoomFull:
                    return TroubleNext.EditCode;
                case RoomTrouble.NoConnection:
                case RoomTrouble.TimedOut:
                case RoomTrouble.MatchRunning:
                case RoomTrouble.Dropped:
                case RoomTrouble.SlowLoad:
                case RoomTrouble.Lost:
                    return TroubleNext.Retry;
                case RoomTrouble.HostLeft:
                case RoomTrouble.HostSilent:
                case RoomTrouble.RoomDied:
                    return TroubleNext.Create;
                default:
                    return TroubleNext.None;
            }
        }
    }
}
