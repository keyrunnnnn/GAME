using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class RoadblocksBuilder
    {
        private const string MatDir = "Assets/_Project/Materials";

        [MenuItem("HillDrive/Obstacles/Build Visible Roadblocks")]
        public static void BuildRoadblocks()
        {
            // Ensure Materials
            Material stripeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_CautionBarricadeRedWhite.mat");
            if (stripeMat == null)
            {
                stripeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                stripeMat.name = "Mat_CautionBarricadeRedWhite";
                Texture2D tex = CreateStripedTexture(128, 128, new Color(0.92f, 0.15f, 0.12f), Color.white);
                AssetDatabase.CreateAsset(tex, $"{MatDir}/Tex_CautionStripesRedWhite.png");
                stripeMat.mainTexture = tex;
                stripeMat.SetColor("_BaseColor", Color.white);
                AssetDatabase.CreateAsset(stripeMat, $"{MatDir}/Mat_CautionBarricadeRedWhite.mat");
            }

            Material drumMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_CautionConeOrange.mat");
            if (drumMat == null)
            {
                drumMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                drumMat.name = "Mat_CautionConeOrange";
                drumMat.SetColor("_BaseColor", new Color(1.0f, 0.42f, 0.05f));
                drumMat.EnableKeyword("_EMISSION");
                drumMat.SetColor("_EmissionColor", new Color(0.35f, 0.12f, 0.01f));
                AssetDatabase.CreateAsset(drumMat, $"{MatDir}/Mat_CautionConeOrange.mat");
            }

            Material rockMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_HimalayanRock.mat");

            // Locate broken patches
            var patch1 = GameObject.Find("BrokenPatch1_CollapsedCliffEdge");
            var patch2 = GameObject.Find("Hazard_Mudslide_Landslide");
            var patch3 = GameObject.Find("BrokenPatch3_RuttedMudSection");

            var roadblocksRoot = GameObject.Find("Roadblocks_And_Hazards");
            if (roadblocksRoot != null) Object.DestroyImmediate(roadblocksRoot);
            roadblocksRoot = new GameObject("Roadblocks_And_Hazards");

            // --- Patch 1: Collapsed Cliff Edge (Knot 15) ---
            Vector3 p1Pos = patch1 != null ? patch1.transform.position : new Vector3(682.10f, 150.22f, 904.10f);
            BuildBarricadeCluster("Patch1_HazardBarricades", roadblocksRoot.transform, p1Pos,
                new Vector3(-1.6f, 0f, -4f), new Vector3(-1.8f, 0f, 4f), stripeMat, drumMat);

            // --- Patch 2: Mudslide / Landslide Debris (Knot 36) ---
            Vector3 p2Pos = patch2 != null ? patch2.transform.position : new Vector3(678.40f, 190.13f, 1633.00f);
            BuildLandslideDebrisCluster("Patch2_LandslideBoulders", roadblocksRoot.transform, p2Pos, rockMat, stripeMat, drumMat);

            // --- Patch 3: Rutted Mud Section (Knot 52) ---
            Vector3 p3Pos = patch3 != null ? patch3.transform.position : new Vector3(782.00f, 281.17f, 2136.20f);
            BuildBarricadeCluster("Patch3_RuttedMudBarricades", roadblocksRoot.transform, p3Pos,
                new Vector3(-1.5f, 0f, -6f), new Vector3(1.5f, 0f, 6f), stripeMat, drumMat);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[RoadblocksBuilder] Built visible striped roadblocks, caution drums, and landslide boulders!");
        }

        private static void BuildBarricadeCluster(string name, Transform parent, Vector3 center, Vector3 offsetA, Vector3 offsetB, Material stripeMat, Material drumMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            // Barricade A (A-frame road barrier)
            CreateBarricadeBoard(root.transform, offsetA, Quaternion.Euler(0f, 18f, 0f), stripeMat);
            CreateBarricadeBoard(root.transform, offsetB, Quaternion.Euler(0f, -22f, 0f), stripeMat);

            // Caution drums / barrels with white bands
            CreateWarningDrum(root.transform, offsetA + new Vector3(1.1f, 0f, 1.2f), drumMat);
            CreateWarningDrum(root.transform, offsetB + new Vector3(-1.1f, 0f, -1.2f), drumMat);
            CreateWarningDrum(root.transform, (offsetA + offsetB) * 0.5f + Vector3.right * 1.4f, drumMat);
        }

        private static void BuildLandslideDebrisCluster(string name, Transform parent, Vector3 center, Material rockMat, Material stripeMat, Material drumMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            // Warning Barricades flanking the landslide
            CreateBarricadeBoard(root.transform, new Vector3(1.4f, 0f, -8f), Quaternion.Euler(0f, 15f, 0f), stripeMat);
            CreateBarricadeBoard(root.transform, new Vector3(1.4f, 0f, 8f), Quaternion.Euler(0f, -15f, 0f), stripeMat);

            // Warning Drums
            CreateWarningDrum(root.transform, new Vector3(0.8f, 0f, -9.5f), drumMat);
            CreateWarningDrum(root.transform, new Vector3(0.8f, 0f, 9.5f), drumMat);

            // 6 Large Physical Landslide Boulders blocking outer half of road (leaving 3.2m lane open on inside)
            float[] zOffsets = { -6.5f, -3.8f, -1.2f, 1.5f, 4.2f, 6.8f };
            float[] xOffsets = { 1.35f, 1.65f, 1.25f, 1.55f, 1.30f, 1.60f };
            float[] scales = { 1.45f, 2.10f, 1.65f, 1.95f, 1.50f, 1.35f };

            for (int i = 0; i < zOffsets.Length; i++)
            {
                var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = $"LandslideBoulder_{i + 1}";
                rock.transform.SetParent(root.transform, false);
                rock.transform.localPosition = new Vector3(xOffsets[i], scales[i] * 0.42f, zOffsets[i]);
                rock.transform.localScale = new Vector3(scales[i] * 1.15f, scales[i] * 0.85f, scales[i] * 1.25f);
                rock.transform.localRotation = Quaternion.Euler(Random.Range(10f, 60f), Random.Range(0f, 360f), Random.Range(5f, 35f));

                var mr = rock.GetComponent<MeshRenderer>();
                if (rockMat != null) mr.sharedMaterial = rockMat;

                // Sphere collider serves as great convex obstacle
                var col = rock.GetComponent<SphereCollider>();
                col.radius = 0.5f;
            }
        }

        private static void CreateBarricadeBoard(Transform parent, Vector3 localPos, Quaternion localRot, Material stripeMat)
        {
            var barrier = new GameObject("BRO_CautionBarricade");
            barrier.transform.SetParent(parent, false);
            barrier.transform.localPosition = localPos;
            barrier.transform.localRotation = localRot;

            // Two vertical support legs
            for (int leg = 0; leg < 2; leg++)
            {
                var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
                l.name = $"Leg_{leg}";
                l.transform.SetParent(barrier.transform, false);
                l.transform.localPosition = new Vector3(leg == 0 ? -0.85f : 0.85f, 0.55f, 0f);
                l.transform.localScale = new Vector3(0.10f, 1.10f, 0.12f);
                var mr = l.GetComponent<MeshRenderer>();
                mr.sharedMaterial = stripeMat;
            }

            // Two horizontal striped boards
            for (int b = 0; b < 2; b++)
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.name = $"StripedBoard_{b}";
                board.transform.SetParent(barrier.transform, false);
                board.transform.localPosition = new Vector3(0f, b == 0 ? 0.45f : 0.88f, 0f);
                board.transform.localScale = new Vector3(2.0f, 0.28f, 0.08f);
                var mr = board.GetComponent<MeshRenderer>();
                mr.sharedMaterial = stripeMat;
            }

            // Box Collider
            var boxCol = barrier.AddComponent<BoxCollider>();
            boxCol.size = new Vector3(2.1f, 1.1f, 0.5f);
            boxCol.center = new Vector3(0f, 0.55f, 0f);
        }

        private static void CreateWarningDrum(Transform parent, Vector3 localPos, Material drumMat)
        {
            var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = "CautionDrum";
            drum.transform.SetParent(parent, false);
            drum.transform.localPosition = localPos + Vector3.up * 0.52f;
            drum.transform.localScale = new Vector3(0.58f, 0.52f, 0.58f);
            var mr = drum.GetComponent<MeshRenderer>();
            mr.sharedMaterial = drumMat;

            // Reflective white ring
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ReflectiveRing";
            ring.transform.SetParent(drum.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            ring.transform.localScale = new Vector3(1.02f, 0.18f, 1.02f);
            var rMr = ring.GetComponent<MeshRenderer>();
            rMr.sharedMaterial = drumMat;
            var rCol = ring.GetComponent<Collider>();
            if (rCol != null) Object.DestroyImmediate(rCol);
        }

        private static Texture2D CreateStripedTexture(int width, int height, Color color1, Color color2)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool stripe = ((x + y) / 16) % 2 == 0;
                    tex.SetPixel(x, y, stripe ? color1 : color2);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
