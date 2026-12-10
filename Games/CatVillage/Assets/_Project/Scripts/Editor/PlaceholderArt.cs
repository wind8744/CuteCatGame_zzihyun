using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>임시 그림(16 × 16 픽셀)을 코드로 그려 스프라이트와 타일 에셋으로 만든다. 진짜 그림이 오면 같은 경로의 PNG 를 바꾼다.</summary>
    internal static class PlaceholderArt
    {
        internal const string TileSpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Tiles";
        internal const string CatSpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Cats";
        internal const string TilesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Tiles";
        internal const string CatSpritePath = CatSpritesFolder + "/SPR_Cat_Player.png";
        internal const string GearIconPath = PlaceholderFarming.ItemIconsFolder + "/SPR_Icon_Gear.png";
        internal const string SoilTilledTilePath = TilesFolder + "/TILE_" + SoilTilledName + ".asset";
        internal const string SoilWateredTilePath = TilesFolder + "/TILE_" + SoilWateredName + ".asset";
        internal const string ShippingBinTilePath = TilesFolder + "/TILE_" + ShippingBinName + ".asset";
        internal const string ShopStallTilePath = TilesFolder + "/TILE_" + ShopStallName + ".asset";
        internal const string FestivalBoothClosedTilePath = TilesFolder + "/TILE_" + FestivalBoothClosedName + ".asset";
        internal const string FestivalBoothOpenTilePath = TilesFolder + "/TILE_" + FestivalBoothOpenName + ".asset";

        /// <summary>임시 그림 한 변의 픽셀 수. 타일 한 칸이 한 유닛이다.</summary>
        internal const int TileSize = 16;

        private const string SoilTilledName = "SoilTilled";
        private const string SoilWateredName = "SoilWatered";
        private const string ShippingBinName = "ShippingBin";
        private const string ShopStallName = "ShopStall";
        private const string QuestBoardName = "QuestBoard";
        private const string GateClosedName = "GateClosed";
        private const string FestivalBoothClosedName = "FestivalBoothClosed";
        private const string FestivalBoothOpenName = "FestivalBoothOpen";

        // 일꾼 게시판의 쪽지 한 변의 픽셀 수.
        private const int WorkNoteSize = 3;

        internal static TileSet BuildTiles()
        {
            var path = new Color32(226, 204, 160, 255);
            var pathDark = new Color32(208, 186, 142, 255);

            return new TileSet
            {
                Grass = CreateTile("Grass", PaintSpringGrass()),
                Path = CreateTile("Path", PaintSpeckled(path, pathDark, 2)),
                Soil = CreateTile("Soil", PaintSoil()),
                SoilTilled = CreateTile(SoilTilledName, PaintTilledSoil()),
                SoilWatered = CreateTile(SoilWateredName, PaintWateredSoil()),
                Water = CreateTile("Water", PaintWater()),
                Tree = CreateTile("Tree", PaintSpringTree()),
                Wall = CreateTile("Wall", PaintWall()),
                Fence = CreateTile("Fence", PaintFence()),
                Portal = CreateTile("Portal", PaintPortal(path, pathDark)),
                Floor = CreateTile("Floor", PaintFloor()),
                InnerWall = CreateTile("InnerWall", PaintInnerWall()),
                Bed = CreateTile("Bed", PaintBed()),
                Door = CreateTile("Door", PaintDoor()),
                ShippingBin = CreateTile(ShippingBinName, PaintShippingBin()),
                ShopStall = CreateTile(ShopStallName, PaintShopStall()),
                QuestBoard = CreateTile(QuestBoardName, PaintQuestBoard()),
                GateClosed = CreateTile(GateClosedName, PaintGateClosed()),
                Stove = CreateTile("Stove", PaintStove()),
                WorkBoard = CreateTile("WorkBoard", PaintWorkBoard()),
                FurnitureStall = CreateTile("FurnitureStall", PaintFurnitureStall()),
                FestivalBoothClosed = CreateTile(FestivalBoothClosedName, PaintFestivalBoothClosed()),
                FestivalBoothOpen = CreateTile(FestivalBoothOpenName, PaintFestivalBoothOpen()),
                CraftTable = CreateTile("CraftTable", PaintCraftTable()),
                Bookshelf = CreateTile("Bookshelf", PaintBookshelf()),
            };
        }

        internal static Sprite BuildCatSprite()
        {
            return CreateSprite(CatSpritePath, PaintPlayerCat());
        }

        /// <summary>설정 톱니의 그림(SPR_Icon_Gear.png)을 만든다. 두 씬이 같은 그림을 쓰므로 씬 빌더가 각자 불러 같은 바이트로 다시 쓴다. 아이콘 폴더가 먼저 있어야 한다.</summary>
        internal static Sprite BuildGearIcon()
        {
            return CreateSprite(GearIconPath, PaintGearIcon());
        }

        /// <summary>설정 톱니의 그림 (16 × 16): 가운데가 뚫린 회색 톱니바퀴. 글자가 없다.</summary>
        internal static Color32[] PaintGearIcon()
        {
            string[] rows =
            {
                "......oooo......",
                "......oaao......",
                "..oo..oaao..oo..",
                ".oaaooaaaaooaao.",
                ".owwaaaaaaaaaao.",
                "..oaaaaaaaaaao..",
                "ooaaaaooooaaaaoo",
                "oaaaaao..oaaaaao",
                "oaaaaao..oaaaaao",
                "ooaaaaooooaaaaoo",
                "..oaaaaaaaaaao..",
                ".oaaaaaaaaaaaao.",
                ".oaaooaaaaooaao.",
                "..oo..oaao..oo..",
                "......oaao......",
                "......oooo......",
            };

            return PlaceholderFarming.PaintRows(
                "Icon_Gear", rows, "oaw",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(176, 184, 196, 255),
                    new Color32(232, 238, 246, 255),
                });
        }

        /// <summary>플레이어 고양이의 임시 그림. 주민의 그림이 이것과 다른지 검증할 때도 쓴다.</summary>
        internal static Color32[] PaintPlayerCat()
        {
            // 플레이어의 임시 색. 무늬가 없으므로 두 무늬 색에 털 색을 넘긴다. 그림은 색을 받기 전과 픽셀까지 같다.
            var coat = new Color32(255, 250, 240, 255);
            var eye = new Color32(60, 45, 40, 255);
            return PaintCat(coat, coat, coat, eye, true);
        }

        /// <summary>SPR_Tile_&lt;name&gt;.png 와 TILE_&lt;name&gt;.asset 을 만든다. 이미 있으면 같은 경로에 덮어쓴다.</summary>
        internal static Tile CreateTile(string name, Color32[] pixels)
        {
            Sprite sprite = CreateSprite(TileSpritesFolder + "/SPR_Tile_" + name + ".png", pixels);
            var tile = LoadOrCreateAsset<Tile>(TilesFolder + "/TILE_" + name + ".asset");
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        /// <summary>픽셀을 PNG 로 쓰고 스프라이트로 임포트한다. 모든 임시 그림이 같은 임포트 설정을 쓴다.</summary>
        internal static Sprite CreateSprite(string path, Color32[] pixels)
        {
            var texture = new Texture2D(TileSize, TileSize, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = TileSize;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("스프라이트를 불러올 수 없다: " + path);
            }

            return sprite;
        }

        /// <summary>한 변이 size 인 그림을 PNG 로 쓰고, 이어 붙여 그릴 수 있게(wrapMode Repeat) 스프라이트로 임포트한다.</summary>
        internal static Sprite CreateRepeatingSprite(string path, int size, Color32[] pixels)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            // CreateSprite 와 같은 임포트 설정에 반복만 더한다.
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = TileSize;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("스프라이트를 불러올 수 없다: " + path);
            }

            return sprite;
        }

        internal static Color32[] NewCanvas(Color32 fill)
        {
            var pixels = new Color32[TileSize * TileSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = fill;
            }

            return pixels;
        }

        // (x, y) 는 왼쪽 아래가 원점이다.
        internal static void SetPixel(Color32[] pixels, int x, int y, Color32 color)
        {
            if (x >= 0 && x < TileSize && y >= 0 && y < TileSize)
            {
                pixels[y * TileSize + x] = color;
            }
        }

        private static bool IsSpeckle(int x, int y, int seed)
        {
            int hash = (x * 73856093) ^ (y * 19349663) ^ (seed * 83492791);
            return (hash & 0x7fffffff) % 9 == 0;
        }

        private static Color32[] PaintSpeckled(Color32 baseColor, Color32 speckle, int seed)
        {
            Color32[] pixels = NewCanvas(baseColor);
            for (int y = 0; y < TileSize; y++)
            {
                for (int x = 0; x < TileSize; x++)
                {
                    if (IsSpeckle(x, y, seed))
                    {
                        SetPixel(pixels, x, y, speckle);
                    }
                }
            }

            return pixels;
        }

        /// <summary>풀 타일. 바탕색에 점을 뿌린다 (점의 자리는 계절이 달라도 같다).</summary>
        internal static Color32[] PaintGrass(Color32 baseColor, Color32 speckle)
        {
            return PaintSpeckled(baseColor, speckle, 1);
        }

        /// <summary>봄의 풀 (TILE_Grass). 지역 프리팹이 이 타일로 만들어진다. 계절의 그림이 서로 다른지 검증할 때도 쓴다.</summary>
        internal static Color32[] PaintSpringGrass()
        {
            return PaintGrass(new Color32(126, 200, 120, 255), new Color32(104, 180, 104, 255));
        }

        /// <summary>봄의 나무 (TILE_Tree). 지역 프리팹이 이 타일로 만들어진다.</summary>
        internal static Color32[] PaintSpringTree()
        {
            return PaintTree(new Color32(62, 140, 84, 255), new Color32(96, 174, 104, 255));
        }

        // 갈기 전의 맨흙. 고랑이 없다 (고랑은 갈린 흙의 그림이다).
        private static Color32[] PaintSoil()
        {
            var soil = new Color32(156, 112, 84, 255);
            var soilDark = new Color32(140, 100, 74, 255);
            return PaintSpeckled(soil, soilDark, 3);
        }

        /// <summary>갈린 흙. 밭 그림 층에 놓여 맨흙을 완전히 덮는다 (불투명).</summary>
        internal static Color32[] PaintTilledSoil()
        {
            return PaintFurrows(
                new Color32(140, 98, 72, 255), new Color32(112, 76, 56, 255), new Color32(160, 116, 88, 255));
        }

        /// <summary>물 준 흙. 갈린 흙과 같은 무늬를 어둡게 칠하고 물방울 셋을 얹는다. 평균 밝기가 갈린 흙보다 낮아야 한다.</summary>
        internal static Color32[] PaintWateredSoil()
        {
            var drop = new Color32(150, 190, 230, 255);
            Color32[] pixels = PaintFurrows(
                new Color32(96, 66, 50, 255), new Color32(74, 50, 38, 255), new Color32(112, 80, 62, 255));

            // 물방울은 고랑도 이랑도 아닌 줄에 둔다.
            SetPixel(pixels, 3, 10, drop);
            SetPixel(pixels, 8, 6, drop);
            SetPixel(pixels, 12, 12, drop);
            return pixels;
        }

        // 네 줄마다 고랑 한 줄과 이랑 한 줄이 가로로 지나간다.
        private static Color32[] PaintFurrows(Color32 soil, Color32 furrow, Color32 ridge)
        {
            Color32[] pixels = NewCanvas(soil);
            for (int y = 0; y < TileSize; y++)
            {
                int band = y % 4;
                if (band != 1 && band != 3)
                {
                    continue;
                }

                for (int x = 0; x < TileSize; x++)
                {
                    SetPixel(pixels, x, y, band == 1 ? furrow : ridge);
                }
            }

            return pixels;
        }

        private static Color32[] PaintWater()
        {
            var water = new Color32(112, 178, 230, 255);
            var wave = new Color32(176, 216, 246, 255);
            Color32[] pixels = NewCanvas(water);
            for (int y = 3; y < TileSize; y += 6)
            {
                int offset = y % 4;
                for (int x = offset; x < TileSize; x += 8)
                {
                    SetPixel(pixels, x, y, wave);
                    SetPixel(pixels, x + 1, y, wave);
                    SetPixel(pixels, x + 2, y + 1, wave);
                }
            }

            return pixels;
        }

        /// <summary>나무 타일. 줄기는 같고 잎의 두 색만 받는다.</summary>
        internal static Color32[] PaintTree(Color32 leaf, Color32 leafLight)
        {
            var clear = new Color32(0, 0, 0, 0);
            var trunk = new Color32(120, 84, 60, 255);
            Color32[] pixels = NewCanvas(clear);

            for (int y = 0; y < 5; y++)
            {
                SetPixel(pixels, 7, y, trunk);
                SetPixel(pixels, 8, y, trunk);
            }

            for (int y = 3; y < TileSize; y++)
            {
                for (int x = 0; x < TileSize; x++)
                {
                    float dx = x - 7.5f;
                    float dy = y - 9.5f;
                    float distance = dx * dx + dy * dy;
                    if (distance <= 39f)
                    {
                        bool isHighlight = dx < -1f && dy > 1f && distance <= 22f;
                        SetPixel(pixels, x, y, isHighlight ? leafLight : leaf);
                    }
                }
            }

            return pixels;
        }

        internal static Color32[] PaintWall()
        {
            var wall = new Color32(244, 190, 170, 255);
            var mortar = new Color32(214, 150, 132, 255);
            Color32[] pixels = NewCanvas(wall);
            for (int y = 0; y < TileSize; y++)
            {
                for (int x = 0; x < TileSize; x++)
                {
                    int brickRow = y / 4;
                    bool isHorizontalLine = y % 4 == 3;
                    bool isVerticalLine = (x + (brickRow % 2 == 0 ? 0 : 4)) % 8 == 7;
                    if (isHorizontalLine || isVerticalLine)
                    {
                        SetPixel(pixels, x, y, mortar);
                    }
                }
            }

            return pixels;
        }

        internal static Color32[] PaintFence()
        {
            var clear = new Color32(0, 0, 0, 0);
            var wood = new Color32(214, 170, 120, 255);
            var woodDark = new Color32(176, 132, 90, 255);
            Color32[] pixels = NewCanvas(clear);

            for (int x = 0; x < TileSize; x++)
            {
                SetPixel(pixels, x, 5, woodDark);
                SetPixel(pixels, x, 6, wood);
                SetPixel(pixels, x, 9, woodDark);
                SetPixel(pixels, x, 10, wood);
            }

            for (int y = 2; y <= 12; y++)
            {
                SetPixel(pixels, 3, y, wood);
                SetPixel(pixels, 4, y, woodDark);
                SetPixel(pixels, 11, y, wood);
                SetPixel(pixels, 12, y, woodDark);
            }

            return pixels;
        }

        private static Color32[] PaintPortal(Color32 path, Color32 pathDark)
        {
            var glow = new Color32(255, 240, 150, 255);
            Color32[] pixels = PaintSpeckled(path, pathDark, 2);
            for (int i = 0; i <= 5; i++)
            {
                // 마름모 테두리.
                SetPixel(pixels, 7 - i, 2 + i, glow);
                SetPixel(pixels, 8 + i, 2 + i, glow);
                SetPixel(pixels, 7 - i, 13 - i, glow);
                SetPixel(pixels, 8 + i, 13 - i, glow);
            }

            return pixels;
        }

        // 나무 바닥. 네 줄마다 가로 이음선이 있고, 판자마다 세로 이음이 엇갈린다.
        internal static Color32[] PaintFloor()
        {
            var board = new Color32(222, 184, 135, 255);
            var seam = new Color32(196, 156, 110, 255);
            Color32[] pixels = NewCanvas(board);
            for (int y = 0; y < TileSize; y++)
            {
                if (y % 4 == 3)
                {
                    for (int x = 0; x < TileSize; x++)
                    {
                        SetPixel(pixels, x, y, seam);
                    }
                }
                else
                {
                    int boardRow = y / 4;
                    SetPixel(pixels, boardRow % 2 == 0 ? 5 : 11, y, seam);
                }
            }

            return pixels;
        }

        // 실내 벽. 아래 세 줄은 걸레받이, 맨 윗줄은 살짝 어두운 띠.
        internal static Color32[] PaintInnerWall()
        {
            var wall = new Color32(250, 240, 220, 255);
            var baseboard = new Color32(170, 120, 90, 255);
            var topEdge = new Color32(232, 220, 198, 255);
            Color32[] pixels = NewCanvas(wall);
            for (int x = 0; x < TileSize; x++)
            {
                for (int y = 0; y <= 2; y++)
                {
                    SetPixel(pixels, x, y, baseboard);
                }

                SetPixel(pixels, x, 15, topEdge);
            }

            return pixels;
        }

        // 위에서 내려다본 침대. 바닥 타일 위에 겹쳐 그리므로 둘레는 투명하다. 베개가 위쪽이다.
        internal static Color32[] PaintBed()
        {
            var clear = new Color32(0, 0, 0, 0);
            var frame = new Color32(150, 104, 72, 255);
            var blanket = new Color32(255, 182, 193, 255);
            var sheet = new Color32(255, 244, 238, 255);
            var pillow = new Color32(255, 255, 255, 255);
            Color32[] pixels = NewCanvas(clear);
            for (int y = 1; y <= 14; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    Color32 color;
                    if (x == 2 || x == 13 || y == 1 || y == 14)
                    {
                        color = frame;
                    }
                    else if (y <= 9)
                    {
                        color = blanket;
                    }
                    else if (y >= 11 && x >= 4 && x <= 11)
                    {
                        color = pillow;
                    }
                    else
                    {
                        color = sheet;
                    }

                    SetPixel(pixels, x, y, color);
                }
            }

            return pixels;
        }

        // 문. 양옆과 위가 문틀이고 맨 아랫줄이 문턱이다.
        private static Color32[] PaintDoor()
        {
            var door = new Color32(176, 124, 84, 255);
            var frame = new Color32(92, 64, 51, 255);
            var threshold = new Color32(208, 186, 142, 255);
            var knob = new Color32(255, 220, 110, 255);
            Color32[] pixels = NewCanvas(door);
            for (int x = 1; x <= 14; x++)
            {
                SetPixel(pixels, x, 0, threshold);
            }

            for (int i = 0; i < TileSize; i++)
            {
                SetPixel(pixels, 0, i, frame);
                SetPixel(pixels, 15, i, frame);
                SetPixel(pixels, i, 15, frame);
            }

            SetPixel(pixels, 11, 7, knob);
            SetPixel(pixels, 11, 8, knob);
            return pixels;
        }

        /// <summary>출하 상자. 풀밭 위에 겹쳐 그리므로 둘레는 투명하다. 뚜껑 아래의 흰 화살표가 "여기에 넣으면 나간다"를 말한다.</summary>
        internal static Color32[] PaintShippingBin()
        {
            var clear = new Color32(0, 0, 0, 0);
            var wood = new Color32(176, 132, 90, 255);
            var frame = new Color32(92, 64, 51, 255);
            var lid = new Color32(120, 86, 60, 255);
            var arrow = new Color32(255, 255, 255, 255);
            Color32[] pixels = NewCanvas(clear);
            for (int y = 1; y <= 11; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    Color32 color;
                    if (x == 2 || x == 13 || y == 1 || y == 11)
                    {
                        color = frame;
                    }
                    else if (y == 8)
                    {
                        color = lid;
                    }
                    else
                    {
                        color = wood;
                    }

                    SetPixel(pixels, x, y, color);
                }
            }

            // 위를 가리키는 화살표: 두 픽셀 너비의 자루와 그 양옆의 날개.
            for (int y = 3; y <= 6; y++)
            {
                SetPixel(pixels, 7, y, arrow);
                SetPixel(pixels, 8, y, arrow);
            }

            SetPixel(pixels, 6, 5, arrow);
            SetPixel(pixels, 9, 5, arrow);
            return pixels;
        }

        /// <summary>가게 좌판. 풀밭 위에 겹쳐 그리므로 둘레는 투명하다. 줄무늬 차양 아래의 판에 씨앗 봉투 셋이 놓여 있다.</summary>
        internal static Color32[] PaintShopStall()
        {
            var clear = new Color32(0, 0, 0, 0);
            var awningRed = new Color32(232, 96, 96, 255);
            var awningCream = new Color32(255, 244, 238, 255);
            var post = new Color32(150, 104, 72, 255);
            var board = new Color32(176, 132, 90, 255);
            var packet = new Color32(250, 240, 220, 255);
            Color32[] pixels = NewCanvas(clear);

            for (int y = 1; y <= 9; y++)
            {
                SetPixel(pixels, 2, y, post);
                SetPixel(pixels, 13, y, post);
            }

            for (int x = 1; x <= 14; x++)
            {
                // 판은 기둥 앞에 그린다.
                for (int y = 4; y <= 6; y++)
                {
                    SetPixel(pixels, x, y, board);
                }

                // 차양의 줄무늬는 두 픽셀마다 색이 바뀐다.
                bool isRedStripe = (x - 1) / 2 % 2 == 0;
                for (int y = 10; y <= 14; y++)
                {
                    SetPixel(pixels, x, y, isRedStripe ? awningRed : awningCream);
                }
            }

            SetPixel(pixels, 4, 7, packet);
            SetPixel(pixels, 7, 7, packet);
            SetPixel(pixels, 10, 7, packet);
            return pixels;
        }

        /// <summary>의뢰 게시판. 집의 벽 자리에 놓이므로 바탕은 벽의 색이다. 갈색 테두리의 판에 흰 쪽지 셋이 붙어 있다.</summary>
        internal static Color32[] PaintQuestBoard()
        {
            var wall = new Color32(244, 190, 170, 255);
            var frame = new Color32(140, 96, 60, 255);
            var board = new Color32(206, 164, 116, 255);
            var note = new Color32(255, 255, 255, 255);
            Color32[] pixels = NewCanvas(wall);
            for (int y = 3; y <= 12; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    bool isFrame = x == 2 || x == 13 || y == 3 || y == 12;
                    SetPixel(pixels, x, y, isFrame ? frame : board);
                }
            }

            // 쪽지 셋: 두 픽셀 너비, 가운데 것은 한 줄 낮게 붙어 있다.
            for (int i = 0; i < 3; i++)
            {
                int left = 4 + i * 3;
                int bottom = i == 1 ? 5 : 7;
                for (int y = bottom; y <= bottom + 3; y++)
                {
                    SetPixel(pixels, left, y, note);
                    SetPixel(pixels, left + 1, y, note);
                }
            }

            return pixels;
        }

        /// <summary>화덕. 집의 실내 벽 자리에 놓이므로 바탕은 실내 벽이다. 잿빛 몸통의 아래 가운데에 아궁이가 있고 그 안에 불이 타고 있다.</summary>
        internal static Color32[] PaintStove()
        {
            var body = new Color32(70, 70, 78, 255);
            var top = new Color32(170, 170, 178, 255);
            var mouth = new Color32(35, 30, 30, 255);
            var fire = new Color32(240, 140, 50, 255);
            var fireCore = new Color32(250, 215, 90, 255);
            Color32[] pixels = PaintInnerWall();
            for (int y = 1; y <= 11; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    SetPixel(pixels, x, y, y == 11 ? top : body);
                }
            }

            for (int y = 2; y <= 6; y++)
            {
                for (int x = 5; x <= 10; x++)
                {
                    SetPixel(pixels, x, y, mouth);
                }
            }

            for (int y = 2; y <= 4; y++)
            {
                for (int x = 6; x <= 9; x++)
                {
                    SetPixel(pixels, x, y, fire);
                }
            }

            // 불의 속: 가운데의 두 픽셀.
            SetPixel(pixels, 7, 2, fireCore);
            SetPixel(pixels, 8, 2, fireCore);
            return pixels;
        }

        /// <summary>
        /// 일꾼 게시판. 집의 실내 벽 자리에 놓이므로 바탕은 실내 벽이다. 테두리를 두른 코르크 판에 흰 쪽지 셋이 붙어 있고, 그 아래에 일꾼이 가져온 것을 받는 나무 상자가 있다.
        /// </summary>
        internal static Color32[] PaintWorkBoard()
        {
            var cork = new Color32(196, 150, 96, 255);
            var frame = new Color32(120, 84, 50, 255);
            var note = new Color32(255, 255, 255, 255);
            var crate = new Color32(150, 110, 70, 255);
            var crateTop = new Color32(110, 78, 48, 255);
            Color32[] pixels = PaintInnerWall();
            for (int y = 5; y <= 13; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    bool isFrame = x == 2 || x == 13 || y == 5 || y == 13;
                    SetPixel(pixels, x, y, isFrame ? frame : cork);
                }
            }

            // 쪽지 셋: 세 픽셀 네모. 높이가 서로 달라 의뢰 게시판의 가지런한 쪽지와 구분된다.
            PaintWorkNote(pixels, 4, 9, note);
            PaintWorkNote(pixels, 8, 10, note);
            PaintWorkNote(pixels, 10, 6, note);

            // 받는 상자: 판의 아래 테두리 앞에 놓인다. 윗변 한 줄이 어둡다.
            for (int y = 1; y <= 3; y++)
            {
                for (int x = 4; x <= 11; x++)
                {
                    SetPixel(pixels, x, y, y == 3 ? crateTop : crate);
                }
            }

            return pixels;
        }

        // 왼쪽 아래 모서리가 (left, bottom) 인 세 픽셀 네모의 쪽지.
        private static void PaintWorkNote(Color32[] pixels, int left, int bottom, Color32 color)
        {
            for (int y = bottom; y < bottom + WorkNoteSize; y++)
            {
                for (int x = left; x < left + WorkNoteSize; x++)
                {
                    SetPixel(pixels, x, y, color);
                }
            }
        }

        /// <summary>닫힌 축제 부스. 집의 벽 자리에 놓인다. 나무 덧문 세 장이 내려와 있다.</summary>
        internal static Color32[] PaintFestivalBoothClosed()
        {
            string[] rows =
            {
                "oooooooooooooooo",
                "oddddddddddddddo",
                "oddddddddddddddo",
                "oooooooooooooooo",
                "opppppppppppppdo",
                "oppppppppppppppo",
                "oooooooooooooooo",
                "opppppppppppppdo",
                "oppppppppppppppo",
                "oooooooooooooooo",
                "opppppppppppppdo",
                "oppppppppppppppo",
                "oooooooooooooooo",
                "oddddddddddddddo",
                "oddddddddddddddo",
                "oooooooooooooooo",
            };

            return PaintFestivalBooth("FestivalBoothClosed", rows);
        }

        /// <summary>열린 축제 부스. 줄무늬 차양과 깃발 아래에 물건 둘이 놓인 진열대가 있다. 축제가 열린 동안만 닫힌 그림 대신 놓인다.</summary>
        internal static Color32[] PaintFestivalBoothOpen()
        {
            string[] rows =
            {
                "oooooooooooooooo",
                "oawawawawawawawo",
                "oawawawawawawawo",
                "owawawawawawawao",
                "dodoodoodoodoodo",
                "oooooooooooooooo",
                "owwwwwwwwwwwwwwo",
                "owwoowwwwwwoowwo",
                "owoaaowwwwoaaowo",
                "owoaaowwwwoaaowo",
                "owwoowwwwwwoowwo",
                "oooooooooooooooo",
                "oppppppppppppppo",
                "opddddddddddddpo",
                "oppppppppppppppo",
                "oooooooooooooooo",
            };

            return PaintFestivalBooth("FestivalBoothOpen", rows);
        }

        // 부스의 색: o 테두리, p 밝은 나무, d 짙은 나무, w 밝은 색, a 차양과 물건의 분홍.
        private static Color32[] PaintFestivalBooth(string name, string[] rows)
        {
            return PlaceholderFarming.PaintRows(
                name, rows, "opdwa",
                new[]
                {
                    PlaceholderFarming.CreateOutlineColor(), new Color32(206, 164, 116, 255),
                    new Color32(170, 120, 80, 255), new Color32(255, 250, 240, 255), new Color32(255, 150, 170, 255),
                });
        }

        /// <summary>
        /// 가구 진열대. 집의 벽 자리에 놓이므로 바탕은 벽이다. 벽에 붙은 선반 두 단에 작은 가구(의자, 화분, 깔개, 쿠션)가 놓여 있다.
        /// </summary>
        internal static Color32[] PaintFurnitureStall()
        {
            var shelf = new Color32(150, 104, 72, 255);
            var shelfDark = new Color32(120, 84, 60, 255);
            var chair = new Color32(214, 170, 120, 255);
            var pot = new Color32(206, 120, 90, 255);
            var leaf = new Color32(96, 174, 104, 255);
            var rug = new Color32(240, 150, 150, 255);
            var cushion = new Color32(186, 140, 220, 255);
            Color32[] pixels = PaintWall();

            // 선반 두 단: 윗줄이 밝고 아랫줄이 어둡다.
            for (int x = 1; x <= 14; x++)
            {
                SetPixel(pixels, x, 3, shelf);
                SetPixel(pixels, x, 2, shelfDark);
                SetPixel(pixels, x, 9, shelf);
                SetPixel(pixels, x, 8, shelfDark);
            }

            // 윗단: 등받이가 있는 의자와 화분.
            SetPixel(pixels, 3, 10, chair);
            SetPixel(pixels, 4, 10, chair);
            SetPixel(pixels, 5, 10, chair);
            SetPixel(pixels, 3, 11, chair);
            SetPixel(pixels, 3, 12, chair);
            SetPixel(pixels, 10, 10, pot);
            SetPixel(pixels, 11, 10, pot);
            SetPixel(pixels, 10, 11, leaf);
            SetPixel(pixels, 11, 11, leaf);
            SetPixel(pixels, 11, 12, leaf);

            // 아랫단: 말아 둔 깔개와 쿠션.
            for (int x = 2; x <= 6; x++)
            {
                SetPixel(pixels, x, 4, rug);
            }

            SetPixel(pixels, 10, 4, cushion);
            SetPixel(pixels, 11, 4, cushion);
            SetPixel(pixels, 12, 4, cushion);
            SetPixel(pixels, 10, 5, cushion);
            SetPixel(pixels, 11, 5, cushion);
            SetPixel(pixels, 12, 5, cushion);
            return pixels;
        }

        /// <summary>
        /// 작업대. 집의 실내 벽 자리에 놓이므로 바탕은 실내 벽이다. 다리 둘의 나무 탁자 위에 톱(잿빛 날과 붉은 손잡이)이 놓여 있다.
        /// </summary>
        internal static Color32[] PaintCraftTable()
        {
            var top = new Color32(206, 164, 116, 255);
            var topDark = new Color32(160, 116, 80, 255);
            var leg = new Color32(140, 96, 60, 255);
            var blade = new Color32(170, 178, 190, 255);
            var tooth = new Color32(120, 128, 140, 255);
            var handle = new Color32(220, 96, 80, 255);
            Color32[] pixels = PaintInnerWall();

            // 탁자의 판: 두 줄 두께, 아랫줄이 어둡다.
            for (int x = 1; x <= 14; x++)
            {
                SetPixel(pixels, x, 8, top);
                SetPixel(pixels, x, 7, topDark);
            }

            for (int y = 1; y <= 6; y++)
            {
                SetPixel(pixels, 2, y, leg);
                SetPixel(pixels, 3, y, leg);
                SetPixel(pixels, 12, y, leg);
                SetPixel(pixels, 13, y, leg);
            }

            // 톱: 판 위에 누운 날, 아랫변의 이, 오른쪽 끝의 손잡이.
            for (int x = 3; x <= 9; x++)
            {
                SetPixel(pixels, x, 10, blade);
                SetPixel(pixels, x, 9, x % 2 == 1 ? tooth : blade);
            }

            for (int y = 9; y <= 11; y++)
            {
                SetPixel(pixels, 10, y, handle);
                SetPixel(pixels, 11, y, handle);
            }

            return pixels;
        }

        /// <summary>
        /// 책장. 집의 실내 벽 자리에 놓이므로 바탕은 실내 벽이다. 갈색 틀에 가로 선반 둘, 선반마다 색이 다른 책등이 꽂혀 있다.
        /// 나무의 색은 작업대와 같다.
        /// </summary>
        internal static Color32[] PaintBookshelf()
        {
            var frame = new Color32(140, 96, 60, 255);
            var shelf = new Color32(160, 116, 80, 255);
            var back = new Color32(206, 164, 116, 255);
            var red = new Color32(220, 96, 80, 255);
            var blue = new Color32(96, 140, 210, 255);
            var green = new Color32(110, 180, 110, 255);
            var yellow = new Color32(240, 200, 90, 255);
            var purple = new Color32(160, 120, 200, 255);
            Color32[] upperBooks = { red, blue, yellow, green, purple };
            Color32[] lowerBooks = { green, purple, red, yellow, blue };
            Color32[] pixels = PaintInnerWall();

            // 틀과 뒤판: 2~13 열, 1~14 줄.
            for (int y = 1; y <= 14; y++)
            {
                for (int x = 2; x <= 13; x++)
                {
                    bool isFrame = x == 2 || x == 13 || y == 1 || y == 14;
                    SetPixel(pixels, x, y, isFrame ? frame : back);
                }
            }

            // 가운데 선반.
            for (int x = 3; x <= 12; x++)
            {
                SetPixel(pixels, x, 7, shelf);
            }

            // 책등: 두 칸 폭의 책 다섯 권씩. 윗칸의 넷째 책과 아랫칸의 둘째 책은 한 칸 낮다.
            for (int book = 0; book < upperBooks.Length; book++)
            {
                int left = 3 + book * 2;
                int upperTop = book == 3 ? 12 : 13;
                int lowerTop = book == 1 ? 5 : 6;
                for (int x = left; x <= left + 1; x++)
                {
                    for (int y = 8; y <= upperTop; y++)
                    {
                        SetPixel(pixels, x, y, upperBooks[book]);
                    }

                    for (int y = 2; y <= lowerTop; y++)
                    {
                        SetPixel(pixels, x, y, lowerBooks[book]);
                    }
                }
            }

            return pixels;
        }

        /// <summary>
        /// 닫힌 문. 포털의 바닥을 완전히 덮으므로 바탕은 봄의 풀 색이다 (불투명). 갈색 널빤지 둘이 X 자로 길을 막고 있다.
        /// 문이 열리면 이 타일이 치워지고 밑의 포털 타일이 보인다.
        /// </summary>
        internal static Color32[] PaintGateClosed()
        {
            var grass = new Color32(126, 200, 120, 255);
            var plank = new Color32(140, 96, 60, 255);
            var outline = new Color32(96, 64, 40, 255);
            Color32[] pixels = NewCanvas(grass);

            // 윤곽을 먼저 넓게 긋고 그 위에 널빤지를 그린다. 두 대각선이 가운데에서 만난다.
            for (int i = 1; i <= 14; i++)
            {
                for (int offset = -2; offset <= 2; offset++)
                {
                    SetGatePixel(pixels, i + offset, i, outline);
                    SetGatePixel(pixels, TileSize - 1 - i + offset, i, outline);
                }
            }

            for (int i = 2; i <= 13; i++)
            {
                for (int offset = -1; offset <= 1; offset++)
                {
                    SetGatePixel(pixels, i + offset, i, plank);
                    SetGatePixel(pixels, TileSize - 1 - i + offset, i, plank);
                }
            }

            return pixels;
        }

        // 닫힌 문의 그림은 가장자리 한 줄을 풀로 남긴다.
        private static void SetGatePixel(Color32[] pixels, int x, int y, Color32 color)
        {
            if (x >= 1 && x <= TileSize - 2)
            {
                SetPixel(pixels, x, y, color);
            }
        }

        /// <summary>고양이 한 마리. 무늬가 없으면 두 무늬 색에 털 색을 넘긴다. hasBlush 가 false 면 볼이 털 색이다.</summary>
        internal static Color32[] PaintCat(Color32 coat, Color32 firstPatch, Color32 secondPatch, Color32 eye, bool hasBlush)
        {
            // 맨 윗줄이 그림의 위쪽이다. a 는 첫째 무늬(왼쪽 귀와 왼쪽 머리), b 는 둘째 무늬(오른쪽 몸)의 자리다.
            string[] rows =
            {
                "................",
                "..oo........oo..",
                ".oaao......owwo.",
                ".oapao....owpwo.",
                ".oaaaaoooowwwwo.",
                ".oaaaawwwwwwwwo.",
                "owaawwwwwwwwwwwo",
                "owweewwwwwweewwo",
                "owweewwwwwweewwo",
                "owwwwwwppwwwwwwo",
                "owcwwwowwowbbcwo",
                ".owwwwwoowwbbbo.",
                ".owwwwwwwwbbbbo.",
                "..owwwwwwwbbbo..",
                "..owwoooooowwo..",
                "...oo......oo...",
            };

            var clear = new Color32(0, 0, 0, 0);
            var outline = new Color32(92, 64, 51, 255);
            var pink = new Color32(255, 170, 180, 255);
            Color32 cheek = hasBlush ? new Color32(255, 204, 208, 255) : coat;

            if (rows.Length != TileSize)
            {
                throw new InvalidOperationException("고양이 그림의 줄 수가 " + TileSize + " 이 아니다");
            }

            Color32[] pixels = NewCanvas(clear);
            for (int row = 0; row < TileSize; row++)
            {
                if (rows[row].Length != TileSize)
                {
                    throw new InvalidOperationException("고양이 그림의 " + row + "번째 줄 길이가 다르다");
                }

                for (int x = 0; x < TileSize; x++)
                {
                    Color32 color;
                    switch (rows[row][x])
                    {
                        case 'o':
                            color = outline;
                            break;
                        case 'w':
                            color = coat;
                            break;
                        case 'a':
                            color = firstPatch;
                            break;
                        case 'b':
                            color = secondPatch;
                            break;
                        case 'p':
                            color = pink;
                            break;
                        case 'e':
                            color = eye;
                            break;
                        case 'c':
                            color = cheek;
                            break;
                        default:
                            color = clear;
                            break;
                    }

                    SetPixel(pixels, x, TileSize - 1 - row, color);
                }
            }

            return pixels;
        }

        internal sealed class TileSet
        {
            public Tile Grass { get; set; }
            public Tile Path { get; set; }
            public Tile Soil { get; set; }
            public Tile SoilTilled { get; set; }
            public Tile SoilWatered { get; set; }
            public Tile Water { get; set; }
            public Tile Tree { get; set; }
            public Tile Wall { get; set; }
            public Tile Fence { get; set; }
            public Tile Portal { get; set; }
            public Tile Floor { get; set; }
            public Tile InnerWall { get; set; }
            public Tile Bed { get; set; }
            public Tile Door { get; set; }
            public Tile ShippingBin { get; set; }
            public Tile ShopStall { get; set; }
            public Tile QuestBoard { get; set; }
            public Tile GateClosed { get; set; }
            public Tile Stove { get; set; }
            public Tile WorkBoard { get; set; }
            public Tile FurnitureStall { get; set; }
            public Tile FestivalBoothClosed { get; set; }
            public Tile FestivalBoothOpen { get; set; }
            public Tile CraftTable { get; set; }
            public Tile Bookshelf { get; set; }
        }
    }
}
