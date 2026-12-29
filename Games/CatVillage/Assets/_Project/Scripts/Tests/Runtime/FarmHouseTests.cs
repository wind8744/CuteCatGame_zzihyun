using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 농장 집의 그림(M10g S2)과 고양이·출하 상자의 앞뒤를 실제 씬에서 그려 픽셀로 본다: 집 뒤의 칸에 선 고양이가 묻히지 않고,
    /// 문 앞의 고양이는 집의 앞이고, 문 칸에 들면 어두운 문 안으로 사라지고, 옆의 출하 상자를 덮지 않는다.
    /// </summary>
    public sealed class FarmHouseTests : SceneTestBase
    {
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string TallLayerName = "PaintedTall";
        private const string HouseTileName = "TILE_House_Home";
        private const string BinTileName = "TILE_ShippingBin_Closed";
        private const int NoonMinute = 720;

        // 1 px = 0.01 칸. 집 전체와 그 뒤의 고양이, 출하 상자가 한 화면에 든다.
        private const int RigSize = 600;
        private const float RigHalf = 3f;
        private const int SameColor = 12;

        // 집 뒤의 칸 가운데에 선 고양이가 가려도 되는 몫 (M10g §2 의 5).
        private const float MaxHiddenBehind = 0.2f;

        // 뒷벽에 붙어 지날 때 두 눈이 다 숨어도 되는 폭 (칸): 굴뚝 하나보다 좁다.
        private const float BlindStep = 0.05f;
        private const float MaxBlindWidth = 0.25f;

        // 문 칸에 든 고양이는 적어도 이만큼 가려진다. 문턱 아래의 고양이는 하나도 가리지 않는다.
        private const float MinHiddenInside = 0.95f;
        private const float DoorLine = 3f;
        private const float DoorX = 22.5f;
        private const float DoorStep = 0.02f;

        // 선 고양이의 두 눈 (DepthOrderTests 와 같은 값: 발에서 위로, 가운데에서 옆으로, 칸).
        private const float EyeHeight = 0.387f;
        private const float EyeSide = 0.095f;

        private readonly Vector2Int _houseFront = new Vector2Int(22, 2);
        private readonly Vector2Int _bin = new Vector2Int(24, 4);

        private RenderRig _rig;
        private Tilemap _tall;
        private Vector3Int _house;

        [SetUp]
        public void SetUpRig()
        {
            RenderRig.Require();
        }

        [TearDown]
        public void TearDownRig()
        {
            _rig?.Dispose();
            _rig = null;
        }

        [UnityTest]
        public IEnumerator House_CatInTheCellsBehindIt_StaysVisible()
        {
            yield return LoadFarm();
            float radius = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().BodyRadius;
            var failures = new List<string>();
            for (int x = 21; x <= 23; x++)
            {
                yield return Stand(new Vector2(x + 0.5f, 5.5f));
                float hidden = HiddenPart();
                TestContext.WriteLine("(" + x + ", 5) 가린 몫 " + hidden.ToString("0.000"));
                if (hidden > MaxHiddenBehind)
                {
                    failures.Add("(" + x + ", 5) 의 고양이가 집에 " + hidden.ToString("0.00") + " 가렸다");
                }

                // 뒷벽에 몸이 닿은 자리에서도 눈이 보인다 (지붕의 마루는 머리에 닿지 않는다. 가는 굴뚝 뒤에서는 한쪽 눈이 숨을 수 있다).
                yield return Stand(new Vector2(x + 0.5f, 5f + radius));
                TestContext.WriteLine("(" + x + ", 5) 벽에 붙어 가린 몫 " + HiddenPart().ToString("0.000"));
                if (VisibleEyes() == 0)
                {
                    failures.Add("(" + x + ", 5) 의 벽에 붙은 고양이의 두 눈을 집이 가렸다");
                }
            }

            // 기록: 굴뚝 뒤를 벽에 붙어 지날 때 두 눈이 다 숨는 폭 (설계가 허용한 가는 굴뚝).
            float blind = 0f;
            for (float x = 21f; x <= 24f; x += BlindStep)
            {
                yield return Stand(new Vector2(x, 5f + radius));
                blind += VisibleEyes() == 0 ? BlindStep : 0f;
            }

            TestContext.WriteLine("벽에 붙어 두 눈이 숨는 폭 " + blind.ToString("0.00"));
            Assert.LessOrEqual(blind, MaxBlindWidth, "집 뒤에서 고양이의 두 눈이 숨는 폭 (칸)");
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [UnityTest]
        public IEnumerator House_CatAtTheDoor_IsInFrontUntilItStepsIn()
        {
            yield return LoadFarm();
            yield return Stand(new Vector2(DoorX, DoorLine - DoorStep));
            Assert.AreEqual(0f, HiddenPart(), "문 앞의 고양이를 집이 가린다");
            yield return Stand(new Vector2(DoorX, DoorLine + DoorStep));
            Assert.Greater(HiddenPart(), MinHiddenInside, "문 칸에 든 고양이가 문 안으로 사라지지 않고 집 위에 그려진다");
        }

        [UnityTest]
        public IEnumerator House_DoesNotCoverTheShippingBin()
        {
            yield return LoadFarm();
            yield return Stand(new Vector2(DoorX, 1.5f));
            var binCell = new Vector3Int(_bin.x, _bin.y, 0);
            TileBase bin = _tall.GetTile(binCell);
            Assert.AreEqual(BinTileName, bin.name, "전제: 출하 상자의 그림");
            int seen = CountChanged(() => _tall.SetTile(binCell, null), () => _tall.SetTile(binCell, bin));
            TileBase house = _tall.GetTile(_house);
            Matrix4x4 place = _tall.GetTransformMatrix(_house);
            _tall.SetTile(_house, null);
            int whole = CountChanged(() => _tall.SetTile(binCell, null), () => _tall.SetTile(binCell, bin));
            _tall.SetTile(_house, house);
            _tall.SetTransformMatrix(_house, place);
            Assert.Greater(whole, 0, "전제: 상자가 그려진다");
            Assert.AreEqual(whole, seen, "집이 출하 상자를 덮는다");
        }

        private IEnumerator LoadFarm()
        {
            yield return LoadWild(true, FarmId, _houseFront, SeededDay, NoonMinute, null);
            _rig = new RenderRig(RigSize, RigSize, RigHalf, new Vector2(DoorX, 4f), Color.black);
            _tall = World.CurrentRegion.transform.Find("Grid/" + TallLayerName).GetComponent<Tilemap>();
            int count = 0;
            _tall.CompressBounds();
            foreach (Vector3Int cell in _tall.cellBounds.allPositionsWithin)
            {
                TileBase tile = _tall.GetTile(cell);
                if (tile != null && tile.name == HouseTileName)
                {
                    _house = cell;
                    count++;
                }
            }

            Assert.AreEqual(1, count, "농장의 집 그림은 한 장이다: " + HouseTileName);
            yield return null;
        }

        private IEnumerator Stand(Vector2 gridPosition)
        {
            Player.transform.position = World.CurrentRegion.GridToWorld(gridPosition, Player.transform.position.z);
            yield return null;
        }

        // 고양이의 픽셀 가운데 집이 가린 몫: 집이 있을 때와 없을 때 고양이를 껐다 켜면 바뀌는 픽셀의 수로 센다.
        private float HiddenPart()
        {
            SpriteRenderer cat = Player.GetComponentInChildren<SpriteRenderer>();
            int seen = CountChanged(() => cat.enabled = false, () => cat.enabled = true);
            int whole = 0;
            WithoutHouse(() => whole = CountChanged(() => cat.enabled = false, () => cat.enabled = true));
            Assert.Greater(whole, 0, "전제: 고양이가 그려진다");
            return 1f - (float)seen / whole;
        }

        private int VisibleEyes()
        {
            Color32[] drawn = _rig.Render();
            Color32[] bare = null;
            WithoutHouse(() => bare = _rig.Render());
            Vector2 feet = Player.transform.position;
            int visible = 0;
            foreach (float side in new[] { -EyeSide, EyeSide })
            {
                Vector2 eye = feet + new Vector2(side, EyeHeight);
                if (IsSame(_rig.At(drawn, eye), _rig.At(bare, eye)))
                {
                    visible++;
                }
            }

            return visible;
        }

        private void WithoutHouse(System.Action measure)
        {
            TileBase house = _tall.GetTile(_house);
            Matrix4x4 place = _tall.GetTransformMatrix(_house);
            _tall.SetTile(_house, null);
            measure();
            _tall.SetTile(_house, house);
            _tall.SetTransformMatrix(_house, place);
        }

        private int CountChanged(System.Action hide, System.Action show)
        {
            Color32[] with = _rig.Render();
            hide();
            Color32[] without = _rig.Render();
            show();
            int count = 0;
            for (int i = 0; i < with.Length; i++)
            {
                count += IsSame(with[i], without[i]) ? 0 : 1;
            }

            return count;
        }

        private static bool IsSame(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) < SameColor && Mathf.Abs(a.g - b.g) < SameColor && Mathf.Abs(a.b - b.b) < SameColor;
        }
    }
}
