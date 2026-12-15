using System;
using UnityEngine;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 진짜 그림으로 그리는 판 (M1 S3): 맵, 고양이 넷, 짝꿍의 자리 표식, 기록선, 부딪친 자리의 효과.
    /// 세계를 읽기만 하고, 고양이의 자리는 앞 틱과 마지막 틱 사이로 이어 그린다 (MatchDirector.DrawX).
    /// </summary>
    public sealed class PaintedMatchView : MatchView
    {
        // 달리는 편의 남은 고양이는 결승선 너머에서 응원한다 (허브 §4.1). 세계에는 없는 고양이다.
        private const float CheerX = -2.3f;
        private const float CheerBeyond = 1.45f;

        // 짝꿍이 제자리에 서면 표식이 몸에 가려 지저분하다
        private const float MarkHideDistance = 1f;

        // 색종이가 내리기 시작하는 높이 (화면이 비추는 고양이에서, u)
        private const float CelebrateAbove = 5f;

        // 연습에서 걸어갈 자리의 표식이 숨 쉬듯 커졌다 작아진다
        private const float GoalScale = 1.6f;
        private const float GoalPulse = 0.2f;
        private const float GoalPulseSpeed = 5f;

        // 맵마다 하나씩. 코스의 맵과 같은 것으로 그린다.
        [SerializeField] private MapAsset[] _maps = Array.Empty<MapAsset>();
        [SerializeField] private Camera _camera;
        [SerializeField] private MatchArtAsset _art;
        [SerializeField] private CatView _catPrefab;
        [SerializeField] private CatMoveAsset _move;
        [SerializeField] private ItemFxAsset _itemFx;
        [SerializeField] private HazardFxAsset _hazardFx;
        [SerializeField] private ImpactFxAsset _impactFx;
        [SerializeField] private WordSticker _stickerPrefab;

        private readonly CatView[] _cats = new CatView[World.MaxCats];
        private CourseView _course;
        private ImpactFx _fx;
        private ItemsView _items;
        private HazardsView _hazards;
        private CatView _cheer;
        private SpriteRenderer _recordLine;
        private SpriteRenderer _partnerMark;
        private SpriteRenderer _goalMark;
        private bool _wasOver;

        /// <summary>세계의 그 고양이를 그리는 것 (테스트가 본다).</summary>
        public CatView GetCat(int index)
        {
            return _cats[index];
        }

        /// <summary>지금 떠 있는 글자 딱지의 낱말. 없으면 false (테스트가 본다).</summary>
        public bool TryGetWord(out WordKind word)
        {
            return _fx.TryGetWord(out word);
        }

        /// <summary>골목의 그 자리 소품과 위험한 자리가 보이는가 (테스트가 본다).</summary>
        public bool IsItemShown(int slot, out bool hasZone, out int pathMarks)
        {
            hasZone = _items.IsZoneShown(slot);
            pathMarks = _items.PathShown(slot);
            return _items.IsShown(slot);
        }

        /// <summary>그 장치의 몸과 예고가 보이는가 (테스트가 본다).</summary>
        public bool IsHazardShown(int mover, out bool isWarned)
        {
            isWarned = _hazards.IsWarned(mover);
            return _hazards.IsShown(mover);
        }

        /// <summary>그 바람의 빨래가 얼마나 날리는가: 0 쉼, 1 예고, 2 부는 중 (테스트가 본다).</summary>
        public int WindStrength(int wind)
        {
            return _hazards.WindStrength(wind);
        }

        public override void Build(MatchDirector director, MatchCast cast)
        {
            Clear();
            Cast = cast;
            World world = director.World;
            MapAsset map = Array.Find(_maps, m => m.Kind == world.Course.Map);
            _camera.backgroundColor = map.OutsideColor;
            _course = new CourseView(NewGroup("Course"), world, map, _art);
            _hazards = new HazardsView(NewGroup("Hazards"), world, _art, _hazardFx);

            Transform group = NewGroup("Cats");
            for (int i = 0; i < _cats.Length; i++)
            {
                _cats[i] = NewCat("Cat" + i, group);
            }

            _cheer = NewCat("Cheer", group);

            _items = new ItemsView(NewGroup("Items"), _art, _itemFx);
            Transform marks = NewGroup("Marks");
            float width = world.Course.Width;
            var lineSize = new Vector2(width, SpriteKit.Height(_art.RecordLine));
            _recordLine = SpriteKit.PlaceTiled(marks, "RecordLine", _art.RecordLine, _art.SpriteMaterial, Vector2.zero, lineSize, DrawOrder.Line);
            _partnerMark = SpriteKit.Place(marks, "PartnerMark", _art.PartnerMark, _art.SpriteMaterial, Vector2.zero, DrawOrder.Badge);
            _goalMark = SpriteKit.Place(marks, "GoalMark", _art.PartnerMark, _art.SpriteMaterial, Vector2.zero, DrawOrder.Line);
            _goalMark.enabled = false;
            _fx = new ImpactFx(NewGroup("Fx"), _art, _impactFx, _move, _stickerPrefab);
        }

        public override void BeginTurn(MatchDirector director)
        {
            World world = director.World;
            bool playerRuns = director.PlayerRuns;
            for (int i = 0; i < _cats.Length; i++)
            {
                bool present = i < world.CatCount;
                if (_cats[i].gameObject.activeSelf != present) _cats[i].gameObject.SetActive(present);
                if (!present) continue;
                bool ally = world.GetCat(i).Team == MatchDirector.PlayerTeam;
                _cats[i].Show(LookOf(i, playerRuns), world.GetCat(i).Spec.Weight, ally, i == director.PlayerCat, world.GetCat(i).IsRunner);
            }

            _cheer.Show(playerRuns ? Cast.Partner : Cast.EnemyMate, 1f, playerRuns, false, false);
            _fx.BeginTurn(director);
            _items.BeginTurn();
            _hazards.BeginTurn();
            _wasOver = false;
        }

        public override void MarkGoal(bool isShown, Vector2 point)
        {
            _goalMark.enabled = isShown;
            _goalMark.transform.localPosition = point;
        }

        public override void OnSimEvent(SimEvent e)
        {
            _fx.OnSimEvent(e);
            switch (e.Type)
            {
                case SimEventType.Hit:
                case SimEventType.ArmorBounce:
                case SimEventType.YarnHit:
                case SimEventType.SpringBump:
                case SimEventType.VacuumBump:
                    _cats[e.Target].Jolt(e.Value);
                    break;
                case SimEventType.Clash:
                    _cats[e.Actor].Jolt(e.Value);
                    _cats[e.Target].Jolt(e.Value);
                    break;
                case SimEventType.HazardBump:
                    _cats[e.Target].Jolt(e.Value);
                    break;
                case SimEventType.ItemBlocked:
                case SimEventType.CucumberScare:
                    _cats[e.Target].Jolt(1f);
                    break;
                case SimEventType.GritGain:
                    _cats[e.Actor].PopGrit(false);
                    break;
                case SimEventType.ArmorOn:
                    _cats[e.Actor].PopGrit(true);
                    break;
            }
        }

        public override void Render(MatchDirector director, float deltaTime)
        {
            World world = director.World;
            _course.Render(world);
            float worldDelta = director.HitStopActive ? 0f : deltaTime;

            bool over = world.Phase == TurnPhase.Done;
            int happyTeam = over ? HappyTeam(director) : -1;
            for (int i = 0; i < world.CatCount; i++)
            {
                float x = director.DrawX(i);
                float y = director.DrawY(i);
                if (over)
                {
                    _cats[i].RenderPosed(world.GetCat(i).Team == happyTeam ? CatAnimState.Happy : CatAnimState.Sad, x, y, deltaTime);
                }
                else
                {
                    _cats[i].IsDozing = director.IsDozing(i);
                    _cats[i].IsGazing = director.IsGazing(i);
                    _cats[i].Render(world, i, x, y, director.DrawLag, worldDelta, deltaTime);
                    if (_cats[i].SteppedThisFrame) _fx.Step(world.GetCat(i), new Vector2(world.Observe(i, 0).Vx, world.Observe(i, 0).Vy));
                    if (_cats[i].LandedThisFrame) _fx.Land(world.GetCat(i));
                }
            }

            ClearFacesOfFlag(world);
            if (over && !_wasOver && happyTeam == MatchDirector.PlayerTeam)
            {
                // 후반의 끝에는 카메라가 깃발 고양이를 비춘다
                int center = director.Half == 1 ? World.RunnerIndex : director.PlayerCat;
                _fx.Celebrate(new Vector2(0f, director.DrawY(center) + CelebrateAbove));
            }

            _wasOver = over;

            CatAnimState cheer = over && happyTeam != world.Runner.Team ? CatAnimState.Sad : CatAnimState.Happy;
            _cheer.RenderPosed(cheer, CheerX, world.Course.Length + CheerBeyond, deltaTime);

            // 턴이 끝난 뒤에도 남긴다: 넘었는지 못 넘었는지가 선과 발로 보인다
            bool recordLine = director.Half == 1 && !director.FirstRecord.Finished;
            _recordLine.enabled = recordLine;
            if (recordLine) _recordLine.transform.localPosition = new Vector3(0f, director.FirstRecord.Progress * world.Course.Length, 0f);

            RenderPartnerMark(director, over);
            if (_goalMark.enabled) _goalMark.transform.localScale = Vector3.one * (GoalScale + GoalPulse * Mathf.Sin(director.StageTime * GoalPulseSpeed));
            _items.Render(director, worldDelta);
            _hazards.Render(director, _cats, worldDelta);
            _fx.Render(deltaTime, worldDelta);
        }

        // 깃발이 뒤에 선 고양이의 얼굴 앞에 오면 비쳐 보이게 한다
        private void ClearFacesOfFlag(World world)
        {
            CatView runner = _cats[World.RunnerIndex];
            bool covers = false;
            for (int i = 1; i < world.CatCount; i++) covers |= runner.FlagCovers(_cats[i].FacePoint());
            runner.SetFlagCovering(covers);
        }

        private static int HappyTeam(MatchDirector director)
        {
            if (director.Half == 1) return director.PlayerWon ? MatchDirector.PlayerTeam : 1 - MatchDirector.PlayerTeam;

            // 전반의 끝: 들어왔으면 달린 쪽이, 막아 냈으면 막은 쪽이 기쁘다
            int runner = director.World.Runner.Team;
            return director.FirstRecord.Finished ? runner : 1 - runner;
        }

        private void RenderPartnerMark(MatchDirector director, bool over)
        {
            int partner = director.PartnerCat;
            bool visible = false;
            if (partner >= 0 && !over)
            {
                float dx = director.PartnerPostX - director.DrawX(partner);
                float dy = director.PartnerPostY - director.DrawY(partner);
                visible = dx * dx + dy * dy > MarkHideDistance * MarkHideDistance;
            }

            _partnerMark.enabled = visible;
            if (!visible) return;
            _partnerMark.transform.localPosition = new Vector3(director.PartnerPostX, director.PartnerPostY, 0f);
            _partnerMark.sortingOrder = DrawOrder.Depth(director.PartnerPostY);
        }

        private CatLookAsset LookOf(int cat, bool playerRuns)
        {
            switch (cat)
            {
                case World.RunnerIndex:
                    return playerRuns ? Cast.Player : Cast.EnemyRunner;
                case 1:
                    return playerRuns ? Cast.EnemyRunner : Cast.Player;
                default:
                    return playerRuns ? Cast.EnemyMate : Cast.Partner;
            }
        }

        // 다른 코스로 다시 차릴 때 앞 판의 그림을 치운다. 없애는 것은 프레임의 끝이라 먼저 끈다.
        private void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject old = transform.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
        }

        private CatView NewCat(string name, Transform parent)
        {
            CatView cat = Instantiate(_catPrefab, parent);
            cat.name = name;
            cat.Build(_art, _itemFx);
            return cat;
        }

        private Transform NewGroup(string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(transform, false);
            return group;
        }
    }
}
