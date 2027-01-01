using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>장면에서 뛰어다니는 고양이 하나. 공통 자세 그림만 쓰고 크기를 바꾸지 않는다. 자리는 발이 닿는 데다.</summary>
    internal sealed class RunnerCat
    {
        private const float DotsPerUnit = 100f;
        private const float FrameSeconds = 0.06f;

        private readonly CatLooksAsset.Look _look;
        private readonly SpriteRenderer _body;

        public RunnerCat(SpritePen pen, CatLooksAsset.Look look, string name)
        {
            _look = look;
            _body = pen.Add(name, look.Poses.GetSprite(CatPose.Stand), ViewOrder.CueCat, look.Tint);
            Hide();
        }

        public void Hide()
        {
            SpritePen.Show(_body, false);
        }

        /// <summary>창밖에 있다: 창턱 위로 나온 만큼만 보인다. 가릴 창 (AddMask) 은 부르는 쪽이 만든다.</summary>
        public bool IsOutside
        {
            set
            {
                _body.sortingOrder = value ? ViewOrder.Outside : ViewOrder.CueCat;
                _body.maskInteraction = value ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
            }
        }

        /// <summary>창턱의 안쪽, 매달린 칠판의 앞에 있다.</summary>
        public void StepInFront()
        {
            _body.sortingOrder = ViewOrder.SillCat;
        }

        /// <summary>앞을 보고 앉았다.</summary>
        public void Sit(Vector2 foot)
        {
            Put(_look.Poses.GetSprite(CatPose.Stand), foot, _look.IsFlipped);
        }

        /// <summary>그쪽으로 뛴다. 위로 가면 뒷모습, 아니면 옆모습이다.</summary>
        public void Run(Vector2 foot, Vector2 way, float time)
        {
            bool isEven = (int)(time / FrameSeconds) % 2 == 0;
            bool isBack = way.y > Mathf.Abs(way.x);
            Sprite sprite = isBack
                ? _look.RunBack.GetSprite(isEven ? CatRunBackStep.Left : CatRunBackStep.Right)
                : _look.Actions.GetSprite(isEven ? CatActionPose.RunSideA : CatActionPose.RunSideB);
            Put(sprite, foot, !isBack && way.x < 0f);
        }

        private void Put(Sprite sprite, Vector2 foot, bool isFlipped)
        {
            SpritePen.Show(_body, true);
            if (_body.sprite != sprite) _body.sprite = sprite;
            _body.flipX = isFlipped;
            SpritePen.Put(_body, foot, _look.RunScale * DotsPerUnit);
        }
    }
}
