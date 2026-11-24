using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Core;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>현재 지역을 관리한다. 지역 프리팹을 띄우고, 고양이가 포털에 도착하면 다음 지역으로 넘긴다.</summary>
    public sealed class WorldController : MonoBehaviour
    {
        [SerializeField] private WorldDefinition _world;
        [SerializeField] private CatMover _player;
        [SerializeField] private CameraFollow _cameraFollow;
        [SerializeField] private ScreenFader _fader;
        [SerializeField, Min(0f)] private float _fadeDuration = 0.25f;

        private Region _currentRegion;
        private bool _isTransitioning;

        public Region CurrentRegion => _currentRegion;

        public bool IsTransitioning => _isTransitioning;

        /// <summary>새 지역에 들어가 고양이가 놓인 뒤에 호출된다.</summary>
        public event Action<Region> RegionChanged;

        private void Awake()
        {
            GameServices.EnsureRegistered();
        }

        private void OnEnable()
        {
            _player.Arrived += OnPlayerArrived;
        }

        private void Start()
        {
            EnterRegion(_world.StartRegion, _world.StartSpawnId);
        }

        private void OnDisable()
        {
            _player.Arrived -= OnPlayerArrived;
        }

        /// <summary>화면을 어둡게 한 뒤 지정한 지역의 스폰 지점으로 옮긴다.</summary>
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

            _isTransitioning = true;
            try
            {
                await _fader.FadeAsync(1f, _fadeDuration, destroyCancellationToken);
                EnterRegion(region, spawnId);
                await _fader.FadeAsync(0f, _fadeDuration, destroyCancellationToken);
            }
            finally
            {
                _isTransitioning = false;
            }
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

        private void EnterRegion(RegionDefinition definition, string spawnId)
        {
            if (_currentRegion != null)
            {
                Destroy(_currentRegion.gameObject);
            }

            _currentRegion = Instantiate(definition.Prefab, transform);
            _currentRegion.name = definition.Prefab.name;

            if (!_currentRegion.TryGetSpawnPosition(spawnId, out Vector3 spawnPosition))
            {
                CatLog.Error("지역 " + definition.Id + " 에 스폰 지점이 없다: " + spawnId, this);
                spawnPosition = _currentRegion.WorldBounds.center;
            }

            _player.Teleport(spawnPosition);
            _cameraFollow.SetBounds(_currentRegion.WorldBounds);
            _cameraFollow.SnapToTarget();

            RegionChanged?.Invoke(_currentRegion);
        }
    }
}
