#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatPool.Proto
{
    /// <summary>
    /// 옆 당구대를 말로 치는 창구 (M2 S3 의 이해 관문, TalkDesk 와 같은 짜임). 앱을 `-talk 폴더 -carom` 으로 띄우면 사구의 연습 1 부터, 그 폴더에 하던 판이 있으면 그 판부터 시작한다.
    /// 한 줄대로 보통 솜씨의 손으로 치고, 내가 정할 다음 때까지 진행한 뒤 화면 그대로의 그림과 그사이의 필름을 남긴다. 규칙이나 정답은 말하지 않는다. 쓰는 법은 Tools/PoolTalk/talk.sh.
    /// </summary>
    public sealed class CaromDesk : MonoBehaviour
    {
        /// <summary>이 창구를 부르는 인자.</summary>
        internal const string Argument = "-carom";
        internal const string FolderArgument = "-talk";
        private const string Usage = "못 알아들었다. 쓰는 법: 공 A 비낌 -40 당점 0 -80 세기 50 / 각도 35 세기 60 (세기를 빼면 겨눠 보기만 하고, 선은 세기 50 의 것이다) / 보기 공 A 비낌 -40 세기 75 (치지 않고 그 세기의 선을 본다) / 당점 가운데, 위, 아래, 왼쪽, 오른쪽 / 자리 4 / 보기 자리 4 / 연습 1 (1–6) / 판 모찌 사구 1 (모찌 나비 까미, 사구 삼구, 칸 1–3) / 단추 넘기기 (보이는 단추의 글) / 그림 / 끝";
        private const string NothingHappened = "아무 일도 일어나지 않았다. 지금 화면을 본다.";
        private const int FramesPerSecond = 60;
        private const int IdleFramesPerSecond = 15;
        private const float FilmStep = 0.4f;
        private const double Percent = 100.0;

        private readonly TalkPhone _phone = new TalkPhone();
        private TalkMail _mail;
        private string _folder;
        private CaromScene _table;
        private CaromScreen _screen;
        private ISceneFlow _flow;
        private CaromTags _tags;
        private CaromPlay _tagged;
        private TMP_FontAsset _font;
        private PoolRandom _random;
        private bool _hasActed = true;

        // 연습이 잠근 것을 말했을 때 무엇이 잠겼는지
        private string _locked;

        private CaromPlay Play => _table == null ? null : _table.Play;

        // 판이 없으면 구슬판이라 내가 고를 때다. 연습은 됐든 아니든 저절로 다음 배치로 간다.
        private bool IsMine => Play == null || (!_screen.IsGettingReady && (Play.Stage == CaromStage.Aim || Play.Stage == CaromStage.Seat || Play.Stage == CaromStage.Pass || (Play.Stage == CaromStage.Over && Play.Lesson == null)));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Open()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, FolderArgument);
            if (at < 0 || at + 1 >= arguments.Length || Application.isEditor || Array.IndexOf(arguments, Argument) < 0) return;

            // 씬이 진짜 저장 폴더를 등록하기 전에 이 폴더의 것을 먼저 올린다
            string folder = arguments[at + 1];
            GameServices.EnsureRegistered(Path.Combine(folder, "data"));
            var desk = new GameObject(nameof(CaromDesk)).AddComponent<CaromDesk>();
            desk._folder = folder;
            DontDestroyOnLoad(desk.gameObject);

            // 창 없이 띄워 두는 창구다. 스피커로 소리가 나지 않게 한다.
            AudioListener.volume = 0f;
        }

        private IEnumerator Start()
        {
            _mail = new TalkMail(_folder, _phone);
            _mail.Resume();
            _random = new PoolRandom((ulong)DateTime.UtcNow.Ticks);
            _flow = Services.Get<ISceneFlow>();
            while (_flow.IsLoading || _flow.CurrentScene == SceneNames.Boot) yield return null;
            yield return EnterCarom();
            Time.captureFramerate = FramesPerSecond;
            yield return Reply();
            Time.captureFramerate = 0;
            while (true)
            {
                yield return Listen();
            }
        }

        // 나가기를 눌렀으면 타이틀이다. 이 창구는 옆 당구대만 치므로 돌아온다.
        private IEnumerator EnterCarom()
        {
            while (_flow.IsLoading) yield return null;
            if (_table != null && _flow.CurrentScene == SceneNames.Carom) yield break;
            if (_flow.CurrentScene != SceneNames.Carom) GoToCarom();
            yield return null;
            while (_flow.IsLoading || _flow.CurrentScene != SceneNames.Carom) yield return null;
            yield return null;
            _table = FindAnyObjectByType<CaromScene>();
            _screen = FindAnyObjectByType<CaromScreen>();
            _font = FindAnyObjectByType<TMP_Text>(FindObjectsInactive.Include).font;
            _phone.Attach(null);
            _table.PointOverride = TalkPhone.PixelsPerPoint;

            // 배율이 바뀌면 여백이 진짜 창의 것으로 돌아간다. 다 바뀐 뒤에 맞춘다.
            yield return null;
            yield return null;
            _phone.Fit();

            // 구슬판은 말로 고르는 데가 아니다. 판도 연습도 없으면 연습부터다.
            if (Play == null) _screen.Teach(CaromGame.Four);
            yield return null;
        }

        private async void GoToCarom()
        {
            try
            {
                await _flow.LoadAsync(SceneNames.Carom);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }

        private void LateUpdate()
        {
            if (Play != _tagged)
            {
                _tags?.Release();
                _tags = Play == null ? null : new CaromTags(_table.Shapes, Play.Setup, _font);
                _tagged = Play;
            }

            if (Play != null) _tags.Draw(Play);
        }

        private IEnumerator Listen()
        {
            Application.targetFrameRate = IdleFramesPerSecond;
            string text;
            while (!_mail.TryTake(out text)) yield return null;
            Application.targetFrameRate = -1;
            Time.captureFramerate = FramesPerSecond;
            yield return Obey(CaromOrder.Parse(text));
            Time.captureFramerate = 0;
        }

        private IEnumerator Obey(CaromOrder order)
        {
            if (!order.IsUnderstood)
            {
                _mail.Answer(Usage);
                yield break;
            }

            if (order.IsQuit)
            {
                _mail.Answer(string.Empty);
                Application.Quit();
                yield break;
            }

            _hasActed = true;
            _locked = LockedIn(order);
            if (_locked != null)
            {
                _hasActed = false;
            }
            else if (order.ButtonText != null)
            {
                yield return Press(order.ButtonText);
            }
            else if (order.LessonNumber != null)
            {
                _screen.OpenLesson(order.LessonNumber.Value - 1);
                yield return null;
            }
            else if (order.Rival != null)
            {
                _screen.Open(order.Rival.Value, order.Game, order.Step - 1, (ulong)(order.SeedNumber ?? _random.Next(1000000)), CaromPlay.Me);
                yield return null;
            }
            else if (order.SeatNumber != null)
            {
                yield return Sit(order.SeatNumber.Value - 1, order.IsLook);
            }
            else if (IsShot(order))
            {
                yield return Strike(order);
            }

            yield return Reply();
        }

        // 내가 정할 다음 때까지 틀고 그 화면을 답한다
        private IEnumerator Reply()
        {
            string films = string.Empty;
            if (!IsMine)
            {
                yield return Film();
                films = _mail.NameFilms();
            }

            yield return Settle();
            _mail.Answer((_hasActed ? string.Empty : (_locked ?? NothingHappened) + "\n") + _mail.TakePicture() + films);

            // 해 보기만 한 자리와 당기기만 한 세기는 손을 뗀 것이다
            Play?.HoldSeat(CaromMatch.NoSeat);
            Play?.SetPower(0.0);
        }

        // 연습은 가르치는 것만 열어 둔다. 창구는 눌러 볼 수 없어 화면의 앞발 대신 말로 알린다.
        private string LockedIn(CaromOrder order)
        {
            if (Play == null) return order.SeatNumber != null || IsShot(order) ? "구슬판이다. 단추 시작, 연습 1, 판 모찌 사구 1 처럼 먼저 판을 연다." : null;
            if (Play.Stage == CaromStage.Pass) Play.TakeOver();
            if (Play.Lesson == null || Play.Stage != CaromStage.Aim) return null;
            var names = new List<string>();
            if ((order.BallName != null || order.Degrees != null) && !Play.CanUse(CaromControl.Aim)) names.Add("겨눔");
            if (order.TipX != null && !Play.CanUse(CaromControl.Tip)) names.Add("당점");
            if (order.SeatNumber != null && !Play.CanUse(CaromControl.Seat)) names.Add("자리");
            return names.Count == 0 ? null : $"이 연습에서 잠긴 것: {string.Join(", ", names)}. 그 말을 빼고 다시 한다. 아직 치지 않았다.";
        }

        private static bool IsShot(CaromOrder order) => order.BallName != null || order.Degrees != null || order.TipX != null || order.PowerPercent != null;

        private IEnumerator Press(string text)
        {
            Button button = TalkButtons.Find(text);
            _hasActed = button != null;
            if (button == null) yield break;
            button.onClick.Invoke();
            yield return null;
            yield return null;
            yield return EnterCarom();
        }

        private IEnumerator Sit(int seat, bool isLook)
        {
            if (Play.Stage == CaromStage.Seat)
            {
                Play.HoldSeat(seat);
                _hasActed = Play.HeldSeat == seat;
                yield return null;
                if (_hasActed && !isLook) Play.Sit(seat);
                yield break;
            }

            _hasActed = !isLook && Play.Sit(seat);
        }

        private IEnumerator Strike(CaromOrder order)
        {
            _hasActed = Play.Stage == CaromStage.Aim;
            if (!_hasActed) yield break;
            if (order.BallName != null || order.Degrees != null) _hasActed = TryAim(order);
            if (!_hasActed) yield break;
            if (order.TipX != null) _table.Hand.PutTip(new Vector2((float)(order.TipX.Value / Percent), (float)(order.TipY.Value / Percent)));
            yield return null;
            if (order.PowerPercent == null) yield break;
            if (order.IsLook)
            {
                // 진짜 손은 당기는 동안 그 세기의 선을 본다
                Play.SetPower(order.PowerPercent.Value / Percent);
                yield break;
            }

            // 보통 솜씨의 손이 떨린 대로 겨누고, 그 선을 잠깐 보인 뒤 친다. 연습이 잠근 것은 떨리지 않는다.
            const float ShownSeconds = 0.3f;
            CaromPreview preview = Play.Preview;
            double dx = preview.PointX(preview.GhostIndex) - preview.PointX(0);
            double dy = preview.PointY(preview.GhostIndex) - preview.PointY(0);
            Vector2 tip = _table.Hand.Tip;
            CaromShot meant = CaromShot.Toward(Play.AimX, Play.AimY, order.PowerPercent.Value / Percent, tip.x, tip.y);
            CaromShot shot = _table.Hall.NormalHand.ToHand().Tremble(meant, Math.Sqrt(dx * dx + dy * dy), Play.Setup.Tuning, ref _random);
            Play.Aim(shot.DirectionX, shot.DirectionY);
            if (Play.CanUse(CaromControl.Tip)) _table.Hand.PutTip(new Vector2((float)shot.TipX, (float)shot.TipY));
            yield return new WaitForSeconds(ShownSeconds);
            _table.Shoot(shot.Power);
        }

        // 공을 말하면 그 공을, 비낌도 말하면 그만큼 옆을 맞히게 겨눈다
        private bool TryAim(CaromOrder order)
        {
            if (order.Degrees != null)
            {
                double angle = order.Degrees.Value * Mathf.Deg2Rad;
                Play.Aim(Math.Sin(angle), Math.Cos(angle));
                return true;
            }

            int ball = CaromTags.BallOf(Play.Setup, order.BallName);
            if (ball == CaromBalls.None) return false;
            CaromBalls balls = Play.Match.Balls;
            int own = CaromBalls.OwnOf(Play.Match.Shooter);
            double x = balls.X(ball) - balls.X(own);
            double y = balls.Y(ball) - balls.Y(own);

            // 내 공의 한가운데가 지나갈 줄을 오른쪽으로 민다. 100 이면 두 공이 겨우 스친다.
            double far = Math.Sqrt(x * x + y * y);
            double sine = Math.Min(1.0, 2.0 * Play.Setup.Tuning.BallRadius * order.AsidePercent / Percent / far);
            double cosine = Math.Sqrt(1.0 - sine * sine);
            Play.Aim(x * cosine + y * sine, y * cosine - x * sine);
            return true;
        }

        // 내가 정할 때가 올 때까지 튼다. 정한 사이마다, 그리고 때가 바뀔 때마다 한 장씩 남긴다.
        private IEnumerator Film()
        {
            _phone.StartFilm();
            CaromStage stage = Play.Stage;
            float wait = 0f;
            while (!IsMine)
            {
                if (wait <= 0f || Play.Stage != stage)
                {
                    stage = Play.Stage;
                    wait = FilmStep;
                    _mail.Shoot();
                }

                yield return null;
                wait -= Time.deltaTime;
            }

            _mail.Shoot();
        }

        // 눈길은 다른 스레드가 셈한다. 떠오를 때까지 기다렸다가 찍는다. 끝난 판이면 결과의 띠가 설 때까지다.
        private IEnumerator Settle()
        {
            const int MostFrames = 600;
            const float FlourishSeconds = 0.75f;
            const float ResultSeconds = 1.5f;
            yield return null;
            if (Play == null) yield break;
            for (int i = 0; i < MostFrames && Play.Stage == CaromStage.Seat && !Play.TryGetLook(out _); i++) yield return null;
            yield return new WaitForSeconds(Play.Stage == CaromStage.Over ? ResultSeconds : FlourishSeconds);
            yield return null;
        }
    }
}
#endif
