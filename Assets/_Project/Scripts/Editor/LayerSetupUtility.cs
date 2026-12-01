#if UNITY_EDITOR
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.Gameplay.Traffic;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    /// <summary>
    /// Task 0.4: Configures Layers 8-16, sets the Physics collision matrix,
    /// and assigns layers across active scene objects and vehicle/traffic prefabs.
    /// </summary>
    public static class LayerSetupUtility
    {
        public const int LayerPlayer = 8;
        public const int LayerTraffic = 9;
        public const int LayerTerrain = 10;
        public const int LayerRoadSurface = 11;
        public const int LayerProps = 12;
        public const int LayerDebris = 13;
        public const int LayerWater = 14;
        public const int LayerTriggers = 15;
        public const int LayerLivestock = 16;

        [MenuItem("HillDrive/Setup/Assign Layers")]
        public static void SetupLayersAndMatrix()
        {
            EnsureLayerNamesInTagManager();
            ApplyCollisionMatrix();
            AssignSceneLayers();
            AssignPrefabLayers();
            AssetDatabase.SaveAssets();
            Debug.Log("[HD/Layer] Configured Layers 8-16, collision matrix, and scene/prefab assignments.");
        }

        private static void EnsureLayerNamesInTagManager()
        {
            var tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(tagManager);
            var layersProp = so.FindProperty("layers");

            SetLayerName(layersProp, LayerPlayer, "Player");
            SetLayerName(layersProp, LayerTraffic, "Traffic");
            SetLayerName(layersProp, LayerTerrain, "Terrain");
            SetLayerName(layersProp, LayerRoadSurface, "RoadSurface");
            SetLayerName(layersProp, LayerProps, "Props");
            SetLayerName(layersProp, LayerDebris, "Debris");
            SetLayerName(layersProp, LayerWater, "Water");
            SetLayerName(layersProp, LayerTriggers, "Triggers");
            SetLayerName(layersProp, LayerLivestock, "Livestock");

            so.ApplyModifiedProperties();
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string name)
        {
            if (index >= 0 && index < layersProp.arraySize)
            {
                layersProp.GetArrayElementAtIndex(index).stringValue = name;
            }
        }

        private static void ApplyCollisionMatrix()
        {
            // Traffic (9): collide with Player (8) + raycast Terrain (10) & RoadSurface (11); ignore Props/Debris/Water/Triggers/Livestock
            for (int other = 0; other < 32; other++)
            {
                bool collide = (other == LayerPlayer || other == LayerTerrain || other == LayerRoadSurface);
                Physics.IgnoreLayerCollision(LayerTraffic, other, !collide);
            }

            // Props (12) ignore Debris (13) & Livestock (16)
            Physics.IgnoreLayerCollision(LayerProps, LayerDebris, true);
            Physics.IgnoreLayerCollision(LayerProps, LayerLivestock, true);

            // Debris (13) ignores Livestock (16)
            Physics.IgnoreLayerCollision(LayerDebris, LayerLivestock, true);

            // Water (14) & Triggers (15) interact ONLY with Player (8)
            for (int other = 0; other < 32; other++)
            {
                bool isPlayer = (other == LayerPlayer);
                Physics.IgnoreLayerCollision(LayerWater, other, !isPlayer);
                Physics.IgnoreLayerCollision(LayerTriggers, other, !isPlayer);
            }
        }

        private static void AssignSceneLayers()
        {
            foreach (var t in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                t.gameObject.layer = LayerTerrain;

            foreach (var c in Object.FindObjectsByType<CarController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetLayerRecursive(c.gameObject, LayerPlayer);

            foreach (var a in Object.FindObjectsByType<KinematicTrafficAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetLayerRecursive(a.gameObject, LayerTraffic);

            foreach (var l in Object.FindObjectsByType<RoadsideLivestock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetLayerRecursive(l.gameObject, LayerLivestock);

            foreach (var w in Object.FindObjectsByType<WaterCrossingVolume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                w.gameObject.layer = LayerWater;

            foreach (var h in Object.FindObjectsByType<RoadHazardZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                h.gameObject.layer = h.HazardType == RoadHazardType.WaterStream ? LayerWater : LayerTriggers;

            foreach (var f in Object.FindObjectsByType<FuelPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                f.gameObject.layer = LayerTriggers;

            EditorSceneManager.MarkAllScenesDirty();
            EditorSceneManager.SaveOpenScenes();
        }

        private static void AssignPrefabLayers()
        {
            string[] playerPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Vehicles" });
            foreach (string guid in playerPrefabs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null)
                {
                    SetLayerRecursive(go, LayerPlayer);
                    EditorUtility.SetDirty(go);
                }
            }

            string[] trafficPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Environment" });
            foreach (string guid in trafficPrefabs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("Traffic_")) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null)
                {
                    SetLayerRecursive(go, LayerTraffic);
                    EditorUtility.SetDirty(go);
                }
            }
        }

        private static void SetLayerRecursive(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }
    }
}
#endif
