using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 방 화면 (`UI_Room`, M2 S6b) 을 만든다. 위에서부터: 방 코드와 복사, 방장의 한 줄, 자리 넷 (내 편이 왼쪽), 지금의 모양 (S7b), 코스와 편 바꾸기,
    /// 지금의 한 줄, 큰 단추, 나가기.
    /// 칸 하나가 단추 하나다 (자유 대전과 같다): 누르면 다음 것으로 바뀐다. 새 그림은 없다.
    /// 코드 판의 복사 단추 왼쪽은 비워 둔다: 공유 단추 (S6c) 가 들어올 자리다.
    /// </summary>
    internal static class RoomPageBuilder
    {
        internal const string CanvasName = "UI_Room";

        private const float SideX = 229f;
        private const float CardHeight = 1700f;
        private const float TitleY = 767f;
        private const float CodeY = 615f;
        private const float NoteY = 493f;
        private const float TeamY = 435f;
        private const float UpperSeatY = 310f;
        private const float LowerSeatY = 110f;
        private const float ModeY = -78f;
        private const float ChoiceY = -240f;
        private const float StatusY = -373f;
        private const float MainY = -525f;
        private const float LeaveY = -708f;
        private const float FaceSize = 116f;

        // 코드 줄의 오른쪽: 공유, 복사. 공유 창이 없는 곳에서는 공유 단추가 없고 복사는 제자리다.
        private const float CopyX = 330f;
        private const float ShareX = 100f;
        private static readonly Vector2 CopySize = new Vector2(220f, CardBuilder.MinTouch);
        private static readonly Vector2 ShareSize = new Vector2(220f, CardBuilder.MinTouch);

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Vector2 SeatSize = new Vector2(440f, 190f);
        private static readonly Vector2 HalfSize = new Vector2(440f, CardBuilder.MinTouch);
        private static readonly Vector2 ModeSize = new Vector2(898f, CardBuilder.MinTouch);

        public static RoomPage Build(int order)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, order, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, CardHeight));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.RoomTitle, new Vector2(0f, TitleY), new Vector2(820f, 104f), CardBuilder.TitleFont * 0.8f, UiPalette.Ink);

            // 누르지 않는 판이라 색이 다르다. 코드는 방 서비스가 준 글자 그대로다 (표에서 오지 않는다).
            Image codePlate = SceneKit.CreateImage(root, "Code", CardBuilder.InnerPanel, Middle, new Vector2(0f, CodeY), new Vector2(898f, 170f));
            codePlate.color = UiPalette.Tray;
            CardBuilder.Label(codePlate.transform, "Caption", MakjaStrings.RoomCodeCaption, new Vector2(-230f, 46f), new Vector2(380f, 50f), 40f, UiPalette.SoftInk);
            TextMeshProUGUI code = SceneKit.AddNumber(
                SceneKit.CreateRect(codePlate.transform, "Number", Middle, new Vector2(-230f, -22f), new Vector2(400f, 96f)), 88f, UiPalette.Ink, TextAlignmentOptions.Center);
            code.characterSpacing = 10f;
            Button copy = SceneKit.CreateButton(
                codePlate.transform, "CopyButton", MakjaStrings.RoomCopy, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(CopyX, 0f), CopySize, CardBuilder.BodyFont, UiPalette.Ink);
            Button share = SceneKit.CreateButton(
                codePlate.transform, "ShareButton", MakjaStrings.RoomShare, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(ShareX, 0f), ShareSize, CardBuilder.BodyFont, UiPalette.Ink);
            TextMeshProUGUI hostNote = CardBuilder.Label(root, "HostNote", MakjaStrings.RoomHostNote, new Vector2(0f, NoteY), new Vector2(900f, 56f), CardBuilder.SmallFont, UiPalette.SoftInk);

            CardBuilder.Label(root, "Us", MakjaStrings.HudUs, new Vector2(-SideX, TeamY), new Vector2(400f, 50f), 40f, UiPalette.SoftInk);
            CardBuilder.Label(root, "Them", MakjaStrings.HudThem, new Vector2(SideX, TeamY), new Vector2(400f, 50f), 40f, UiPalette.SoftInk);
            var seats = new RoomSeat[]
            {
                Seat(root, "SeatMine", BalanceReport.Hero, new Vector2(-SideX, UpperSeatY), 0f),
                Seat(root, "SeatMate", BalanceReport.Kkami, new Vector2(-SideX, LowerSeatY), 0.3f),
                Seat(root, "SeatRival", BalanceReport.Nabi, new Vector2(SideX, UpperSeatY), 0.55f),
                Seat(root, "SeatRivalMate", BalanceReport.Mochi, new Vector2(SideX, LowerSeatY), 0.8f),
            };

            // 지금 시작하면 무엇으로 열리는가와 그 모양의 귀띔. 협동이면 귀띔의 자리가 AI 의 수준이고, 방장에게는 화살이 있어 눌러 바꾼다.
            string[] modes = MakjaStrings.RoomModeKeys();
            string[] modeHints = MakjaStrings.RoomModeHintKeys();
            Image modePlate = SceneKit.CreateImage(root, "Mode", CardBuilder.InnerPanel, Middle, new Vector2(0f, ModeY), ModeSize);
            Button mode = SceneKit.AddPlainButton(modePlate, SoundId.UiTap);
            TextMeshProUGUI modeTitle = CardBuilder.Label(modePlate.transform, "Title", modes[1], new Vector2(0f, 30f), new Vector2(760f, 70f), 52f, UiPalette.Ink);
            TextMeshProUGUI modeHint = CardBuilder.Label(modePlate.transform, "Hint", modeHints[1], new Vector2(0f, -36f), new Vector2(760f, 52f), 40f, UiPalette.SoftInk);
            Image modeArrow = Arrow(modePlate.transform, ModeSize.x);

            // 코스: 방장만 바꾼다. 손님에게는 화살이 없다.
            Image coursePlate = SceneKit.CreateImage(root, "Course", CardBuilder.InnerPanel, Middle, new Vector2(-SideX, ChoiceY), HalfSize);
            Button course = SceneKit.AddPlainButton(coursePlate, SoundId.UiTap);
            CardBuilder.Label(coursePlate.transform, "Caption", MakjaStrings.FreeCourse, new Vector2(0f, 42f), new Vector2(300f, 48f), 40f, UiPalette.SoftInk);
            TextMeshProUGUI courseName = CardBuilder.Label(
                coursePlate.transform, "Value", MakjaStrings.RoomAnyCourse, new Vector2(-30f, -22f), new Vector2(250f, 76f), 52f, UiPalette.Ink);
            TextMeshProUGUI courseNumber = SceneKit.AddNumber(
                SceneKit.CreateRect(coursePlate.transform, "Number", Middle, new Vector2(128f, -22f), new Vector2(70f, 76f)), 56f, UiPalette.Ink);
            Image courseArrow = Arrow(coursePlate.transform, HalfSize.x);
            Button move = SceneKit.CreateButton(
                root, "MoveButton", MakjaStrings.RoomMove, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(SideX, ChoiceY), HalfSize, CardBuilder.BodyFont, UiPalette.Ink);

            string[] blocks = MakjaStrings.RoomBlockKeys();
            TextMeshProUGUI status = CardBuilder.Label(root, "Status", blocks[4], new Vector2(0f, StatusY), new Vector2(880f, 104f), CardBuilder.SmallFont, UiPalette.SoftInk);
            status.textWrappingMode = TextWrappingModes.Normal;
            status.alignment = TextAlignmentOptions.Midline;
            Button main = SceneKit.CreateButton(
                root, "MainButton", MakjaStrings.RoomStart, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, MainY), new Vector2(640f, 176f), 76f, UiPalette.Ink);
            Button leave = SceneKit.CreateButton(
                root, "LeaveButton", MakjaStrings.PauseLeave, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, LeaveY), new Vector2(360f, CardBuilder.MinTouch), CardBuilder.BodyFont, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<RoomPage>();
            var page = new SerializedObject(component);
            SceneKit.SetObject(page, "_code", code);
            SceneKit.SetObject(page, "_copyButton", copy);
            SceneKit.SetObject(page, "_shareButton", share);
            SceneKit.SetObject(page, "_hostNote", Text(hostNote));
            SceneKit.SetObjects(page, "_seats", System.Array.ConvertAll(seats, seat => (Object)seat));
            SceneKit.SetObject(page, "_courseButton", course);
            SceneKit.SetObject(page, "_courseName", Text(courseName));
            SceneKit.SetObject(page, "_courseNumber", courseNumber);
            SceneKit.SetObject(page, "_courseArrow", courseArrow.gameObject);
            SceneKit.SetObject(page, "_seatButton", move);
            SceneKit.SetObject(page, "_seatGroup", move.gameObject.AddComponent<CanvasGroup>());
            SceneKit.SetObject(page, "_modeButton", mode);
            SceneKit.SetObject(page, "_modeTitle", Text(modeTitle));
            SceneKit.SetObject(page, "_modeHint", Text(modeHint));
            SceneKit.SetObject(page, "_modeArrow", modeArrow.gameObject);
            SceneKit.SetObject(page, "_status", Text(status));
            SceneKit.SetObject(page, "_mainButton", main);
            SceneKit.SetObject(page, "_mainGroup", main.gameObject.AddComponent<CanvasGroup>());
            SceneKit.SetObject(page, "_mainLabel", main.GetComponentInChildren<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_leaveButton", leave);
            SceneKit.SetKeys(
                page, ("_hostNoteKey", MakjaStrings.RoomHostNote), ("_guestNoteKey", MakjaStrings.RoomGuestNote), ("_catPrefix", MakjaStrings.CatPrefix),
                ("_mapPrefix", MakjaStrings.MapPrefix), ("_anyCourseKey", MakjaStrings.RoomAnyCourse), ("_hostTagKey", MakjaStrings.RoomTagHost),
                ("_readyTagKey", MakjaStrings.RoomTagReady), ("_pickingTagKey", MakjaStrings.RoomTagPicking), ("_aiTagKey", MakjaStrings.RoomTagAi),
                ("_startKey", MakjaStrings.RoomStart), ("_readyKey", MakjaStrings.RoomReady), ("_unreadyKey", MakjaStrings.RoomUnready),
                ("_pressReadyKey", MakjaStrings.RoomPressReady), ("_waitHostKey", MakjaStrings.RoomWaitHost), ("_openingKey", MakjaStrings.RoomOpening),
                ("_busyKey", MakjaStrings.RoomBusy), ("_choosingKey", MakjaStrings.RoomChoosing), ("_lockedKey", MakjaStrings.RoomLocked),
                ("_shareTextKey", MakjaStrings.RoomShareText),
                ("_normalLevelKey", MakjaStrings.RoomLevelNormal), ("_gentleLevelKey", MakjaStrings.RoomLevelGentle));
            SceneKit.SetStrings(page, "_modeKeys", modes);
            SceneKit.SetStrings(page, "_modeHintKeys", modeHints);
            SceneKit.SetStrings(page, "_blockKeys", blocks);
            SceneKit.SetStrings(page, "_noticeKeys", MakjaStrings.RoomNoticeKeys());
            page.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, main, leave, share, copy, seats[0].Button, seats[1].Button, seats[2].Button, seats[3].Button, mode, course, move, main, leave);

            RectTransform topper = CardBuilder.Topper(canvas, card, 150f);
            CardBuilder.Sparrows(topper, 250f, 0f);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        // 자리 하나: 얼굴, 이름, 한 줄 (방장, 준비, AI), 내 자리의 표시, 바꿀 수 있다는 화살
        private static RoomSeat Seat(Transform root, string name, string cat, Vector2 position, float breath)
        {
            Image plate = SceneKit.CreateImage(root, name, CardBuilder.InnerPanel, Middle, position, SeatSize);
            Button button = SceneKit.AddPlainButton(plate, SoundId.UiTap);
            Image face = CardBuilder.Portrait(plate.transform, cat, CatPose.Stand, new Vector2(-142f, -16f), FaceSize, breath);
            face.name = "Face";
            TextMeshProUGUI catName = CardBuilder.Label(plate.transform, "Name", MakjaStrings.CatPrefix + cat, new Vector2(50f, 26f), new Vector2(250f, 66f), 50f, UiPalette.Ink);
            TextMeshProUGUI tag = CardBuilder.Label(plate.transform, "Tag", MakjaStrings.RoomTagAi, new Vector2(50f, -40f), new Vector2(250f, 52f), 40f, UiPalette.SoftInk);
            Image mine = SceneKit.CreateImage(plate.transform, "Mine", CardBuilder.InnerPanel, Middle, new Vector2(-166f, 62f), new Vector2(96f, 56f));
            mine.color = UiPalette.Mint;
            CardBuilder.Label(mine.transform, "Label", MakjaStrings.RoomMine, Vector2.zero, new Vector2(84f, 48f), 40f, UiPalette.Ink);
            Image arrow = Arrow(plate.transform, SeatSize.x);

            var component = plate.gameObject.AddComponent<RoomSeat>();
            var seat = new SerializedObject(component);
            SceneKit.SetObject(seat, "_button", button);
            SceneKit.SetObject(seat, "_plate", plate);
            SceneKit.SetObject(seat, "_face", face);
            SceneKit.SetObject(seat, "_name", Text(catName));
            SceneKit.SetObject(seat, "_tag", Text(tag));
            SceneKit.SetObject(seat, "_mine", mine.gameObject);
            SceneKit.SetObject(seat, "_arrow", arrow.gameObject);
            SceneKit.Find(seat, "_mineColor").colorValue = Color.white;
            SceneKit.Find(seat, "_otherColor").colorValue = UiPalette.Tray;
            seat.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        // 다음으로 가는 화살 (자유 대전의 칸과 같다)
        private static Image Arrow(Transform plate, float width)
        {
            Image arrow = SceneKit.CreateImage(
                plate, "Arrow", MakjaViewBuilder.LoadSprite("Fx", "SPR_PlayerArrow_Idle"), Middle, new Vector2(width * 0.5f - 42f, 0f), new Vector2(46f, 40f));
            arrow.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return arrow;
        }

        private static LocalizeStringEvent Text(TextMeshProUGUI label)
        {
            return label.GetComponent<LocalizeStringEvent>();
        }
    }
}
