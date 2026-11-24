using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    internal static class PlayModeTestHelpers
    {
        public const float TimeoutSeconds = 15f;
        public const string CaptureDirectoryVariable = "CATVILLAGE_CAPTURE_DIR";

        public const int CaptureWidth = 1334;
        public const int CaptureHeight = 750;
        private const float CaptureCanvasDistance = 1f;

        /// <summary>조건이 참이 될 때까지 프레임을 넘긴다. 실제 시간 기준으로 제한 시간을 넘기면 실패한다.</summary>
        public static IEnumerator WaitUntil(Func<bool> condition, string description)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail("제한 시간 안에 조건이 만족되지 않았다: " + description);
                }

                yield return null;
            }
        }

        public static IEnumerator WaitForActiveScene(string sceneName)
        {
            return WaitUntil(() => SceneManager.GetActiveScene().name == sceneName, "활성 씬이 " + sceneName);
        }

        /// <summary>배속과 무관한 실제 시간만큼 프레임을 넘긴다. "일어나지 않는다"를 볼 때만 쓴다.</summary>
        public static IEnumerator WaitForRealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        /// <summary>씬 하나만 남기고 불러온 뒤 한 프레임을 넘긴다 (Start 가 끝난다).</summary>
        public static IEnumerator LoadScene(string sceneName)
        {
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            yield return null;
        }

        /// <summary>
        /// 진행 중인 씬 로드를 기다린 뒤, 불러와 있는 씬의 루트 오브젝트를 전부 파괴해 빈 씬으로 만든다.
        /// 이전 씬의 구독자와 진행 중인 흐름이 다음 테스트로 넘어가지 않게 한다.
        /// </summary>
        public static IEnumerator DestroySceneObjects()
        {
            if (Services.TryGet(out ISceneFlow sceneFlow))
            {
                yield return WaitUntil(() => !sceneFlow.IsLoading, "씬 로드가 끝남");
            }

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    // 테스트 러너의 오브젝트(HideFlags.DontSave)는 건드리지 않는다.
                    if ((root.hideFlags & HideFlags.DontSave) == HideFlags.None)
                    {
                        Object.Destroy(root);
                    }
                }
            }

            // Destroy 는 프레임 끝에 일어난다.
            yield return null;
        }

        /// <summary>캔버스 아래의 패널을 이름으로 찾는다. 꺼져 있어도 찾는다.</summary>
        public static ModalPanel FindPanel(string canvasName, string panelName)
        {
            GameObject canvas = GameObject.Find(canvasName);
            Assert.IsNotNull(canvas, "캔버스가 없다: " + canvasName);
            Transform panel = canvas.transform.Find(panelName);
            Assert.IsNotNull(panel, canvasName + " 아래에 패널이 없다: " + panelName);
            ModalPanel modal = panel.GetComponent<ModalPanel>();
            Assert.IsNotNull(modal, panelName + " 에 ModalPanel 이 없다");
            return modal;
        }

        /// <summary>root 아래의 버튼을 이름으로 찾아 누른다. 꺼져 있는 버튼도 찾는다.</summary>
        public static void Click(Component root, string buttonName)
        {
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name == buttonName)
                {
                    buttons[i].onClick.Invoke();
                    return;
                }
            }

            Assert.Fail(root.name + " 아래에 버튼이 없다: " + buttonName);
        }

        /// <summary>켜져 있는 Global Light 2D 를 돌려준다. 정확히 하나가 아니면 실패한다.</summary>
        public static Light2D FindGlobalLight()
        {
            Light2D[] lights = Object.FindObjectsByType<Light2D>();
            Light2D found = null;
            int count = 0;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].lightType == Light2D.LightType.Global)
                {
                    found = lights[i];
                    count++;
                }
            }

            Assert.AreEqual(1, count, "켜진 Global Light 2D 는 정확히 하나여야 한다");
            return found;
        }

        /// <summary>씬이 참조해 메모리에 올라와 있는 에셋을 타입으로 찾는다 (예: DaySettings).</summary>
        public static T FindLoadedAsset<T>() where T : Object
        {
            T[] assets = Resources.FindObjectsOfTypeAll<T>();
            Assert.IsTrue(assets.Length > 0, "불러온 에셋이 없다: " + typeof(T).Name);
            return assets[0];
        }

        /// <summary>섹션들을 담은 정상 세이브 파일을 폴더에 만든다. sections 는 id 와 JSON 을 번갈아 준다.</summary>
        public static void WriteSave(string directory, long unixSeconds, params string[] sections)
        {
            Assert.AreEqual(0, sections.Length % 2, "sections 는 id 와 JSON 의 쌍이어야 한다");
            var saves = new SaveSystem(directory, () => unixSeconds);
            for (int i = 0; i < sections.Length; i += 2)
            {
                saves.Register(new TestSaveable(sections[i], 1, sections[i + 1]));
            }

            Assert.IsTrue(saves.Save(), "세이브 파일을 심지 못했다");
        }

        /// <summary>
        /// 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 없으면 null. 읽을 수 있는 세이브에만 쓴다.
        /// SaveSystem 을 하나 더 만들어 읽으므로 정상 파일은 바꾸지 않지만, 깨진 파일이 있으면 그것을 옮기고 오류 로그를 낸다.
        /// </summary>
        public static string ReadSection(string directory, string sectionId)
        {
            var reader = new TestSaveable(sectionId, int.MaxValue, null);
            new SaveSystem(directory, () => 0L).Register(reader);
            return reader.RestoredJson;
        }

        public static string SaveFilePath(string directory)
        {
            return Path.Combine(directory, SaveSystem.FileName);
        }

        /// <summary>
        /// 폴더를 만들고 save.json 에 글자를 그대로 쓴다 (BOM 없는 UTF-8). 깨진 파일이나 골든 문자열을 심을 때 쓴다.
        /// 세이브 폴더는 첫 저장 전에는 없으므로, 테스트가 파일을 직접 쓸 때는 이 메서드로 쓴다.
        /// </summary>
        public static void WriteRawSave(string directory, string text)
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(SaveFilePath(directory), text, new UTF8Encoding(false));
        }

        /// <summary>
        /// 세이브 폴더가 만들어질 자리에 파일을 두어 쓰기가 실패하게 한다. 부모 폴더는 만든다.
        /// 아직 한 번도 저장하지 않은(폴더가 없는) 경로에만 쓴다.
        /// </summary>
        public static void BlockDirectoryWithFile(string directory)
        {
            Assert.IsFalse(Directory.Exists(directory), "이미 만들어진 세이브 폴더는 막을 수 없다: " + directory);
            Directory.CreateDirectory(Path.GetDirectoryName(directory));
            File.WriteAllText(directory, "blocked");
        }

        /// <summary>세이브 섹션 "clock" 버전 1 의 JSON.</summary>
        public static string ClockJson(int day, int minuteOfDay)
        {
            return "{\"_day\":" + day.ToString(CultureInfo.InvariantCulture)
                + ",\"_minuteOfDay\":" + minuteOfDay.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>세이브 섹션 "world" 버전 1 의 JSON.</summary>
        public static string WorldJson(string regionId, int cellX, int cellY)
        {
            return "{\"_regionId\":\"" + regionId + "\",\"_cellX\":" + cellX.ToString(CultureInfo.InvariantCulture)
                + ",\"_cellY\":" + cellY.ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// <summary>
        /// 메인 카메라를 RenderTexture 에 그려 PNG 로 남긴다. includeUi 면 찍는 동안만 켜진 루트 캔버스를
        /// 카메라 공간으로 바꾼다 (Screen Space Overlay 는 camera.Render() 에 찍히지 않는다). 크기를 주면 그 화면비로 찍는다.
        /// </summary>
        public static void Capture(string path, bool includeUi, int width = CaptureWidth, int height = CaptureHeight)
        {
            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            var renderTexture = new RenderTexture(width, height, 24);
            RenderTexture previousActive = RenderTexture.active;
            var canvases = new List<Canvas>();
            if (includeUi)
            {
                Canvas[] all = Object.FindObjectsByType<Canvas>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].isRootCanvas && all[i].renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        all[i].renderMode = RenderMode.ScreenSpaceCamera;
                        all[i].worldCamera = camera;
                        all[i].planeDistance = CaptureCanvasDistance;
                        canvases.Add(all[i]);
                    }
                }
            }

            camera.targetTexture = renderTexture;
            follow.SnapToTarget();
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            for (int i = 0; i < canvases.Count; i++)
            {
                canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                canvases[i].worldCamera = null;
            }

            follow.SnapToTarget();
            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
        }
    }
}
