using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기에서 사람에게 생기는 일의 화면을 남긴다 (M2 S4c): 이모트 줄과 말풍선, 나가기 창, 기다림, 대신 뛰는 AI 의 알림,
    /// 접힌 까닭, 온라인의 결과 카드. 그리고 사람이 모는 고양이의 이름 두 시안으로 같은 순간의 중계를 나란히 남긴다.
    /// </summary>
    public sealed partial class OnlineCaptureTests
    {
        private const string CaptionBody = HudCanvas + "/Commentary/Body";
        private const float CardSettle = 0.7f;
        private const float BubbleSettle = 0.45f;
        private const float ResultSettle = 2.5f;
        private const int CaptionPad = 24;

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Capture_Online_PeopleScreens([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            string tag = language == SystemLanguage.Korean ? "ko_" : "en_";
            yield return Relaunch(language);
            yield return BootToTitle();
            EventBus bus = Services.Get<EventBus>();
            var said = new List<string>();
            Action<CommentaryShown> listen = shown => said.Add(shown.Text);

            // 가: 끝까지 함께 한 경기. 카드마다의 이모트, 나가기 창, 결과 카드.
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60 });
            BeginPictures();
            StepOnline(default);
            yield return CaptureClock.Wait(CardSettle);
            yield return Emote(EmoteKind.Happy, EmoteKind.Meow);
            Save(tag + "a1_lineup_emotes");

            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 150, "전반의 달리기");
            bus.Publish(new PauseRequested());
            yield return CaptureClock.Wait(CardSettle);
            Save(tag + "a2_leave_window");
            bus.Publish(new EmoteMuteRequested());
            yield return CaptureClock.Wait(0.2f);
            Save(tag + "a3_leave_window_muted");
            bus.Publish(new EmoteMuteRequested());
            bus.Publish(new ResumeRequested());

            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.HalfEnd, "전반의 끝");
            for (int i = 0; i < 30; i++) StepOnline(default);
            yield return Emote(EmoteKind.Startle, EmoteKind.Sad);
            Save(tag + "a4_halfend_emotes");
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Swap, "교대 카드");
            for (int i = 0; i < 70; i++) StepOnline(default);
            yield return CaptureClock.Wait(CardSettle);
            yield return Emote(EmoteKind.Sad, EmoteKind.Startle);
            Save(tag + "a5_swap_emotes");

            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.MatchEnd, "경기의 끝");
            for (int i = 0; i < 30; i++) StepOnline(default);
            yield return CaptureClock.Wait(CardSettle);
            Save(tag + "a5b_matchend_verdict");

            yield return PlayOnlineToResult();
            yield return CaptureClock.Wait(ResultSettle);
            yield return Emote(EmoteKind.Meow, EmoteKind.Happy);
            Save(tag + "a6_result");
            EndPictures();

            // 나: 상대가 달리는 중에 나갔다. 중계의 알림과 결과 카드의 한마디.
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60 });
            BeginPictures();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 240, "전반의 달리기");
            bus.Subscribe(listen);
            Bed.RemoteLeaves();
            yield return PlayUntilSaid(said, CommentaryKind.RivalGone);
            Save(tag + "b1_rival_gone_caption");
            bus.Unsubscribe(listen);
            yield return PlayOnlineToResult();
            yield return CaptureClock.Wait(ResultSettle);
            Save(tag + "b2_result_rival_gone");
            EndPictures();

            // 다: 손님인 내가 방장을 잃었다. 기다림의 표시, 중계의 알림, 혼자 끝낸 결과.
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, IsHost = false });
            BeginPictures();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 200, "전반의 달리기");
            Bed.KillRemote(false);
            for (int i = 0; i < 300 && !Online.IsWaiting; i++) StepOnline(MyHand());
            Assert.IsTrue(Online.IsWaiting, "전제: 방장의 입력을 기다린다");
            yield return CaptureClock.Wait(1.2f);
            Save(tag + "c1_waiting");
            said.Clear();
            bus.Subscribe(listen);
            yield return PlayUntilSaid(said, CommentaryKind.HostGone);
            Save(tag + "c2_host_gone_caption");
            bus.Unsubscribe(listen);
            yield return PlayOnlineToResult();
            yield return CaptureClock.Wait(ResultSettle);
            Save(tag + "c3_result_alone");
            EndPictures();

            // 라: 접힌 까닭마다의 창
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, IsHost = false });
            BeginPictures();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 150, "전반의 달리기");
            foreach (FoldCause cause in Enum.GetValues(typeof(FoldCause)))
            {
                bus.Publish(new MatchFolded(cause));
                yield return CaptureClock.Wait(CardSettle);
                Save(tag + "d_fold_" + (int)cause + "_" + cause);
            }

            EndPictures();
            if (language != SystemLanguage.Korean) yield break;

            // 마: 이름의 두 시안으로 같은 순간의 중계를 남긴다. 먼저 두 사람의 털이 다를 때.
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60 });
            BeginPictures();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 150, "전반의 달리기");
            yield return CaptureNames("t1_differ_");
            EndPictures();

            // 두 사람이 같은 털을 골랐다. 라인업 카드의 이름과 중계의 이름에 번호가 붙는다.
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, GuestFur = 0 });
            BeginPictures();
            StepOnline(default);
            yield return CaptureClock.Wait(CardSettle);
            Save(tag + "e1_lineup_same_fur");
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 150, "전반의 달리기");
            yield return CaptureNames("t1_same_");
            EndPictures();
        }

        // 내가 mine 을, 상대가 theirs 를 보낸다. 둘 다 뜬 뒤의 화면을 남길 수 있게 기다린다.
        private IEnumerator Emote(EmoteKind mine, EmoteKind theirs)
        {
            Assert.IsTrue(Online.CanEmote, "전제: 이모트를 보내는 구간이다 (" + Online.Stage + ")");
            Services.Get<EventBus>().Publish(new EmoteRequested(mine));
            Bed.Remote.SendEmote(theirs);
            for (int i = 0; i < 12; i++) StepOnline(default);
            yield return CaptureClock.Wait(BubbleSettle);
        }

        // 그 사건의 줄이 자막에 뜰 때까지 경기를 한다
        private IEnumerator PlayUntilSaid(List<string> said, CommentaryKind kind)
        {
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            var heads = new List<string>();
            foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
            {
                for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                {
                    string line = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, CommentarySetAsset.KeyOf(kind, i, tone));
                    heads.Add(line.Substring(line.Length - 8));
                }
            }

            yield return PlayOnlineUntil(() => said.Exists(text => heads.Exists(head => text.EndsWith(head, StringComparison.Ordinal))), kind + " 의 중계");
            for (int i = 0; i < 20; i++) StepOnline(MyHand());
            yield return CaptureClock.Wait(0.3f);
        }

        // 같은 순간의 중계 네 줄을 이름의 두 시안 (털, 관점) 으로 자막에 띄워 남긴다. 글은 경기가 쓰는 CommentaryTexts 가 만든다.
        private IEnumerator CaptureNames(string tag)
        {
            Object.FindAnyObjectByType<MatchCommentary>().enabled = false;
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            CommentaryTone tone = Services.Get<CommentarySettings>().Tone;
            int me = Online.PlayerCat;
            int rival = Online.PlayerRuns ? OnlinePlan.BlockerSeat : OnlinePlan.RunnerSeat;
            var moments = new[]
            {
                Moment(set, tone, CommentaryKind.Shove, me),
                Moment(set, tone, CommentaryKind.Block, rival),
                Moment(set, tone, CommentaryKind.Yarn, rival),
                Moment(set, tone, CommentaryKind.RivalGone, rival),
            };
            var written = new List<string>();
            foreach (HumanNaming naming in Enum.GetValues(typeof(HumanNaming)))
            {
                var texts = new CommentaryTexts(set, "cat.", naming);
                texts.Prepare(Match.Cast, tone);
                for (int i = 0; i < moments.Length; i++)
                {
                    string text = texts.Get(moments[i], Match.Cast.IndexOf(moments[i].Cat));
                    written.Add(naming + "\t" + i + "\t" + text.Replace("\n", " / "));
                    Services.Get<EventBus>().Publish(new CommentaryShown(text));
                    yield return CaptureClock.Wait(0.4f);
                    SaveRect((RectTransform)Find(CaptionBody).transform, tag + naming + "_" + i);
                }
            }

            File.WriteAllLines(Path.Combine(_dir, tag + "lines.tsv"), written);
        }

        // 그 사건의 줄 가운데 이름이 들어가는 첫 줄
        private static CommentaryLine Moment(CommentarySetAsset set, CommentaryTone tone, CommentaryKind kind, int cat)
        {
            for (int i = 0; i < set.GetRule(kind).LineCount; i++)
            {
                string line = LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, CommentarySetAsset.KeyOf(kind, i, tone));
                if (line.Contains("{0}")) return new CommentaryLine(kind, i, cat, 0);
            }

            Assert.Fail("이름이 들어가는 줄이 없다: " + kind);
            return default;
        }

        private void BeginPictures()
        {
            _camera = Camera.main;
            UseCameraCanvases();
            _texture = new RenderTexture(PhoneWidth, PhoneHeight, DepthBits);
            _camera.targetTexture = _texture;
        }

        private void EndPictures()
        {
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        // 그 UI 의 둘레만 남긴다 (캔버스는 카메라 공간으로 옮겨 둔 뒤다)
        private void SaveRect(RectTransform rect, string name)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 min = _camera.WorldToScreenPoint(corners[0]);
            Vector3 max = _camera.WorldToScreenPoint(corners[2]);
            float x = Mathf.Clamp(Mathf.Floor(min.x) - CaptionPad, 0f, _texture.width);
            float y = Mathf.Clamp(Mathf.Floor(min.y) - CaptionPad, 0f, _texture.height);
            float right = Mathf.Clamp(Mathf.Ceil(max.x) + CaptionPad, 0f, _texture.width);
            float top = Mathf.Clamp(Mathf.Ceil(max.y) + CaptionPad, 0f, _texture.height);
            Write(name, new Rect(x, y, right - x, top - y));
        }
    }
}
