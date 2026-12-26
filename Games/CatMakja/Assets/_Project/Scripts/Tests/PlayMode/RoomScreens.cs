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
        public const string ModeButton = RoomCard + "/Mode";
        public const string ModeTitle = ModeButton + "/Title";
        public const string ModeHint = ModeButton + "/Hint";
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
        public const string FoldRetry = FoldCard + "/RetryButton";
        public const string OnlineMenuCard = "UI_Pause/OnlineMenu/Card";
        public const string MenuNote = OnlineMenuCard + "/Note";
        public const string MenuTeamNote = OnlineMenuCard + "/TeamNote";
        public const string ResultDifference = "UI_Result/Content/Card/Difference";
        public const string HungNote = "UI_Result/Content/Card/NewsPlace/HungNote";
        public const string Hud = "UI_Hud";

        // 사람 여럿의 경기 (M2 S7b)
        public const string LineupCardPath = "UI_Cards/Lineup/Card";
        public const string LineupSeries = LineupCardPath + "/Series";
        public const string LineupTurns = LineupCardPath + "/Turns";
        public const string LineupUs = LineupCardPath + "/Us";
        public const string LineupThem = LineupCardPath + "/Them";
        public const string AllyItem = LineupUs + "/AllyItem";
        public const string PickRivalChip = LineupCardPath + "/OnlinePick/Rival";
        public const string SwapCard = "UI_Cards/Swap/Card";
        public const string SwapRest = SwapCard + "/Rest";
        public const string SwapBlock = SwapCard + "/Block";
        public const string RestBadge = Hud + "/RestBadge";
        public const string RestNote = Hud + "/RestNote";
        public const string OnlineCanvas = "UI_Online";
        public const string EmoteRow = OnlineCanvas + "/Emotes";
        public const string MineBubble = OnlineCanvas + "/MineBubble";
        public const string TheirBubble = OnlineCanvas + "/TheirBubble";
        public const string CheerBubble = OnlineCanvas + "/CheerBubble";
        public const string ResultSeries = "UI_Result/Content/Card/Series";
        public const string SeriesOverPlate = "UI_Result/Content/Card/SeriesOver";
    }
}
