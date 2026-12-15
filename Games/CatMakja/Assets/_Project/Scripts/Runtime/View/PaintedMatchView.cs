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
    /// 세계를 읽기만 하고, 고양이의 자리는 앞 틱과 마지막 틱 사이로 이어 그린다 (IMatchScene.DrawX). 다시 보기도 같은 길로 그린다.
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
        private SparrowCrowd _crowd;
        private bool _wasOver;
        private bool _wasSlow;
        private bool _isCalm;

        public override bool IsCalm
        {
            get => _isCalm;
            set
            {
                _isCalm = value;
                if (_fx != null) _fx.IsCalm = value;
                if (_crowd != null) _crowd.IsCalm = value;
            }
        }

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

        /// <summary>지금 보이는 속도선의 수 (테스트가 본다).</summary>
        public int LinesShown => _fx.LinesShown;

        /// <summary>폴짝 뛰고 있는 참새의 수 (테스트가 본다).</summary>
        public int SparrowsHopping => _crowd.CountHopping();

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

        public override void Build(IMatchScene scene, MatchCast cast)
        {
            Clear();
            Cast = cast;
            World world = scene.World;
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
            _fx = new ImpactFx(NewGroup("Fx"), _art, _impactFx, _move, _stickerPrefab) { IsCalm = _isCalm };
            _crowd = new SparrowCrowd(NewGroup("Crowd"), _art, _impactFx, width * 0.5f) { IsCalm = _isCalm };
        }

        public override void BeginTurn(IMatchScene scene)
        {
            World world = scene.World;
            bool playerRuns = scene.PlayerRuns;
            for (int i = 0; i < _cats.Length; i++)
            {
                bool present = i < world.CatCount;
                if (_cats[i].gameObject.activeSelf != present) _cats[i].gameObject.SetActive(present);
                if (!present) continue;
                bool ally = world.GetCat(i).Team == MatchDirector.PlayerTeam;
                _cats[i].Show(LookOf(i, playerRuns), world.GetCat(i).Spec.Weight, ally, i == scene.PlayerCat, world.GetCat(i).IsRunner);
            }

            _cheer.Show(playerRuns ? Cast.Partner : Cast.EnemyMate, 1f, playerRuns, false, false);
            _fx.BeginTurn(scene);
            _items.BeginTurn();
            _hazards.BeginTurn();
            _crowd.BeginTurn();
            _wasOver = false;
            _wasSlow = false;
        }

        public override void SwitchScene(IMatchScene scene)
        {
            BeginTurn(scene);

            // 전반의 끝으로 돌아온 것이면 색종이를 다시 뿌리지 않는다. 후반이면 결과 카드 뒤에서 한 번 더 내린다.
            _wasOver = scene.Half == 0;
            _wasSlow = scene.TimeScale < 1f;
        }

        public override void MarkGoal(bool isShown, Vector2 point)
        {
            _goalMark.enabled = isShown;
            _goalMark.transform.localPosition = point;
        }

        public override void OnSimEvent(SimEvent e)
        {
            _fx.OnSimEvent(e);
            if (IsBig(e)) _crowd.Cheer(_impactFx.SparrowHops);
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

        public override void Render(IMatchScene scene, float deltaTime)
        {
            World world = scene.World;
            _course.Render(world);

            // 늦춘 동안에는 별과 먼지와 몸짓도 함께 느려진다
            deltaTime *= scene.TimeScale;
            float worldDelta = scene.HitStopActive ? 0f : deltaTime;

            bool over = world.Phase == TurnPhase.Done;
            int happyTeam = over ? HappyTeam(scene) : -1;
            for (int i = 0; i < world.CatCount; i++)
            {
                float x = scene.DrawX(i);
                float y = scene.DrawY(i);
                if (over)
                {
                    _cats[i].RenderPosed(world.GetCat(i).Team == happyTeam ? CatAnimState.Happy : CatAnimState.Sad, x, y, deltaTime);
                }
                else
                {
                    _cats[i].IsDozing = scene.IsDozing(i);
                    _cats[i].IsGazing = scene.IsGazing(i);
                    _cats[i].Render(world, i, x, y, scene.DrawLag, worldDelta, deltaTime);
                    if (_cats[i].SteppedThisFrame) _fx.Step(world.GetCat(i), new Vector2(world.Observe(i, 0).Vx, world.Observe(i, 0).Vy));
                    if (_cats[i].LandedThisFrame) _fx.Land(world.GetCat(i));
                }
            }

            ClearFacesOfFlag(world);
            if (over && !_wasOver && happyTeam == MatchDirector.PlayerTeam)
            {
                // 후반의 끝에는 카메라가 깃발 고양이를 비춘다
                int center = scene.Half == 1 ? World.RunnerIndex : scene.PlayerCat;
                _fx.Celebrate(new Vector2(0f, scene.DrawY(center) + CelebrateAbove));
            }

            // 막판의 느린 순간과 턴의 끝에는 관중도 자리를 박찬다
            bool isSlow = scene.TimeScale < 1f;
            if (over ? !_wasOver : isSlow && !_wasSlow) _crowd.Cheer(over ? _impactFx.SparrowFinishHops : _impactFx.SparrowHops);
            _wasSlow = isSlow;
            _wasOver = over;
            _crowd.Render(_camera.transform.localPosition.y, deltaTime);

            CatAnimState cheer = over && happyTeam != world.Runner.Team ? CatAnimState.Sad : CatAnimState.Happy;
            _cheer.RenderPosed(cheer, CheerX, world.Course.Length + CheerBeyond, deltaTime);

            // 턴이 끝난 뒤에도 남긴다: 넘었는지 못 넘었는지가 선과 발로 보인다
            bool recordLine = scene.Half == 1 && !scene.FirstRecord.Finished;
            _recordLine.enabled = recordLine;
            if (recordLine) _recordLine.transform.localPosition = new Vector3(0f, scene.FirstRecord.Progress * world.Course.Length, 0f);

            RenderPartnerMark(scene, over);
            if (_goalMark.enabled) _goalMark.transform.localScale = Vector3.one * (GoalScale + GoalPulse * Mathf.Sin(scene.StageTime * GoalPulseSpeed));
            _items.Render(scene, worldDelta);
            _hazards.Render(scene, _cats, worldDelta);
            _fx.Render(deltaTime, worldDelta);
        }

        // 관중이 들썩일 만한 일
        private static bool IsBig(in SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    return (e.Flags & (SimEvent.FlagCharged | SimEvent.FlagOwnGoal)) != 0;
                case SimEventType.Bowl:
                case SimEventType.ArmorOn:
                case SimEventType.ArmorBounce:
                case SimEventType.BoxCollapse:
                case SimEventType.CucumberScare:
                case SimEventType.SpringLaunch:
                case SimEventType.HazardBump:
                case SimEventType.Fall:
                    return true;
                default:
                    return false;
            }
        }

        // 깃발이 뒤에 선 고양이의 얼굴 앞에 오면 비쳐 보이게 한다
        private void ClearFacesOfFlag(World world)
        {
            CatView runner = _cats[World.RunnerIndex];
            bool covers = false;
            for (int i = 1; i < world.CatCount; i++) covers |= runner.FlagCovers(_cats[i].FacePoint());
            runner.SetFlagCovering(covers);
        }

        private static int HappyTeam(IMatchScene scene)
        {
            if (scene.Half == 1) return scene.PlayerWon ? MatchDirector.PlayerTeam : 1 - MatchDirector.PlayerTeam;

            // 전반의 끝: 들어왔으면 달린 쪽이, 막아 냈으면 막은 쪽이 기쁘다
            int runner = scene.World.Runner.Team;
            return scene.FirstRecord.Finished ? runner : 1 - runner;
        }

        private void RenderPartnerMark(IMatchScene scene, bool over)
        {
            int partner = scene.PartnerCat;
            bool visible = false;
            if (partner >= 0 && !over)
            {
                float dx = scene.PartnerPostX - scene.DrawX(partner);
                float dy = scene.PartnerPostY - scene.DrawY(partner);
                visible = dx * dx + dy * dy > MarkHideDistance * MarkHideDistance;
            }

            _partnerMark.enabled = visible;
            if (!visible) return;
            _partnerMark.transform.localPosition = new Vector3(scene.PartnerPostX, scene.PartnerPostY, 0f);
            _partnerMark.sortingOrder = DrawOrder.Depth(scene.PartnerPostY);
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
