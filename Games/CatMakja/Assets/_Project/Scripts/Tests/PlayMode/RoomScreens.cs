namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>친구와 온라인의 화면에서 시험이 누르고 읽는 것들의 자리 (M2 S6b). 빌더 (OnlinePageBuilder, RoomPageBuilder, CardBuilder) 가 붙인 이름이다.</summary>
    internal static class RoomScreens
    {
        private const string ResultButtons = "UI_Result/Content/Card/Buttons";

        public const string OnlineButton = "UI_Title/Menu/OnlineButton";
        public const string DoorCanvas = "UI_OnlineDoor";
        public const string DoorCard = DoorCanvas + "/Card";
        public const string IntroView = DoorCard + "/Intro";
        public const string IntroOk = IntroView + "/OkButton";
        public const string DoorView = DoorCard + "/Door";
        public const string CreateButton = DoorView + "/CreateButton";
        public const string JoinButton = DoorView + "/JoinButton";
        public const string DoorBack = DoorView + "/BackButton";
        public const string CodeView = DoorCard + "/Code";
        public const string CodeInput = CodeView + "/CodeInput";
        public const string CodeHint = CodeView + "/Hint";
        public const string PasteButton = CodeView + "/PasteButton";
        public const string EnterButton = CodeView + "/EnterButton";
        public const string CodeBack = CodeView + "/BackButton";
        public const string WaitView = DoorCard + "/Wait";
        public const string WaitLine = WaitView + "/Line";
        public const string CancelButton = WaitView + "/CancelButton";
        public const string TroubleView = DoorCard + "/Trouble";
        public const string TroubleLine = TroubleView + "/Line";
        public const string TroubleNextButton = TroubleView + "/NextButton";
        public const string TroubleBack = TroubleView + "/BackButton";
        public const string RoomCanvas = "UI_Room";
        public const string RoomCard = RoomCanvas + "/Card";
        public const string RoomCode = RoomCard + "/Code/Number";
        public const string CopyButton = RoomCard + "/Code/CopyButton";
        public const string ShareButton = RoomCard + "/Code/ShareButton";
        public const string HostNote = RoomCard + "/HostNote";
        public const string SeatMine = RoomCard + "/SeatMine";
        public const string SeatMate = RoomCard + "/SeatMate";
        public const string SeatRival = RoomCard + "/SeatRival";
        public const string SeatRivalMate = RoomCard + "/SeatRivalMate";
        public const string CourseButton = RoomCard + "/Course";
        public const string MoveButton = RoomCard + "/MoveButton";
        public const string StatusLine = RoomCard + "/Status";
        public const string MainButton = RoomCard + "/MainButton";
        public const string RoomLeave = RoomCard + "/LeaveButton";
        public const string QuitButton = ResultButtons + "/QuitButton";
        public const string ResultNoteLine = ResultButtons + "/OnlineNote";
        public const string HoldCard = "UI_Pause/Hold/Card";
        public const string HoldLeave = HoldCard + "/LeaveButton";
        public const string FoldCard = "UI_Pause/Fold/Card";
        public const string FoldLeave = FoldCard + "/LeaveButton";
        public const string Hud = "UI_Hud";
    }
}
