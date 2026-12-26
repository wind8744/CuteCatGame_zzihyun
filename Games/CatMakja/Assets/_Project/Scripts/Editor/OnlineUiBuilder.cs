using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using CatGames.UI;
using TMPro;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 온라인 경기에서만 보이는 것들의 캔버스 (M2 S4c): 이모트 줄 (단추 넷과 두 사람의 말풍선), 기다림의 표시.
    /// 결과 카드와 얻은 소품의 카드보다 위, 멈춤과 나가기 창보다 아래에 선다: 카드가 떠 있을 때 누르는 것이고, 창이 뜨면 가려진다.
    /// 혼자 하는 경기에서는 아무것도 보이지 않는다 (전부 투명도 0 이고 누름을 받지 않는다).
    /// 새 그림은 없다: 소품 단추의 판, 낱말 스티커의 구름, 경고 표시의 느낌표, 고양이의 자세 그림을 쓴다.
    /// </summary>
    internal static class OnlineUiBuilder
    {
        private const string CanvasName = "UI_Online";
        private const int Order = 18;
        private const string FxGroup = "Fx";

        // 이모트 줄: 화면 아래 가운데. 카드 (가장 낮은 것이 교대 카드, 아래에서 380) 밑이고 홈 표시줄 위다.
        // 조작 단추가 화면에 남는 구간 (전반 끝, 경기 끝) 에는 그 위로 올린다 (밀치기 단추의 게이지 고리가 400 까지, 스틱의 길잡이가 그 조금 위까지다).
        private const float RowY = 196f;
        private const float FieldRowY = 520f;
        private const float ButtonGap = 164f;
        private static readonly Vector2 ButtonSize = new Vector2(150f, 159f);
        private const float FaceSize = 104f;

        // 말풍선: 줄의 양옆. 내 것이 왼쪽, 상대의 것이 오른쪽이다.
        private const float BubbleX = 432f;
        private static readonly Vector2 BubbleSize = new Vector2(196f, 123f);
        private const float BubbleCat = 132f;

        // 응원의 말풍선: 위 오른쪽 구석에서 (멈춤 단추는 167 까지, 자막의 띠는 328 까지 내려온다)
        private const float CheerScale = 0.8f;
        private static readonly Vector2 CheerAt = new Vector2(-104f, -398f);

        // 기다림의 표시: 이모트 줄 바로 위. 달리는 동안에는 자막 (위에서 216–328) 바로 밑이다: 아래는 조작 단추가, 가운데는 달리는 고양이가 쓴다.
        private const float WaitingY = 330f;
        private const float FieldWaitingDrop = 388f;
        private static readonly Vector2 WaitingSize = new Vector2(560f, 84f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        public static void Build()
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, Order, true);
            PersonaAsset hero = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(BalanceReport.Hero));
            RectTransform row = SceneKit.CreateRect(canvas, "Emotes", Bottom, new Vector2(0f, RowY), Vector2.zero);
            CanvasGroup group = row.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var kinds = (EmoteKind[])System.Enum.GetValues(typeof(EmoteKind));
            var buttons = new Object[kinds.Length];
            var faces = new Object[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                float x = (i - (kinds.Length - 1) * 0.5f) * ButtonGap;
                Button button = SceneKit.CreateImageButton(
                    row, kinds[i] + "Button", "SPR_PropButton_Normal", "SPR_PropButton_Pressed", CardBuilder.Middle, new Vector2(x, 0f), ButtonSize);
                SceneKit.AddSound(button, SoundId.UiTap);
                Image face = Cat(button.transform, hero.Look, EmoteBubble.PoseOf(kinds[i]), new Vector2(0f, 6f), FaceSize);
                if (kinds[i] == EmoteKind.Startle) Mark(button.transform, new Vector2(40f, 44f), 52f);
                buttons[i] = button;
                faces[i] = face;
            }

            EmoteBubble mine = Bubble(canvas, "MineBubble", -BubbleX, CatFacing.Right, hero.Look);
            EmoteBubble theirs = Bubble(canvas, "TheirBubble", BubbleX, CatFacing.Left, hero.Look);

            // 달리는 중에 받은 응원 (M2 S7b): 화면 오른쪽 위, 멈춤 단추와 자막의 띠 밑에 작게. 달리는 고양이도 엄지의 자리도 가리지 않는다.
            EmoteBubble cheer = Bubble(canvas, "CheerBubble", 0f, CatFacing.Left, hero.Look);
            var cheerRect = (RectTransform)cheer.transform;
            cheerRect.anchorMin = cheerRect.anchorMax = HudBuilder.TopRight;
            cheerRect.anchoredPosition = CheerAt;
            cheerRect.localScale = Vector3.one * CheerScale;

            var bar = new SerializedObject(canvas.gameObject.AddComponent<EmoteBar>());
            SceneKit.SetObject(bar, "_group", group);
            SceneKit.SetObjects(bar, "_buttons", buttons);
            SceneKit.SetObjects(bar, "_faces", faces);
            SceneKit.SetObject(bar, "_mine", mine);
            SceneKit.SetObject(bar, "_theirs", theirs);
            SceneKit.SetObject(bar, "_cheer", cheer);
            SceneKit.SetObject(bar, "_voice", hero.Voice);
            SceneKit.SetObject(bar, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObjects(bar, "_movers", new Object[] { row, mine.transform, theirs.transform });
            SceneKit.Find(bar, "_cardY").floatValue = RowY;
            SceneKit.Find(bar, "_fieldY").floatValue = FieldRowY;
            bar.ApplyModifiedPropertiesWithoutUndo();

            RectTransform waiting = BuildWaiting(canvas);
            SceneKit.Fit(canvas, row, mine, theirs, waiting, cheer);
        }

        private static Image Cat(Transform parent, CatLookAsset look, CatPose pose, Vector2 position, float size)
        {
            Image cat = SceneKit.CreateImage(parent, "Cat", look.GetPicture(pose), CardBuilder.Middle, position, new Vector2(size, size));
            cat.preserveAspect = true;
            cat.raycastTarget = false;
            return cat;
        }

        // 놀람의 느낌표. 놀란 자세의 그림이 따로 없어 선 그림에 붙인다.
        private static Image Mark(Transform parent, Vector2 position, float size)
        {
            Image mark = SceneKit.CreateImage(parent, "StartleMark", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_Warning_Idle"), CardBuilder.Middle, position, new Vector2(size, size));
            mark.preserveAspect = true;
            mark.raycastTarget = false;
            return mark;
        }

        private static EmoteBubble Bubble(RectTransform canvas, string name, float x, CatFacing facing, CatLookAsset look)
        {
            RectTransform root = SceneKit.CreateRect(canvas, name, Bottom, new Vector2(x, RowY), BubbleSize);
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            RectTransform body = SceneKit.CreateRect(root, "Body", CardBuilder.Middle, Vector2.zero, BubbleSize);
            Image cloud = SceneKit.CreateImage(body, "Cloud", MakjaViewBuilder.LoadSprite(FxGroup, "SPR_WordSticker_Puff"), CardBuilder.Middle, new Vector2(0f, -8f), BubbleSize);
            cloud.raycastTarget = false;
            Image cat = Cat(body, look, CatPose.Stand, new Vector2(0f, 14f), BubbleCat);
            Image mark = Mark(body, new Vector2(facing == CatFacing.Right ? 62f : -62f, 60f), 58f);
            mark.gameObject.SetActive(false);

            var bubble = new SerializedObject(root.gameObject.AddComponent<EmoteBubble>());
            SceneKit.SetObject(bubble, "_group", group);
            SceneKit.SetObject(bubble, "_body", body);
            SceneKit.SetObject(bubble, "_cat", cat);
            SceneKit.SetObject(bubble, "_startleMark", mark.gameObject);
            SceneKit.Find(bubble, "_facing").intValue = (int)facing;
            bubble.ApplyModifiedPropertiesWithoutUndo();
            return (EmoteBubble)bubble.targetObject;
        }

        private static RectTransform BuildWaiting(RectTransform canvas)
        {
            Image plate = SceneKit.CreateImage(canvas, "Waiting", "SPR_Caption_Strip", Bottom, new Vector2(0f, WaitingY), WaitingSize);
            plate.raycastTarget = false;
            CanvasGroup group = plate.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            RectTransform text = SceneKit.CreateRect(plate.transform, "Text", CardBuilder.Middle, Vector2.zero, WaitingSize - new Vector2(48f, 16f));
            TextMeshProUGUI label = SceneKit.AddLabel(text, MakjaStrings.OnlineWaiting, CardBuilder.SmallFont, CardBuilder.SmallFont * 0.9f, Color.white);
            label.raycastTarget = false;

            // 혼자 하는 경기에서는 깨지 않는다 (WaitingChip 이 사람과 하는 경기의 대진 카드에서 켠다)
            text.gameObject.SetActive(false);
            var chip = new SerializedObject(plate.gameObject.AddComponent<WaitingChip>());
            SceneKit.SetObject(chip, "_group", group);
            SceneKit.SetObject(chip, "_label", text.gameObject);
            SceneKit.SetObject(chip, "_fitter", canvas.GetComponent<SafeAreaFitter>());
            SceneKit.SetObject(chip, "_body", plate.rectTransform);
            SceneKit.Find(chip, "_cardY").floatValue = WaitingY;
            SceneKit.Find(chip, "_fieldDrop").floatValue = FieldWaitingDrop;
            chip.ApplyModifiedPropertiesWithoutUndo();
            return plate.rectTransform;
        }
    }
}
