using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// Boot / Title / Game 씬의 내용을 채운다. 빌더가 만드는 루트는 이름으로 지우고 다시 만들고,
    /// 템플릿에서 온 카메라와 라이트는 남긴 채 컴포넌트만 없으면 더한다.
    /// 씬을 열면 그 전에 불러온 에셋 참조가 무효가 되므로 필요한 에셋은 씬을 연 뒤에 경로로 다시 불러온다.
    /// </summary>
    internal static class PlaceholderScenes
    {
        internal const string ScenesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Scenes";

        private const float CameraOrthographicSize = 5.5f;
        private const int FaderSortingOrder = 100;

        internal static void BuildBootScene()
        {
            Scene scene = OpenScene(SceneNames.Boot);
            RemoveRoot(scene, "Bootstrap");

            var bootstrap = new GameObject("Bootstrap");
            bootstrap.AddComponent<GameBootstrap>();

            FindCamera(scene).backgroundColor = new Color32(255, 236, 210, 255);
            SaveScene(scene);
        }

        // 씬에 저장되는 모습이 곧 저장이 없을 때의 모습이다: Continue 는 꺼져 있고 새 게임 버튼의 글자는 "Start" 다.
        internal static void BuildTitleScene()
        {
            Scene scene = OpenScene(SceneNames.Title);
            Sprite catSprite = LoadRequiredAsset<Sprite>(PlaceholderArt.CatSpritePath);
            RemoveRoot(scene, "UI_TitleScreen");
            RemoveRoot(scene, "EventSystem");

            var cream = new Color32(255, 236, 210, 255);
            FindCamera(scene).backgroundColor = cream;

            GameObject canvasObject = CreateCanvas("UI_TitleScreen", 0);

            Image background = CreateImage(canvasObject.transform, "Background", cream);
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            Image cat = CreateImage(canvasObject.transform, "Cat", Color.white);
            cat.sprite = catSprite;
            cat.raycastTarget = false;
            Place(cat.rectTransform, new Vector2(0f, 190f), new Vector2(288f, 288f));

            var titleColor = new Color32(92, 64, 51, 255);
            CreateText(canvasObject.transform, "Title", "Cat Village", 150f, titleColor,
                new Vector2(0f, -70f), new Vector2(1400f, 200f));

            Button continueButton = CreateButton(canvasObject.transform, "ContinueButton", "Continue",
                new Vector2(0f, -230f), new Vector2(520f, 110f));
            Button newGameButton = CreateButton(canvasObject.transform, "NewGameButton", "Start",
                new Vector2(0f, -370f), new Vector2(520f, 110f));
            ModalPanel confirm = CreateConfirmPanel(canvasObject.transform, "UI_NewGameConfirm", "Start a new game?");

            var titleScreen = canvasObject.AddComponent<TitleScreen>();
            SetObject(titleScreen, "_continueButton", continueButton);
            SetObject(titleScreen, "_newGameButton", newGameButton);
            SetObject(titleScreen, "_newGameLabel", newGameButton.GetComponentInChildren<TextMeshProUGUI>(true));
            SetObject(titleScreen, "_confirm", confirm);

            continueButton.gameObject.SetActive(false);

            CreateEventSystem();
            SaveScene(scene);
        }

        internal static void BuildGameScene()
        {
            Scene scene = OpenScene(SceneNames.Game);
            WorldDefinition world = LoadRequiredAsset<WorldDefinition>(PlaceholderWorldBuilder.WorldAssetPath);
            GameObject playerPrefab = LoadRequiredAsset<GameObject>(PlaceholderWorldBuilder.PlayerPrefabPath);
            DaySettings settings = LoadRequiredAsset<DaySettings>(PlaceholderWorldBuilder.DaySettingsAssetPath);
            RemoveRoot(scene, "GameSession");
            RemoveRoot(scene, "World");
            RemoveRoot(scene, "P_CatPlayer");
            RemoveRoot(scene, "DayCycle");
            RemoveRoot(scene, "UI_Hud");
            RemoveRoot(scene, "EventSystem");

            Camera camera = FindCamera(scene);
            camera.orthographic = true;
            camera.orthographicSize = CameraOrthographicSize;
            camera.backgroundColor = new Color32(74, 122, 84, 255);
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow>();
            }

            // 라이트는 씬에 원래 있던 것을 쓴다. 켜진 Global 라이트가 둘이면 Unity 가 오류를 낸다.
            Light2D globalLight = FindGlobalLight(scene);
            DayNightLight dayNight = globalLight.GetComponent<DayNightLight>();
            if (dayNight == null)
            {
                dayNight = globalLight.gameObject.AddComponent<DayNightLight>();
            }

            SetObject(dayNight, "_settings", settings);
            SetObject(dayNight, "_camera", camera);

            // 루트는 GameSession, P_CatPlayer, World, DayCycle, UI_Hud, EventSystem 순서로 만든다.
            var sessionObject = new GameObject("GameSession");
            sessionObject.AddComponent<GameSession>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            var controller = player.GetComponent<PlayerController>();

            var worldObject = new GameObject("World");
            var worldController = worldObject.AddComponent<WorldController>();
            worldObject.AddComponent<AutoSave>();

            var dayObject = new GameObject("DayCycle");
            var dayCycle = dayObject.AddComponent<DayCycle>();

            // 자식 순서가 그리는 순서다. 시계는 페이더에 함께 가려지고, 두 패널은 페이더 위에 그려진다.
            GameObject hud = CreateCanvas("UI_Hud", FaderSortingOrder);
            CreateClock(hud.transform, settings);

            Image faderImage = CreateImage(hud.transform, "ScreenFader", Color.black);
            Stretch(faderImage.rectTransform);
            var faderGroup = faderImage.gameObject.AddComponent<CanvasGroup>();
            faderGroup.alpha = 0f;
            faderGroup.blocksRaycasts = false;
            faderGroup.interactable = false;
            var fader = faderImage.gameObject.AddComponent<ScreenFader>();

            ModalPanel sleepConfirm = CreateConfirmPanel(hud.transform, "UI_SleepConfirm", "Sleep until morning?");
            ModalPanel daySummary = CreateSummaryPanel(hud.transform, "UI_DaySummary");

            SetObject(worldController, "_world", world);
            SetObject(worldController, "_player", player.GetComponent<CatMover>());
            SetObject(worldController, "_cameraFollow", follow);
            SetObject(worldController, "_fader", fader);

            SetObject(controller, "_world", worldController);
            SetObject(controller, "_camera", camera);

            SetObject(follow, "_target", player.transform);

            SetObject(dayCycle, "_settings", settings);
            SetObject(dayCycle, "_world", worldController);
            SetObject(dayCycle, "_player", controller);
            SetObject(dayCycle, "_fader", fader);
            SetObject(dayCycle, "_sleepConfirm", sleepConfirm);
            SetObject(dayCycle, "_daySummary", daySummary);

            CreateEventSystem();
            SaveScene(scene);
        }

        private static Scene OpenScene(string sceneName)
        {
            return EditorSceneManager.OpenScene(ScenesFolder + "/" + sceneName + ".unity", OpenSceneMode.Single);
        }

        private static void SaveScene(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new IOException("씬 저장 실패: " + scene.path);
            }
        }

        private static void RemoveRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static Camera FindCamera(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Camera camera = root.GetComponentInChildren<Camera>(true);
                if (camera != null)
                {
                    return camera;
                }
            }

            throw new InvalidOperationException("씬에 카메라가 없다: " + scene.path);
        }

        private static Light2D FindGlobalLight(Scene scene)
        {
            var found = new List<Light2D>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light2D light in root.GetComponentsInChildren<Light2D>(true))
                {
                    if (light.lightType == Light2D.LightType.Global)
                    {
                        found.Add(light);
                    }
                }
            }

            if (found.Count != 1)
            {
                throw new InvalidOperationException(
                    scene.path + " 의 Global Light 2D 가 정확히 하나가 아니다: " + found.Count);
            }

            return found[0];
        }

        // ------------------------------------------------------------------ UI 조립
        // 좌표는 캔버스 단위(1920 × 1080 기준)다. 캔버스의 실제 크기는 화면비에 따라 달라지므로 모든 UI 를 가운데 1600 × 900 안에 둔다.

        private static GameObject CreateCanvas(string name, int sortingOrder)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject;
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();
        }

        // 화면 위 가운데의 시계. 반투명 판 위에 글자를 얹는다. 둘 다 탭을 가리지 않는다.
        private static ClockHud CreateClock(Transform parent, DaySettings settings)
        {
            Image plate = CreateImage(parent, "Clock", new Color(0f, 0f, 0f, 0.45f));
            plate.raycastTarget = false;

            var topCenter = new Vector2(0.5f, 1f);
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = topCenter;
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(520f, 84f);

            var hud = plate.gameObject.AddComponent<ClockHud>();

            TextMeshProUGUI label = CreateText(plate.transform, "Label", "Day 1  06:00", 48f, Color.white,
                Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);

            SetObject(hud, "_label", label);
            SetObject(hud, "_settings", settings);
            return hud;
        }

        // 예/아니오를 묻는 패널. 떠 있는 동안 Blocker 가 뒤의 월드 탭을 막는다. 씬에는 꺼진 채로 저장한다.
        private static ModalPanel CreateConfirmPanel(Transform parent, string name, string bodyText)
        {
            var panelObject = new GameObject(name, typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);
            Stretch((RectTransform)panelObject.transform);
            var panel = panelObject.AddComponent<ModalPanel>();

            Image blocker = CreateImage(panelObject.transform, "Blocker", new Color(0f, 0f, 0f, 0.5f));
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            Image window = CreateImage(panelObject.transform, "Window", new Color32(255, 236, 210, 255));
            Place(window.rectTransform, Vector2.zero, new Vector2(900f, 440f));

            TextMeshProUGUI body = CreateText(window.transform, "Body", bodyText, 56f, new Color32(92, 64, 51, 255),
                new Vector2(0f, 90f), new Vector2(800f, 160f));
            body.textWrappingMode = TextWrappingModes.Normal;

            Button primaryButton = CreateButton(window.transform, "PrimaryButton", "Yes",
                new Vector2(-190f, -110f), new Vector2(320f, 110f));
            Button secondaryButton = CreateButton(window.transform, "SecondaryButton", "No",
                new Vector2(190f, -110f), new Vector2(320f, 110f));

            SetObject(panel, "_body", body);
            SetObject(panel, "_primaryButton", primaryButton);
            SetObject(panel, "_secondaryButton", secondaryButton);

            panelObject.SetActive(false);
            return panel;
        }

        // 하루 정산. 어두워진 화면 위에 글자만 띄우고 아무 데나 탭하면 닫힌다. 씬에는 꺼진 채로 저장한다.
        private static ModalPanel CreateSummaryPanel(Transform parent, string name)
        {
            var panelObject = new GameObject(name, typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);
            Stretch((RectTransform)panelObject.transform);
            var panel = panelObject.AddComponent<ModalPanel>();

            // 화면 전체가 버튼이다. 첫 자식으로 두어 글자가 그 위에 그려지게 한다.
            Image buttonImage = CreateImage(panelObject.transform, "PrimaryButton", new Color(1f, 1f, 1f, 0f));
            Stretch(buttonImage.rectTransform);
            buttonImage.raycastTarget = true;
            var primaryButton = buttonImage.gameObject.AddComponent<Button>();
            primaryButton.transition = Selectable.Transition.None;
            primaryButton.targetGraphic = buttonImage;

            TextMeshProUGUI title = CreateText(panelObject.transform, "Title", "Day 1 complete", 96f, Color.white,
                new Vector2(0f, 220f), new Vector2(1400f, 140f));
            TextMeshProUGUI body = CreateText(panelObject.transform, "Body", "Fell asleep at 22:00.", 52f, Color.white,
                new Vector2(0f, 20f), new Vector2(1400f, 260f));
            body.textWrappingMode = TextWrappingModes.Normal;
            CreateText(panelObject.transform, "Hint", "Tap to continue", 44f, Color.white,
                new Vector2(0f, -300f), new Vector2(1000f, 80f));

            SetObject(panel, "_title", title);
            SetObject(panel, "_body", body);
            SetObject(panel, "_primaryButton", primaryButton);

            panelObject.SetActive(false);
            return panel;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(parent, name, new Color32(255, 250, 240, 255));
            Place(image.rectTransform, position, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            TextMeshProUGUI text = CreateText(image.transform, "Label", label, 52f, new Color32(92, 64, 51, 255),
                Vector2.zero, Vector2.zero);
            Stretch(text.rectTransform);
            return button;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            var image = imageObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        // 한 줄짜리 글자를 만든다. 여러 줄이 필요한 본문은 호출한 쪽이 줄바꿈을 켠다. 글자는 탭을 가리지 않는다.
        private static TextMeshProUGUI CreateText(
            Transform parent, string name, string content, float fontSize, Color color, Vector2 position, Vector2 size)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Place(text.rectTransform, position, size);
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
