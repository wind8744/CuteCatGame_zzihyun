using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>
    /// 골목에 놓였거나 구르는 소품 (털실, 발판, 오이)과 그 위험한 자리: 오이가 듣는 범위, 발판이 보내는 쪽, 털실이 굴러갈 길.
    /// 당하기 전에 보이는 것이 일이다. 상자와 청소기는 고양이의 몸에 붙으므로 CatView 가 그린다. 전부 미리 만들어 두고 켜고 끈다.
    /// </summary>
    internal sealed class ItemsView
    {
        private const float FeetDrop = CatView.FeetDrop;
        private const float HalfTurn = 180f;

        // 자리 그림의 반지름 (u, 크기 1 일 때)
        private const float ZoneSpriteRadius = 1.2f;
        private const int PathMarks = 8;

        // 윗판의 화살: 비스듬히 본 판이라 세로로 눌러 붙인다
        private const float PadFlat = 0.42f;
        private const float PadTop = 0.3f;

        private readonly ItemFxAsset _fx;
        private readonly MatchArtAsset _art;
        private readonly Slot[] _slots = new Slot[World.MaxFieldItems];

        public ItemsView(Transform parent, MatchArtAsset art, ItemFxAsset fx)
        {
            _art = art;
            _fx = fx;
            for (int i = 0; i < _slots.Length; i++) _slots[i] = new Slot(parent, i, art);
        }

        /// <summary>그 자리의 소품이 보이는가 (테스트가 본다).</summary>
        public bool IsShown(int slot)
        {
            return _slots[slot].Body.enabled;
        }

        /// <summary>그 자리의 위험한 범위가 보이는가.</summary>
        public bool IsZoneShown(int slot)
        {
            return _slots[slot].Zone.enabled;
        }

        /// <summary>그 자리의 길에 깔린 토막의 수.</summary>
        public int PathShown(int slot)
        {
            int count = 0;
            foreach (SpriteRenderer mark in _slots[slot].Path)
            {
                if (mark.enabled) count++;
            }

            return count;
        }

        public void BeginTurn()
        {
            foreach (Slot slot in _slots) slot.Hide();
        }

        /// <summary>한 프레임. lag 는 그리는 자리가 마지막 틱보다 뒤인 시간, deltaTime 은 판의 시간이다.</summary>
        public void Render(IMatchScene scene, float deltaTime)
        {
            World world = scene.World;
            for (int i = 0; i < _slots.Length; i++)
            {
                FieldItem item = world.GetFieldItem(i);
                Slot slot = _slots[i];
                if (!item.Active)
                {
                    if (slot.Body.enabled) slot.Hide();
                    continue;
                }

                if (slot.Serial != item.Serial)
                {
                    slot.Hide();
                    slot.Serial = item.Serial;
                    slot.Age = 0f;
                    slot.Spin = 0f;
                }

                slot.Age += deltaTime;
                switch (item.Kind)
                {
                    case ItemKind.Yarn:
                        RenderYarn(world, item, slot, scene.DrawLag, deltaTime);
                        break;
                    case ItemKind.Spring:
                        RenderSpring(world, item, slot);
                        break;
                    case ItemKind.Cucumber:
                        RenderCucumber(world, item, slot);
                        break;
                }
            }
        }

        private void RenderYarn(World world, FieldItem yarn, Slot slot, float lag, float deltaTime)
        {
            float radius = world.Items.YarnRadius;
            float speed = world.Items.YarnSpeed;
            float x = yarn.X - yarn.DirX * speed * lag;
            float y = yarn.Y - yarn.DirY * speed * lag;

            // 구르는 쪽으로 돈다 (위로 구를 때도 멈춰 보이지 않게)
            float turn = Mathf.Abs(yarn.DirX) > 0.2f ? Mathf.Sign(yarn.DirX) : 1f;
            slot.Spin -= turn * speed / radius * Mathf.Rad2Deg * deltaTime;
            float size = Pop(slot) * radius * 2f / SpriteKit.Width(_art.YarnBall) * 1.1f;
            Body(slot, _art.YarnBall, x, y - FeetDrop + radius, y - FeetDrop, size, slot.Spin, 1f);
            Shadow(slot, x, y - FeetDrop, radius * 2f);
            slot.Zone.enabled = false;
            slot.Warning.enabled = false;
            slot.Arrow.enabled = false;
            RenderPath(world, slot, x, y, yarn.DirX, yarn.DirY, radius, _art.DangerDash, _fx.PathSize);
        }

        // 앞으로 굴러갈 길. 옆 담에서는 꺾이고 길목의 벽 앞에서 끝난다.
        private void RenderPath(World world, Slot slot, float x, float y, float dirX, float dirY, float radius, Sprite sprite, float size)
        {
            float limit = world.Course.Width * 0.5f - radius;
            float step = _fx.PathStart;
            bool isOpen = true;
            for (int i = 0; i < slot.Path.Length; i++)
            {
                float nextX = x + dirX * step;
                float nextY = y + dirY * step;
                if (Mathf.Abs(nextX) > limit)
                {
                    nextX = Mathf.Sign(nextX) * limit * 2f - nextX;
                    dirX = -dirX;
                    isOpen = isOpen && Mathf.Abs(nextX) <= limit;
                }
                else
                {
                    isOpen = isOpen && world.IsLaneClear(x, y, nextX, nextY, radius, false);
                }

                SpriteRenderer mark = slot.Path[i];
                mark.enabled = isOpen;
                if (!isOpen) continue;
                Mark(slot, mark, sprite, nextX, nextY, dirX, dirY, size, i);
                x = nextX;
                y = nextY;
                step = _fx.PathGap;
            }
        }

        private void RenderSpring(World world, FieldItem pad, Slot slot)
        {
            float alpha = Expire(slot, pad.LifeLeft);
            float feet = pad.Y - FeetDrop;
            Body(slot, pad.Armed ? _art.SpringIdle : _art.SpringPopped, pad.X, feet, feet, Pop(slot), 0f, alpha);
            slot.Shadow.enabled = false;
            slot.Zone.enabled = false;
            slot.Warning.enabled = false;

            slot.Arrow.enabled = pad.Armed;
            slot.ArrowRoot.localPosition = new Vector3(pad.X, feet + PadTop, 0f);
            slot.Arrow.transform.localRotation = Rotation(pad.DirX, pad.DirY);
            slot.Arrow.sortingOrder = DrawOrder.Depth(feet) + DrawOrder.Front;
            slot.Arrow.color = new Color(1f, 1f, 1f, alpha);

            // 나는 길: 발판에서 내리는 자리까지
            int marks = Mathf.Min(slot.Path.Length, Mathf.FloorToInt((world.Items.SpringDistance - _fx.PathStart) / _fx.PathGap) + 1);
            for (int i = 0; i < slot.Path.Length; i++)
            {
                float along = _fx.PathStart + _fx.PathGap * i;
                float x = pad.X + pad.DirX * along;
                SpriteRenderer mark = slot.Path[i];
                mark.enabled = pad.Armed && i < marks && Mathf.Abs(x) < world.Course.Width * 0.5f;
                if (mark.enabled) Mark(slot, mark, _art.SpringArrow, x, pad.Y + pad.DirY * along, pad.DirX, pad.DirY, _fx.SpringArrowSize * 0.5f, i);
            }
        }

        private void RenderCucumber(World world, FieldItem cucumber, Slot slot)
        {
            float alpha = Expire(slot, cucumber.LifeLeft);
            float feet = cucumber.Y - FeetDrop;

            // 굴러가는 동안은 남은 길만큼 구른다 (미끄러지지 않는 바퀴처럼). 멈추면 바로 서서 떤다.
            float armed = Mathf.Clamp01(slot.Age / world.Items.CucumberArmSeconds);
            float left = (1f - armed) * world.Items.CucumberRollAhead;
            float side = cucumber.DirX < 0f ? 1f : -1f;
            float turn = cucumber.Armed
                ? Mathf.Sin(slot.Age * _fx.ZonePulseSpeed * 2f) * _fx.WiggleDegrees
                : side * left / world.Items.CucumberBody * Mathf.Rad2Deg;
            Body(slot, _art.Cucumber, cucumber.X, feet, feet, Pop(slot), turn, alpha);
            slot.Shadow.enabled = false;
            slot.Arrow.enabled = false;
            foreach (SpriteRenderer mark in slot.Path) mark.enabled = false;

            float grown = cucumber.Armed ? 1f + _fx.ZonePulse * Mathf.Sin(slot.Age * _fx.ZonePulseSpeed) : Mathf.Lerp(_fx.ZoneStart, 1f, armed);
            slot.Zone.enabled = true;
            slot.Zone.transform.localPosition = new Vector3(cucumber.X, feet, 0f);
            slot.Zone.transform.localScale = Vector3.one * (grown * world.Items.CucumberRadius / ZoneSpriteRadius);
            slot.Zone.color = new Color(1f, 1f, 1f, cucumber.Armed ? alpha : _fx.ZoneArmingAlpha);

            slot.Warning.enabled = cucumber.Armed;
            float bob = Mathf.Abs(Mathf.Sin(slot.Age * _fx.ZonePulseSpeed)) * 0.1f;
            slot.Warning.transform.localPosition = new Vector3(cucumber.X, feet + _fx.WarningLift + bob, 0f);
            slot.Warning.transform.localScale = Vector3.one * _fx.WarningSize;
            slot.Warning.sortingOrder = DrawOrder.Depth(feet) + DrawOrder.Front;
            slot.Warning.color = new Color(1f, 1f, 1f, alpha);
        }

        // 앞으로 흐르듯 차례로 밝아진다
        private void Mark(Slot slot, SpriteRenderer mark, Sprite sprite, float x, float y, float dirX, float dirY, float size, int index)
        {
            float flow = Mathf.Repeat(slot.Age * _fx.PathFlow - index, PathMarks) / PathMarks;
            mark.sprite = sprite;
            mark.transform.localPosition = new Vector3(x, y - FeetDrop, 0f);
            mark.transform.localRotation = Rotation(dirX, dirY);
            mark.transform.localScale = Vector3.one * size;
            mark.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.6f, flow) * (1f - 0.4f * index / PathMarks));
        }

        private float Pop(Slot slot)
        {
            float k = slot.Age / _fx.PopSeconds;
            return k < 1f ? Mathf.Lerp(0.3f, _fx.PopScale, k) : Mathf.Lerp(_fx.PopScale, 1f, k - 1f);
        }

        private float Expire(Slot slot, float lifeLeft)
        {
            return lifeLeft < _fx.ExpireSeconds && Mathf.Sin(slot.Age * _fx.ExpireBlinkSpeed) < 0f ? 0.45f : 1f;
        }

        private static void Body(Slot slot, Sprite sprite, float x, float y, float feet, float size, float degrees, float alpha)
        {
            SpriteRenderer body = slot.Body;
            body.enabled = true;
            body.sprite = sprite;
            body.sortingOrder = DrawOrder.Depth(feet) + DrawOrder.Body;
            body.color = new Color(1f, 1f, 1f, alpha);
            body.transform.localPosition = new Vector3(x, y, 0f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            body.transform.localScale = new Vector3(size, size, 1f);
        }

        private void Shadow(Slot slot, float x, float y, float width)
        {
            slot.Shadow.enabled = true;
            slot.Shadow.transform.localPosition = new Vector3(x, y, 0f);
            slot.Shadow.transform.localScale = Vector3.one * (width / SpriteKit.Width(_art.Shadow));
        }

        // 위쪽이 앞인 그림을 그쪽으로 돌린다
        private static Quaternion Rotation(float dirX, float dirY)
        {
            return Quaternion.Euler(0f, 0f, Mathf.Atan2(-dirX, dirY) / Mathf.PI * HalfTurn);
        }

        /// <summary>소품 자리 하나의 그림들.</summary>
        private sealed class Slot
        {
            public Slot(Transform parent, int index, MatchArtAsset art)
            {
                Transform root = new GameObject("Item" + index).transform;
                root.SetParent(parent, false);
                Zone = SpriteKit.Place(root, "Zone", art.DangerZone, art.SpriteMaterial, Vector2.zero, DrawOrder.Flat);
                Shadow = SpriteKit.Place(root, "Shadow", art.Shadow, art.SpriteMaterial, Vector2.zero, DrawOrder.Shadow);
                Body = SpriteKit.Place(root, "Body", art.Cucumber, art.SpriteMaterial, Vector2.zero, 0);
                Warning = SpriteKit.Place(root, "Warning", art.Warning, art.SpriteMaterial, Vector2.zero, 0);
                ArrowRoot = new GameObject("ArrowRoot").transform;
                ArrowRoot.SetParent(root, false);
                ArrowRoot.localScale = new Vector3(1f, PadFlat, 1f);
                Arrow = SpriteKit.Place(ArrowRoot, "Arrow", art.SpringArrow, art.SpriteMaterial, Vector2.zero, 0);
                for (int i = 0; i < Path.Length; i++)
                {
                    Path[i] = SpriteKit.Place(root, "Path" + i, art.DangerDash, art.SpriteMaterial, Vector2.zero, DrawOrder.Flat);
                }

                Hide();
            }

            public SpriteRenderer Zone { get; }
            public SpriteRenderer Shadow { get; }
            public SpriteRenderer Body { get; }
            public SpriteRenderer Warning { get; }
            public Transform ArrowRoot { get; }
            public SpriteRenderer Arrow { get; }
            public SpriteRenderer[] Path { get; } = new SpriteRenderer[PathMarks];
            public int Serial { get; set; }
            public float Age { get; set; }
            public float Spin { get; set; }

            public void Hide()
            {
                Zone.enabled = false;
                Shadow.enabled = false;
                Body.enabled = false;
                Warning.enabled = false;
                Arrow.enabled = false;
                foreach (SpriteRenderer mark in Path) mark.enabled = false;
            }
        }
    }
}
