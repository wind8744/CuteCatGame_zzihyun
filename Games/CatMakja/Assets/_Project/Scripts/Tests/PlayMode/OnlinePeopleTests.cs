using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기에서 사람에게 생기는 일의 화면 (M2 S4c): 멈추지 않는 나가기 창, 접힌 까닭, 대신 뛰는 AI 의 알림, 기다림의 표시,
    /// 이모트 넷, 온라인의 결과 카드, 사람이 모는 고양이의 이름.
    /// </summary>
    public sealed class OnlinePeopleTests : OnlineTestBase
    {
        private const string OnlineCanvas = "UI_Online";
        private const string EmoteRow = OnlineCanvas + "/Emotes";
        private const string MineBubble = OnlineCanvas + "/MineBubble";
        private const string TheirBubble = OnlineCanvas + "/TheirBubble";
        private const string Waiting = OnlineCanvas + "/Waiting";
        private const string OnlineMenu = PauseCanvas + "/OnlineMenu";
        private const string MenuResume = OnlineMenu + "/Card/ResumeButton";
        private const string MenuLeave = OnlineMenu + "/Card/LeaveButton";
        private const string MenuMute = OnlineMenu + "/Card/MuteButton";
        private const string Fold = PauseCanvas + "/Fold";
        private const string FoldReason = Fold + "/Card/Reason";
        private const string FoldLeave = Fold + "/Card/LeaveButton";
        private const string ResultNoteLabel = ResultButtons + "/OnlineNote";
        private const string ResultChip = ResultButtons + "/ItemSwapButton";
        private const string Lineup = CardsCanvas + "/Lineup/Card";

        private const string LeaveKey = "pause.leave";
        private const string FoldKeyPrefix = "online.fold.";
        private const string NoteKeyPrefix = "online.result.";
        private const float MinTouch = 150f;
        private const float ClockStep = 0.1f;

        // 화면의 시계를 붙들어 둔 동안의 한 프레임: 줄이 자리 잡는 시간이 흐르지 않게 짧다
        private const float HeldStep = 0.01f;

        private readonly List<Action> _forget = new List<Action>();

        [TearDown]
        public void ForgetPeople()
        {
            foreach (Action forget in _forget) forget();
            _forget.Clear();
            ScreenClock.Release();
        }

        [UnityTest]
        public IEnumerator Emote_AtTheLineupCard_ShowsMine_ReachesTheRival_AndGoesOnceASecond([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost });
            List<EmoteShown> shown = Collect<EmoteShown>();
            var heardThere = new List<EmoteKind>();
            Bed.Remote.EmoteHeard += (place, emote) => heardThere.Add(emote);
            StepOnline(default);
            Assert.AreEqual(MatchStage.Lineup, Online.Stage);
            Assert.IsTrue(Online.CanEmote, "라인업 카드에서는 이모트를 보낸다");
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "이모트 줄");

            yield return Tap(EmoteRow + "/HappyButton");

            Assert.AreEqual(1, shown.Count, "누른 이모트가 내 화면에 뜨지 않았다");
            Assert.IsTrue(shown[0].IsMine);
            Assert.AreEqual(EmoteKind.Happy, shown[0].Emote);
            Assert.AreSame(Match.PlayerLook, shown[0].Look, "내 이모트는 내 털의 고양이다");
            yield return null;
            Assert.Greater(Find(MineBubble).GetComponent<CanvasGroup>().alpha, 0f, "내 말풍선");
            Assert.IsFalse(Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "보낸 뒤 1초는 줄이 쉰다");

            // 1초에 하나: 줄을 거치지 않은 청도 링크가 막는다
            Publish(new EmoteRequested(EmoteKind.Sad));
            Assert.AreEqual(1, shown.Count, "1초가 지나기 전에 또 나갔다");
            for (int i = 0; i < 12; i++) StepOnline(default);
            CollectionAssert.AreEqual(new[] { EmoteKind.Happy }, heardThere, "상대 기기가 들은 것");

            // 상대의 것은 상대의 털로, 상대의 말풍선에 뜬다
            Assert.IsTrue(Bed.Remote.SendEmote(EmoteKind.Meow));
            Assert.IsFalse(Bed.Remote.SendEmote(EmoteKind.Startle), "상대 기기도 1초에 하나다");
            for (int i = 0; i < 12; i++) StepOnline(default);
            Assert.AreEqual(2, shown.Count, "상대의 이모트가 뜨지 않았다");
            Assert.IsFalse(shown[1].IsMine);
            Assert.AreEqual(EmoteKind.Meow, shown[1].Emote);
            Assert.AreSame(Match.RivalLook, shown[1].Look, "상대의 이모트는 상대 털의 고양이다");
            Assert.AreNotSame(Match.PlayerLook, Match.RivalLook, "전제: 두 사람의 털이 다르다");
            yield return null;
            Assert.Greater(Find(TheirBubble).GetComponent<CanvasGroup>().alpha, 0f, "상대의 말풍선");

            for (int i = 0; i < 40; i++) StepOnline(default);
            Publish(new EmoteRequested(EmoteKind.Sad));
            Assert.AreEqual(3, shown.Count, "1초 뒤에는 다시 나간다");
            Assert.AreEqual(MatchStage.Lineup, Online.Stage, "전제: 아직 라인업 카드다");
        }

        [UnityTest]
        public IEnumerator Emote_WhileRunning_IsNeitherSentNorShown_AndComesBackAtTheHalfEnd()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60 });
            List<EmoteShown> shown = Collect<EmoteShown>();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Bed.Remote.Stage == MatchStage.Run && Online.Session.Frame > 60, "전반의 달리기");

            Assert.IsFalse(Online.CanEmote, "달리는 중에는 이모트가 없다");
            Publish(new EmoteRequested(EmoteKind.Happy));
            Assert.IsFalse(Bed.Remote.SendEmote(EmoteKind.Meow), "상대 기기도 달리는 중에는 보내지 않는다");

            // 규칙을 지키지 않는 기기가 달리는 중에 보낸 것도 뜨지 않는다
            Assert.IsTrue(Bed.RemoteLink.Emotes.Send((int)EmoteKind.Startle));
            for (int i = 0; i < 20; i++) StepOnline(MyHand());
            Assert.AreEqual(0, shown.Count, "달리는 중에 이모트가 떴다");
            yield return null;
            var row = Find(EmoteRow).GetComponent<CanvasGroup>();
            Assert.IsFalse(row.blocksRaycasts, "달리는 중의 이모트 줄이 누름을 받는다");

            // 줄은 화면의 시간으로 옅어진다 (시험의 경기는 그보다 빨리 달린다)
            yield return WaitUntil(() => row.alpha == 0f, "달리는 중에 이모트 줄이 사라지기");

            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.HalfEnd, "전반의 끝");
            Assert.IsTrue(Online.CanEmote, "반이 끝나면 이모트를 보낸다");

            // 줄이 막 뜬 동안의 누름은 나가지 않는다: 달리기의 끝에 밀치기를 누르던 손가락이 이모트를 보내면 안 된다
            ScreenClock.Hold(ScreenClock.Now, HeldStep);
            yield return WaitUntil(() => row.blocksRaycasts, "전반 끝의 이모트 줄");
            Assert.IsFalse(row.interactable, "전제: 줄이 아직 자리 잡지 않았다");
            Vector2 point = CenterOf(EmoteRow + "/SadButton");
            Touch(1, UnityEngine.InputSystem.TouchPhase.Began, point);
            yield return null;
            yield return null;
            Touch(1, UnityEngine.InputSystem.TouchPhase.Ended, point);
            yield return null;
            yield return null;
            Assert.AreEqual(0, shown.Count, "줄이 뜨자마자 눌린 것이 나갔다");
            ScreenClock.Release();
            yield return WaitUntil(() => row.interactable, "이모트 줄이 자리 잡기");
            yield return Tap(EmoteRow + "/SadButton");
            Assert.AreEqual(1, shown.Count);

            yield return PlayOnlineToResult();
            Assert.IsTrue(Online.CanEmote, "결과 카드에서도 보낸다");
            Publish(new EmoteRequested(EmoteKind.Happy));
            Assert.AreEqual(2, shown.Count);
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().blocksRaycasts, "결과 카드의 이모트 줄");
        }

        [UnityTest]
        public IEnumerator Mute_HidesTheRivalsEmotes_ForThisMatchOnly_AndWritesNothing()
        {
            yield return BootToTitle();
            SeedEverythingOpen();
            Services.Get<CatGames.Core.Save.SaveSystem>().Save();

            // 타이틀이 제 몫으로 적는 것을 먼저 적게 한다
            yield return ReopenTitle();
            yield return null;
            Dictionary<string, string> before = Snapshot();
            Assert.Greater(before.Count, 0, "전제: 저장 파일이 있다");
            for (int match = 0; match < 2; match++)
            {
                yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, Seed = 31u });
                List<EmoteShown> shown = Collect<EmoteShown>();
                List<EmoteMuteChanged> muted = Collect<EmoteMuteChanged>();
                StepOnline(default);

                if (match == 0)
                {
                    Publish(new PauseRequested());
                    Assert.IsTrue(IsShown(MenuMute));
                    string label = LabelOf(MenuMute);
                    yield return Tap(MenuMute);
                    Assert.AreEqual(1, muted.Count);
                    Assert.IsTrue(muted[0].IsMuted);
                    Assert.AreNotEqual(label, LabelOf(MenuMute), "끈 뒤에는 단추가 켜기를 말한다");
                    yield return Tap(MenuResume);
                }

                Assert.IsTrue(Bed.Remote.SendEmote(EmoteKind.Happy));
                for (int i = 0; i < 12; i++) StepOnline(default);

                // 둘째 경기는 끈 적이 없다: 끄기는 저장되지도 다음 경기로 넘어가지도 않는다
                Assert.AreEqual(match == 0 ? 0 : 1, shown.Count, match == 0 ? "꺼 둔 상대의 이모트가 떴다" : "새 경기인데 상대의 이모트가 꺼져 있다");

                // 내 것은 끄기와 상관없이 나간다
                Publish(new EmoteRequested(EmoteKind.Meow));
                Assert.IsTrue(shown[shown.Count - 1].IsMine);

                Publish(new PauseRequested());
                yield return Tap(MenuLeave);
                yield return WaitForScene(SceneNames.Title);
                ForgetPeople();
            }

            yield return null;
            Assert.AreEqual(string.Empty, Changes(before, Snapshot()), "이모트, 끄기, 나가기가 저장에 무언가를 적었다");
        }

        [UnityTest]
        public IEnumerator LeaveWindow_WhileRunning_TheMatchGoesOn_MyHandsAreOff_AndTheRivalDoesNotStall([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost });
            List<PauseChanged> paused = Collect<PauseChanged>();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 90, "전반의 달리기");

            yield return Tap(PauseButton);

            Assert.IsTrue(IsShown(OnlineMenu), "나가기 창이 뜨지 않았다");
            Assert.IsFalse(IsShown(PauseCanvas + "/Content"), "혼자 하는 경기의 멈춤 창이 떴다");
            Assert.AreEqual(0, paused.Count, "경기가 멈춘 것으로 알려졌다 (소리와 화면이 선다)");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Match.IsPaused, "경기가 섰다");
            Assert.IsTrue(Online.IsHandsOff);

            RollbackSession session = Online.Session;
            int seat = Online.PlayerCat;
            int from = session.Log.Known(seat);
            int mine = session.Frame;
            int theirs = Bed.Remote.Session.Frame;
            bool isStalled = false;
            const int Frames = 120;
            for (int i = 0; i < Frames; i++)
            {
                // 창 뒤에서 스틱과 단추를 누르고 있어도 고양이는 가만히 있는다
                Match.PressShove();
                StepOnline(new SimInput { MoveX = 1f, MoveY = 1f, Shove = true, AimAssist = true });
                isStalled |= Online.IsStalled || Bed.Remote.IsStalled;
            }

            Assert.AreSame(session, Online.Session, "전제: 같은 턴이다");
            Assert.GreaterOrEqual(session.Frame - mine, Frames - 2, "창이 떠 있는 동안 내 경기가 섰다");
            Assert.GreaterOrEqual(Bed.Remote.Session.Frame - theirs, Frames - 2, "창이 떠 있는 동안 상대의 경기가 섰다");
            Assert.IsFalse(isStalled, "창이 떠 있는 동안 누군가 기다렸다");
            Assert.Greater(session.Log.Known(seat) - from, Frames / 2, "전제: 그동안의 내 입력이 적혔다");
            for (int frame = from + 1; frame < session.Log.Known(seat); frame++)
            {
                Assert.AreEqual(default(PackedInput), session.Log.Get(seat, frame), "창이 떠 있는 동안 내 입력이 나갔다: 프레임 " + frame);
            }

            // 계속하기, 그리고 Esc 로 열고 닫기
            yield return Tap(MenuResume);
            Assert.IsFalse(IsShown(OnlineMenu));
            Assert.IsFalse(Online.IsHandsOff, "창을 닫았는데 손이 돌아오지 않았다");
            Publish(new PauseRequested());
            Assert.IsTrue(IsShown(OnlineMenu));
            Publish(new PauseRequested());
            Assert.IsFalse(IsShown(OnlineMenu), "한 번 더 누르면 닫힌다");
            Publish(new PauseRequested());
            Publish(new ResumeRequested());
            Assert.IsFalse(IsShown(OnlineMenu));
            StepOnline(new SimInput { MoveX = 1f });
            Assert.AreNotEqual(default(PackedInput), session.Log.Get(seat, session.Log.Known(seat) - 1), "창을 닫은 뒤의 입력이 나가지 않는다");

            // 나가면 상대는 서지 않고 AI 와 이어서 한다 (방장인 내가 나가면 상대는 방장을 잃고 제 기기에서 혼자 끝낸다)
            var noticedThere = new List<MatchNotice>();
            Bed.Remote.Noticed += noticedThere.Add;
            Publish(new PauseRequested());
            yield return Tap(MenuLeave);
            yield return WaitForScene(SceneNames.Title);
            theirs = Bed.Remote.Session.Frame;
            for (int i = 0; i < Frames; i++) Bed.StepRemoteOnly();
            Assert.IsFalse(Bed.Remote.IsFolded, "내가 나가자 상대의 경기가 접혔다: " + Bed.Remote.FoldReason);
            Assert.GreaterOrEqual(Bed.Remote.Session.Frame - theirs, Frames - 2, "내가 나간 뒤 상대의 경기가 섰다");
            CollectionAssert.AreEqual(new[] { isHost ? MatchNotice.HostGone : MatchNotice.RivalGone }, noticedThere, "상대의 중계가 내가 나간 것을 알리지 않는다");
        }

        [UnityTest]
        public IEnumerator Rival_LeavesWhileRunning_TheCommentarySaysSo_AndTheResultCardKeepsANote([Values] bool isHost)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = isHost, RunsFirst = true });
            List<CommentaryShown> said = Collect<CommentaryShown>();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 240, "전반의 달리기");
            Assert.IsFalse(Online.IsRivalGone || Online.IsAlone);

            // 방장인 내가 남으면 상대가 알리고 나간 것이고, 손님인 내가 남으면 방장의 기기가 꺼진 것이다
            if (isHost) Bed.RemoteLeaves();
            else Bed.KillRemote(true);
            int at = said.Count;
            yield return PlayOnlineUntil(() => Online.IsTurnOver, "전반의 끝");

            CommentaryKind kind = isHost ? CommentaryKind.RivalGone : CommentaryKind.HostGone;
            string rival = Text(CastNames.HumanKey(Match.Cast.NameOf(OnlineCast.RivalIndex), CastNames.Scheme));
            List<string> lines = LinesOf(kind, rival);
            Assert.IsTrue(said.GetRange(at, said.Count - at).Exists(line => lines.Contains(line.Text)),
                "중계가 알리지 않았다. 나온 줄: " + string.Join(" / ", said.GetRange(at, said.Count - at).ConvertAll(line => line.Text)));

            yield return PlayOnlineToResult();
            Assert.AreEqual(!isHost, Online.IsAlone);
            Assert.IsTrue(IsShown(ResultNoteLabel), "결과 카드에 한마디가 없다");
            Assert.AreEqual(Text(NoteKeyPrefix + (isHost ? ResultNote.RivalGone : ResultNote.FinishedAlone)), LabelOf(ResultNoteLabel));
            Assert.AreEqual(Text(LeaveKey), LabelOf(RematchButton));
        }

        [UnityTest]
        public IEnumerator Rival_GoneBehindACard_TheCommentaryWaitsForTheRun()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = true, RunsFirst = true });
            List<CommentaryShown> said = Collect<CommentaryShown>();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Swap, "교대 카드");
            Bed.RemoteLeaves();
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 120, "후반의 달리기");

            string rival = Text(CastNames.HumanKey(Match.Cast.NameOf(OnlineCast.RivalIndex), CastNames.Scheme));
            List<string> lines = LinesOf(CommentaryKind.RivalGone, rival);
            Assert.IsTrue(said.Exists(line => lines.Contains(line.Text)), "카드 뒤에서 나간 상대를 달리기가 시작해도 알리지 않았다");
        }

        [UnityTest]
        public IEnumerator ResultCard_Online_SaysLeave_HidesWhatDoesNotWork_AndLeaves()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60 });
            yield return PlayOnlineToResult();

            Assert.AreEqual(Text(LeaveKey), LabelOf(RematchButton), "큰 단추는 하는 일 (나가기) 을 말한다");
            Assert.IsFalse(IsShown(ToTitleButton), "나가기가 둘이다");
            Assert.IsFalse(IsShown(ResultChip), "온라인에서 듣지 않는 소품 바꾸기가 보인다");
            Assert.IsFalse(IsShown(ResultNoteLabel), "끝까지 함께 한 경기에 한마디가 붙었다");
            Assert.IsFalse(IsShown(OnlineMenu));

            Match.enabled = true;
            yield return Tap(RematchButton);
            yield return WaitForScene(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator Fold_ByBeingReplaced_ShowsWhy_AndLeavesOnlyWhenAsked()
        {
            // 손님인 내 기기가 오래 서 있었다: 방장이 내 자리를 두뇌에 넘기고 그것을 알린다
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = false });
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 90, "전반의 달리기");
            Publish(new PauseRequested());
            Assert.IsTrue(IsShown(OnlineMenu));

            int frames = (int)(new RollbackTuning().GraceSeconds * 60.0) + 120;
            for (int i = 0; i < frames; i++) Bed.StepRemoteOnly();
            for (int i = 0; i < 30 && !Online.IsFolded; i++) StepOnline(default);

            Assert.IsTrue(Online.IsFolded, "전제: 경기가 접혔다. 내 턴 " + Online.Session.Phase + " " + Online.Session.Outcome + (Online.IsAlone ? " 혼자" : string.Empty)
                + ", 상대 " + Bed.Remote.Session.Phase + (Bed.Remote.IsRivalGone ? " 나를 뺐다" : " 나를 빼지 않았다"));
            Assert.AreEqual(SessionOutcome.Replaced, Online.FoldReason);
            Assert.IsTrue(IsShown(Fold), "접힌 까닭의 창이 뜨지 않았다");
            Assert.IsFalse(IsShown(OnlineMenu), "나가기 창이 까닭의 창과 함께 떠 있다");
            Assert.AreEqual(Text(FoldKeyPrefix + FoldCause.Replaced), LabelOf(FoldReason));
            Assert.AreEqual(SceneNames.Game, Services.Get<ISceneFlow>().CurrentScene, "까닭을 읽기 전에 나갔다");

            // 접힌 뒤에는 나가기 창이 다시 뜨지 않는다
            Publish(new PauseRequested());
            Assert.IsFalse(IsShown(OnlineMenu));

            yield return WaitUntil(() => Object.FindAnyObjectByType<FoldNotice>().IsSettled, "창이 자리 잡기");
            yield return Tap(FoldLeave);
            yield return WaitForScene(SceneNames.Title);
        }

        [UnityTest]
        public IEnumerator Fold_ByLosingTheHostBeforeTheStart_ShowsWhy()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = false });
            for (int i = 0; i < 30; i++) StepOnline(default);
            Assert.AreEqual(MatchStage.Lineup, Online.Stage);

            Bed.KillRemote(true);
            for (int i = 0; i < 600 && !Online.IsFolded; i++) StepOnline(default);

            Assert.IsTrue(Online.IsFolded, "전제: 시작하기 전에 방장을 잃으면 접는다");
            Assert.IsTrue(IsShown(Fold));
            Assert.AreEqual(Text(FoldKeyPrefix + FoldCause.Disconnected), LabelOf(FoldReason));
        }

        [UnityTest]
        public IEnumerator Fold_EveryCause_HasItsOwnWords_InBothLanguages()
        {
            var seen = new HashSet<string>();
            foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
            {
                yield return Relaunch(language);
                yield return BootToTitle();
                yield return OpenOnline(new OnlineBedOptions());
                StepOnline(default);
                foreach (FoldCause cause in Enum.GetValues(typeof(FoldCause)))
                {
                    Publish(new MatchFolded(cause));
                    Assert.IsTrue(IsShown(Fold));
                    var reason = Find(FoldReason).GetComponent<TMP_Text>();
                    Assert.AreEqual(Text(FoldKeyPrefix + cause), reason.text);
                    Assert.IsTrue(seen.Add(reason.text), "까닭이 다른데 글이 같다: " + reason.text);
                    reason.ForceMeshUpdate();
                    Assert.IsFalse(reason.isTextOverflowing, "넘쳤다: " + reason.text);
                    Assert.LessOrEqual(reason.textInfo.lineCount, 2, reason.text);
                }

                // 세션이 끝난 까닭마다 화면의 까닭이 있다
                Assert.AreEqual(FoldCause.Replaced, OnlinePeople.CauseOf(SessionOutcome.Replaced));
                Assert.AreEqual(FoldCause.Desync, OnlinePeople.CauseOf(SessionOutcome.Desync));
                Assert.AreEqual(FoldCause.Mismatch, OnlinePeople.CauseOf(SessionOutcome.SetupMismatch));
                Assert.AreEqual(FoldCause.Disconnected, OnlinePeople.CauseOf(SessionOutcome.HostLost));
                Assert.AreEqual(FoldCause.Disconnected, OnlinePeople.CauseOf(SessionOutcome.Left));
            }
        }

        [UnityTest]
        public IEnumerator Waiting_ShortStallsDoNotShow_LongOnesDo_AndItStaysLongEnoughToRead()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = true });
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 90, "전반의 달리기");
            var chip = Find(Waiting).GetComponent<WaitingChip>();
            var group = Find(Waiting).GetComponent<CanvasGroup>();
            Assert.IsFalse(Online.IsWaiting);

            // 화면의 시간을 시험이 쥔다: 한 프레임이 0.1초다
            float now = ScreenClock.Now;
            IEnumerator Frames(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    now += ClockStep;
                    ScreenClock.Hold(now, ClockStep);
                    yield return null;
                }
            }

            yield return Frames(3);
            Assert.IsFalse(chip.IsShown);

            // 상대의 기기가 말없이 선다 (채널은 아직 끊긴 줄 모른다): 내 경기가 상대의 입력을 기다린다
            Bed.KillRemote(false);
            for (int i = 0; i < 200 && !Online.IsWaiting; i++) StepOnline(MyHand());
            Assert.IsTrue(Online.IsWaiting, "전제: 상대의 입력이 오지 않아 기다린다");

            yield return Frames(4);
            Assert.IsFalse(chip.IsShown, "0.4초의 기다림에 표시가 떴다");
            Assert.AreEqual(0f, group.alpha);

            // 짧은 기다림이 풀리면 처음부터 다시 센다
            Publish(FrameWith(false));
            yield return Frames(1);
            Publish(FrameWith(true));
            yield return Frames(4);
            Assert.IsFalse(chip.IsShown, "끊어진 기다림을 이어서 셌다");

            yield return Frames(4);
            Assert.IsTrue(chip.IsShown, "0.8초를 기다렸는데 표시가 없다");
            Assert.Greater(group.alpha, 0.9f);
            Assert.AreEqual(Text("online.waiting"), LabelOf(Waiting));

            // 막 뜬 표시는 기다림이 풀려도 읽을 만큼은 남는다
            Publish(FrameWith(false));
            yield return Frames(2);
            Assert.IsTrue(chip.IsShown, "뜨자마자 사라졌다");
            yield return Frames(10);
            Assert.IsFalse(chip.IsShown);
            Assert.AreEqual(0f, group.alpha);
        }

        [UnityTest]
        public IEnumerator LineupCard_NamesTheTwoPeople_AsTheCommentaryDoes([Values(1, 0)] int guestFur)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60, IsHost = true, GuestFur = guestFur });
            StepOnline(default);
            yield return null;
            IMatchCast cast = Match.Cast;
            string mine = CastNames.HumanKey(cast.NameOf(OnlineCast.MyIndex), CastNames.Scheme);
            string theirs = CastNames.HumanKey(cast.NameOf(OnlineCast.RivalIndex), CastNames.Scheme);
            Assert.AreNotEqual(mine, theirs, "두 사람을 같은 이름으로 부른다");

            var names = new List<string>();
            foreach (TMP_Text label in Find(Lineup).GetComponentsInChildren<TMP_Text>())
            {
                if (!label.name.StartsWith("Name_", StringComparison.Ordinal)) continue;
                names.Add(label.text);
                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing, "이름이 넘쳤다: " + label.text);
            }

            Assert.AreEqual(4, names.Count, "전제: 카드의 이름 넷");
            if (mine != null) CollectionAssert.Contains(names, Text(mine), "내 이름");
            CollectionAssert.Contains(names, Text(theirs), "상대의 이름");
            CollectionAssert.AllItemsAreUnique(names);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Commentary_EveryLine_FitsWithEveryHumanName_InBothLanguages()
        {
            const string CaptionText = HudCanvas + "/Commentary/Body/Text";
            const int CaptionRows = 2;
            const float EdgeTolerance = 1f;
            foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
            {
                yield return Relaunch(language);
                yield return BootToTitle();
                yield return OpenOnline(new OnlineBedOptions());
                StepOnline(default);
                Object.FindAnyObjectByType<MatchCommentary>().enabled = false;
                HeroFursAsset all = Resources.FindObjectsOfTypeAll<HeroFursAsset>()[0];
                var names = new List<string> { Text(CastNames.RivalKey), Text(CastNames.AllyKey) };
                for (int i = 0; i < all.Count; i++)
                {
                    names.Add(Text(CastNames.FurKeyPrefix + all.GetId(i)));
                    for (int n = 1; n <= CastNames.MaxNumber; n++) names.Add(Text(CastNames.FurKeyPrefix + all.GetId(i) + "." + n));
                }

                TMP_Text text = Find(CaptionText).GetComponent<TMP_Text>();
                CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
                var problems = new List<string>();
                int lines = 0;
                foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
                {
                    foreach (CommentaryKind kind in Enum.GetValues(typeof(CommentaryKind)))
                    {
                        for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                        {
                            string raw = Text(CommentarySetAsset.KeyOf(kind, i, tone));
                            if (!raw.Contains("{0}")) continue;
                            foreach (string name in names)
                            {
                                string line = CommentaryTexts.BreakRows(string.Format(raw, name, "59.99"), true);
                                Publish(new CommentaryShown(line));
                                text.ForceMeshUpdate();
                                string shown = line.Replace("\n", " / ");
                                if (text.textInfo.lineCount > CaptionRows) problems.Add("세 줄: " + shown);
                                else if (line.Split('\n').Length != text.textInfo.lineCount) problems.Add("정한 자리가 아닌 곳에서 줄이 바뀐다: " + shown);
                                if (text.isTextOverflowing) problems.Add("넘쳤다: " + shown);
                                if (text.GetRenderedValues(true).x > text.rectTransform.rect.width + EdgeTolerance) problems.Add("옆으로 넘쳤다: " + shown);
                                lines++;
                            }
                        }
                    }
                }

                Assert.Greater(lines, 300, "전제: 이름이 들어가는 줄을 다 보았다");
                Assert.IsEmpty(problems, language + ": " + problems.Count + " 줄\n" + string.Join("\n", problems));
            }
        }

        [UnityTest]
        public IEnumerator OnlineUi_TouchTargets_AreBigEnough_AndStayInsideTheScreen([Values] bool isLeftHanded)
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60 });
            var settings = Services.Get<CatGames.Core.Settings.DeviceSettings>();
            settings.SetLeftHanded(isLeftHanded);
            StepOnline(default);
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "이모트 줄");
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            var canvas = Find(OnlineCanvas).GetComponent<Canvas>();
            float scale = canvas.scaleFactor;
            var rects = new List<Rect>();
            foreach (EmoteKind emote in Enum.GetValues(typeof(EmoteKind)))
            {
                Rect button = PixelsOf(EmoteRow + "/" + emote + "Button");
                Assert.GreaterOrEqual(button.width / scale, MinTouch - 0.5f, emote + " 단추의 너비");
                Assert.GreaterOrEqual(button.height / scale, MinTouch - 0.5f, emote + " 단추의 높이");
                Assert.IsTrue(Contains(screen, button), emote + " 단추가 화면 밖이다");
                foreach (Rect other in rects) Assert.IsFalse(other.Overlaps(button), "이모트 단추가 겹친다");
                rects.Add(button);
            }

            // 줄은 라인업 카드 아래에 있다: 카드의 단추와 겹치지 않는다
            Rect card = PixelsOf(Lineup);
            foreach (Rect button in rects) Assert.IsFalse(card.Overlaps(button), "이모트 단추가 라인업 카드와 겹친다");
            Assert.IsTrue(Contains(screen, PixelsOf(MineBubble)) && Contains(screen, PixelsOf(TheirBubble)), "말풍선이 화면 밖이다");

            // 카드가 닫힐 때 떠 있던 말풍선은 제자리에서 사라진다: 줄이 올라갈 자리 (화면 가운데) 로 튀지 않는다
            Publish(new EmoteRequested(EmoteKind.Happy));
            var mine = Find(MineBubble).GetComponent<EmoteBubble>();
            Assert.IsTrue(mine.IsShown, "전제: 내 말풍선이 떴다");
            Rect bubble = PixelsOf(MineBubble);
            ScreenClock.Hold(ScreenClock.Now, 0f);
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Run && Online.Session.Frame > 30, "전반의 달리기");
            yield return null;
            Assert.IsTrue(mine.IsShown, "전제: 말풍선이 아직 떠 있다");
            Assert.AreEqual(bubble.yMin, PixelsOf(MineBubble).yMin, 0.5f, "떠 있던 말풍선이 카드가 닫힐 때 튀었다");
            ScreenClock.Release();
            yield return WaitUntil(() => !mine.IsShown && Find(EmoteRow).GetComponent<CanvasGroup>().alpha == 0f, "말풍선과 줄이 사라지기");
            yield return null;
            yield return null;

            // 달리는 동안의 기다림 표시는 자막 밑에, 전반 끝의 이모트 줄은 조작 단추 위에 선다 (조작의 그림과도 자막과도 겹치지 않는다)
            string[] controls = { HudCanvas + "/ShoveArt", ItemButton, HudCanvas + "/StickHint", HudCanvas + "/Commentary/Body" };
            Rect chip = PixelsOf(Waiting);
            Assert.IsTrue(Contains(screen, chip), "기다림 표시가 화면 밖이다");
            Assert.Greater(chip.yMin, screen.height * 0.5f, "달리는 동안의 기다림 표시가 자막 밑으로 올라가지 않았다");
            foreach (string control in controls) Assert.IsFalse(PixelsOf(control).Overlaps(chip), "기다림 표시가 조작과 겹친다: " + control);
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.HalfEnd, "전반의 끝");
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "전반 끝의 이모트 줄");
            var raised = new List<Rect> { PixelsOf(MineBubble), PixelsOf(TheirBubble) };
            foreach (EmoteKind emote in Enum.GetValues(typeof(EmoteKind))) raised.Add(PixelsOf(EmoteRow + "/" + emote + "Button"));
            foreach (Rect rect in raised)
            {
                Assert.IsTrue(Contains(screen, rect), "전반 끝의 이모트가 화면 밖이다");
                Assert.Greater(rect.yMin, rects[0].yMax, "전반 끝의 이모트 줄이 올라가지 않았다");
                Assert.IsFalse(rect.Overlaps(chip), "올라간 이모트 줄이 기다림 표시의 자리와 겹친다");
                foreach (string control in controls) Assert.IsFalse(PixelsOf(control).Overlaps(rect), "전반 끝의 이모트가 조작과 겹친다: " + control);
            }

            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Swap, "교대 카드");
            yield return null;
            Assert.AreEqual(rects[0].yMin, PixelsOf(EmoteRow + "/" + EmoteKind.Meow + "Button").yMin, 0.5f, "카드가 뜨면 이모트 줄이 카드 아래로 돌아온다");

            Publish(new PauseRequested());
            PopIn pop = Find(MenuResume).GetComponentInParent<PopIn>();
            yield return WaitUntil(() => pop.transform.localScale == Vector3.one, "나가기 창이 제자리에 서기");
            foreach (string path in new[] { MenuResume, MenuLeave, MenuMute })
            {
                Rect button = PixelsOf(path);
                Assert.GreaterOrEqual(button.height / scale, MinTouch - 0.5f, path);
                Assert.IsTrue(Contains(screen, button), path + " 가 화면 밖이다");
            }

            Publish(new ResumeRequested());
            settings.SetLeftHanded(false);
        }

        // 시뮬레이터에서 찾은 것 (2026-12-29): 뛴 사람의 이모트 줄이 경기 끝의 "기록을 지켰다!" 위에 서서 글을 가렸다
        [UnityTest]
        public IEnumerator MatchEnd_TheEmoteRow_LeavesTheVerdictReadable_AndStandsWhereTheResultCardKeepsIt()
        {
            yield return OpenOnline(new OnlineBedOptions { RoundTripMs = 60 });
            yield return PlayOnlineUntil(() => Online.Stage == MatchStage.MatchEnd, "경기의 끝");
            Assert.IsFalse(Online.IsResting, "전제: 이번 턴을 뛴 사람이다");
            Assert.IsTrue(Online.CanEmote, "전제: 경기 끝에는 이모트를 보낸다");
            yield return WaitUntil(() => Find(EmoteRow).GetComponent<CanvasGroup>().interactable, "경기 끝의 이모트 줄");
            Assert.AreEqual(MatchStage.MatchEnd, Online.Stage);

            string[] plates = { HudCanvas + "/Verdict/Held", HudCanvas + "/Verdict/Broken", HudCanvas + "/Verdict/Tied" };
            var row = new List<string> { MineBubble, TheirBubble };
            foreach (EmoteKind emote in Enum.GetValues(typeof(EmoteKind))) row.Add(EmoteRow + "/" + emote + "Button");
            foreach (string part in row)
            {
                foreach (string plate in plates) Assert.IsFalse(PixelsOf(part).Overlaps(PixelsOf(plate)), part + " 이 승패의 글을 가린다: " + plate);
            }

            // 줄이 조작의 자리로 내려왔으니 조작의 그림은 거둔다
            Assert.AreEqual(0f, Find(HudCanvas + "/ShoveArt").GetComponentInParent<CanvasGroup>().alpha, "밀치기 단추의 그림이 이모트 줄과 겹친다");
            float y = PixelsOf(EmoteRow + "/" + EmoteKind.Meow + "Button").yMin;
            yield return PlayOnlineToResult();
            yield return null;
            Assert.AreEqual(y, PixelsOf(EmoteRow + "/" + EmoteKind.Meow + "Button").yMin, 0.5f, "결과 카드가 뜰 때 이모트 줄이 튄다");
        }

        [UnityTest]
        public IEnumerator Solo_TheOnlineUi_StaysAsleep_AndThePauseButtonStillPauses()
        {
            yield return BootToTitle();
            yield return TouchStart();
            List<EmoteShown> shown = Collect<EmoteShown>();
            yield return SkipTo(MatchStage.Run);
            yield return null;

            var row = GameObject.Find(EmoteRow).GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, row.alpha, "혼자 하는 경기에 이모트 줄이 보인다");
            Assert.IsFalse(row.blocksRaycasts, "보이지 않는 줄이 누름을 받는다");
            Assert.AreEqual(0f, GameObject.Find(Waiting).GetComponent<CanvasGroup>().alpha, "혼자 하는 경기에 기다림 표시가 보인다");
            Assert.IsFalse(IsShown(Waiting + "/Text"), "혼자 하는 경기는 기다림의 글을 깨우지 않는다 (글꼴에 글자를 청하지 않는다)");
            Assert.IsFalse(IsShown(OnlineMenu) || IsShown(Fold), "온라인의 창이 떠 있다");
            Publish(new EmoteRequested(EmoteKind.Happy));
            Assert.AreEqual(0, shown.Count, "혼자 하는 경기에서 이모트가 떴다");

            // 멈춤 단추는 전처럼 경기를 세운다
            Publish(new PauseRequested());
            Assert.IsTrue(Match.IsPaused, "혼자 하는 경기의 멈춤 단추가 경기를 세우지 않는다");
            Assert.IsFalse(IsShown(OnlineMenu), "혼자 하는 경기에 나가기 창이 떴다");
            Publish(new ResumeRequested());
            Assert.IsFalse(Match.IsPaused);
        }

        // 지금의 경기 그대로이고 기다림만 다른 프레임
        private static MatchFrame FrameWith(bool isWaiting)
        {
            MatchFrame frame = MatchReadout.Frame(Match);
            frame.IsWaiting = isWaiting;
            return frame;
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            return inner.xMin >= outer.xMin && inner.xMax <= outer.xMax && inner.yMin >= outer.yMin && inner.yMax <= outer.yMax;
        }

        private static Rect PixelsOf(string path)
        {
            var rect = (RectTransform)Find(path).transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static string Text(string key)
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, key);
        }

        private static string LabelOf(string path)
        {
            foreach (TMP_Text label in Find(path).GetComponentsInChildren<TMP_Text>())
            {
                if (label.gameObject.activeInHierarchy) return label.text;
            }

            Assert.Fail("글이 없다: " + path);
            return null;
        }

        // 그 사건의 모든 줄 (두 말투). 이름이 들어간 채로, 자막이 보이는 모양 그대로다.
        private static List<string> LinesOf(CommentaryKind kind, string name)
        {
            CommentarySetAsset set = Resources.FindObjectsOfTypeAll<CommentarySetAsset>()[0];
            var lines = new List<string>();
            foreach (CommentaryTone tone in Enum.GetValues(typeof(CommentaryTone)))
            {
                for (int i = 0; i < set.GetRule(kind).LineCount; i++)
                {
                    lines.Add(CommentaryTexts.BreakRows(Text(CommentarySetAsset.KeyOf(kind, i, tone)).Replace("{0}", name), true));
                }
            }

            Assert.Greater(lines.Count, 1, "전제: 그 사건의 줄이 있다");
            return lines;
        }

        private static void Publish<T>(T message) where T : struct
        {
            Services.Get<EventBus>().Publish(message);
        }

        private List<T> Collect<T>() where T : struct
        {
            var seen = new List<T>();
            Action<T> listen = seen.Add;
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe(listen);
            _forget.Add(() => bus.Unsubscribe(listen));
            return seen;
        }
    }
}
