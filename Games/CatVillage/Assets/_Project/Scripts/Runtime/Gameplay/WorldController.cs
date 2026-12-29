using System;
using System.IO;
using System.Threading;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>현재 지역을 관리한다. 지역 프리팹을 띄우고, 고양이가 포털에 도착하면 다음 지역으로 넘기고, 위치를 저장하고 되돌린다.</summary>
    public sealed class WorldController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "world";
        private const int SaveSectionVersion = 1;

        // 칸 예약에서 플레이어의 번호. 예약은 플레이어를 막지 않는다. 플레이어를 따로 보는 주인(곁에 서는 것들)이 이 번호를 뺀다.
        private const int PlayerOccupantNumber = 0;

        [SerializeField] private WorldDefinition _world;
        [SerializeField] private NewGameSettings _newGame;
        [SerializeField] private CatMover _player;
        [SerializeField] private CameraFollow _cameraFollow;
        [SerializeField] private ScreenFader _fader;
        [SerializeField, Min(0f)] private float _fadeDuration = 0.25f;

        private readonly GridPathfinder _pathfinder = new GridPathfinder();

        // 지금 지역의 칸 예약. 걷는 것들의 주인이 번호를 받아 적는다. 지역을 띄울 때마다 칸만 잊는다.
        // 플레이어의 몫으로 비워 두는 첫 번호.
        private readonly CellOccupancy _occupancy = new CellOccupancy(PlayerOccupantNumber + 1);


        private EventBus _bus;
        private SaveSystem _saves;
        private Region _currentRegion;
        private RegionDefinition _currentDefinition;
        private bool _isTransitioning;

        // Start 에서 놓을 자리: 저장된 자리, 타이틀에서 온 새 게임이면 새 게임의 첫 자리. 둘 다 없으면 월드의 시작 지점이다.
        private bool _hasStartLocation;
        private string _startRegionId;
        private Vector2Int _startCell;

        // 다음에 띄울 때부터 넓힌 프리팹으로 띄우는 지역 (하나다). 저장하지 않는다: 넓혔는지는 그것을 정한 주인이 저장하고 다시 알린다.
        private RegionDefinition _expandedRegion;

        public Region CurrentRegion => _currentRegion;

        public bool IsTransitioning => _isTransitioning;

        /// <summary>지금 지역의 칸 예약. 필드 초기화로 만들어 두므로 다른 주인의 Awake 에서 번호를 받아도 된다.</summary>
        public CellOccupancy Occupancy => _occupancy;

        /// <summary>칸 예약에서 플레이어의 번호. 예약을 만들 때 비워 둔 첫 번호다. 적는 것은 CellTraffic 이다.</summary>
        public int PlayerOccupant => PlayerOccupantNumber;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _saves = Services.Get<SaveSystem>();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 값만 받아 두고 지역은 Start 에서 띄운다.
            bool restored = _saves.Register(this);

            // 타이틀에서 온 새 게임의 첫 자리 (M10f S2). 저장된 자리와 같은 길로 놓는다. 시작 지역이 비었으면 월드의 시작 지점이다.
            if (!restored && _newGame.StartRegion != null && Services.IsRegistered<NewGameChoice>())
            {
                _startRegionId = _newGame.StartRegion.Id;
                _startCell = _newGame.StartCell;
                _hasStartLocation = true;
            }
        }

        private void OnEnable()
        {
            _player.Arrived += OnPlayerArrived;
        }

        private void Start()
        {
            if (_hasStartLocation)
            {
                if (_world.TryGetRegion(_startRegionId, out RegionDefinition saved) && TryEnterStartLocation(saved))
                {
                    return;
                }

                CatLog.Warn("[World] SavedLocationFallback: 저장된 지역을 쓸 수 없어 시작 지역에서 시작한다: " + _startRegionId, this);
            }

            EnterRegion(_world.StartRegion, _world.StartSpawnId);
        }

        private void OnDisable()
        {
            _player.Arrived -= OnPlayerArrived;
        }

        private void OnDestroy()
        {
            _saves.Unregister(this);
        }

        /// <summary>화면을 어둡게 한 뒤 지정한 지역의 스폰 지점으로 옮기고, 화면이 가려진 동안 저장한다.</summary>
        public async Awaitable TransitionToAsync(string regionId, string spawnId)
        {
            if (_isTransitioning)
            {
                return;
            }

            if (!_world.TryGetRegion(regionId, out RegionDefinition region))
            {
                CatLog.Error("월드에 없는 지역이다: " + regionId, this);
                return;
            }

            // 파괴된 뒤에는 읽을 수 없으므로 첫 await 전에 지역 변수에 담는다.
            CancellationToken token = destroyCancellationToken;
            _isTransitioning = true;
            try
            {
                await _fader.FadeAsync(1f, _fadeDuration, token);
                EnterRegion(region, spawnId);
                _saves.Save();
                await _fader.FadeAsync(0f, _fadeDuration, token);
            }
            catch (Exception exception) when (!(exception is OperationCanceledException))
            {
                // 검은 화면에 갇히지 않게 바로 걷는다. 길이가 0 이면 그 자리에서 끝난다. 예외는 부른 쪽이 기록한다.
                if (_fader != null)
                {
                    await _fader.FadeAsync(0f, 0f);
                }

                throw;
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        /// <summary>
        /// 페이드 없이 그 자리에서 지역을 바꾸고 스폰 지점에 놓는다. 화면이 가려져 있을 때와 테스트에서만 쓴다.
        /// 저장하지 않는다. 월드에 없는 지역이거나 전환 중이면 오류를 남기고 false 를 돌려준다.
        /// </summary>
        public bool WarpTo(string regionId, string spawnId)
        {
            if (_isTransitioning)
            {
                CatLog.Error("지역 전환 중에는 옮길 수 없다: " + regionId, this);
                return false;
            }

            if (!_world.TryGetRegion(regionId, out RegionDefinition region))
            {
                CatLog.Error("월드에 없는 지역이다: " + regionId, this);
                return false;
            }

            EnterRegion(region, spawnId);
            return true;
        }

        /// <summary>
        /// 집의 침대 옆(깨어나는 자리)으로 옮긴다. 이미 집에 있으면 지역을 다시 만들지 않고 자리만 옮긴다.
        /// 화면이 가려져 있을 때만 부른다. 저장하지 않는다.
        /// </summary>
        public bool PlaceAtWakeSpot()
        {
            RegionDefinition home = _world.HomeRegion;
            if (home == null)
            {
                CatLog.Error("월드에 집 지역이 정해져 있지 않다", this);
                return false;
            }

            if (_currentRegion == null || _currentDefinition != home)
            {
                return WarpTo(home.Id, _world.WakeSpawnId);
            }

            if (!_currentRegion.TryGetSpawnPosition(_world.WakeSpawnId, out Vector3 position))
            {
                CatLog.Error("지역 " + home.Id + " 에 스폰 지점이 없다: " + _world.WakeSpawnId, this);
                return false;
            }

            PlacePlayer(position);
            return true;
        }

        /// <summary>
        /// 그 지역을 다음에 띄울 때부터 넓힌 프리팹(RegionDefinition.ExpandedPrefab)으로 띄운다. 지금 떠 있는 인스턴스는 바꾸지 않는다.
        /// 직렬화 필드만 읽으므로 다른 주인의 Awake 에서 불러도 된다. 월드에 없는 지역이거나 넓힌 프리팹이 없으면 오류를 남기고 false 를 돌려준다.
        /// </summary>
        public bool ExpandRegion(string regionId)
        {
            if (!_world.TryGetRegion(regionId, out RegionDefinition region) || region.ExpandedPrefab == null)
            {
                CatLog.Error("넓힌 프리팹이 없는 지역이다: " + regionId, this);
                return false;
            }

            _expandedRegion = region;
            return true;
        }

        public string CaptureState()
        {
            if (_currentRegion == null)
            {
                // 아직 지역을 띄우기 전이다. 저장돼 있던 값을 그대로 둔다.
                return null;
            }

            Vector2Int cell = _currentRegion.WorldToCell(_player.transform.position);
            return JsonUtility.ToJson(new WorldSaveData(_currentDefinition.Id, cell.x, cell.y));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 위치는 시작 위치로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던진다.
            WorldSaveData data = JsonUtility.FromJson<WorldSaveData>(json);
            if (data == null || string.IsNullOrEmpty(data.RegionId))
            {
                // 이 게임은 지역 id 없이 저장하지 않는다.
                throw new InvalidDataException("world 섹션에 지역 id 가 없다");
            }

            _startRegionId = data.RegionId;
            _startCell = new Vector2Int(data.CellX, data.CellY);
            _hasStartLocation = true;
        }

        private async void OnPlayerArrived()
        {
            if (_isTransitioning || _currentRegion == null)
            {
                return;
            }

            Vector2Int cell = _currentRegion.WorldToCell(_player.transform.position);
            if (!_currentRegion.TryGetPortalAt(cell, out RegionPortal portal))
            {
                return;
            }

            try
            {
                await TransitionToAsync(portal.TargetRegionId, portal.TargetSpawnId);
            }
            catch (OperationCanceledException)
            {
                // 전환 도중 씬이 내려갔다. 할 일이 없다.
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception, this);
            }
        }

        // 저장된(새 게임이면 정해진) 지역을 띄우고 그 칸(쓸 수 없으면 가까운 칸, 그것도 없으면 그 지역의 기본 스폰)에 놓는다.
        // 그 지역에 기본 스폰이 없으면 false 를 돌려주고, 부른 쪽이 시작 지역으로 물러난다.
        private bool TryEnterStartLocation(RegionDefinition definition)
        {
            SpawnRegion(definition);
            if (!_currentRegion.TryGetDefaultSpawnPosition(out Vector3 anchor))
            {
                return false;
            }

            Vector3 position = anchor;
            Vector2Int anchorCell = _currentRegion.WorldToCell(anchor);
            if (SavedLocationResolver.TryResolve(
                    _currentRegion.WalkGrid, _pathfinder, _startCell, anchorCell, out Vector2Int cell))
            {
                position = _currentRegion.CellToWorld(cell);
                if (cell != _startCell)
                {
                    CatLog.Warn("[World] SavedLocationFallback: 저장된 칸을 쓸 수 없어 가까운 칸에 놓는다: " + _startCell, this);
                }
            }
            else
            {
                CatLog.Warn("[World] SavedLocationFallback: 저장된 칸을 쓸 수 없어 기본 스폰에 놓는다: " + _startCell, this);
            }

            PlacePlayer(position);
            AnnounceRegion();
            return true;
        }

        private void EnterRegion(RegionDefinition definition, string spawnId)
        {
            SpawnRegion(definition);
            if (!_currentRegion.TryGetSpawnPosition(spawnId, out Vector3 spawnPosition))
            {
                CatLog.Error("지역 " + definition.Id + " 에 스폰 지점이 없다: " + spawnId, this);
                spawnPosition = _currentRegion.WorldBounds.center;
            }

            PlacePlayer(spawnPosition);
            AnnounceRegion();
        }

        private void SpawnRegion(RegionDefinition definition)
        {
            if (_currentRegion != null)
            {
                // Destroy 는 프레임 끝에 일어난다. 그때까지 이전 지역이 검색에 잡히지 않게 먼저 끈다.
                _currentRegion.gameObject.SetActive(false);
                Destroy(_currentRegion.gameObject);
            }

            // 넓힌 지역은 넓힌 프리팹으로 띄운다. 칸의 좌표와 지역 id 는 같다.
            Region prefab = definition == _expandedRegion ? definition.ExpandedPrefab : definition.Prefab;
            // 옛 지역의 칸은 새 지역에서 뜻이 없다. 걷는 것들의 주인이 새 자리를 다시 적는다.
            _occupancy.Clear();
            _currentRegion = Instantiate(prefab, transform);
            _currentRegion.name = prefab.name;
            _currentDefinition = definition;
        }

        private void PlacePlayer(Vector3 position)
        {
            _player.Teleport(position);
            _cameraFollow.SetBounds(_currentRegion.WorldBounds);
            SetCameraFocus();
            SetCameraRoom();
            _cameraFollow.SnapToTarget();
        }

        // 실내 지역이면 걸을 수 있는 범위를 카메라에 알린다 (M10g): 화면보다 작은 방을 위 HUD 띠에 맞추고 조작 뭉치의 반대쪽으로 붙인다.
        // 범위는 지형만의 것이라 (Region.WalkArea) 가구를 놓아도, 자고 일어나 다시 놓여도 같다.
        private void SetCameraRoom()
        {
            if (_currentDefinition.IsIndoor)
            {
                _cameraFollow.SetRoom(_currentRegion.WalkArea);
            }
            else
            {
                _cameraFollow.ClearRoom();
            }
        }

        // 지금 지역의 흙(밭) 칸 전부를 둘러싼 사각형을 카메라에 알린다: 끝 단계까지, 아직 잠긴 칸도 넣는다 (M11 S8).
        // 그래서 넓히기 표지판 앞에서는 사기 전부터 살 땅이 화면에 들어와 있고, 산 순간에 카메라가 움직이지 않는다 (걷히는 덮개를 멈춘 화면에서 본다).
        // 흙이 없으면 치우치지 않는다. 지역이 바뀔 때만 불린다.
        private void SetCameraFocus()
        {
            int count = _currentDefinition.GetSoilCellCount(_currentDefinition.MaxSoilLevel);
            if (count == 0)
            {
                _cameraFollow.ClearFocus();
                return;
            }

            // 칸의 중심들을 감싼 뒤 한 칸만큼(양쪽 반 칸씩) 넓혀 칸의 가장자리까지 넣는다.
            Vector2Int first = _currentDefinition.GetSoilCell(0);
            Vector3 cellSize = _currentRegion.CellToWorld(first + Vector2Int.one) - _currentRegion.CellToWorld(first);
            var focus = new Bounds(_currentRegion.CellToWorld(first), Vector3.zero);
            for (int i = 1; i < count; i++)
            {
                focus.Encapsulate(_currentRegion.CellToWorld(_currentDefinition.GetSoilCell(i)));
            }

            focus.Expand(new Vector3(Mathf.Abs(cellSize.x), Mathf.Abs(cellSize.y), 0f));
            _cameraFollow.SetFocus(focus);
        }

        private void AnnounceRegion()
        {
            _bus.Publish(new RegionEntered(_currentDefinition.Id, _currentDefinition.IsIndoor));
        }
    }
}
