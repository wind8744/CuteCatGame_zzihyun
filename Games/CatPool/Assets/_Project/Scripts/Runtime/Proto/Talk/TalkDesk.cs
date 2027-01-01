#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Bots;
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
    /// 말로 치는 창구 (M1 S3, 관문 D). 앱을 `-talk 폴더` 로 띄우면 창 대신 그 폴더로 이야기한다: ask.txt 의 한 줄대로 보통 솜씨의 손으로 치고,
    /// 내가 정할 다음 때까지 진행한 뒤, 화면 그대로의 그림과 그사이의 필름을 남기고 answer.txt 에 그 이름만 적는다. 규칙이나 정답은 말하지 않는다.
    /// 저장은 그 폴더 안에만 한다. 쓰는 법은 Tools/PoolTalk/talk.sh.
    /// </summary>
    public sealed class TalkDesk : MonoBehaviour
    {
        private const string Argument = "-talk";
        private const string AskFile = "ask.txt";
        private const string AnswerFile = "answer.txt";
        private const string Usage = "못 알아들었다. 쓰는 법: 판 9 (9 10 11 12 1 2 3 4 5 6) / 공 3 구멍 2 (겨눠 보기) / 공 3 구멍 2 세기 45 / 각도 35 세기 60 / 보기 자리 4 / 자리 4 / 단추 다음 시각 (보이는 단추의 글) / 그림 / 끝";
        private const string BackName = "BackButton";
        private const string NothingHappened = "아무 일도 일어나지 않았다. 지금 화면을 본다.";
        private const int FramesPerSecond = 60;
        private const int IdleFramesPerSecond = 15;
        private const float FilmStep = 0.4f;
        private const double Percent = 100.0;

        private readonly TalkPhone _phone = new TalkPhone();
        private string _folder;
        private GameTable _table;
        private NightScreen _night;
        private ISceneFlow _flow;
        private string _scene;
        private TalkNumbers _numbers;
        private MatchPlay _numbered;
        private PoolRandom _random;
        private int _turn;
        private bool _hasActed = true;

        // 타이틀에는 당구대가 없다
        private MatchPlay Play => _table == null ? null : _table.Play;
        private PlayStage StageNow => Play == null ? PlayStage.Over : Play.Stage;

        // 한 수는 못 풀면 저절로 다시 놓인다
        private bool IsMine => _table == null || (!_night.IsBusy && (Play == null || Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.Seat || (Play.Stage == PlayStage.Over && (Play.Problem == null || Play.IsSolved))));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Open()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, Argument);
            if (at < 0 || at + 1 >= arguments.Length || Application.isEditor) return;

            // 씬이 진짜 저장 폴더를 등록하기 전에 이 폴더의 것을 먼저 올린다
            string folder = arguments[at + 1];
            GameServices.EnsureRegistered(Path.Combine(folder, "data"));
            var desk = new GameObject(nameof(TalkDesk)).AddComponent<TalkDesk>();
            desk._folder = folder;
            DontDestroyOnLoad(desk.gameObject);

            // 창 없이 띄워 두는 창구다. 스피커로 소리가 나지 않게 한다.
            AudioListener.volume = 0f;
        }

        private IEnumerator Start()
        {
            _random = new PoolRandom((ulong)DateTime.UtcNow.Ticks);
            _flow = Services.Get<ISceneFlow>();

            // 처음 켠 앱은 타이틀을 거치지 않고 들어온다
            while (_flow.IsLoading || (_flow.CurrentScene != SceneNames.Title && _flow.CurrentScene != SceneNames.Game)) yield return null;
            if (_flow.CurrentScene == SceneNames.Title) LoadGame(_flow);
            yield return FollowScene();

            // 저장된 판이 있으면 이미 이어지고 있다. 새 그림이 앞의 그림을 덮지 않게 번호를 이어 가고, 상대의 차례에 꺼졌으면 내 차례까지 튼다.
            string last = Directory.GetFiles(_folder, "*_now.png").Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).LastOrDefault();
            if (last != null) _turn = int.Parse(last.Substring(0, last.IndexOf('_'))) + 1;
            Time.captureFramerate = FramesPerSecond;
            yield return Reply();
            Time.captureFramerate = 0;
            while (true)
            {
                yield return Listen();
            }
        }

        // 단추가 씬을 바꿨으면 새 씬의 당구대와 캔버스를 다시 찾아 건다. 앞 씬에서 쥔 것은 모두 죽어 있다.
        private IEnumerator FollowScene()
        {
            while (_flow.IsLoading) yield return null;
            if (_flow.CurrentScene == _scene) yield break;
            _scene = _flow.CurrentScene;
            yield return null;
            _table = FindAnyObjectByType<GameTable>();
            _night = FindAnyObjectByType<NightScreen>();
            _phone.Attach(_table);
            yield return null;
            _phone.Fit();
            yield return null;
        }

        private void LateUpdate()
        {
            if (Play != _numbered)
            {
                _numbers?.Release();
                _numbers = Play == null ? null : new TalkNumbers(_table, FindAnyObjectByType<TMP_Text>(FindObjectsInactive.Include).font);
                _numbered = Play;
            }

            if (Play != null) _numbers.Draw(Play);
        }

        private static async void LoadGame(ISceneFlow flow)
        {
            try
            {
                await flow.LoadAsync(SceneNames.Game);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }

        private IEnumerator Listen()
        {
            string ask = Path.Combine(_folder, AskFile);
            Application.targetFrameRate = IdleFramesPerSecond;
            while (!File.Exists(ask)) yield return null;
            string text = File.ReadAllText(ask);
            File.Delete(ask);
            Application.targetFrameRate = -1;
            Time.captureFramerate = FramesPerSecond;
            yield return Obey(TalkOrder.Parse(text));
            Time.captureFramerate = 0;
        }

        private IEnumerator Obey(TalkOrder order)
        {
            if (!order.IsUnderstood)
            {
                Answer(Usage);
                yield break;
            }

            if (order.IsQuit)
            {
                Answer(string.Empty);
                Application.Quit();
                yield break;
            }

            if (_table == null && order.Hour != null)
            {
                Answer("여기는 타이틀이다. 단추 시작 으로 들어간다.");
                yield break;
            }

            if (order.Hour != null && !_table.Night.TryGet(order.Hour.Value, out _))
            {
                Answer("그런 판은 없다. 있는 판: " + string.Join(" ", _table.Night.Rivals.Select(rival => rival.Hour)));
                yield break;
            }

            _hasActed = false;
            if (order.ButtonText != null) yield return Press(order.ButtonText);
            else if (order.Hour != null) yield return OpenMatch(order);
            else if (order.SeatNumber != null) yield return Sit(order.SeatNumber.Value - 1, order.IsLook);
            else if (order.BallNumber != null || order.Degrees != null) yield return Strike(order);
            else _hasActed = true;
            yield return Reply();
        }

        // 내가 정할 다음 때까지 틀고 그 화면을 답한다
        private IEnumerator Reply()
        {
            string films = string.Empty;
            if (!IsMine)
            {
                yield return Film();
                films = NameFilms();
            }

            yield return Settle();
            Answer((_hasActed ? string.Empty : NothingHappened + "\n") + TakePicture() + films);

            // 해 보기만 한 자리는 손을 뗀 것이다
            if (Play != null) Play.HoldSeat(PoolMatch.NoSeat);
        }

        // 보이는 단추 가운데 그 글이 적힌 것이나 그 이름의 것. BackButton 은 화면마다 이름이 다르니 (ShelfBackButton 들) 맨 위에 보이는 < 를 누른다.
        private IEnumerator Press(string text)
        {
            Button[] buttons = FindObjectsByType<Button>().Where(shown => shown.IsInteractable()).ToArray();
            Button button = text == BackName
                ? buttons.Where(shown => shown.name.EndsWith(BackName, StringComparison.Ordinal)).OrderByDescending(shown => shown.targetGraphic.canvas.sortingOrder).ThenByDescending(shown => shown.targetGraphic.depth).FirstOrDefault()
                : buttons.FirstOrDefault(shown => shown.name == text || shown.GetComponentsInChildren<TMP_Text>().Any(label => label.text == text));
            if (button == null) yield break;
            _hasActed = true;
            button.onClick.Invoke();
            yield return null;

            // 새 화면이 열리면 글을 이 창의 크기로 다시 그린다
            yield return null;
            yield return FollowScene();
        }

        private IEnumerator OpenMatch(TalkOrder order)
        {
            _hasActed = _night.Open(order.Hour.Value, (ulong)(order.SeedNumber ?? _random.Next(1000000)));
            yield return null;
        }

        private IEnumerator Sit(int pocket, bool isLook)
        {
            // 한 수에서는 겨누다가도 옮겨 앉는다
            if (Play != null && Play.Stage == PlayStage.Aim && !isLook)
            {
                _hasActed = Play.MoveSeat(pocket);
                yield break;
            }

            if (Play == null || Play.Stage != PlayStage.Seat || pocket < 0 || pocket >= Play.Setup.Table.PocketCount) yield break;
            Play.HoldSeat(pocket);
            _hasActed = Play.HeldSeat == pocket;
            yield return null;
            if (_hasActed && !isLook) Play.Sit(pocket);
        }

        private IEnumerator Strike(TalkOrder order)
        {
            if (Play == null || Play.Stage != PlayStage.Aim || !TryAim(order)) yield break;
            _hasActed = true;
            yield return null;
            if (order.PowerPercent == null || order.IsLook) yield break;

            // 보통 솜씨의 손이 떨린 대로 겨누고, 그 선을 잠깐 보인 뒤 친다
            const double Weakest = 0.06;
            const float ShownSeconds = 0.3f;
            Hand hand = _table.NormalHand.ToHand();
            BallSet balls = Play.Match.Balls;
            double dx = Play.Preview.GhostX - balls.X(BallSet.Cue);
            double dy = Play.Preview.GhostY - balls.Y(BallSet.Cue);
            double sideways = _random.NextGauss() * hand.AimError(Math.Sqrt(dx * dx + dy * dy), Play.Setup.Tuning.BallRadius);
            Play.Aim(Play.AimX - Play.AimY * sideways, Play.AimY + Play.AimX * sideways);
            double power = order.PowerPercent.Value / Percent * (1.0 + _random.NextGauss() * hand.Power);
            yield return new WaitForSeconds(ShownSeconds);
            _table.Shoot(Math.Max(Weakest, Math.Min(1.0, power)));
        }

        // 공만 말하면 한가운데를, 구멍도 말하면 공이 그 구멍으로 가게 맞을 데를 눈으로 겨눈다
        private bool TryAim(TalkOrder order)
        {
            BallSet balls = Play.Match.Balls;
            if (order.Degrees != null)
            {
                double angle = order.Degrees.Value * Mathf.Deg2Rad;
                Play.Aim(Math.Sin(angle), Math.Cos(angle));
                return true;
            }

            int ball = order.BallNumber.Value;
            if (ball <= BallSet.Cue || ball >= balls.Count || !balls.IsOn(ball)) return false;
            double x = balls.X(ball);
            double y = balls.Y(ball);
            if (order.PocketNumber != null)
            {
                int pocket = order.PocketNumber.Value - 1;
                if (pocket < 0 || pocket >= Play.Setup.Table.PocketCount) return false;
                ref readonly Pocket hole = ref Play.Setup.Table.PocketAt(pocket);
                double wayX = hole.X - x;
                double wayY = hole.Y - y;
                double behind = 2.0 * Play.Setup.Tuning.BallRadius / Math.Sqrt(wayX * wayX + wayY * wayY);
                x -= wayX * behind;
                y -= wayY * behind;
            }

            Play.Aim(x - balls.X(BallSet.Cue), y - balls.Y(BallSet.Cue));
            return true;
        }

        // 내가 정할 때가 올 때까지 튼다. 정한 사이마다, 그리고 때가 바뀔 때마다 한 장씩 남긴다.
        private IEnumerator Film()
        {
            _phone.StartFilm();
            PlayStage stage = StageNow;
            float wait = 0f;
            while (!IsMine)
            {
                if (wait <= 0f || StageNow != stage)
                {
                    stage = StageNow;
                    wait = FilmStep;
                    _phone.Shoot(FilmStart);
                }

                // 둘이서는 이 창구가 두 편을 다 친다. 넘기는 화면은 필름에 남기고 받는다.
                if (stage == PlayStage.Pass) Play.TakeOver();
                yield return null;
                wait -= Time.deltaTime;
            }

            _phone.Shoot(FilmStart);
        }

        // 눈길은 다른 스레드가 셈한다. 떠오를 때까지 기다렸다가 찍는다.
        private IEnumerator Settle()
        {
            const int MostFrames = 600;
            yield return null;
            for (int i = 0; i < MostFrames && Play != null && Play.Stage == PlayStage.Seat && !Play.IsDuo && !Play.TryGetLook(out _, out _); i++) yield return null;

            // 돌아오는 흰 공과 칠판으로 날아가는 점수가 멎은 뒤에 찍는다
            const float FlourishSeconds = 0.75f;
            if (Play != null) yield return new WaitForSeconds(FlourishSeconds);
            yield return null;
        }

        private string PicturePath => Path.Combine(_folder, _turn.ToString("000") + "_now.png");
        private string FilmStart => Path.Combine(_folder, _turn.ToString("000") + "_film");

        private string NameFilms()
        {
            int sheets = _phone.EndFilm(FilmStart);
            var names = new StringBuilder();
            for (int i = 0; i < sheets; i++) names.Append("\n필름: ").Append(TalkPhone.SheetPath(FilmStart, i));
            return names.ToString();
        }

        private string TakePicture()
        {
            string path = PicturePath;
            _phone.Save(path);
            return "지금: " + path;
        }

        // 다 쓴 뒤에 이름을 바꾼다: 기다리는 쪽이 반만 쓴 답을 읽지 않는다
        private void Answer(string text)
        {
            const string Unfinished = ".part";
            string path = Path.Combine(_folder, AnswerFile);
            File.WriteAllText(path + Unfinished, text + "\n");
            if (File.Exists(path)) File.Delete(path);
            File.Move(path + Unfinished, path);
            _turn++;
        }
    }
}
#endif
