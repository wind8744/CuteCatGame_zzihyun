using System;
using System.Threading;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Cats;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 지도의 주인 (M10c S6). 지도 창에 지금 지역, 잠긴 지역, 지역마다의 주민 얼굴을 채워 띄우고,
    /// 다른 지역의 카드를 고르면 평소의 전환(페이드, 저장)으로 그 지역의 입구에 세운다. 시간은 들지 않는다 (흐름 동안 시계가 멈춘다).
    /// 창을 여는 것은 DayCycle 의 지도 흐름이고, 열 수 있는지(낚시 중이 아닌가)는 여기서 답한다. 상태가 없어 저장하지 않는다.
    /// </summary>
    public sealed class MapController : MonoBehaviour
    {
        private const int NotOnMap = -1;

        [SerializeField] private WorldController _world;
        [Tooltip("Region of each card of the map panel, in card order.")]
        [SerializeField] private RegionDefinition[] _cards;
        [Tooltip("Region that stays locked on the map until the ranch opens.")]
        [SerializeField] private RegionDefinition _ranchRegion;
        [SerializeField] private RanchController _ranch;
        [SerializeField] private FishingController _fishing;
        [SerializeField] private ResidentController _residents;
        [SerializeField] private CatAnimator _playerCat;
        [SerializeField] private MapPanel _panel;

        // 카드마다 이번에 놓은 주민 얼굴의 수. 띄울 때마다 채운다.
        private int[] _faceCounts;

        /// <summary>지금 지도를 열 수 있으면 true: 지역이 떠 있고 낚시 중이 아니다. 다른 흐름과 전환은 DayCycle 이 막는다.</summary>
        public bool CanOpen => _world.CurrentRegion != null && !_fishing.IsActive;

        private void Awake()
        {
            _faceCounts = new int[_cards.Length];
        }

        /// <summary>그 지역이 지도에서 잠겨 있으면 true (목장이 아직 열리지 않았다).</summary>
        public bool IsLocked(RegionDefinition region)
        {
            return region == _ranchRegion && !_ranch.IsOpen;
        }

        /// <summary>
        /// 지도를 띄우고 닫힐 때까지 기다린다. 다른 지역의 카드를 골랐으면 그 지역의 입구로 옮겨 가는 전환까지 기다린다.
        /// minuteOfDay 는 주민의 자리를 정하는 지금 시각이다. DayCycle 의 지도 흐름만 부른다 (잠근 뒤에).
        /// 카드의 수가 창과 다르면 InvalidOperationException 이다.
        /// </summary>
        public async Awaitable ShowAsync(int minuteOfDay, CancellationToken cancellationToken)
        {
            if (_cards.Length != _panel.CardCount)
            {
                throw new InvalidOperationException("지도의 카드 수가 창과 다르다: " + _cards.Length + " != " + _panel.CardCount);
            }

            Fill(minuteOfDay);
            int picked = await _panel.ShowAsync(cancellationToken);
            if (picked == MapPanel.NoCard)
            {
                return;
            }

            RegionDefinition target = _cards[picked];
            if (IsLocked(target) || target.Id == _world.CurrentRegion.Id)
            {
                return;
            }

            await _world.TransitionToAsync(target.Id, target.MapSpawnId);
        }

        private void Fill(int minuteOfDay)
        {
            string hereId = _world.CurrentRegion.Id;
            for (int i = 0; i < _cards.Length; i++)
            {
                _panel.SetCard(i, _cards[i].Id == hereId, IsLocked(_cards[i]));
                _faceCounts[i] = 0;
            }

            CatPoseSet player = _playerCat.Poses;
            _panel.SetPlayerFace(player.GetSprite(CatPose.Stand), player.Face);

            _panel.ClearResidentFaces();
            for (int r = 0; r < _residents.ResidentCount; r++)
            {
                if (!_residents.TryGetWhereabouts(r, minuteOfDay, out string regionId, out bool isIndoors))
                {
                    continue;
                }

                int card = IndexOfCard(regionId);
                if (card == NotOnMap || _faceCounts[card] >= _panel.FacesPerCard)
                {
                    // 지도에 없는 지역이거나 카드의 얼굴 자리가 찼다. 빌더가 자리를 주민 수만큼 두므로 보통은 없다.
                    continue;
                }

                CatPoseSet poses = _residents.GetPoses(r);
                _panel.SetResidentFace(card, _faceCounts[card], poses.GetSprite(CatPose.Stand), poses.Face, isIndoors);
                _faceCounts[card]++;
            }
        }

        private int IndexOfCard(string regionId)
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                if (_cards[i].Id == regionId)
                {
                    return i;
                }
            }

            return NotOnMap;
        }
    }
}
