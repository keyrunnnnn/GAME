using System.Collections.Generic;
using HillDrive.Gameplay.Traffic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class SetupSceneTraffic
    {
        [MenuItem("HillDrive/Traffic/Wire Traffic to Manager")]
        public static void WireTraffic()
        {
            var mgr = Object.FindAnyObjectByType<SingleLaneTrafficManager>();
            if (mgr == null)
            {
                Debug.LogError("SingleLaneTrafficManager not found in active scene!");
                return;
            }

            string[] prefabNames = {
                "Traffic_Alto800", "Traffic_Bolero", "Traffic_ScorpioN", "Traffic_Fortuner",
                "Traffic_Hilux", "Traffic_Safari", "Traffic_Endeavour", "Traffic_WagonR",
                "Traffic_Ambassador", "Traffic_AutoRickshaw", "Traffic_Truck", "Traffic_Wrangler"
            };

            var list = new List<GameObject>();
            foreach (var name in prefabNames)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Environment/{name}.prefab");
                if (p != null) list.Add(p);
            }

            var so = new SerializedObject(mgr);
            var prop = so.FindProperty("trafficPrefabs");
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
            so.FindProperty("maxActiveVehicles").intValue = 8;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(mgr.gameObject.scene);
            EditorSceneManager.SaveScene(mgr.gameObject.scene);
            Debug.Log($"[SetupSceneTraffic] Successfully assigned {list.Count} traffic prefabs and saved {mgr.gameObject.scene.name}!");
        }

        [MenuItem("HillDrive/Traffic/Wire EncounterDirector (R5)")]
        public static void WireEncounterDirector()
        {
            var roadData = Object.FindAnyObjectByType<RoadData>();
            if (roadData == null)
            {
                Debug.LogError("[SetupSceneTraffic] RoadData not found in active scene!");
                return;
            }

            var director = Object.FindAnyObjectByType<EncounterDirector>();
            if (director == null)
            {
                var go = new GameObject("EncounterDirector");
                director = go.AddComponent<EncounterDirector>();
            }

            string[] prefabNames = {
                "Traffic_Alto800", "Traffic_Bolero", "Traffic_ScorpioN", "Traffic_Fortuner",
                "Traffic_Hilux", "Traffic_Safari", "Traffic_Endeavour", "Traffic_WagonR",
                "Traffic_Ambassador", "Traffic_AutoRickshaw", "Traffic_Truck", "Traffic_Wrangler"
            };

            var list = new List<GameObject>();
            foreach (var name in prefabNames)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Environment/{name}.prefab");
                if (p != null) list.Add(p);
            }

            var hornClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Horn_Pahadi.wav");

            var so = new SerializedObject(director);
            so.FindProperty("roadData").objectReferenceValue = roadData;
            so.FindProperty("hornAudioClip").objectReferenceValue = hornClip;
            so.FindProperty("maxActiveVehicles").intValue = 8;
            var prop = so.FindProperty("trafficPrefabs");
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
            so.ApplyModifiedProperties();

            var legacyMgr = Object.FindAnyObjectByType<SingleLaneTrafficManager>();
            if (legacyMgr != null)
            {
                legacyMgr.enabled = false;
                legacyMgr.gameObject.SetActive(false);
                EditorUtility.SetDirty(legacyMgr.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
            EditorSceneManager.SaveScene(director.gameObject.scene);
            Debug.Log($"[SetupSceneTraffic] Wired EncounterDirector with {list.Count} prefabs, retired SingleLaneTrafficManager, and saved {director.gameObject.scene.name}!");
        }
    }
}
