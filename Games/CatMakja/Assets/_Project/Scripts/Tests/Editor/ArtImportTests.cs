using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>그림과 소리의 들여오기, 아틀라스, 고양이 그림의 자리 (M1 S3).</summary>
    public sealed class ArtImportTests
    {
        [Test]
        public void Sprites_EveryManifestEntry_ImportedAsListed()
        {
            foreach (MakjaArtEntry entry in MakjaArtManifest.Load().Sprites)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.Path);
                Assert.IsNotNull(sprite, entry.Path);
                Assert.AreEqual(entry.PixelsPerUnit, sprite.pixelsPerUnit, entry.Path);
                Assert.That(Vector2.Distance(entry.Pivot * entry.Size, sprite.pivot), Is.LessThan(0.01f), "피벗 " + entry.Path);
                Assert.AreEqual(entry.Border, sprite.border, "가장자리 " + entry.Path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(entry.Path);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.IsFalse(importer.mipmapEnabled, entry.Path);
                Assert.IsFalse(importer.isReadable, entry.Path);
                if (entry.Tiled) Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, "늘이는 그림은 사각형이어야 한다: " + entry.Path);
            }
        }

        [Test]
        public void Atlases_HoldEverySpriteOnce_ExceptSeamlessOnes()
        {
            var packed = new Dictionary<string, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:SpriteAtlas", new[] { MakjaPaths.AtlasFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (string dependency in AssetDatabase.GetDependencies(path, false))
                {
                    if (!dependency.EndsWith(".png")) continue;
                    Assert.IsFalse(packed.ContainsKey(dependency), dependency + " 이 아틀라스 둘에 들었다");
                    packed.Add(dependency, path);
                }

                var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(MakjaArtBuilder.MaxTextureSize, importer.GetPlatformSettings(MakjaArtBuilder.IosPlatform).maxTextureSize, path);
                Assert.IsFalse(importer.packingSettings.enableRotation, path);
            }

            foreach (MakjaArtEntry entry in MakjaArtManifest.Load().Sprites)
            {
                Assert.AreEqual(!entry.StandsAlone, packed.ContainsKey(entry.Path), entry.Path);
            }

            foreach (string path in CatPoseSetBuilder.AllSpritePaths())
            {
                Assert.AreEqual(MakjaArtBuilder.AtlasPath(MakjaArtBuilder.CharactersAtlas), packed[path], path);
            }

            foreach (string path in CatPoseSetBuilder.RunBackSpritePaths())
            {
                Assert.AreEqual(MakjaArtBuilder.AtlasPath(MakjaArtBuilder.CharactersAtlas), packed[path], path);
            }

            foreach (string path in CatPoseSetBuilder.ActionSpritePaths())
            {
                Assert.AreEqual(MakjaArtBuilder.AtlasPath(MakjaArtBuilder.CharactersAtlas), packed[path], path);
            }
        }

        [Test]
        public void Sounds_EveryClip_FollowsItsNameRule()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { MakjaPaths.AudioFolder });
            Assert.IsNotEmpty(guids);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings expected = MakjaAudioBuilder.SettingsFor(name, MakjaAudioBuilder.SecondsOf(path));
                AudioImporterSampleSettings actual = importer.defaultSampleSettings;
                Assert.AreEqual(expected.loadType, actual.loadType, path);
                Assert.AreEqual(expected.compressionFormat, actual.compressionFormat, path);
                Assert.AreEqual(expected.quality, actual.quality, 0.001f, path);
                Assert.AreEqual(expected.preloadAudioData, actual.preloadAudioData, path);
                Assert.AreEqual(!MakjaAudioBuilder.IsMusic(name) || name.StartsWith("BGM_Rush_"), importer.forceToMono, path);
                Assert.IsFalse(new SerializedObject(importer).FindProperty("m_Normalize").boolValue, path);
            }
        }

        [TestCase("SFX_Shove_Dash_01", 0.3f, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, true)]
        [TestCase("SFX_Hit_Heavy_01", 0.7f, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.ADPCM, true)]
        [TestCase("SFX_Hero_Effort_01", 0.2f, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.Vorbis, true)]
        [TestCase("SFX_Hero_Meow_01", 0.6f, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, true)]
        [TestCase("BGM_Title", 34f, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, false)]
        [TestCase("BGM_Match_Alley", 53f, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, false)]
        [TestCase("BGM_Rush_Alley", 53f, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, false)]
        [TestCase("BGM_Win_01", 4f, AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, true)]
        public void SoundRule_KnownNames_MatchTheTable(string name, float seconds, AudioClipLoadType loadType, AudioCompressionFormat format, bool isPreloaded)
        {
            AudioImporterSampleSettings settings = MakjaAudioBuilder.SettingsFor(name, seconds);

            Assert.AreEqual(loadType, settings.loadType);
            Assert.AreEqual(format, settings.compressionFormat);
            Assert.AreEqual(isPreloaded, settings.preloadAudioData);
        }

        [Test]
        public void Music_EveryMap_HasItsOwnSongAndALayerInStep()
        {
            var set = AssetDatabase.LoadAssetAtPath<AudioSetAsset>(MakjaPaths.AudioSet);
            var songs = new HashSet<AudioClip>();
            foreach (MapKind map in System.Enum.GetValues(typeof(MapKind)))
            {
                AudioClip song = set.GetMatchMusic(map);
                Assert.IsTrue(songs.Add(song), map + " 의 곡이 다른 맵과 같다");
                Assert.AreEqual(song.samples, set.GetRushLayer(map).samples, map + " 의 층이 곡과 길이가 다르다");
                Assert.AreEqual(0, song.samples % set.MusicSections, map + " 의 곡이 구절로 나누어떨어지지 않는다");
            }

            Assert.AreNotSame(set.GetResultMusic(true, 0), set.GetResultMusic(true, 1));
            Assert.AreNotSame(set.GetResultMusic(false, 0), set.GetResultMusic(false, 1));
        }

        [Test]
        public void CatLooks_EveryPose_KnowsWhereTheHeadIs()
        {
            foreach (string name in MakjaViewBuilder.LookNames())
            {
                var look = AssetDatabase.LoadAssetAtPath<CatLookAsset>(MakjaPaths.CatLook(name));
                Assert.IsNotNull(look, name);
                Assert.IsTrue(look.Poses.IsComplete, name);
                foreach (CatPose pose in System.Enum.GetValues(typeof(CatPose)))
                {
                    PoseAnchor measured = PoseMeasure.Measure(look.Poses.GetSprite(pose));
                    PoseAnchor stored = look.GetAnchor(pose);
                    Assert.That(Vector2.Distance(measured.Crown, stored.Crown), Is.LessThan(0.001f), name + " " + pose + ": 그림이 바뀌었다. 빌더를 돌린다");
                    Assert.That(stored.Crown.y, Is.InRange(1.2f, 2.5f), name + " " + pose);
                    Assert.That(stored.Center.y, Is.InRange(0.5f, 1.3f), name + " " + pose);
                }
            }
        }

        [Test]
        public void CatLooks_Actions_KnowCrownCenterAndTail()
        {
            foreach (string name in MakjaViewBuilder.LookNames())
            {
                var look = AssetDatabase.LoadAssetAtPath<CatLookAsset>(MakjaPaths.CatLook(name));
                Assert.IsNotNull(look.Actions, name);
                Assert.IsTrue(look.Actions.IsComplete, name);
                foreach (CatActionPose pose in CatPoseSetBuilder.ActionPoses())
                {
                    PoseAnchor measured = PoseMeasure.Measure(look.Actions.GetSprite(pose), out float reach, out float behind);
                    PoseAnchor stored = look.GetActionAnchor(pose);
                    Vector2 crown = look.Actions.GetCrown(pose);
                    string where = name + " " + pose;
                    Assert.AreEqual(measured.Crown.y, stored.Crown.y, 0.001f, where + ": 그림이 바뀌었다. 빌더를 돌린다");
                    Assert.That(Vector2.Distance(measured.Center, stored.Center), Is.LessThan(0.001f), where);
                    Assert.AreEqual(crown.x, stored.Crown.x, 0.001f, where + ": 정수리의 x 는 귀 사이다");
                    Assert.That(stored.Crown.y - crown.y, Is.InRange(0f, 0.75f), where + ": 그림의 맨 위(귀 끝, 꼬리, 주먹)는 정수리보다 위다");
                    Assert.That(stored.Center.y, Is.InRange(0.4f, 1.3f), where);
                    if (pose == CatActionPose.ShoveBack) Assert.LessOrEqual(reach, look.RunBackReach + 0.001f, where + ": 주먹이나 꼬리가 표시의 자리를 넘는다");
                    bool isSide = pose == CatActionPose.RunSideA || pose == CatActionPose.RunSideB || pose == CatActionPose.ShoveSide;
                    if (isSide) Assert.LessOrEqual(behind, look.SideReach + 0.001f, where + ": 꼬리가 표시의 자리를 넘는다");
                }

                Assert.That(look.SideReach, Is.InRange(0.5f, 1.28f), name);

                // 이 게임은 표준 자세의 걷기와 시무룩 그림을 보이지 않는다
                Assert.AreSame(look.Actions.GetSprite(CatActionPose.RunSideA), look.GetPicture(CatPose.Walk), name);
                Assert.AreSame(look.Actions.GetSprite(CatActionPose.Tearful), look.GetPicture(CatPose.Sad), name);
                Assert.AreEqual(CatFacing.Right, look.GetPictureFacing(CatPose.Walk), name);
                Assert.AreEqual(look.Poses.GetFacing(CatPose.Stand), look.GetPictureFacing(CatPose.Sad), name);
                Assert.AreSame(look.Poses.GetSprite(CatPose.Stand), look.GetPicture(CatPose.Stand), name);
            }
        }

        [Test]
        public void HeroBackings_EveryPicture_IsTheSameShapeGrownAndOnlyTheHeroHasThem()
        {
            foreach (string name in MakjaViewBuilder.LookNames())
            {
                var look = AssetDatabase.LoadAssetAtPath<CatLookAsset>(MakjaPaths.CatLook(name));
                bool isHero = name.StartsWith(CatPoseSetBuilder.HeroName);
                Assert.AreEqual(isHero, look.HasBackings, name);
                if (!isHero) continue;

                foreach (CatPose pose in System.Enum.GetValues(typeof(CatPose)))
                {
                    CheckBacking(look.GetPicture(pose), look.GetBacking(pose, CatRunBackStep.None, CatActionPose.None), name + " " + pose);
                }

                foreach (CatRunBackStep step in new[] { CatRunBackStep.Left, CatRunBackStep.Right })
                {
                    CheckBacking(look.RunBack.GetSprite(step), look.GetBacking(CatPose.Walk, step, CatActionPose.None), name + " " + step);
                }

                foreach (CatActionPose pose in CatPoseSetBuilder.ActionPoses())
                {
                    CheckBacking(look.Actions.GetSprite(pose), look.GetBacking(CatPose.Stand, CatRunBackStep.None, pose), name + " " + pose);
                }
            }
        }

        // 받침은 그림과 같은 피벗(발)에 놓여 사방으로 같은 폭만큼 넓다
        private static void CheckBacking(Sprite picture, Sprite backing, string where)
        {
            // 메시의 둘레는 그림의 둘레를 몇 픽셀 넉넉하게 두른다. 어긋난 자리(한쪽으로 밀림)를 잡을 만큼만 본다.
            const float Edge = 0.07f;
            const float Tolerance = 0.06f;
            Assert.IsNotNull(backing, where);
            Bounds body = picture.bounds;
            Bounds grown = backing.bounds;
            Assert.AreEqual(body.min.x - Edge, grown.min.x, Tolerance, where + ": 왼쪽 (" + backing.name + ")");
            Assert.AreEqual(body.max.x + Edge, grown.max.x, Tolerance, where + ": 오른쪽 (" + backing.name + ")");
            Assert.AreEqual(body.max.y + Edge, grown.max.y, Tolerance, where + ": 위 (" + backing.name + ")");
            Assert.AreEqual(body.min.y - Edge, grown.min.y, Tolerance, where + ": 아래 (" + backing.name + ")");
        }

        [Test]
        public void StickerAlbum_EveryPicture_HasItsWhiteEdgeAroundTheSameMiddle()
        {
            var album = AssetDatabase.LoadAssetAtPath<StickerAlbumAsset>(MakjaPaths.StickerAlbum);
            for (int i = 0; i < album.Count; i++)
            {
                var id = (Sim.Stickers.StickerId)i;
                CheckEdge(album.GetPicture(id), album.GetPictureEdge(id), id + " 큰 그림");
                Assert.AreEqual(album.GetBadge(id) == null, album.GetBadgeEdge(id) == null, id + " 작은 그림");
                if (album.GetBadge(id) != null) CheckEdge(album.GetBadge(id), album.GetBadgeEdge(id), id + " 작은 그림");
            }
        }

        // 테두리의 피벗은 그림 칸의 가운데이고, 보이는 곳은 그림보다 사방으로 조금씩 넓다 (긴 변의 5.5 %)
        private static void CheckEdge(Sprite picture, Sprite edge, string where)
        {
            const float Ratio = 0.055f;
            Assert.IsNotNull(edge, where);
            Vector2 middle = (picture.rect.size * 0.5f - picture.pivot) / picture.pixelsPerUnit;
            Bounds body = picture.bounds;
            Bounds grown = edge.bounds;
            float width = Ratio * Mathf.Max(body.size.x, body.size.y);
            float tolerance = width + 0.02f;
            Assert.AreEqual(body.min.x - middle.x - width, grown.min.x, tolerance, where + ": 왼쪽 (" + edge.name + ")");
            Assert.AreEqual(body.max.x - middle.x + width, grown.max.x, tolerance, where + ": 오른쪽 (" + edge.name + ")");
            Assert.AreEqual(body.min.y - middle.y - width, grown.min.y, tolerance, where + ": 아래 (" + edge.name + ")");
            Assert.AreEqual(body.max.y - middle.y + width, grown.max.y, tolerance, where + ": 위 (" + edge.name + ")");
        }

        [Test]
        public void CatLooks_RunBack_KnowsCrownAndTail()
        {
            foreach (string name in MakjaViewBuilder.LookNames())
            {
                var look = AssetDatabase.LoadAssetAtPath<CatLookAsset>(MakjaPaths.CatLook(name));
                Assert.IsNotNull(look.RunBack, name);
                Assert.IsTrue(look.RunBack.IsComplete, name);
                foreach (CatRunBackStep step in new[] { CatRunBackStep.Left, CatRunBackStep.Right })
                {
                    PoseAnchor measured = PoseMeasure.Measure(look.RunBack.GetSprite(step), out float reach);
                    PoseAnchor stored = look.GetRunBackAnchor(step);
                    Vector2 crown = look.RunBack.GetCrown(step);
                    string where = name + " " + step;
                    Assert.AreEqual(measured.Crown.y, stored.Crown.y, 0.001f, where + ": 그림이 바뀌었다. 빌더를 돌린다");
                    Assert.AreEqual(crown.x, stored.Crown.x, 0.001f, where);
                    Assert.That(stored.Crown.y - crown.y, Is.InRange(0.1f, 0.5f), where + ": 정수리는 귀 끝보다 조금 아래다");
                    Assert.LessOrEqual(reach, look.RunBackReach + 0.001f, where + ": 꼬리가 표시의 자리를 넘는다");
                }

                Assert.That(look.RunBackReach, Is.InRange(0.5f, 1.28f), name);
            }
        }

        [Test]
        public void Personas_WhoPlay_HaveALook()
        {
            foreach (string name in new[] { "Hero", "Mochi", "Nabi", "Kkami" })
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<PersonaAsset>(MakjaPaths.Persona(name)).Look, name);
            }
        }
    }
}
