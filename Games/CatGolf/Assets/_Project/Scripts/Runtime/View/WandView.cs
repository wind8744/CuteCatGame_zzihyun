using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>컵에 꽂힌 깃털 낚싯대. 늘 살랑거리고, 넣거나 스치면 크게 흔들린다.</summary>
    internal sealed class WandView
    {
        private const float IdleDegrees = 2f;
        private const float IdleSpeed = 1.6f;
        private const float SwingDegrees = 16f;
        private const float LipSwing = 0.5f;
        private const float SwingSpeed = 17f;
        private const float SwingTime = 0.9f;

        private readonly Transform _wand;
        private float _swing;
        private float _time;

        public WandView(PlayArtAsset art, Transform parent, HoleData hole)
        {
            var pen = new SpritePen(parent, art.SpriteMaterial, "Wand");
            _wand = pen.Add("Feather", art.CupWand, ViewOrder.Wand).transform;
            SpritePen.Put(_wand, new Vector2((float)hole.CupX, (float)hole.CupY));
        }

        public void Hear(in GolfMoment moment)
        {
            if (moment.Kind == MomentKind.Holed || moment.Kind == MomentKind.Dunked) _swing = 1f;
            else if (moment.Kind == MomentKind.LippedOut) _swing = LipSwing;
        }

        public void Draw(float seconds)
        {
            _time += seconds;
            _swing = Mathf.MoveTowards(_swing, 0f, seconds / SwingTime);
            float degrees = IdleDegrees * Mathf.Sin(_time * IdleSpeed) + SwingDegrees * _swing * Mathf.Sin(_time * SwingSpeed);
            _wand.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }
    }
}
