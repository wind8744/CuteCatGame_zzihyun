using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 안내의 모양 (M10f S4): 왼쪽 위의 목표 판과 가리킴 하나. HUD 의 알약과 동작 그림을 다시 쓰고, 새 그림은 가리킴의 핀 하나다 (UiKit).
    /// 둘 다 톱니 다음, 조작 뭉치와 창보다 앞의 형제다: 버튼과 창이 그 위에 그려진다. 탭은 목표 판의 누르는 자리만 받는다 (가리킴을 다시 보인다).
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        /// <summary>목표 판과 가리킴의 이름 (테스트가 이 이름으로 찾는다).</summary>
        internal const string GuideGoalName = "GuideGoal";
        internal const string GuidePointerName = "GuidePointer";

        /// <summary>목표 판의 누르는 자리 (판의 자식이라 판의 폭을 따르고 판과 함께 꺼진다).</summary>
        internal const string GuideGoalTapName = "Tap";

        /// <summary>목표 판이 접혔을 때 남는 수 ("0/4").</summary>
        internal const string GuideGoalCountName = "Count";

        /// <summary>목표 판의 꼬리: 의뢰에서 끝난 줄의 수.</summary>
        internal const string GuideGoalQuestName = "Quest";

        // 목표 판: 위 띠(아랫변 108) 바로 아래, 왼쪽 가장자리. 화면마다 유일하게 늘 비어 있는 둘째 줄이다.
        private const float GuideGoalTop = 116f;
        private const float GuideGoalWidth = 700f;
        private const float GuideGoalHeight = 60f;
        private const float GuideGoalIconSize = 48f;
        private const float GuideGoalIconInset = 14f;
        private const float GuideGoalFontSize = 40f;
        private const float GuideGoalLabelLeft = 72f;
        private const float GuideGoalLabelRight = 20f;

        // 꼬리는 지금 할 일보다 작고 색이 다르다. 눈이 먼저 가는 것은 할 일이어야 한다.
        private const float GuideGoalQuestFontSize = 30f;

        // 한글은 줄의 한가운데보다 위에 그려진다. 판의 가운데에 오게 글을 이만큼 내린다.
        private const float GuideGoalTextDrop = 3f;
        private const float GuideGoalQuestGap = 20f;

        // 누르는 자리: SE 에서 44 pt (128) 이 되게 판의 윗변 위로 키운다. 아래는 조이스틱 구역의 윗변보다 위에서 끝난다
        // (구역은 화면 높이의 16% 아래부터라 19.5:9 폰에서 위에서 156 이다). 판의 아래쪽 20 은 구역의 것이다.
        private const float GuideGoalTapAbove = 88f;
        private const float GuideGoalTapBottom = 20f;

        // 에디터에서만 보이는 견본. 글은 GuideGoalPlate 가 표에서 써 넣으므로 낱말을 두지 않는다.
        private const string GuideGoalSample = "0/4";

        // 가리킴의 핀 안에 드는 그림.
        private const float GuidePinIconSize = 58f;

        // 판은 글의 폭에 맞춰 줄어든다 (GuideGoalPlate). 여기의 폭은 가장 넓을 때다. 왼쪽 위에 붙어 있어 오른쪽 끝만 움직인다.
        // 글자 칸을 보이고 숨기는 묶음. 누름은 받지 않는다.
        private static CanvasGroup AddTextGroup(TextMeshProUGUI text, float alpha)
        {
            var group = text.gameObject.AddComponent<CanvasGroup>();
            group.alpha = alpha;
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        // 접히면 글 대신 수만 남는다. 수는 글과 같은 자리에서 시작하는 따로 둔 글자 칸이다 (판이 표에서 온 글을 필드에 담아 두지 않는다).
        private static GuideGoalPlate CreateGuideGoal(Transform parent, GuideSettings settings, Camera worldCamera)
        {
            var root = new GameObject(GuideGoalName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            PlaceAt(
                (RectTransform)root.transform, new Vector2(0f, 1f), new Vector2(HudTopMargin, -GuideGoalTop), new Vector2(GuideGoalWidth, GuideGoalHeight));
            var goal = root.AddComponent<GuideGoalPlate>();

            Image plate = CreatePillImage(root.transform, "Plate");
            PlaceAt(plate.rectTransform, new Vector2(0f, 1f), Vector2.zero, new Vector2(GuideGoalWidth, GuideGoalHeight));
            plate.raycastTarget = false;

            Image icon = CreateImage(plate.transform, "Icon", Color.white);
            icon.sprite = UiKit.LoadActionIcon(UiKit.ActionPaw);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = iconRect.anchorMin;
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(GuideGoalIconInset + GuideGoalIconSize * 0.5f, 0f);
            iconRect.sizeDelta = Vector2.one * GuideGoalIconSize;

            TextMeshProUGUI label = CreateText(
                plate.transform, "Label", GuideGoalSample, GuideGoalFontSize, UiStyle.Current.Text, Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(GuideGoalLabelLeft, -GuideGoalTextDrop);
            label.rectTransform.offsetMax = new Vector2(-GuideGoalLabelRight, -GuideGoalTextDrop);
            label.alignment = TextAlignmentOptions.Left;

            TextMeshProUGUI count = CreateText(
                plate.transform, GuideGoalCountName, GuideGoalSample, GuideGoalFontSize, UiStyle.Current.Text, Vector2.zero, Vector2.zero);
            Stretch(count.rectTransform);
            count.rectTransform.offsetMin = label.rectTransform.offsetMin;
            count.rectTransform.offsetMax = label.rectTransform.offsetMax;
            count.alignment = TextAlignmentOptions.Left;

            TextMeshProUGUI quest = CreateText(
                plate.transform, GuideGoalQuestName, GuideGoalSample, GuideGoalQuestFontSize, UiStyle.Current.AccentText, Vector2.zero, Vector2.zero);
            RectTransform questRect = quest.rectTransform;
            questRect.anchorMin = new Vector2(1f, 0f);
            questRect.anchorMax = Vector2.one;
            questRect.pivot = new Vector2(1f, 0.5f);
            questRect.anchoredPosition = new Vector2(-GuideGoalLabelRight, -GuideGoalTextDrop);
            questRect.sizeDelta = Vector2.zero;
            quest.alignment = TextAlignmentOptions.Right;

            Image tap = CreateImage(plate.transform, GuideGoalTapName, new Color(1f, 1f, 1f, 0f));
            tap.raycastTarget = true;
            Stretch(tap.rectTransform);
            tap.rectTransform.offsetMin = new Vector2(0f, GuideGoalTapBottom);
            tap.rectTransform.offsetMax = new Vector2(0f, GuideGoalTapAbove);

            var icons = new List<Object>();
            foreach (ActionKind kind in System.Enum.GetValues(typeof(ActionKind)))
            {
                icons.Add(UiKit.LoadActionIcon(UiKit.KindIcon(kind)));
            }

            SetObject(goal, "_plate", plate.gameObject);
            SetObject(goal, "_icon", icon);
            SetObject(goal, "_label", label);
            SetObject(goal, "_countLabel", count);
            SetObject(goal, "_labelGroup", AddTextGroup(label, 1f));
            SetObject(goal, "_countGroup", AddTextGroup(count, 0f));
            SetObject(goal, "_questGroup", AddTextGroup(quest, 1f));
            SetObject(goal, "_questLabel", quest);
            SetObject(goal, "_worldCamera", worldCamera);
            SetFloat(goal, "_questGap", GuideGoalQuestGap);
            SetFloat(goal, "_maxWidth", GuideGoalWidth);
            SetObject(goal, "_tap", tap.rectTransform);
            SetObjectArray(goal, "_kindIcons", icons);
            SetObject(goal, "_stamp", icon.sprite);
            SetObject(goal, "_settings", settings);
            plate.gameObject.SetActive(false);
            return goal;
        }

        // 화면 전체를 덮는 빈 판 안에서 원판이 옮겨 다닌다. Safe Area 는 GuidePointer 가 스스로 본다 (CollectSafeAreaTargets 가 건너뛴다).
        private static void CreateGuidePointer(Transform parent, GuideGoalPlate plate, GuideSettings settings, Camera worldCamera, Transform cat)
        {
            var root = new GameObject(GuidePointerName, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Stretch((RectTransform)root.transform);
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var disc = new GameObject("Disc", typeof(RectTransform));
            disc.transform.SetParent(root.transform, false);
            var discRect = (RectTransform)disc.transform;
            discRect.anchorMin = Vector2.zero;
            discRect.anchorMax = Vector2.zero;
            discRect.sizeDelta = Vector2.one * UiKit.GuidePinDisc;

            Image pin = CreateImage(disc.transform, "Tail", Color.white);
            pin.sprite = UiKit.Load(UiKit.GuidePin);
            pin.raycastTarget = false;
            Place(pin.rectTransform, Vector2.zero, new Vector2(UiKit.GuidePinWidth, UiKit.GuidePinHeight));

            Image icon = CreateImage(disc.transform, "Icon", Color.white);
            icon.sprite = UiKit.LoadActionIcon(UiKit.ActionPaw);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, Vector2.zero, Vector2.one * GuidePinIconSize);

            Transform stickHint = parent.Find(StickZoneName + "/" + StickRestHintName);
            var pointer = root.AddComponent<GuidePointer>();
            SetObject(pointer, "_settings", settings);
            SetObject(pointer, "_plate", plate);
            SetObject(pointer, "_disc", discRect);
            SetObject(pointer, "_tail", pin.rectTransform);
            SetObject(pointer, "_icon", icon);
            SetObject(pointer, "_group", group);
            SetFloat(pointer, "_reach", UiKit.GuidePinReach);
            SetObject(pointer, "_stickHint", stickHint.GetComponent<StickRestHint>());
            SetObject(pointer, "_stickDisc", stickHint);
            SetObject(pointer, "_worldCamera", worldCamera);
            SetObject(pointer, "_cat", cat);
        }
    }
}
