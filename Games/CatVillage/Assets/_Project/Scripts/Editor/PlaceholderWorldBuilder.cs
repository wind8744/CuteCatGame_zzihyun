using System;
using System.Collections.Generic;
using System.IO;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// M1 용 임시 월드를 코드로 만든다. 임시 타일 그림, 타일 에셋, 지역 프리팹, 데이터 에셋을 만들고
    /// Boot / Title / Game 씬의 내용을 채운다. 다시 실행하면 같은 경로의 에셋을 덮어쓴다.
    /// 씬이나 프리팹을 손으로 고치기 시작하면 이 빌더로 다시 만들지 않는다.
    /// </summary>
    public static class PlaceholderWorldBuilder
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string TileSpritesFolder = ProjectRoot + "/Art/Sprites/Tiles";
        private const string CatSpritesFolder = ProjectRoot + "/Art/Sprites/Cats";
        private const string TilesFolder = ProjectRoot + "/Art/Tiles";
        private const string DataFolder = ProjectRoot + "/Data";
        private const string EnvironmentPrefabsFolder = ProjectRoot + "/Prefabs/Environment";
        private const string GameplayPrefabsFolder = ProjectRoot + "/Prefabs/Gameplay";
        private const string ScenesFolder = ProjectRoot + "/Scenes";
        private const string InputActionsPath = ProjectRoot + "/Settings/IA_Gameplay.inputactions";
        private const string CatSpritePath = CatSpritesFolder + "/SPR_Cat_Player.png";
        private const string WorldAssetPath = DataFolder + "/SO_World_Main.asset";
        private const string PlayerPrefabPath = GameplayPrefabsFolder + "/P_CatPlayer.prefab";

        private const int TileSize = 16;
        private const float CameraOrthographicSize = 5.5f;
        private const int PlayerSortingOrder = 10;
        private const int FaderSortingOrder = 100;

        private const string VillageId = "Village";
        private const string FarmId = "Farm";
        private const string StartSpawnId = "Start";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromVillageSpawnId = "FromVillage";

        [MenuItem("CatGames/Setup/Rebuild Placeholder World (overwrites)")]
        public static void Build()
        {
            if (AssetDatabase.LoadMainAssetAtPath("Assets/TextMesh Pro/Resources/TMP Settings.asset") == null)
            {
                throw new InvalidOperationException(
                    "TMP 필수 리소스가 없다. 먼저 CatGames/Setup/Import TMP Essentials 를 실행한다.");
            }

            EnsureFolder(TileSpritesFolder);
            EnsureFolder(CatSpritesFolder);
            EnsureFolder(TilesFolder);
            EnsureFolder(DataFolder);
            EnsureFolder(EnvironmentPrefabsFolder);
            EnsureFolder(GameplayPrefabsFolder);

            // 프리팹을 조립할 빈 작업 씬.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            TileSet tiles = BuildTiles();
            Sprite catSprite = CreateSprite(CatSpritePath, PaintCat());

            Region villagePrefab = BuildRegionPrefab(CreateVillageSpec(), tiles);
            Region farmPrefab = BuildRegionPrefab(CreateFarmSpec(), tiles);

            RegionDefinition village = BuildRegionDefinition(VillageId, "Village", villagePrefab);
            RegionDefinition farm = BuildRegionDefinition(FarmId, "Farm", farmPrefab);
            BuildWorldDefinition(village, farm);
            BuildPlayerPrefab(catSprite);
            AssetDatabase.SaveAssets();

            // 씬을 열면 그 전에 불러온 에셋 참조가 무효가 되므로, 씬 빌더는 필요한 에셋을 경로로 다시 불러온다.
            BuildBootScene();
            BuildTitleScene();
            BuildGameScene();

            ProjectSetup.SyncGitKeepFiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 마지막에 연 씬을 Boot 로 돌려놓는다.
            EditorSceneManager.OpenScene(ScenesFolder + "/" + SceneNames.Boot + ".unity", OpenSceneMode.Single);
            Debug.Log("[PlaceholderWorldBuilder] done");
        }

        // ------------------------------------------------------------------ 지역 배치

        // 맨 윗줄이 지도의 북쪽이다. 글자의 뜻은 PaintRegion 을 본다.
        private static RegionSpec CreateVillageSpec()
        {
            return new RegionSpec
            {
                Id = VillageId,
                PrefabName = "P_Region_Village",
                ArrivalSpawnId = FromFarmSpawnId,
                PortalTargetRegionId = FarmId,
                PortalTargetSpawnId = FromVillageSpawnId,
                Rows = new[]
                {
                    "TTTTTTTTTTTTTTTTTTTTTTTT",
                    "TggggggggggggTTggggggggT",
                    "TggHHHHggggggggggHHHHggT",
                    "TggHHHHggggggggggHHHHggT",
                    "TggggpgggggwwwgggggpgggT",
                    "TggggpgggggwwwgggggpgggT",
                    "Tpppppppppppppppppppppa1",
                    "TggggpgggggggggggggpgggT",
                    "TggggpggffffffgggggpgggT",
                    "TggggpggfssssfgggggpgggT",
                    "TggggSggfssssfgggggpgggT",
                    "TggggggggggggggggggggggT",
                    "TggTggggggTgggggTggggggT",
                    "TTTTTTTTTTTTTTTTTTTTTTTT",
                },
            };
        }

        private static RegionSpec CreateFarmSpec()
        {
            return new RegionSpec
            {
                Id = FarmId,
                PrefabName = "P_Region_Farm",
                ArrivalSpawnId = FromVillageSpawnId,
                PortalTargetRegionId = VillageId,
                PortalTargetSpawnId = FromFarmSpawnId,
                Rows = new[]
                {
                    "TTTTTTTTTTTTTTTTTTTT",
                    "TggggggggggggggggggT",
                    "TggssssssggggwwwwggT",
                    "TggssssssggggwwwwggT",
                    "TggssssssggggwwwwggT",
                    "TggggggggggggggggggT",
                    "1apppppppppppppggggT",
                    "TgggggggggggggpggggT",
                    "TggffffffgggggpHHHgT",
                    "TggggggggggggggHHHgT",
                    "TggggggggggggggggggT",
                    "TTTTTTTTTTTTTTTTTTTT",
                },
            };
        }

        private static Region BuildRegionPrefab(RegionSpec spec, TileSet tiles)
        {
            int height = spec.Rows.Length;
            int width = spec.Rows[0].Length;

            var root = new GameObject(spec.PrefabName);
            var region = root.AddComponent<Region>();

            var gridObject = new GameObject("Grid");
            gridObject.transform.SetParent(root.transform, false);
            var grid = gridObject.AddComponent<Grid>();

            Tilemap ground = CreateTilemap(gridObject.transform, "Ground", 0);
            Tilemap obstacles = CreateTilemap(gridObject.transform, "Obstacles", 1);

            var spawnsRoot = new GameObject("Spawns");
            spawnsRoot.transform.SetParent(root.transform, false);
            var portalsRoot = new GameObject("Portals");
            portalsRoot.transform.SetParent(root.transform, false);

            var spawns = new List<Object>();
            var portals = new List<Object>();

            for (int row = 0; row < height; row++)
            {
                string line = spec.Rows[row];
                if (line.Length != width)
                {
                    throw new InvalidOperationException(
                        spec.Id + " 지도의 " + row + "번째 줄 길이가 다르다: " + line.Length + " != " + width);
                }

                for (int x = 0; x < width; x++)
                {
                    int y = height - 1 - row;
                    var cell = new Vector3Int(x, y, 0);
                    var center = new Vector3(x + 0.5f, y + 0.5f, 0f);

                    switch (line[x])
                    {
                        case 'g':
                            ground.SetTile(cell, tiles.Grass);
                            break;
                        case 'p':
                            ground.SetTile(cell, tiles.Path);
                            break;
                        case 's':
                            ground.SetTile(cell, tiles.Soil);
                            break;
                        case 'w':
                            ground.SetTile(cell, tiles.Grass);
                            obstacles.SetTile(cell, tiles.Water);
                            break;
                        case 'T':
                            ground.SetTile(cell, tiles.Grass);
                            obstacles.SetTile(cell, tiles.Tree);
                            break;
                        case 'H':
                            ground.SetTile(cell, tiles.Grass);
                            obstacles.SetTile(cell, tiles.Wall);
                            break;
                        case 'f':
                            ground.SetTile(cell, tiles.Grass);
                            obstacles.SetTile(cell, tiles.Fence);
                            break;
                        case 'S':
                            ground.SetTile(cell, tiles.Path);
                            spawns.Add(CreateSpawn(spawnsRoot.transform, StartSpawnId, center));
                            break;
                        case 'a':
                            ground.SetTile(cell, tiles.Path);
                            spawns.Add(CreateSpawn(spawnsRoot.transform, spec.ArrivalSpawnId, center));
                            break;
                        case '1':
                            ground.SetTile(cell, tiles.Portal);
                            portals.Add(CreatePortal(portalsRoot.transform, spec, center));
                            break;
                        default:
                            throw new InvalidOperationException(
                                spec.Id + " 지도에 모르는 글자가 있다: '" + line[x] + "'");
                    }
                }
            }

            SetString(region, "_id", spec.Id);
            SetObject(region, "_grid", grid);
            SetObject(region, "_ground", ground);
            SetObject(region, "_obstacles", obstacles);
            SetObjectArray(region, "_spawnPoints", spawns);
            SetObjectArray(region, "_portals", portals);

            string path = EnvironmentPrefabsFolder + "/" + spec.PrefabName + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Region>();
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var tilemapObject = new GameObject(name);
            tilemapObject.transform.SetParent(parent, false);
            var tilemap = tilemapObject.AddComponent<Tilemap>();
            var renderer = tilemapObject.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        private static SpawnPoint CreateSpawn(Transform parent, string id, Vector3 position)
        {
            var spawnObject = new GameObject("Spawn_" + id);
            spawnObject.transform.SetParent(parent, false);
            spawnObject.transform.localPosition = position;
            var spawn = spawnObject.AddComponent<SpawnPoint>();
            SetString(spawn, "_id", id);
            return spawn;
        }

        private static RegionPortal CreatePortal(Transform parent, RegionSpec spec, Vector3 position)
        {
            var portalObject = new GameObject("Portal_To" + spec.PortalTargetRegionId);
            portalObject.transform.SetParent(parent, false);
            portalObject.transform.localPosition = position;
            var portal = portalObject.AddComponent<RegionPortal>();
            SetString(portal, "_targetRegionId", spec.PortalTargetRegionId);
            SetString(portal, "_targetSpawnId", spec.PortalTargetSpawnId);
            return portal;
        }

        // ------------------------------------------------------------------ 데이터와 프리팹

        private static RegionDefinition BuildRegionDefinition(string id, string displayName, Region prefab)
        {
            var definition = LoadOrCreateAsset<RegionDefinition>(DataFolder + "/SO_Region_" + id + ".asset");
            SetString(definition, "_id", id);
            SetString(definition, "_displayName", displayName);
            SetObject(definition, "_prefab", prefab);
            return definition;
        }

        private static void BuildWorldDefinition(RegionDefinition village, RegionDefinition farm)
        {
            var world = LoadOrCreateAsset<WorldDefinition>(WorldAssetPath);
            SetObjectArray(world, "_regions", new List<Object> { village, farm });
            SetObject(world, "_startRegion", village);
            SetString(world, "_startSpawnId", StartSpawnId);
        }

        private static void BuildPlayerPrefab(Sprite catSprite)
        {
            InputActionReference tap = LoadActionReference("Gameplay/Tap");
            InputActionReference point = LoadActionReference("Gameplay/Point");

            var root = new GameObject("P_CatPlayer");
            var mover = root.AddComponent<CatMover>();
            var controller = root.AddComponent<PlayerController>();

            var spriteObject = new GameObject("Sprite");
            spriteObject.transform.SetParent(root.transform, false);
            var spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = catSprite;
            spriteRenderer.sortingOrder = PlayerSortingOrder;

            SetObject(mover, "_sprite", spriteRenderer);
            SetObject(controller, "_tapAction", tap);
            SetObject(controller, "_pointAction", point);

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static InputActionReference LoadActionReference(string actionPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is InputActionReference reference && reference.name == actionPath)
                {
                    return reference;
                }
            }

            throw new InvalidOperationException(InputActionsPath + " 에 액션이 없다: " + actionPath);
        }

        // ------------------------------------------------------------------ 씬

        private static void BuildBootScene()
        {
            Scene scene = OpenScene(SceneNames.Boot);
            RemoveRoot(scene, "Bootstrap");

            var bootstrap = new GameObject("Bootstrap");
            bootstrap.AddComponent<GameBootstrap>();

            FindCamera(scene).backgroundColor = new Color32(255, 236, 210, 255);
            SaveScene(scene);
        }

        private static void BuildTitleScene()
        {
            Scene scene = OpenScene(SceneNames.Title);
            Sprite catSprite = LoadRequiredAsset<Sprite>(CatSpritePath);
            RemoveRoot(scene, "UI_TitleScreen");
            RemoveRoot(scene, "EventSystem");

            FindCamera(scene).backgroundColor = new Color32(255, 236, 210, 255);

            GameObject canvasObject = CreateCanvas("UI_TitleScreen", 0);

            Image background = CreateImage(canvasObject.transform, "Background", new Color32(255, 236, 210, 255));
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            Image cat = CreateImage(canvasObject.transform, "Cat", Color.white);
            cat.sprite = catSprite;
            cat.raycastTarget = false;
            Place(cat.rectTransform, new Vector2(0f, 190f), new Vector2(288f, 288f));

            var titleColor = new Color32(92, 64, 51, 255);
            CreateText(canvasObject.transform, "Title", "Cat Village", 150f, titleColor,
                new Vector2(0f, -70f), new Vector2(1400f, 200f));
            CreateText(canvasObject.transform, "Hint", "Tap to start", 56f, titleColor,
                new Vector2(0f, -250f), new Vector2(1000f, 100f));

            // 화면 전체가 시작 버튼이다.
            Image buttonImage = CreateImage(canvasObject.transform, "StartButton", new Color(1f, 1f, 1f, 0f));
            Stretch(buttonImage.rectTransform);
            var button = buttonImage.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = buttonImage;

            var titleScreen = canvasObject.AddComponent<TitleScreen>();
            SetObject(titleScreen, "_startButton", button);

            CreateEventSystem();
            SaveScene(scene);
        }

        private static void BuildGameScene()
        {
            Scene scene = OpenScene(SceneNames.Game);
            WorldDefinition world = LoadRequiredAsset<WorldDefinition>(WorldAssetPath);
            GameObject playerPrefab = LoadRequiredAsset<GameObject>(PlayerPrefabPath);
            RemoveRoot(scene, "World");
            RemoveRoot(scene, "P_CatPlayer");
            RemoveRoot(scene, "UI_Hud");
            RemoveRoot(scene, "EventSystem");

            Camera camera = FindCamera(scene);
            camera.orthographic = true;
            camera.orthographicSize = CameraOrthographicSize;
            camera.backgroundColor = new Color32(74, 122, 84, 255);
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow>();
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);

            GameObject hud = CreateCanvas("UI_Hud", FaderSortingOrder);
            Image faderImage = CreateImage(hud.transform, "ScreenFader", Color.black);
            Stretch(faderImage.rectTransform);
            var faderGroup = faderImage.gameObject.AddComponent<CanvasGroup>();
            faderGroup.alpha = 0f;
            faderGroup.blocksRaycasts = false;
            faderGroup.interactable = false;
            var fader = faderImage.gameObject.AddComponent<ScreenFader>();

            var worldObject = new GameObject("World");
            var worldController = worldObject.AddComponent<WorldController>();

            SetObject(worldController, "_world", world);
            SetObject(worldController, "_player", player.GetComponent<CatMover>());
            SetObject(worldController, "_cameraFollow", follow);
            SetObject(worldController, "_fader", fader);

            var controller = player.GetComponent<PlayerController>();
            SetObject(controller, "_world", worldController);
            SetObject(controller, "_camera", camera);

            SetObject(follow, "_target", player.transform);

            CreateEventSystem();
            SaveScene(scene);
        }

        private static Scene OpenScene(string sceneName)
        {
            return EditorSceneManager.OpenScene(ScenesFolder + "/" + sceneName + ".unity", OpenSceneMode.Single);
        }

        private static void SaveScene(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new IOException("씬 저장 실패: " + scene.path);
            }
        }

        private static void RemoveRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static Camera FindCamera(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Camera camera = root.GetComponentInChildren<Camera>(true);
                if (camera != null)
                {
                    return camera;
                }
            }

            throw new InvalidOperationException("씬에 카메라가 없다: " + scene.path);
        }

        // ------------------------------------------------------------------ UI 조립

        private static GameObject CreateCanvas(string name, int sortingOrder)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject;
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var imageObject = new GameObject(name, typeof(RectTransform));
            imageObject.transform.SetParent(parent, false);
            var image = imageObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static void CreateText(
            Transform parent, string name, string content, float fontSize, Color color, Vector2 position, Vector2 size)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            Place(text.rectTransform, position, size);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // ------------------------------------------------------------------ 임시 그림

        private static TileSet BuildTiles()
        {
            var grass = new Color32(126, 200, 120, 255);
            var grassDark = new Color32(104, 180, 104, 255);
            var path = new Color32(226, 204, 160, 255);
            var pathDark = new Color32(208, 186, 142, 255);

            return new TileSet
            {
                Grass = CreateTile("Grass", PaintSpeckled(grass, grassDark, 1)),
                Path = CreateTile("Path", PaintSpeckled(path, pathDark, 2)),
                Soil = CreateTile("Soil", PaintSoil()),
                Water = CreateTile("Water", PaintWater()),
                Tree = CreateTile("Tree", PaintTree()),
                Wall = CreateTile("Wall", PaintWall()),
                Fence = CreateTile("Fence", PaintFence()),
                Portal = CreateTile("Portal", PaintPortal(path, pathDark)),
            };
        }

        private static Tile CreateTile(string name, Color32[] pixels)
        {
            Sprite sprite = CreateSprite(TileSpritesFolder + "/SPR_Tile_" + name + ".png", pixels);
            var tile = LoadOrCreateAsset<Tile>(TilesFolder + "/TILE_" + name + ".asset");
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Sprite CreateSprite(string path, Color32[] pixels)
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

        private static Color32[] NewCanvas(Color32 fill)
        {
            var pixels = new Color32[TileSize * TileSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = fill;
            }

            return pixels;
        }

        private static void SetPixel(Color32[] pixels, int x, int y, Color32 color)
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

        private static Color32[] PaintSoil()
        {
            var soil = new Color32(156, 112, 84, 255);
            var furrow = new Color32(128, 90, 66, 255);
            Color32[] pixels = NewCanvas(soil);
            for (int y = 1; y < TileSize; y += 4)
            {
                for (int x = 0; x < TileSize; x++)
                {
                    SetPixel(pixels, x, y, furrow);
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

        private static Color32[] PaintTree()
        {
            var clear = new Color32(0, 0, 0, 0);
            var trunk = new Color32(120, 84, 60, 255);
            var leaf = new Color32(62, 140, 84, 255);
            var leafLight = new Color32(96, 174, 104, 255);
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

        private static Color32[] PaintWall()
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

        private static Color32[] PaintFence()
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

        private static Color32[] PaintCat()
        {
            // 맨 윗줄이 그림의 위쪽이다.
            string[] rows =
            {
                "................",
                "..oo........oo..",
                ".owwo......owwo.",
                ".owpwo....owpwo.",
                ".owwwwoooowwwwo.",
                ".owwwwwwwwwwwwo.",
                "owwwwwwwwwwwwwwo",
                "owweewwwwwweewwo",
                "owweewwwwwweewwo",
                "owwwwwwppwwwwwwo",
                "owcwwwowwowwwcwo",
                ".owwwwwoowwwwwo.",
                ".owwwwwwwwwwwwo.",
                "..owwwwwwwwwwo..",
                "..owwoooooowwo..",
                "...oo......oo...",
            };

            var clear = new Color32(0, 0, 0, 0);
            var outline = new Color32(92, 64, 51, 255);
            var fur = new Color32(255, 250, 240, 255);
            var pink = new Color32(255, 170, 180, 255);
            var eye = new Color32(60, 45, 40, 255);
            var cheek = new Color32(255, 204, 208, 255);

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
                            color = fur;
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

        // ------------------------------------------------------------------ 에셋과 직렬화 도우미

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T LoadRequiredAsset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("에셋을 불러올 수 없다: " + path);
            }

            return asset;
        }

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    serialized.targetObject.GetType().Name + " 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }

        private static void SetObject(Object target, string propertyName, Object value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value), target.GetType().Name + "." + propertyName);
            }

            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string propertyName, string value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, propertyName).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(Object target, string propertyName, List<Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class RegionSpec
        {
            public string Id { get; set; }
            public string PrefabName { get; set; }
            public string ArrivalSpawnId { get; set; }
            public string PortalTargetRegionId { get; set; }
            public string PortalTargetSpawnId { get; set; }
            public string[] Rows { get; set; }
        }

        private sealed class TileSet
        {
            public Tile Grass { get; set; }
            public Tile Path { get; set; }
            public Tile Soil { get; set; }
            public Tile Water { get; set; }
            public Tile Tree { get; set; }
            public Tile Wall { get; set; }
            public Tile Fence { get; set; }
            public Tile Portal { get; set; }
        }
    }
}
