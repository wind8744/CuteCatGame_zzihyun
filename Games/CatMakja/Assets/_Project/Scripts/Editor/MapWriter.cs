using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>맵 하나의 그림 에셋(`SO_Map_*`)을 채운다. 맵마다의 빌더는 어떤 그림을 어디에 놓을지만 적고 Save 로 끝낸다.</summary>
    internal sealed class MapWriter
    {
        private readonly SerializedObject _map;
        private readonly string _group;
        private readonly List<(Sprite Sprite, Vector2 At, PlacementLayer Layer, float WallY)> _placements =
            new List<(Sprite, Vector2, PlacementLayer, float)>();

        public MapWriter(MapKind kind, string group, Color outside)
        {
            _group = group;
            _map = new SerializedObject(MakjaDataBuilder.LoadOrCreate<MapAsset>(MakjaPaths.Map(kind.ToString())));
            SceneKit.Find(_map, "_kind").intValue = (int)kind;
            SceneKit.Find(_map, "_outsideColor").colorValue = outside;
            SceneKit.SetObject(_map, "_startLine", Load("SPR_Alley_StartLine"));
            SceneKit.SetObject(_map, "_finishLine", Load("SPR_Alley_FinishLine"));
        }

        /// <summary>바닥의 띠를 아래에서 위로. 이음매가 없는 맵은 seam 이 null 이다.</summary>
        public void Ground(string seam, params (string Sprite, float FromY)[] bands)
        {
            SceneKit.Find(_map, "_groundSeam").objectReferenceValue = seam == null ? null : Load(seam);
            SerializedProperty ground = SceneKit.Find(_map, "_ground");
            ground.ClearArray();
            _map.ApplyModifiedPropertiesWithoutUndo();
            ground.arraySize = bands.Length;
            for (int i = 0; i < bands.Length; i++)
            {
                SerializedProperty band = ground.GetArrayElementAtIndex(i);
                band.FindPropertyRelative("_sprite").objectReferenceValue = Load(bands[i].Sprite);
                band.FindPropertyRelative("_fromY").floatValue = bands[i].FromY;
            }
        }

        public void Sprite(string field, string sprite)
        {
            SceneKit.SetObject(_map, field, Load(sprite));
        }

        public void Sprites(string field, params string[] sprites)
        {
            SceneKit.SetObjects(_map, field, Array.ConvertAll(sprites, name => (Object)Load(name)));
        }

        /// <summary>바닥에 깔린 것.</summary>
        public void Floor(string sprite, float x, float y)
        {
            _placements.Add((Load(sprite), new Vector2(x, y), PlacementLayer.Ground, 0f));
        }

        /// <summary>서 있는 것. 발바닥의 자리다.</summary>
        public void Stand(string sprite, float x, float y)
        {
            _placements.Add((Load(sprite), new Vector2(x, y), PlacementLayer.Standing, 0f));
        }

        /// <summary>밑동이 wallY 인 벽에 붙거나 그 앞에 걸린 것.</summary>
        public void Hang(string sprite, float x, float y, float wallY)
        {
            _placements.Add((Load(sprite), new Vector2(x, y), PlacementLayer.OnWall, wallY));
        }

        public void Save()
        {
            SerializedProperty array = SceneKit.Find(_map, "_placements");
            array.ClearArray();
            _map.ApplyModifiedPropertiesWithoutUndo();
            array.arraySize = _placements.Count;
            for (int i = 0; i < _placements.Count; i++)
            {
                SerializedProperty item = array.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("_sprite").objectReferenceValue = _placements[i].Sprite;
                item.FindPropertyRelative("_position").vector2Value = _placements[i].At;
                item.FindPropertyRelative("_layer").intValue = (int)_placements[i].Layer;
                item.FindPropertyRelative("_wallY").floatValue = _placements[i].WallY;
            }

            _map.ApplyModifiedPropertiesWithoutUndo();
        }

        // 출발선과 분필 자국은 맵 넷이 뒷골목의 것을 함께 쓴다
        private Sprite Load(string name)
        {
            return MakjaViewBuilder.LoadSprite(name.StartsWith("SPR_Alley", StringComparison.Ordinal) ? "Alley" : _group, name);
        }
    }
}
