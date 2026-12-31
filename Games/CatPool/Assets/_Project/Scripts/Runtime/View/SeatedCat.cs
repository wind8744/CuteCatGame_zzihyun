using UnityEngine;
using CatGames.CatPool.Sim;
using CatGames.Cats;

namespace CatGames.CatPool.View
{
    /// <summary>구멍에 앉은 고양이 하나: 공통 자세 그림의 윗몸, 편의 표시, 뻗는 앞발. 옮겨 앉을 때는 한 구멍으로 내려가 다른 구멍에서 올라온다.</summary>
    internal sealed class SeatedCat
    {
        // 얼굴 사각형보다 조금 넓게 잘라 귀와 목까지 담는다 (그림의 크기에 대한 몫)
        private const float CropWidth = 0.6f;
        private const float CropHeight = 0.52f;
        private const float CropUnder = 0.03f;

        private const float BadgeSize = 0.062f;
        private const float LipHeight = 0.032f;
        private const float LipShare = 0.98f;
        private const float LegUnit = 0.26f;
        private const float WaitingAlpha = 0.6f;
        private const float GhostLip = 0.35f;
        private const float BobHeight = 0.008f;
        private const float BobsPerSecond = 1.1f;

        private readonly PoolTable _table;
        private readonly SpriteRenderer _body;
        private readonly SpriteRenderer _lip;
        private readonly SpriteRenderer _badge;
        private readonly SpriteRenderer _leg;
        private readonly SpriteRenderer _waitingLeg;
        private readonly Sprite _calm;
        private readonly Sprite _glad;
        private readonly float _scale;
        private readonly float _height;
        private int _shownSeat = PoolMatch.NoSeat;
        private int _hopFrom = PoolMatch.NoSeat;
        private float _hop = 1f;
        private float _gladness;
        private float _clock;

        public SeatedCat(SpritePen pen, PoolShapesAsset shapes, PoolTable table, CatLooksAsset.Look look, int side)
        {
            const float Dots = 100f;
            _table = table;
            _calm = Crop(look.Poses, CatPose.Stand, 0f, Dots);
            _glad = Crop(look.Poses, CatPose.Happy, look.HappyLift, Dots);
            _scale = SeatSpot.CatWidth / _calm.bounds.size.x;
            _height = _calm.bounds.size.y * _scale;
            _body = pen.Add("Cat" + side, _calm, ViewOrder.Cat, look.Tint);
            _body.flipX = look.IsFlipped;
            _lip = pen.AddPanel("Lip" + side, shapes.Arm, ViewOrder.Badge, PoolPalette.Of(side));
            _badge = pen.Add("Badge" + side, shapes.MarkOf(side), ViewOrder.BadgeMark, PoolPalette.Of(side));
            _leg = pen.AddPanel("Leg" + side, shapes.Foreleg, ViewOrder.Arm, look.Paw);
            _waitingLeg = pen.AddPanel("WaitingLeg" + side, shapes.Foreleg, ViewOrder.WaitingLeg, look.Paw);
            SpritePen.Fade(_waitingLeg, WaitingAlpha);
            HidePaw();
            HideWaiting();
        }

        public Sprite Face => _calm;

        /// <summary>기뻐하는 얼굴로 잠깐 바꾼다.</summary>
        public void Cheer(float seconds)
        {
            _gladness = seconds;
        }

        /// <summary>그 구멍으로 옮겨 앉는 움직임을 시작한다.</summary>
        public void HopFrom(int pocket)
        {
            _hopFrom = pocket;
            _hop = 0f;
        }

        /// <param name="seat">앉은 구멍.</param>
        /// <param name="isBusy">제 차례라 들썩인다.</param>
        /// <param name="alpha">자리를 고르며 미리 앉혀 본 것이면 옅고, 앞 테와 편의 표시도 함께 옅다.</param>
        public void Draw(int seat, bool isBusy, float alpha, float seconds, float hopSeconds)
        {
            _clock += seconds;
            _gladness -= seconds;
            _hop = Mathf.Min(1f, _hop + seconds / hopSeconds);
            _shownSeat = _hop < 0.5f && _hopFrom != PoolMatch.NoSeat ? _hopFrom : seat;
            float up = Mathf.Abs(_hop * 2f - 1f);
            _body.sprite = _gladness > 0f ? _glad : _calm;
            Vector2 foot = SeatSpot.CatFoot(_table, _shownSeat, _height);
            if (isBusy) foot.y += BobHeight * (1f + Mathf.Sin(_clock * BobsPerSecond * 2f * Mathf.PI));
            Transform body = _body.transform;
            body.localPosition = foot;
            body.localScale = new Vector3(_scale, _scale * up, 1f);
            SpritePen.Fade(_body, alpha);

            // 윗몸만 나온 그림의 잘린 데를 구멍의 앞 테로 덮는다
            SpritePen.Resize(_lip, foot, new Vector2(SeatSpot.CatWidth * LipShare, LipHeight), LipHeight);
            SpritePen.Put(_badge, SeatSpot.Badge(_table, _shownSeat, _height), BadgeSize * up);
            SpritePen.Fade(_lip, alpha < 1f ? GhostLip : 1f);
            SpritePen.Show(_badge, alpha >= 1f);
        }

        /// <summary>앞발을 뻗는다. outward 가 1 이면 발끝이 target 에 닿는다.</summary>
        public void Reach(Vector2 target, float outward)
        {
            Vector2 from = Hole();
            SpritePen.Show(_leg, true);
            Stretch(_leg, from, Vector2.Lerp(from, target, outward), target - from);
        }

        /// <summary>떨어뜨릴 공으로 옅은 앞발을 뻗어 둔다: 그 공이 이 고양이의 것이라는 뜻이다.</summary>
        public void Wait(Vector2 target)
        {
            Vector2 from = Hole();
            SpritePen.Show(_waitingLeg, true);
            Stretch(_waitingLeg, from, target, target - from);
        }

        public void HidePaw()
        {
            SpritePen.Show(_leg, false);
        }

        public void HideWaiting()
        {
            SpritePen.Show(_waitingLeg, false);
        }

        private Vector2 Hole()
        {
            ref readonly Pocket hole = ref _table.PocketAt(_shownSeat);
            return new Vector2((float)hole.X, (float)hole.Y);
        }

        private static void Stretch(SpriteRenderer leg, Vector2 from, Vector2 tip, Vector2 toward)
        {
            const float Behind = 0.03f;
            SpritePen.PutLeg(leg, tip, toward, (tip - from).magnitude + Behind, LegUnit);
        }

        /// <summary>코드로 자른 그림은 씬과 함께 사라지지 않는다.</summary>
        public void Release()
        {
            Object.Destroy(_calm);
            Object.Destroy(_glad);
        }

        // 머리의 자리는 선 자세에서만 안다. 뛰어오르는 고양이는 머리가 더 높아 lift 만큼 올려 자른다.
        private static Sprite Crop(CatPoseSet poses, CatPose pose, float lift, float dots)
        {
            Sprite whole = poses.GetSprite(pose);
            Rect face = poses.Face;

            // textureRect 는 투명한 데를 뺀 것이라 얼굴의 몫이 어긋난다. 그림 전체의 자리를 쓴다 (고양이 그림은 아틀라스에 없다).
            Rect area = whole.rect;
            float x = Mathf.Clamp01(face.center.x - CropWidth * 0.5f);
            float y = Mathf.Clamp01(face.yMin - CropUnder + lift);
            var cut = new Rect(
                area.x + x * area.width,
                area.y + y * area.height,
                Mathf.Min(CropWidth, 1f - x) * area.width,
                Mathf.Min(CropHeight, 1f - y) * area.height);
            return Sprite.Create(whole.texture, cut, new Vector2(0.5f, 0f), dots, 0, SpriteMeshType.FullRect);
        }
    }
}
