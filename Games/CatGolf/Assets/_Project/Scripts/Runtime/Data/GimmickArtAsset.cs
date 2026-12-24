using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>홀마다의 배경과 장치의 그림 (`SO_GimmickArt_Main`). 빌더(GolfArtBuilder.FillGimmickArt)가 채운다: 여기서 고치지 않는다.</summary>
    public sealed class GimmickArtAsset : ScriptableObject
    {
        [Tooltip("Tiled pattern outside the room, one per hole. Holes of a course may share one.")]
        [SerializeField] private Sprite[] _backdrops = Array.Empty<Sprite>();

        [Header("Boxes. Drawn upright.")]
        [SerializeField] private BoxArt _boxIn;
        [SerializeField] private BoxArt _boxOut;
        [SerializeField] private BoxArt _wheeledIn;
        [SerializeField] private BoxArt _wheeledOut;
        [Tooltip("Points up. Turned to where the ball leaves the box.")]
        [SerializeField] private Sprite _boxArrow;

        [Header("Catnip")]
        [Tooltip("A patch of radius 0.5 u. Scaled to the patch.")]
        [SerializeField] private Sprite _catnip;
        [Tooltip("After the cat has stepped on it. The same size.")]
        [SerializeField] private Sprite _catnipTrampled;
        [Tooltip("Points up. The track of a cat that runs on catnip.")]
        [SerializeField] private Sprite _catnipPrint;
        [SerializeField] private Sprite _catnipLeaf;

        [Header("Other cats")]
        [SerializeField] private PusherArt _nabi;
        [SerializeField] private PusherArt _kkami;
        [Tooltip("Radius 0.5 u. Flashes when either of them hits the ball.")]
        [SerializeField] private Sprite _pushRing;
        [Tooltip("Points up. Slides off with the ball.")]
        [SerializeField] private Sprite _pushPrint;

        [Header("Water, sand and night")]
        [SerializeField] private Sprite[] _ripples = Array.Empty<Sprite>();
        [Tooltip("The pivot is where the ball touched the water.")]
        [SerializeField] private Sprite[] _splashes = Array.Empty<Sprite>();
        [SerializeField] private Sprite _waterDrop;
        [Tooltip("The pivot is where the ball touched the sand.")]
        [SerializeField] private Sprite[] _sandBursts = Array.Empty<Sprite>();
        [SerializeField] private Sprite _sandGrain;
        [Tooltip("Floats up in a sunny spot.")]
        [SerializeField] private Sprite _mote;
        [Tooltip("Behind the cat on the dark holes.")]
        [SerializeField] private Sprite _catGlow;

        public Sprite BoxArrow => _boxArrow;
        public Sprite Catnip => _catnip;
        public Sprite CatnipTrampled => _catnipTrampled;
        public Sprite CatnipPrint => _catnipPrint;
        public Sprite CatnipLeaf => _catnipLeaf;
        public PusherArt Nabi => _nabi;
        public PusherArt Kkami => _kkami;
        public Sprite PushRing => _pushRing;
        public Sprite PushPrint => _pushPrint;
        public Sprite Mote => _mote;
        public Sprite WaterDrop => _waterDrop;
        public Sprite SandGrain => _sandGrain;
        public Sprite CatGlow => _catGlow;

        /// <summary>물결이 번지는 차례의 그림.</summary>
        public IReadOnlyList<Sprite> Ripples => _ripples;

        /// <summary>물이 튀는 차례의 그림.</summary>
        public IReadOnlyList<Sprite> Splashes => _splashes;

        /// <summary>모래가 튀는 차례의 그림.</summary>
        public IReadOnlyList<Sprite> SandBursts => _sandBursts;

        /// <summary>그 홀의 배경 무늬.</summary>
        public Sprite GetBackdrop(int holeNumber)
        {
            return _backdrops[holeNumber - HoleNumbers.First];
        }

        /// <summary>공과 고양이가 들어가는 상자.</summary>
        public BoxArt GetBoxIn(bool hasWheels)
        {
            return hasWheels ? _wheeledIn : _boxIn;
        }

        /// <summary>공과 고양이가 나오는 상자.</summary>
        public BoxArt GetBoxOut(bool hasWheels)
        {
            return hasWheels ? _wheeledOut : _boxOut;
        }
    }
}
