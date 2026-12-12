using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 새 고양이 그림(M10b S3)의 에셋: 목록에 30장이 캐릭터로 들어갔고, 자세 모음·털 색 후보·플레이어 프리팹이 규격대로 조립됐는지 본다.
    /// 그림의 픽셀 내용은 보지 않는다 (같은 이름으로 다시 그려 바꿔 끼운다).
    /// </summary>
    public sealed class PaintedCatAssetTests
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Gameplay/P_CatPlayer.prefab";
        private const string CharactersAtlas = "ATL_Characters";
        private const string TrialHeroName = "SPR_TrialHero_Stand";
        private const string ExpectedDefaultFur = "CheeseTabby";
        private const int SortingOrder = 9;

        [Test]
        public void Manifest_EveryCatPose_IsCharacterInCharactersAtlas()
        {
            var byPath = new Dictionary<string, PaintedArtBuilder.ResolvedEntry>();
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                byPath.Add(entry.Path, entry);
                Assert.AreNotEqual(TrialHeroName, entry.Name, "시안 TrialHero 는 목록에서 뺐다");
            }

            List<string> cats = PaintedCats.AllSpritePaths();
            Assert.AreEqual(30, cats.Count, "털 셋 × 다섯 + 주민 셋 × 다섯");
            foreach (string path in cats)
            {
                Assert.IsTrue(byPath.TryGetValue(path, out PaintedArtBuilder.ResolvedEntry entry), "목록에 없다: " + path);
                Assert.AreEqual(PaintedArtKind.Character, entry.Kind, path);
                Assert.AreEqual(CharactersAtlas, entry.Atlas, path);
            }
        }

        [Test]
        public void FurSettings_Candidates_AreThreeFursWithCheeseTabbyFirst()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerFurSettings>(PaintedCats.FurSettingsPath);
            Assert.IsNotNull(settings, "에셋이 없다: " + PaintedCats.FurSettingsPath);
            CollectionAssert.AreEqual(new[] { ExpectedDefaultFur, "Tuxedo", "GreyTabby" }, Ids(settings));
            Assert.AreEqual(ExpectedDefaultFur, settings.DefaultFurId);
            for (int i = 0; i < settings.Count; i++)
            {
                string furId = settings.GetFurId(i);
                Assert.AreSame(
                    AssetDatabase.LoadAssetAtPath<CatPoseSet>(PaintedCats.HeroPoseSetPath(furId)), settings.GetPoses(i), furId);
                Assert.IsTrue(settings.GetPoses(i).IsComplete, furId + " 의 자세 모음에 빈 자세가 있다");
                foreach (CatPose pose in PaintedCats.Poses())
                {
                    Assert.AreEqual(
                        PaintedCats.HeroSpritePath(furId, pose),
                        AssetDatabase.GetAssetPath(settings.GetPoses(i).GetSprite(pose)),
                        furId + " 의 " + pose);
                }
            }

            Assert.AreEqual(-1, settings.IndexOf("Cream"));
            Assert.IsFalse(settings.Contains(null));
        }

        [Test]
        public void PlayerPrefab_CatBody_SortsByRootFeetAndTweensOnlyTheChild()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsTrue(player != null, "에셋이 없다: " + PlayerPrefabPath);

            var animator = player.GetComponent<CatAnimator>();
            Assert.IsTrue(animator != null, "플레이어에 CatAnimator 가 없다");
            SpriteRenderer renderer = animator.Renderer;
            Assert.IsTrue(renderer != null && renderer.transform.parent == player.transform, "그림은 뿌리의 바로 아래 자식이어야 한다");
            Assert.AreEqual(Vector3.zero, renderer.transform.localPosition, "그림의 쉬는 자리는 발바닥이다");
            Assert.AreEqual(SortingOrder, renderer.sortingOrder);
            Assert.AreEqual(SpriteSortPoint.Pivot, renderer.spriteSortPoint);

            var group = player.GetComponent<SortingGroup>();
            Assert.IsTrue(group != null, "뿌리에 Sorting Group 이 없다 (튀어도 앞뒤가 뿌리의 발바닥으로 정해져야 한다)");
            Assert.AreEqual(SortingOrder, group.sortingOrder);

            var motion = AssetDatabase.LoadAssetAtPath<CatMotion>(PaintedCats.StandardMotionPath);
            Assert.AreSame(motion, new SerializedObject(animator).FindProperty("_motion").objectReferenceValue, "표준 표를 써야 한다");

            var mover = player.GetComponent<CatMover>();
            Assert.AreSame(renderer, new SerializedObject(mover).FindProperty("_sprite").objectReferenceValue, "CatMover 가 같은 그림을 뒤집어야 한다");

            var driver = player.GetComponent<CatStateDriver>();
            Assert.IsTrue(driver != null, "플레이어에 CatStateDriver 가 없다");
            Assert.AreSame(animator, driver.Animator);

            var fur = player.GetComponent<PlayerFurController>();
            Assert.IsTrue(fur != null, "플레이어에 PlayerFurController 가 없다");
            Assert.AreSame(animator, new SerializedObject(fur).FindProperty("_player").objectReferenceValue);
            Assert.AreSame(
                AssetDatabase.LoadAssetAtPath<PlayerFurSettings>(PaintedCats.FurSettingsPath),
                fur.Settings);
        }

        [Test]
        public void StandardMotion_PackageAsset_IsValid()
        {
            var motion = AssetDatabase.LoadAssetAtPath<CatMotion>(PaintedCats.StandardMotionPath);
            Assert.IsNotNull(motion, "공통 패키지의 표준 표가 없다: " + PaintedCats.StandardMotionPath);
            Assert.IsTrue(motion.IsValid(out string error), error);
        }

        private static List<PaintedArtBuilder.ResolvedEntry> Entries()
        {
            return PaintedArtBuilder.Resolve(PaintedArtManifest.Load(PaintedArtBuilder.ManifestPath));
        }

        private static string[] Ids(PlayerFurSettings settings)
        {
            var ids = new string[settings.Count];
            for (int i = 0; i < ids.Length; i++)
            {
                ids[i] = settings.GetFurId(i);
            }

            return ids;
        }
    }
}
