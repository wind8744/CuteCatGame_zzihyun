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
    /// 새 고양이 그림(M10b S3, 지금은 공통 패키지)의 에셋: 30장이 캐릭터 아틀라스에 묶였고, 자세 모음·털 색 후보·플레이어 프리팹이 규격대로 조립됐는지 본다.
    /// 그림의 픽셀 내용은 보지 않는다 (같은 이름으로 다시 그려 바꿔 끼운다).
    /// </summary>
    public sealed class PaintedCatAssetTests
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Gameplay/P_CatPlayer.prefab";
        private const string CharactersAtlas = "ATL_Characters";
        private const string TrialHeroName = "SPR_TrialHero_Stand";
        private const string ExpectedDefaultFur = "CheeseTabby";
        private const int SortingOrder = 9;

        // 마을에서 고양이가 서는 키 (칸, 사용자 결정 F, M10b S4e)와 그 허용 오차. 오차는 그림의 둘레 여백(Tight 메시)과 털 사이의 1 px 차이를 받는다.
        private const float CatHeightCells = 0.7f;
        private const float CatHeightTolerance = 0.03f;
        private const float BodyScale = 0.4375f;

        [Test]
        public void CharactersAtlas_HoldsEveryPackageCatPoseAndManifestHasNoCats()
        {
            // 고양이 자세 그림은 공통 패키지에 있고 목록(PaintedArt.json) 밖이다. ATL_Characters 는 패키지의 그림만 묶는다.
            foreach (PaintedArtBuilder.ResolvedEntry entry in Entries())
            {
                Assert.AreNotEqual(TrialHeroName, entry.Name, "시안 TrialHero 는 목록에서 뺐다");
                Assert.AreNotEqual(CharactersAtlas, entry.Atlas, entry.Path + " 는 패키지의 고양이 그림이 아니다");
            }

            List<PaintedArtBuilder.ResolvedEntry> cats = PaintedArtBuilder.PackageEntries();
            Assert.AreEqual(30, cats.Count, "털 셋 × 다섯 + 주민 셋 × 다섯");
            var atlasDependencies = new HashSet<string>(AssetDatabase.GetDependencies(PaintedArtBuilder.AtlasPath(CharactersAtlas), false));
            foreach (PaintedArtBuilder.ResolvedEntry entry in cats)
            {
                Assert.AreEqual(PaintedArtKind.Character, entry.Kind, entry.Path);
                Assert.AreEqual(CharactersAtlas, entry.Atlas, entry.Path);
                Assert.IsTrue(atlasDependencies.Contains(entry.Path), CharactersAtlas + " 에 없다: " + entry.Path + ". Build Painted Art 를 돌린다");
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
            Assert.IsTrue(renderer != null, "CatAnimator 에 그림이 없다");
            Transform body = renderer.transform.parent;
            Assert.IsTrue(body != null && body.parent == player.transform, "그림은 뿌리 → Body → Sprite 에 있어야 한다");
            Assert.AreEqual(Vector3.zero, body.localPosition, "몸의 자리는 발바닥이다");
            Assert.AreEqual(Vector3.zero, renderer.transform.localPosition, "그림의 쉬는 자리는 발바닥이다");
            Assert.AreEqual(SortingOrder, renderer.sortingOrder);
            Assert.AreEqual(SpriteSortPoint.Pivot, renderer.spriteSortPoint);

            var group = player.GetComponent<SortingGroup>();
            Assert.IsTrue(group != null, "뿌리에 Sorting Group 이 없다 (튀어도 앞뒤가 뿌리의 발바닥으로 정해져야 한다)");
            Assert.AreEqual(SortingOrder, group.sortingOrder);

            var motion = AssetDatabase.LoadAssetAtPath<CatMotion>(PaintedCats.StandardMotionPath);
            Assert.AreSame(motion, new SerializedObject(animator).FindProperty("_motion").objectReferenceValue, "표준 표를 써야 한다");

            var mover = player.GetComponent<CatMover>();
            Assert.AreSame(animator, new SerializedObject(mover).FindProperty("_animator").objectReferenceValue, "CatMover 가 같은 애니메이터에 볼 쪽을 알려야 한다");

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
        public void PlayerPrefab_EveryFurStand_IsSevenTenthsOfACellTall()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            Assert.IsTrue(player != null, "에셋이 없다: " + PlayerPrefabPath);
            SpriteRenderer renderer = player.GetComponent<CatAnimator>().Renderer;
            Transform body = renderer.transform.parent;
            Assert.AreEqual(new Vector3(BodyScale, BodyScale, 1f), body.localScale, "몸의 배율");
            Assert.AreEqual(Vector3.one, renderer.transform.localScale, "그림의 쉬는 배율은 1 이다 (크기는 Body 가 정한다)");

            // 그림은 256² 그대로이고 몸의 배율로 줄어 세상에서 0.7 칸이다. 털마다, 주민마다 서 있는 자세를 잰다.
            float worldScale = renderer.transform.lossyScale.y;
            var settings = AssetDatabase.LoadAssetAtPath<PlayerFurSettings>(PaintedCats.FurSettingsPath);
            for (int i = 0; i < settings.Count; i++)
            {
                AssertStandHeight(settings.GetPoses(i).GetSprite(CatPose.Stand), worldScale);
            }

            foreach (PlaceholderResidents.ResidentSpec spec in PlaceholderResidents.CreateSpecs())
            {
                var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(PaintedCats.ResidentPoseSetPath(spec.Id));
                AssertStandHeight(poses.GetSprite(CatPose.Stand), worldScale);
            }
        }

        [Test]
        public void PoseSets_Facing_WalkFacesRightAndFursShareTheDrawing()
        {
            // 걷기 그림은 모두 오른쪽을 본다 (그림의 규격). 털 셋은 같은 그림이므로 자세마다 보는 쪽이 같다.
            // 플레이어의 선 자세는 꼬리가 그림 오른쪽에 있어 왼쪽을 본다: 이것이 오른쪽이면 오른쪽을 보고 선 고양이가 대상에 꼬리를 내민다 (M10d S3b).
            var settings = AssetDatabase.LoadAssetAtPath<PlayerFurSettings>(PaintedCats.FurSettingsPath);
            CatPoseSet first = settings.GetPoses(0);
            for (int i = 0; i < settings.Count; i++)
            {
                CatPoseSet poses = settings.GetPoses(i);
                Assert.AreEqual(CatFacing.Right, poses.GetFacing(CatPose.Walk), poses.name);
                Assert.AreEqual(CatFacing.Left, poses.GetFacing(CatPose.Stand), poses.name);
                foreach (CatPose pose in PaintedCats.Poses())
                {
                    Assert.AreEqual(first.GetFacing(pose), poses.GetFacing(pose), poses.name + " " + pose);
                    Assert.AreEqual(PaintedCats.HeroFacing(pose), poses.GetFacing(pose), poses.name + " " + pose);
                }
            }

            foreach (PlaceholderResidents.ResidentSpec spec in PlaceholderResidents.CreateSpecs())
            {
                var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(PaintedCats.ResidentPoseSetPath(spec.Id));
                Assert.AreEqual(CatFacing.Right, poses.GetFacing(CatPose.Walk), poses.name);
                foreach (CatPose pose in PaintedCats.Poses())
                {
                    Assert.AreEqual(PaintedCats.ResidentFacing(spec.Id, pose), poses.GetFacing(pose), poses.name + " " + pose);
                }
            }
        }

        [Test]
        public void StandardMotion_PackageAsset_IsValid()
        {
            var motion = AssetDatabase.LoadAssetAtPath<CatMotion>(PaintedCats.StandardMotionPath);
            Assert.IsNotNull(motion, "공통 패키지의 표준 표가 없다: " + PaintedCats.StandardMotionPath);
            Assert.IsTrue(motion.IsValid(out string error), error);
        }

        // 그림의 보이는 부분(Tight 메시의 꼭짓점)의 세로 길이에 배율을 곱한 것이 0.7 칸이다. 발은 피벗(0)에 닿는다.
        private static void AssertStandHeight(Sprite sprite, float worldScale)
        {
            Vector2[] vertices = sprite.vertices;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < vertices.Length; i++)
            {
                minY = Mathf.Min(minY, vertices[i].y);
                maxY = Mathf.Max(maxY, vertices[i].y);
            }

            Assert.AreEqual(CatHeightCells, (maxY - minY) * worldScale, CatHeightTolerance, sprite.name + " 의 키 (칸)");
            Assert.AreEqual(0f, minY * worldScale, CatHeightTolerance, sprite.name + " 의 발이 피벗에 있지 않다");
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
