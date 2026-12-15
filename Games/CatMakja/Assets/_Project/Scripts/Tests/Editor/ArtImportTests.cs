using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;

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
                AudioImporterSampleSettings expected = MakjaAudioBuilder.SettingsFor(name);
                AudioImporterSampleSettings actual = importer.defaultSampleSettings;
                Assert.AreEqual(expected.loadType, actual.loadType, path);
                Assert.AreEqual(expected.compressionFormat, actual.compressionFormat, path);
                Assert.AreEqual(expected.quality, actual.quality, 0.001f, path);
                Assert.AreEqual(expected.preloadAudioData, actual.preloadAudioData, path);
                Assert.AreEqual(!MakjaAudioBuilder.IsMusic(name), importer.forceToMono, path);
                Assert.IsFalse(new SerializedObject(importer).FindProperty("m_Normalize").boolValue, path);
            }
        }

        [TestCase("SFX_Hit_Heavy_01", AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM)]
        [TestCase("SFX_Hero_Meow_01", AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.Vorbis)]
        [TestCase("BGM_Match_A", AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis)]
        [TestCase("BGM_Win", AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis)]
        public void SoundRule_KnownNames_MatchTheTable(string name, AudioClipLoadType loadType, AudioCompressionFormat format)
        {
            AudioImporterSampleSettings settings = MakjaAudioBuilder.SettingsFor(name);

            Assert.AreEqual(loadType, settings.loadType);
            Assert.AreEqual(format, settings.compressionFormat);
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
        public void Personas_WhoPlay_HaveALook()
        {
            foreach (string name in new[] { "Hero", "Mochi", "Nabi", "Kkami" })
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<PersonaAsset>(MakjaPaths.Persona(name)).Look, name);
            }
        }
    }
}
