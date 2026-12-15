using System;
using System.Collections.Generic;
using HillDrive.CameraSystem;
using HillDrive.InputSystem;
using HillDrive.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HillDrive.EditorTools
{
    public static class BuildNewCarFromFBX
    {
        private const string FbxAssetPath = "Assets/_Project/Models/Vehicles/Fortuner/Fortuner_HillDrive.fbx";
        private const string OutputPrefabPath = "Assets/Resources/Vehicles/FortunerCar.prefab";
        private const string SpecOutputPath = "Assets/_Project/Data/Vehicles/CarSpec_Fortuner_LowPoly.asset";

        [MenuItem("HillDrive/Tools/Build Car From FBX")]
        public static void BuildFortunerFromFbx()
        {
            AssetDatabase.Refresh();

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxAssetPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[BuildCarFromFBX] FBX not found at: {FbxAssetPath}");
                return;
            }

            // 1. Create empty GameObject FortunerCar_New
            var root = new GameObject("FortunerCar_New");
            try
            {
                // 2. Add Rigidbody (mass 2000), CarController, CarInputProvider
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 2000f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var carController = root.AddComponent<CarController>();
                root.AddComponent<CarInputProvider>();

                // 3. Instantiate FBX as child named VisualModel
                var visualModel = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                if (visualModel == null)
                    visualModel = UnityEngine.Object.Instantiate(fbxAsset);
                visualModel.name = "VisualModel";
                visualModel.transform.SetParent(root.transform, false);
                visualModel.transform.localPosition = Vector3.zero;
                visualModel.transform.localRotation = Quaternion.identity;

                // 4. Find 4 wheels & create WheelColliders at their exact positions
                var wheelNames = new[] { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
                var wheelColliders = new WheelCollider[4];
                var wheelVisuals = new Transform[4];

                var collidersRoot = new GameObject("WheelColliders");
                collidersRoot.transform.SetParent(root.transform, false);

                for (int i = 0; i < wheelNames.Length; i++)
                {
                    Transform wheelT = FindChildRecursive(visualModel.transform, wheelNames[i]);
                    wheelVisuals[i] = wheelT;

                    var wcGo = new GameObject($"WC_{wheelNames[i]}");
                    wcGo.transform.SetParent(collidersRoot.transform, false);

                    float radius = 0.38f;
                    if (wheelT != null)
                    {
                        wcGo.transform.position = wheelT.position;
                        var mr = wheelT.GetComponentInChildren<Renderer>();
                        if (mr != null)
                            radius = Mathf.Clamp(mr.bounds.extents.y, 0.25f, 0.65f);
                    }
                    else
                    {
                        Debug.LogWarning($"[BuildCarFromFBX] Wheel '{wheelNames[i]}' not found in FBX.");
                    }

                    var wc = wcGo.AddComponent<WheelCollider>();
                    wc.radius = radius;
                    wc.suspensionDistance = 0.22f;
                    wc.mass = 35f;
                    wheelColliders[i] = wc;
                }

                // Wire WheelColliders into CarController via SerializedObject
                var ccSo = new SerializedObject(carController);
                AssignProp(ccSo, "frontLeftWheel", wheelColliders[0]);
                AssignProp(ccSo, "frontRightWheel", wheelColliders[1]);
                AssignProp(ccSo, "rearLeftWheel", wheelColliders[2]);
                AssignProp(ccSo, "rearRightWheel", wheelColliders[3]);

                // 5. Add WheelVisualBinder, CarLightsController, CarCustomizationApplier
                var binder = root.AddComponent<WheelVisualBinder>();
                var binderSo = new SerializedObject(binder);
                AssignProp(binderSo, "frontLeftCollider", wheelColliders[0]);
                AssignProp(binderSo, "frontRightCollider", wheelColliders[1]);
                AssignProp(binderSo, "rearLeftCollider", wheelColliders[2]);
                AssignProp(binderSo, "rearRightCollider", wheelColliders[3]);
                AssignProp(binderSo, "frontLeftVisual", wheelVisuals[0]);
                AssignProp(binderSo, "frontRightVisual", wheelVisuals[1]);
                AssignProp(binderSo, "rearLeftVisual", wheelVisuals[2]);
                AssignProp(binderSo, "rearRightVisual", wheelVisuals[3]);
                binderSo.ApplyModifiedPropertiesWithoutUndo();

                root.AddComponent<CarLightsController>();
                root.AddComponent<CarCustomizationApplier>();

                // Add FPV camera anchor at Y = 1.4
                var fpvAnchor = new GameObject("FpvCameraAnchor");
                fpvAnchor.transform.SetParent(root.transform, false);
                fpvAnchor.transform.localPosition = new Vector3(-0.35f, 1.4f, 0.15f);
                var fpvRig = fpvAnchor.AddComponent<FixedAnchorCameraRig>();
                var fpvSo = new SerializedObject(fpvRig);
                var offsetProp = fpvSo.FindProperty("localAnchorOffset");
                if (offsetProp != null)
                {
                    offsetProp.vector3Value = new Vector3(0f, 0.04f, -0.08f);
                    fpvSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // 7. Duplicate CarSpec_Fortuner -> CarSpec_Fortuner_LowPoly and assign
                var specGuids = AssetDatabase.FindAssets("CarSpec_Fortuner");
                ScriptableObject newSpec = null;
                foreach (var guid in specGuids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) &&
                        !path.Contains("LowPoly", StringComparison.OrdinalIgnoreCase))
                    {
                        AssetDatabase.CopyAsset(path, SpecOutputPath);
                        AssetDatabase.ImportAsset(SpecOutputPath);
                        newSpec = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SpecOutputPath);
                        break;
                    }
                }

                if (newSpec != null)
                {
                    AssignProp(ccSo, "carSpec", newSpec);
                }
                ccSo.ApplyModifiedPropertiesWithoutUndo();

                // 8. Save prefab over Assets/Resources/Vehicles/FortunerCar.prefab
                var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, OutputPrefabPath);

                // Print summary stats
                int totalTris = 0;
                var mfs = savedPrefab.GetComponentsInChildren<MeshFilter>(true);
                foreach (var mf in mfs)
                {
                    if (mf.sharedMesh != null)
                        totalTris += mf.sharedMesh.triangles.Length / 3;
                }
                var mrs = savedPrefab.GetComponentsInChildren<MeshRenderer>(true);
                var wcs = savedPrefab.GetComponentsInChildren<WheelCollider>(true);

                Debug.Log($"[BuildCarFromFBX] SUCCESS: Saved '{OutputPrefabPath}' | " +
                          $"Tris={totalTris} | MeshRenderers={mrs.Length} | WheelColliders={wcs.Length} | " +
                          $"Spec={(newSpec != null ? newSpec.name : "None")}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent.name.Equals(targetName, StringComparison.OrdinalIgnoreCase))
                return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void AssignProp(SerializedObject so, string propName, UnityEngine.Object val)
        {
            var p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = val;
        }
    }
}
