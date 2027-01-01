using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>실제 씬의 단추, 창, 하루의 흐름이 내는 소리와 설정 창의 음량 줄 (M10e S4).</summary>
    public sealed class SoundFlowTests : SoundTestBase
    {
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string GearName = "Settings";
        private const string SettingsName = "UI_Settings";
        private const string MusicRow = "Content/Window/MusicVolume";
        private const string SfxRow = "Content/Window/SfxVolume";
        private const string HeroYawn = "SFX_Hero_Yawn";
        private const string TabPrefix = "Tab";
        private const float VolumeStep = 0.2f;
        private const float Tolerance = 0.001f;
        private const int NoonMinute = 720;
        private const string FarmEntrance = "FromHome";

        [TearDown]
        public void TearDown()
        {
            StopListening();
        }

        [UnityTest]
        public IEnumerator Buttons_InBothScenes_AllAnnounceThePress()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            AssertButtonsAnnounce();

            yield return LoadGameFrozen();
            AssertButtonsAnnounce();
        }

        [UnityTest]
        public IEnumerator Settings_OnTitle_OpenTapAndCloseEachSoundOnce()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ListenToSounds();
            yield return AssertSettingsSounds(GameObject.Find(TitleCanvasName).transform);
        }

        [UnityTest]
        public IEnumerator Settings_InGame_OpenTapAndCloseEachSoundOnce()
        {
            yield return LoadNoon();
            yield return AssertSettingsSounds(GameObject.Find(HudCanvasName).transform);
        }

        [UnityTest]
        public IEnumerator Entering_AtDawn_PlaysOnlyTheMorning()
        {
            yield return LoadGameFrozen();
            ListenToSounds();
            yield return Settle();

            // 씬이 뜨자마자의 소리는 듣기 전에 났을 수 있다: 나고 있는 수로 본다. 문, 핫바, 창의 소리가 섞이면 둘 이상이다
            Assert.AreEqual(1, Sounds.ActiveVoices, "새벽에 들어올 때는 아침 징글 하나만 난다");
        }

        [UnityTest]
        public IEnumerator Entering_AtNoon_IsQuiet()
        {
            yield return LoadNoon();
            Assert.AreEqual(0, Sounds.ActiveVoices, "한낮에 들어올 때 소리가 났다");
        }

        [UnityTest]
        public IEnumerator Night_WithoutEarnings_PlaysSleepThenMorning()
        {
            yield return LoadNoon();
            yield return Sleep();
            yield return Settle();

            // 주인공의 하품은 자장가 뒤에 실제 시간으로 얹힌다. 창과의 앞뒤는 페이드에 달렸으므로 따로 센다
            Assert.AreEqual(1, PlayedClips.Count(clip => clip == HeroYawn), "잠들 때의 하품: " + string.Join(", ", PlayedClips));

            // 정산을 닫는 단추는 창 닫힘이 답한다. 아침 징글은 그 뒤에 온다
            CollectionAssert.AreEqual(
                new[] { "SFX_Jingle_Sleep", "SFX_UI_Open", "SFX_UI_Close", "SFX_Jingle_Morning_Spring" },
                PlayedClips.Where(clip => clip != HeroYawn));
        }

        [UnityTest]
        public IEnumerator Night_ThatNeverReachesTheSummary_LeavesTheDoorAudibleTheNextDay()
        {
            // M10h S8d: 날은 넘어갔는데 정산을 띄우다 흐름이 예외로 끝났다. 아침의 알림이 오지 않아 다음 아침까지 문 소리가 꺼져 있었다.
            yield return LoadNoon();
            FieldInfo field = typeof(DayCycle).GetField("_daySummary", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "DayCycle._daySummary 가 없다");
            object panel = field.GetValue(Cycle);
            field.SetValue(Cycle, null);
            int day = Cycle.Day;
            LogAssert.Expect(LogType.Exception, new Regex("NullReferenceException"));
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitUntil(() => Cycle.Day == day + 1, "날이 넘어감");
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy && Player.enabled, "예외로 끝난 밤의 흐름이 풀림");
            field.SetValue(Cycle, panel);
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 깬다");
            CollectionAssert.DoesNotContain(PlayedClips, "SFX_Jingle_Morning_Spring", "전제: 아침의 알림이 오지 않았다");
            yield return Settle();
            ClearPlayed();

            // 걸어서 문을 나선다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.FarmRegionId, FarmEntrance));
            yield return Settle();
            Assert.AreEqual(1, PlayedClips.Count(clip => clip.StartsWith("SFX_Door_Close")), "밤이 지난 뒤 문 소리가 없다: " + string.Join(", ", PlayedClips));
        }

        [UnityTest]
        public IEnumerator Volume_Pressed_IsSavedAndFollowedAtOnce()
        {
            yield return LoadNoon();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            yield return ChangeVolumes(hud);
            DeviceSettings settings = Services.Get<DeviceSettings>();
            Assert.AreEqual(1f - VolumeStep, settings.MusicVolume, Tolerance, "음악 음량");
            Assert.AreEqual(1f - 2f * VolumeStep, settings.SfxVolume, Tolerance, "효과음 음량");

            // 껐다 켜도 남고, 타이틀의 창도 같은 칸을 켠다
            StopListening();
            yield return Relaunch(SceneNames.Title);
            settings = Services.Get<DeviceSettings>();
            Assert.AreEqual(1f - VolumeStep, settings.MusicVolume, Tolerance, "다시 켠 뒤의 음악 음량");
            Assert.AreEqual(1f - 2f * VolumeStep, settings.SfxVolume, Tolerance, "다시 켠 뒤의 효과음 음량");
            Transform title = GameObject.Find(TitleCanvasName).transform;
            PlayModeTestHelpers.Click(title, GearName);
            yield return null;
            Assert.AreEqual(4, LitPips(title, MusicRow), "음악의 켠 칸");
            Assert.AreEqual(3, LitPips(title, SfxRow), "효과음의 켠 칸");
        }

        [UnityTest]
        public IEnumerator Volume_LoweredToZero_SilencesEffects()
        {
            yield return LoadNoon();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Transform panel = hud.Find(SettingsName);
            PlayModeTestHelpers.Click(hud, GearName);
            yield return Settle();
            for (int i = 0; i < 6; i++)
            {
                PlayModeTestHelpers.Click(panel.Find(SfxRow), "LessButton");
                yield return Settle();
            }

            Assert.AreEqual(0f, Services.Get<DeviceSettings>().SfxVolume, Tolerance, "여섯 번 줄인 효과음 음량");
            Assert.AreEqual(0f, PlayedVolumes.Last(), Tolerance, "0 에서 누른 단추가 들린다");
            Assert.AreEqual(1f, Services.Get<DeviceSettings>().MusicVolume, Tolerance, "음악 음량이 함께 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Volume_PipTouched_PreviewsThatLoudnessOnce()
        {
            yield return LoadNoon();
            Transform hud = GameObject.Find(HudCanvasName).transform;
            Transform panel = hud.Find(SettingsName);
            PlayModeTestHelpers.Click(hud, GearName);
            yield return Settle();
            ClearPlayed();

            // 0.4 의 칸을 손가락으로 누른 것과 같은 길이다
            Transform pip = panel.Find(SfxRow).Find("Pip1");
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, pip.position);
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            EventSystem.current.RaycastAll(pointer, hits);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerUpHandler);
            yield return Settle();
            Assert.AreEqual(0.4f, Services.Get<DeviceSettings>().SfxVolume, Tolerance);
            Assert.AreEqual(1, PlayedClips.Count, string.Join(", ", PlayedClips));
            StringAssert.StartsWith("SFX_Heart_Pop", PlayedClips[0]);
        }

        // 연다 → 열림, 음량 단추 → 톡, 닫는다 → 닫힘. 저마다 하나다
        private IEnumerator AssertSettingsSounds(Transform canvas)
        {
            Transform panel = canvas.Find(SettingsName);
            PlayModeTestHelpers.Click(canvas, GearName);
            yield return Settle();
            PlayModeTestHelpers.Click(panel.Find(MusicRow), "LessButton");
            yield return Settle();
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return Settle();

            Assert.AreEqual(3, PlayedClips.Count, string.Join(", ", PlayedClips));
            StringAssert.StartsWith("SFX_UI_Open", PlayedClips[0]);
            StringAssert.StartsWith("SFX_UI_Tap", PlayedClips[1]);
            StringAssert.StartsWith("SFX_UI_Close", PlayedClips[2]);
        }

        private IEnumerator ChangeVolumes(Transform canvas)
        {
            Transform panel = canvas.Find(SettingsName);
            PlayModeTestHelpers.Click(canvas, GearName);
            yield return Settle();
            PlayModeTestHelpers.Click(panel.Find(MusicRow), "LessButton");
            yield return Settle();
            PlayModeTestHelpers.Click(panel.Find(SfxRow), "LessButton");
            yield return Settle();
            PlayModeTestHelpers.Click(panel.Find(SfxRow), "LessButton");
            yield return Settle();

            // 효과음의 단추는 톡 대신 고른 크기의 본보기를 들려준다. 칸의 제곱이 크기다
            Assert.AreEqual(4, PlayedClips.Count, string.Join(", ", PlayedClips));
            StringAssert.StartsWith("SFX_Heart_Pop", PlayedClips[2]);
            StringAssert.StartsWith("SFX_Heart_Pop", PlayedClips[3]);
            Assert.AreEqual(PlayedVolumes[2] * 0.36f / 0.64f, PlayedVolumes[3], Tolerance, "0.8 에서 0.6 으로");
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "설정 창이 닫힘");
        }

        // 한낮에 이어한다: 아침 징글이 없어 그 뒤의 소리만 모인다
        private IEnumerator LoadNoon()
        {
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, "clock", PlayModeTestHelpers.ClockJson(2, NoonMinute));
            RestartSaveSystem();
            yield return LoadGameFrozen();
            ListenToSounds();
            yield return Settle();
            Assert.IsEmpty(PlayedClips, "한낮에 들어온 뒤 소리가 났다");
        }

        private static int LitPips(Transform canvas, string row)
        {
            Transform volume = canvas.Find(SettingsName).Find(row);
            Assert.IsNotNull(volume.GetComponent<SettingVolume>(), row + " 에 음량 줄이 없다");
            int lit = 0;
            for (int i = 0; ; i++)
            {
                Transform pip = volume.Find("Pip" + i);
                if (pip == null)
                {
                    return lit;
                }

                lit += pip.localScale.y >= 1f ? 1 : 0;
            }
        }

        private static void AssertButtonsAnnounce()
        {
            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            Assert.IsNotEmpty(buttons);
            foreach (Button button in buttons)
            {
                var sound = button.GetComponent<ButtonSound>();
                Assert.IsNotNull(sound, "눌림을 알리지 않는 단추: " + PlayModeTestHelpers.PathOf(button.transform));
                bool isTab = button.name.StartsWith(TabPrefix, System.StringComparison.Ordinal) && char.IsDigit(button.name[button.name.Length - 1]);
                Assert.AreEqual(isTab ? ButtonKind.Page : ButtonKind.Tap, sound.Kind, "단추의 갈래: " + PlayModeTestHelpers.PathOf(button.transform));
            }
        }
    }
}
