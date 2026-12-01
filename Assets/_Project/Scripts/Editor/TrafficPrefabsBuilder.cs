using System.IO;
using HillDrive.Gameplay.Traffic;
using UnityEditor;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class TrafficPrefabsBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Environment";

        [MenuItem("HillDrive/Traffic/Build All Textured Traffic Prefabs")]
        public static void BuildAllTrafficPrefabs()
        {
            if (!Directory.Exists(PrefabDir))
                Directory.CreateDirectory(PrefabDir);

            Material dipperMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_TrafficDipper.mat");
            if (dipperMat == null)
            {
                dipperMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                dipperMat.name = "Mat_TrafficDipper";
                dipperMat.EnableKeyword("_EMISSION");
                dipperMat.SetColor("_BaseColor", new Color(1f, 0.95f, 0.7f));
                dipperMat.SetColor("_EmissionColor", new Color(2f, 1.8f, 0.8f));
                AssetDatabase.CreateAsset(dipperMat, "Assets/_Project/Materials/Mat_TrafficDipper.mat");
            }

            Material boleroMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Vehicles/Mat_BoleroBody.mat");

            // 1. Maruti Alto 800 (destroy floor Plane child)
            BuildTrafficVehicle(
                "Traffic_Alto800",
                "Assets/_Project/Models/Vehicles/Alto800/Maruti 800 AC.fbx",
                new Vector3(1.50f, 1.45f, 3.50f),
                new Vector3(0f, 0.72f, 0f),
                Vector3.one * 0.82f,
                Quaternion.identity,
                null,
                dipperMat,
                removePlaneChild: true
            );

            // 2. Mahindra Bolero (with UV-mapped Bolero texture)
            BuildTrafficVehicle(
                "Traffic_Bolero",
                "Assets/_Project/Models/Vehicles/Bolero/BoleroToolbag.fbx",
                new Vector3(1.75f, 1.80f, 4.10f),
                new Vector3(0f, 0.90f, 0f),
                Vector3.one,
                Quaternion.identity,
                boleroMat,
                dipperMat
            );

            // 3. Mahindra Scorpio N
            BuildTrafficVehicle(
                "Traffic_ScorpioN",
                "Assets/_Project/Models/Vehicles/ScorpioN/scorpio_n.fbx",
                new Vector3(1.88f, 1.85f, 4.65f),
                new Vector3(0f, 0.92f, 0f),
                Vector3.one,
                Quaternion.Euler(0f, 180f, 0f),
                null,
                dipperMat
            );

            // 4. Toyota Fortuner (model exported in 0.01 units)
            BuildTrafficVehicle(
                "Traffic_Fortuner",
                "Assets/_Project/Models/Vehicles/Fortuner/fortuner_2021.fbx",
                new Vector3(1.85f, 1.82f, 4.79f),
                new Vector3(0f, 0.91f, 0f),
                Vector3.one * 100f,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 5. Toyota Hilux
            BuildTrafficVehicle(
                "Traffic_Hilux",
                "Assets/_Project/Models/Vehicles/Hilux/hilux.fbx",
                new Vector3(1.85f, 1.80f, 5.30f),
                new Vector3(0f, 0.90f, 0f),
                Vector3.one,
                Quaternion.Euler(0f, 180f, 0f),
                null,
                dipperMat
            );

            // 6. Tata Safari
            BuildTrafficVehicle(
                "Traffic_Safari",
                "Assets/_Project/Models/Vehicles/Safari/safari.fbx",
                new Vector3(1.89f, 1.78f, 4.66f),
                new Vector3(0f, 0.89f, 0f),
                Vector3.one * 0.92f,
                Quaternion.Euler(0f, 180f, 0f),
                null,
                dipperMat
            );

            // 7. Ford Endeavour / Raptor
            BuildTrafficVehicle(
                "Traffic_Endeavour",
                "Assets/_Project/Models/Vehicles/Endeavour/everest/everest.fbx",
                new Vector3(1.86f, 1.84f, 4.89f),
                new Vector3(0f, 0.92f, 0f),
                Vector3.one * 0.95f,
                Quaternion.Euler(0f, 180f, 0f),
                null,
                dipperMat
            );

            // 8. Maruti WagonR
            BuildTrafficVehicle(
                "Traffic_WagonR",
                "Assets/_Project/Models/Vehicles/Traffic_WagonR/wagonr.fbx",
                new Vector3(1.48f, 1.68f, 3.60f),
                new Vector3(0f, 0.84f, 0f),
                Vector3.one * 0.85f,
                Quaternion.Euler(0f, 180f, 0f),
                null,
                dipperMat
            );

            // 9. Hindustan Ambassador
            BuildTrafficVehicle(
                "Traffic_Ambassador",
                "Assets/_Project/Models/Vehicles/Traffic_Ambassador/ambassador.fbx",
                new Vector3(1.65f, 1.58f, 4.25f),
                new Vector3(0f, 0.79f, 0f),
                Vector3.one,
                Quaternion.Euler(0f, 90f, 0f),
                null,
                dipperMat
            );

            // 10. Auto Rickshaw
            BuildTrafficVehicle(
                "Traffic_AutoRickshaw",
                "Assets/_Project/Models/Vehicles/Traffic_AutoRickshaw/auto Rickshaw.obj",
                new Vector3(1.30f, 1.70f, 2.60f),
                new Vector3(0f, 0.85f, 0f),
                Vector3.one * 0.90f,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 11. Tata Cargo Truck
            BuildTrafficVehicle(
                "Traffic_Truck",
                "Assets/_Project/Models/Vehicles/Traffic_Truck/Truck_low_poly.fbx",
                new Vector3(2.40f, 2.80f, 7.50f),
                new Vector3(0f, 1.40f, 0f),
                Vector3.one * 0.52f,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 12. Jeep Wrangler Rubicon / Thar
            BuildTrafficVehicle(
                "Traffic_Wrangler",
                "Assets/_Project/Models/Vehicles/Wrangler/FIANL_MODEL.fbx",
                new Vector3(1.85f, 1.85f, 4.30f),
                new Vector3(0f, 0.92f, 0f),
                Vector3.one * 100f,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 13. Hyundai Creta
            BuildTrafficVehicle(
                "Traffic_Creta",
                "Assets/_Project/Models/Vehicles/Creta/creta_hp.fbx",
                new Vector3(1.80f, 1.62f, 4.30f),
                new Vector3(0f, 0.81f, 0f),
                Vector3.one * 0.50f,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 14. Renault Duster
            BuildTrafficVehicle(
                "Traffic_Duster",
                "Assets/_Project/Models/Vehicles/Duster/duster-11.fbx",
                new Vector3(1.76f, 1.48f, 3.89f),
                new Vector3(0f, 0.74f, 0f),
                Vector3.one,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 15. Suzuki Gypsy
            BuildTrafficVehicle(
                "Traffic_Gypsy",
                "Assets/_Project/Models/Vehicles/Gypsy/Suzuki_Gypsy_2016.obj",
                new Vector3(1.54f, 1.85f, 4.05f),
                new Vector3(0f, 0.92f, 0f),
                Vector3.one * 0.01f,
                Quaternion.Euler(-90f, 0f, 0f),
                null,
                dipperMat
            );

            // 16. Mercedes G63
            BuildTrafficVehicle(
                "Traffic_G63",
                "Assets/_Project/Models/Vehicles/G63/FINAL_MODEL_20.fbx",
                new Vector3(1.91f, 1.72f, 4.43f),
                new Vector3(0f, 0.86f, 0f),
                Vector3.one,
                Quaternion.identity,
                null,
                dipperMat
            );

            // 17. Ashok Leyland Bus
            BuildTrafficVehicle(
                "Traffic_AshokBus",
                "Assets/_Project/Models/Vehicles/Traffic_AshokBus/ashok leyland with texture.fbx",
                new Vector3(2.35f, 2.85f, 7.25f),
                new Vector3(0f, 1.42f, 0f),
                Vector3.one * 0.62f,
                Quaternion.identity,
                null,
                dipperMat
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TrafficPrefabsBuilder] Successfully built and saved all 17 textured traffic prefabs!");
        }

        private static void BuildTrafficVehicle(
            string prefabName,
            string modelPath,
            Vector3 colSize,
            Vector3 colCenter,
            Vector3 modelScale,
            Quaternion modelRot,
            Material overrideBodyMat,
            Material dipperMat,
            bool removePlaneChild = false)
        {
            GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"[TrafficPrefabsBuilder] Model not found at {modelPath}, skipping {prefabName}");
                return;
            }

            string prefabPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);
            root.tag = "Untagged"; // Never tag traffic as Player!

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = root.AddComponent<BoxCollider>();
            col.size = colSize;
            col.center = colCenter;
            col.isTrigger = false;

            var trafficComp = root.AddComponent<SingleLaneTrafficCar>();

            // Instantiate visual model inside VisualModel wrapper to preserve FBX root Blender-to-Unity rotation & scale
            GameObject modelInstance = new GameObject("VisualModel");
            modelInstance.transform.SetParent(root.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = modelRot;
            modelInstance.transform.localScale = Vector3.one;

            GameObject innerMesh = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, modelInstance.transform);
            innerMesh.name = "ModelMesh";

            if (removePlaneChild)
            {
                var plane = innerMesh.transform.Find("Plane");
                if (plane != null) Object.DestroyImmediate(plane.gameObject);
            }

            // Remove any colliders inside visual model
            foreach (var childCol in modelInstance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(childCol);
            }

            // Apply override material or fix uncolored/default materials
            Material fallbackTrimMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_TharTrim.mat");
            if (overrideBodyMat != null)
            {
                foreach (var r in modelInstance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.sharedMaterial = overrideBodyMat;
                }
            }
            else if (fallbackTrimMat != null)
            {
                foreach (var r in modelInstance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.sharedMaterial == null || r.sharedMaterial.name == "Default-Material" || r.sharedMaterial.name == "Lit")
                        r.sharedMaterial = fallbackTrimMat;
                }
            }

            // Auto-normalize scale to targetLengthZ and snap VisualModel bottom (tyres) to exact y = 0
            var allRends = modelInstance.GetComponentsInChildren<MeshRenderer>(true);
            if (allRends.Length > 0)
            {
                Bounds b = allRends[0].bounds;
                for (int i = 1; i < allRends.Length; i++) b.Encapsulate(allRends[i].bounds);

                if (b.size.z > 0.0001f && colSize.z > 0.5f)
                {
                    float ratio = colSize.z / b.size.z;
                    if (Mathf.Abs(ratio - 1f) > 0.05f)
                    {
                        modelInstance.transform.localScale *= ratio;
                        b = allRends[0].bounds;
                        for (int i = 1; i < allRends.Length; i++) b.Encapsulate(allRends[i].bounds);
                    }
                }

                if (Mathf.Abs(b.min.y) > 0.005f)
                {
                    Vector3 lp = modelInstance.transform.localPosition;
                    lp.y -= b.min.y;
                    modelInstance.transform.localPosition = lp;
                }
            }

            // Add headlight dipper quads for mountain horn flashing
            float halfWidth = colSize.x * 0.38f;
            float lightHeight = colSize.y * 0.50f;
            float frontZ = colSize.z * 0.48f;

            var dippers = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * halfWidth;
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = i == 0 ? "Dipper_L" : "Dipper_R";
                quad.transform.SetParent(root.transform, false);
                quad.transform.localPosition = new Vector3(x, lightHeight, frontZ);
                quad.transform.localScale = new Vector3(0.22f, 0.16f, 1f);
                quad.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                var mr = quad.GetComponent<MeshRenderer>();
                mr.sharedMaterial = dipperMat;
                var qCol = quad.GetComponent<Collider>();
                if (qCol != null) Object.DestroyImmediate(qCol);
                dippers[i] = mr;
            }

            var so = new SerializedObject(trafficComp);
            var dipperProp = so.FindProperty("headlightDippers");
            dipperProp.arraySize = 2;
            dipperProp.GetArrayElementAtIndex(0).objectReferenceValue = dippers[0];
            dipperProp.GetArrayElementAtIndex(1).objectReferenceValue = dippers[1];
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[TrafficPrefabsBuilder] Saved {prefabPath}");
        }
    }
}
