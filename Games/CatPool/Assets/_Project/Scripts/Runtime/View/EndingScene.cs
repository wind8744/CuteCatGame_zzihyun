using System.Collections.Generic;
using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 7시의 엔딩 (허브 §10.2): 고양이 넷이 창으로 나가고, 불이 켜지고, 천에 6시 판에서 정말 남긴 발자국이 있고, 아침 볕이 천을 가로질러 쥐구멍까지 든다.
    /// 칠판의 글씨와 사장님의 손은 화면의 UI 가 같은 때 (EndingBeats) 에 그린다 (OwnerHand).
    /// </summary>
    internal sealed class EndingScene : TableScene
    {
        private const int Cats = 4;
        private const float PrintSize = 0.036f;
        private const float DarkAtFirst = 0.55f;
        private const float LeaveSeconds = 0.95f;
        private const float LeaveStep = 0.3f;
        private const float LeapSeconds = 0.4f;
        private const float BeamWidth = 0.2f;
        private const float BeamDegrees = 62f;
        private const float BeamAlpha = 0.42f;
        private const float WarmAlpha = 0.06f;

        private readonly RunnerCat[] _cats = new RunnerCat[Cats];
        private readonly Vector2[] _from = new Vector2[Cats];
        private readonly SpriteRenderer _board;
        private readonly SpriteRenderer _morning;
        private readonly SpriteRenderer[] _beams;
        private readonly SpriteRenderer _warmth;
        private readonly RunnerCat _back;
        private readonly float _sill;

        /// <param name="prints">6시 판에서 내가 남긴 발자국.</param>
        public EndingScene(PoolShapesAsset shapes, TableStyle style, NightAsset night, PoolTable table, IReadOnlyList<Footprint> prints)
            : base(shapes, style, table, NightSky.Dawn, new[] { EndingBeats.Light, EndingBeats.First, EndingBeats.FirstDone, EndingBeats.Second, EndingBeats.SecondDone, EndingBeats.Sun, EndingBeats.SunDone, EndingBeats.End })
        {
            const float SpriteTurn = -90f;
            _sill = RoomView.SillTop((float)table.Length);
            Color chalk = style.ChalkOf(MatchPlay.Me);
            chalk.a = PrintView.Loud;
            foreach (Footprint print in prints)
            {
                SpriteRenderer paw = Pen.Add(PrintName, shapes.PawPrint, ViewOrder.Print, chalk);
                SpritePen.Put(paw, print.Place, PrintSize);
                SpritePen.Turn(paw, print.Toward, SpriteTurn);
            }

            // 나와 밤마다 온 셋. 창 속 고양이는 없다: 창에 비친 나다.
            var mine = new List<CatLooksAsset.Look> { style.Mine };
            foreach (RivalAsset rival in night.Rivals)
            {
                CatLooksAsset.Look look = style.Find(rival.ToRival().Cat);
                if (mine.Count < Cats && !mine.Contains(look)) mine.Add(look);
            }

            int[] seats = { 0, 1, 4, 5 };
            for (int i = 0; i < Cats; i++)
            {
                ref readonly Pocket hole = ref table.PocketAt(seats[i]);
                _from[i] = new Vector2((float)hole.X, (float)hole.Y);
                _cats[i] = new RunnerCat(Pen, mine[i], "Leaving" + i);
            }

            SpriteMask outside = Pen.AddMask("Outside", shapes.Square, ViewOrder.Outside);
            SpritePen.Cover(outside, new Rect(-1f, _sill, (float)table.Width + 2f, 1f));
            _morning = Room.Add("Morning", shapes.Square, ViewOrder.Outside, PoolPalette.Morning);
            _beams = Pen.AddMany("Beam", shapes.Square, ViewOrder.Beam, PoolPalette.Morning, 2);
            const float Below = 3f;
            SpriteMask indoors = Pen.AddMask("Indoors", shapes.Square, ViewOrder.Beam);
            SpritePen.Cover(indoors, new Rect(-1f, _sill - Below, (float)table.Width + 2f, Below));
            _warmth = Pen.Add("Warmth", shapes.Square, ViewOrder.Beam, PoolPalette.Morning);
            _back = new RunnerCat(Pen, style.Mine, "Back");
            _back.StepInFront();
            foreach (SpriteRenderer beam in _beams) beam.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            _board = Room.AddPanel("Board", style.Art.Board, ViewOrder.Panel, Color.white);
        }

        /// <summary>천에 남은 발자국 하나의 이름 (시험이 센다).</summary>
        public const string PrintName = "KeptPrint";

        protected override float Darkness => DarkAtFirst * (1f - Mathf.SmoothStep(0f, 1f, ShareOf(EndingBeats.Fled, EndingBeats.Light)));

        protected override void Play(TableLayout layout, float seconds)
        {
            BoardView.Place(_board, layout, out _, out _);
            ShowChalk(Time < EndingBeats.Pick || Time >= EndingBeats.PutBack);
            for (int i = 0; i < Cats; i++) Leave(i);
            DrawMorning(layout);
            ComeBack(layout);
        }

        // 창문은 조금 열려 있다: 볕이 드는 동안 내 고양이가 창턱을 따라 돌아와 칠판의 오른쪽 끝에 앉는다. 글은 덮지 않는다.
        private void ComeBack(TableLayout layout)
        {
            const float Farthest = 1.2f;
            const float FromEdge = 0.085f;
            const float Tall = 0.205f;
            const float Outside = 0.2f;
            const float Seconds = 1.1f;
            if (Time < EndingBeats.Sun) return;
            float share = (Time - EndingBeats.Sun) / Seconds;
            Vector2 corner = layout.ToTable(layout.Screen);
            float seat = Mathf.Min((float)Table.Width * Farthest, corner.x - FromEdge);
            var foot = new Vector2(Mathf.Lerp(corner.x + Outside, seat, share), Mathf.Min(_sill, corner.y - Tall));
            if (share < 1f) _back.Run(foot, Vector2.left, Time);
            else _back.Sit(foot);
        }

        /// <summary>그 고양이가 창턱에서 뛰어 나가는 때 (초).</summary>
        internal static float LeaveAt(int cat) => EndingBeats.Flee + LeaveStep * cat + LeaveSeconds;

        private void Leave(int i)
        {
            float start = EndingBeats.Flee + LeaveStep * i;
            float away = LeaveAt(i);
            RunnerCat cat = _cats[i];
            var gate = new Vector2(Mathf.Lerp((float)Table.Width * 0.5f, _from[i].x, 0.45f), _sill - 0.04f);
            if (Time >= away + LeapSeconds)
            {
                cat.Hide();
            }
            else if (Time >= away)
            {
                // 창턱을 넘으면 창밖으로 떨어진다
                const float Height = 0.16f;
                const float Drop = 0.42f;
                float share = (Time - away) / LeapSeconds;
                cat.IsOutside = true;
                cat.Run(gate + Vector2.up * (Height * Mathf.Sin(Mathf.Min(1f, share * 2f) * Mathf.PI * 0.5f) - Drop * Mathf.Max(0f, share * 2f - 1f)), Vector2.up, Time);
            }
            else if (Time >= start)
            {
                cat.IsOutside = false;
                cat.Run(Vector2.Lerp(_from[i], gate, (Time - start) / LeaveSeconds), Vector2.up, Time);
            }
        }

        // 하늘이 밝아지고, 볕 두 줄이 왼쪽 앞에서 들어와 먼 난간의 쥐구멍에 닿는다. 창턱에서 마루까지 이어지고 구멍은 검은 그대로다
        private void DrawMorning(TableLayout layout)
        {
            const float SkyAlpha = 0.5f;
            const float Apart = 0.3f;
            const float Travel = 1.1f;
            const float Beyond = 0.5f;
            float dawn = ShareOf(EndingBeats.Light, EndingBeats.SunDone);
            Vector2 low = layout.ToTable(Vector2.zero);
            Vector2 high = layout.ToTable(layout.Screen);
            SpritePen.Cover(_morning, Rect.MinMaxRect(low.x - Beyond, _sill, high.x + Beyond, Mathf.Max(_sill, high.y) + Beyond));
            SpritePen.Fade(_morning, SkyAlpha * dawn);
            SpritePen.Cover(_warmth, Rect.MinMaxRect(low.x - Beyond, low.y - Beyond, high.x + Beyond, _sill));
            SpritePen.Fade(_warmth, WarmAlpha * dawn);
            float share = Mathf.SmoothStep(0f, 1f, ShareOf(EndingBeats.Sun, EndingBeats.SunDone));
            var hole = new Vector2((float)Table.Width * 0.5f, (float)Table.Length);
            Vector2 along = Quaternion.Euler(0f, 0f, BeamDegrees) * Vector2.right;
            for (int i = 0; i < _beams.Length; i++)
            {
                Vector2 end = hole + Vector2.left * (Travel * (1f - share) + Apart * i);
                SpritePen.Show(_beams[i], share > 0f);
                SpritePen.Stretch(_beams[i], end - along * 3f, end + along, BeamWidth);
                SpritePen.Fade(_beams[i], BeamAlpha * share);
            }
        }
    }
}
