using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>어제의 나 (허브 §9.2): 옅은 공 하나와 고양이의 발자국. 컵과 길의 표시와 지금의 공보다 모두 아래에 그린다. 만든 뒤에는 할당하지 않는다.</summary>
    internal sealed class YesterdayView
    {
        private const float BallAlpha = 0.4f;
        private const float PrintAlpha = 0.3f;
        private const float PrintScale = 0.8f;
        private const float PrintTime = 1.4f;
        private const float StepGap = 0.6f;

        // 이보다 멀리 옮긴 것은 걸음이 아니다: 새 톡의 자리로 가거나 상자로 나왔다
        private const float LongestStep = 1.5f;
        private const float PrintSide = 0.13f;
        private const int PrintCount = 24;

        private readonly SpriteRenderer _ball;
        private readonly SpriteRenderer[] _prints;
        private readonly float[] _left = new float[PrintCount];
        private Vector2 _lastFeet;
        private int _steps;

        public YesterdayView(PlayArtAsset art, HeroLookAsset look, Transform parent)
        {
            var pen = new SpritePen(parent, art.SpriteMaterial, "Yesterday");
            _prints = pen.AddMany("YesterdayPrint", look.PawPrint, ViewOrder.Yesterday, PrintCount);
            _ball = pen.Add("YesterdayBall", art.BallGhost, ViewOrder.Yesterday);
            SpritePen.Fade(_ball, BallAlpha);
            SpritePen.Show(_ball, false);
        }

        /// <summary>옅은 공이 보이는가.</summary>
        public bool IsShown => _ball.gameObject.activeSelf;

        /// <summary>ghost 는 없으면 null 이다. isOn 이 거짓이면 (설정, 사람이 넣은 뒤) 모두 감춘다.</summary>
        public void Draw(GhostPlay ghost, bool isOn, float seconds)
        {
            if (!isOn || ghost == null || ghost.Session.Strokes == 0)
            {
                Clear();
                return;
            }

            PlayPose pose = PlayPose.Read(ghost.Session, ghost.Tuning, ghost.Blend);
            SpritePen.Show(_ball, ghost.IsOut);
            SpritePen.Put(_ball.transform, pose.Ball + Vector2.up * (pose.BallLift * BallView.LiftHeight), 1f + pose.BallLift * BallView.LiftScale);
            if (ghost.Session.IsRolling) Walk(pose.Cat);
            FadePrints(seconds);
        }

        private void Walk(Vector2 feet)
        {
            Vector2 moved = feet - _lastFeet;
            float distance = moved.magnitude;
            if (distance < StepGap) return;
            _lastFeet = feet;
            if (distance > LongestStep) return;
            int index = _steps++ % PrintCount;
            Vector2 toward = moved / distance;
            float side = _steps % 2 == 0 ? PrintSide : -PrintSide;
            Transform print = _prints[index].transform;
            SpritePen.Put(print, feet + new Vector2(-toward.y, toward.x) * side, PrintScale);
            SpritePen.Turn(print, toward, -90f);
            SpritePen.Show(_prints[index], true);
            _left[index] = PrintTime;
        }

        private void FadePrints(float seconds)
        {
            for (int i = 0; i < PrintCount; i++)
            {
                if (_left[i] <= 0f) continue;
                _left[i] -= seconds;
                SpritePen.Fade(_prints[i], PrintAlpha * Mathf.Clamp01(2f * _left[i] / PrintTime));
                if (_left[i] <= 0f) SpritePen.Show(_prints[i], false);
            }
        }

        private void Clear()
        {
            SpritePen.Show(_ball, false);
            for (int i = 0; i < PrintCount; i++)
            {
                _left[i] = 0f;
                SpritePen.Show(_prints[i], false);
            }
        }
    }
}
