using System;
using UnityEngine;

namespace CatGames.CatGolf.Audio
{
    /// <summary>한 코스의 소리: 벽 셋, 바닥, 고양이의 발, 곡.</summary>
    [Serializable]
    public struct CourseSounds
    {
        [Tooltip("The high walls inside the room.")]
        [SerializeField] private GolfSoundId _wall;
        [Tooltip("The high walls around the room.")]
        [SerializeField] private GolfSoundId _rim;
        [Tooltip("The low things a ball in the air flies over.")]
        [SerializeField] private GolfSoundId _low;
        [SerializeField] private GolfSoundId _floor;
        [SerializeField] private GolfSoundId _step;
        [Tooltip("Filled in by the builder.")]
        [SerializeField] private LayeredSong _song;

        public CourseSounds(GolfSoundId wall, GolfSoundId rim, GolfSoundId low, GolfSoundId floor, GolfSoundId step)
        {
            _wall = wall;
            _rim = rim;
            _low = low;
            _floor = floor;
            _step = step;
            _song = default;
        }

        /// <summary>방 안에 선 높은 벽.</summary>
        public GolfSoundId Wall => _wall;

        /// <summary>방을 두른 높은 벽.</summary>
        public GolfSoundId Rim => _rim;

        /// <summary>뜬 공이 넘는 낮은 것.</summary>
        public GolfSoundId Low => _low;

        /// <summary>은박지와 모래가 아닌 바닥을 구르는 고리.</summary>
        public GolfSoundId Floor => _floor;

        /// <summary>그 바닥을 달리는 고양이의 발.</summary>
        public GolfSoundId Step => _step;

        public LayeredSong Song => _song;
    }
}
