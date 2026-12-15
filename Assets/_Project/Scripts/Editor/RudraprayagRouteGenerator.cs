using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HillDrive.EditorTools
{
    public static class RudraprayagRouteGenerator
    {
        private const string KitPath = "Assets/_Project/Models/Environment/RudraprayagLowPolyKit.fbx";
        private const string ScenePath = "Assets/_Project/Scenes/RudraprayagRoute.unity";

        [MenuItem("HillDrive/Maps/Generate Rudraprayag Low-Poly Route (3.2 km)")]
        public static void GenerateScene()
        {
            AssetDatabase.Refresh();
            var kitAsset = AssetDatabase.LoadAssetAtPath<GameObject>(KitPath);
            if (kitAsset == null)
            {
                Debug.LogError($"[Rudraprayag] Kit FBX not found at {KitPath}");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0022f;
            RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.88f, 1f);

            // Cache kit parts by name
            var parts = new Dictionary<string, GameObject>();
            foreach (Transform child in kitAsset.transform)
            {
                parts[child.name] = child.gameObject;
            }

            // Build 3.2 km (3200m) spline-like path with 7 hairpins in 650-1300m
            var waypoints = BuildRouteWaypoints();
            CreateLowPolyRoadMesh(waypoints);
            CreateCliffAndValleyTerrain(waypoints);
            CreateWaterfallZone(SamplePoint(waypoints, 1450f));
            CreateCheckpoints(waypoints);
            CreatePlayerSpawnAndLighting(waypoints[0]);

            // Zone 1: Checkpost (0-300m)
            SpawnPart(parts, "LP_CheckpostHut", new Vector3(4.5f, 0f, 18f), Quaternion.Euler(0, -90, 0));
            SpawnPart(parts, "LP_ChaiStall", new Vector3(-5.5f, 0f, 35f), Quaternion.Euler(0, 90, 0));

            // Zone 2: Aakhri Pahadi Gaon (300-650m)
            for (int i = 0; i < 6; i++)
            {
                float z = 320f + i * 52f;
                float side = (i % 2 == 0) ? -7f : 7f;
                SpawnPart(parts, "LP_PahadiHouse", SamplePoint(waypoints, z) + new Vector3(side, 0, 0), Quaternion.Euler(0, side > 0 ? -90 : 90, 0));
            }

            // Zone 5: Steel Bridge (1600-1950m)
            SpawnPart(parts, "LP_SteelBridge", SamplePoint(waypoints, 1775f), Quaternion.identity);

            // Zone 6: Landslide Boulders (1950-2350m)
            for (int i = 0; i < 10; i++)
            {
                float d = 1980f + i * 34f;
                SpawnPart(parts, "LP_Boulder", SamplePoint(waypoints, d) + new Vector3((i % 2 == 0 ? 2.4f : -2.6f), 0f, 0f), Quaternion.Euler(0, i * 37f, 0));
            }

            // Zone 7: Foggy Road Milestones & Barriers (2350-2750m)
            for (int i = 0; i < 8; i++)
            {
                float d = 2360f + i * 48f;
                Vector3 p = SamplePoint(waypoints, d);
                SpawnPart(parts, "LP_Milestone", p + new Vector3(3.4f, 0f, 0f), Quaternion.identity);
                SpawnPart(parts, "LP_CrashBarrier", p + new Vector3(-3.4f, 0f, 0f), Quaternion.identity);
            }

            // Zone 8: Summit Pahadi Mandir (2750-3200m)
            Vector3 summit = waypoints[waypoints.Count - 1];
            SpawnPart(parts, "LP_PahadiMandir", summit + new Vector3(0f, 0f, 12f), Quaternion.identity);
            SpawnPart(parts, "LP_PahadiHouse", summit + new Vector3(-9f, 0f, 8f), Quaternion.Euler(0, 45, 0));

            // Scatter Pine Trees along the 3.2 km route
            for (int i = 0; i < 90; i++)
            {
                float d = 40f + i * 34f;
                Vector3 p = SamplePoint(waypoints, d);
                float side = (i % 2 == 0 ? 1f : -1f) * (7.5f + (i % 5) * 2.5f);
                SpawnPart(parts, "LP_PineTree", p + new Vector3(side, -0.5f, 0f), Quaternion.Euler(0, i * 53f, 0));
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            Debug.Log($"[Rudraprayag] Saved {ScenePath} | Waypoints={waypoints.Count} | RouteLength~3200m | Added to BuildSettings");
        }

        private static void CreateCliffAndValleyTerrain(List<Vector3> pts)
        {
            var cliffGo = new GameObject("LowPoly_CliffAndValley");
            var mf = cliffGo.AddComponent<MeshFilter>();
            var mr = cliffGo.AddComponent<MeshRenderer>();
            var mc = cliffGo.AddComponent<MeshCollider>();

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 fwd = (i < pts.Count - 1) ? (pts[i + 1] - pts[i]).normalized : (pts[i] - pts[i - 1]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                // Left side: tall rocky cliff (+22m up); Right side: deep valley drop (-35m down)
                verts.Add(pts[i] - right * 18f + Vector3.up * 22f);
                verts.Add(pts[i] - right * 3.4f);
                verts.Add(pts[i] + right * 3.4f);
                verts.Add(pts[i] + right * 28f + Vector3.down * 35f);

                if (i > 0)
                {
                    int b = (i - 1) * 4;
                    // Cliff face
                    tris.Add(b); tris.Add(b + 4); tris.Add(b + 1);
                    tris.Add(b + 1); tris.Add(b + 4); tris.Add(b + 5);
                    // Valley drop
                    tris.Add(b + 2); tris.Add(b + 6); tris.Add(b + 3);
                    tris.Add(b + 3); tris.Add(b + 6); tris.Add(b + 7);
                }
            }

            var mesh = new Mesh { name = "Rudraprayag_CliffValleyMesh" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;
            mc.sharedMesh = mesh;

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.32f, 0.30f, 0.27f, 1f));
            mr.sharedMaterial = mat;

            // River plane under steel bridge (1775m)
            var river = GameObject.CreatePrimitive(PrimitiveType.Plane);
            river.name = "Gorge_River";
            river.transform.position = SamplePoint(pts, 1775f) + Vector3.down * 18f;
            river.transform.localScale = new Vector3(12f, 1f, 25f);
            Object.DestroyImmediate(river.GetComponent<Collider>());
            var rMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            rMat.SetColor("_BaseColor", new Color(0.12f, 0.42f, 0.58f, 1f));
            river.GetComponent<Renderer>().sharedMaterial = rMat;
        }

        private static void CreateWaterfallZone(Vector3 pos)
        {
            var wf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wf.name = "Zone4_Waterfall";
            wf.transform.position = pos + new Vector3(-5.5f, 8f, 0f);
            wf.transform.localScale = new Vector3(1.2f, 18f, 6f);
            Object.DestroyImmediate(wf.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.45f, 0.78f, 0.95f, 1f));
            wf.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateCheckpoints(List<Vector3> pts)
        {
            var root = new GameObject("Checkpoints");
            for (int d = 400; d <= 3200; d += 400)
            {
                var cp = new GameObject($"Checkpoint_{d}m");
                cp.transform.SetParent(root.transform, false);
                cp.transform.position = SamplePoint(pts, d) + Vector3.up * 1.5f;
                var box = cp.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(10f, 5f, 6f);
            }
        }

        private static void CreatePlayerSpawnAndLighting(Vector3 startPos)
        {
            var spawn = new GameObject("PlayerSpawnPoint");
            spawn.transform.position = startPos + new Vector3(0f, 0.8f, 8f);
            spawn.transform.rotation = Quaternion.identity;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
            {
                if (s.path == scenePath) return;
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static List<Vector3> BuildRouteWaypoints()
        {
            var pts = new List<Vector3>();
            Vector3 cur = Vector3.zero;
            pts.Add(cur);

            // 0-650m: Checkpost + Village climb
            for (int i = 1; i <= 13; i++)
            {
                cur += new Vector3(Mathf.Sin(i * 0.35f) * 8f, 3.2f, 50f);
                pts.Add(cur);
            }

            // 650-1300m: 7 Khatarnak Hairpin Turns
            for (int h = 0; h < 7; h++)
            {
                float dir = (h % 2 == 0) ? 1f : -1f;
                cur += new Vector3(dir * 38f, 6.5f, 22f);
                pts.Add(cur);
                cur += new Vector3(dir * 18f, 5.5f, 26f);
                pts.Add(cur);
            }

            // 1300-3200m: Waterfall, Bridge, Landslide, Fog, Summit Mandir
            for (int i = 0; i < 38; i++)
            {
                cur += new Vector3(Mathf.Sin(i * 0.25f) * 10f, 4.0f, 50f);
                pts.Add(cur);
            }
            return pts;
        }

        private static Vector3 SamplePoint(List<Vector3> pts, float approxDist)
        {
            float t = Mathf.Clamp01(approxDist / 3200f);
            float idxF = t * (pts.Count - 1);
            int i0 = Mathf.FloorToInt(idxF);
            int i1 = Mathf.Min(i0 + 1, pts.Count - 1);
            return Vector3.Lerp(pts[i0], pts[i1], idxF - i0);
        }

        private static void SpawnPart(Dictionary<string, GameObject> parts, string key, Vector3 pos, Quaternion rot)
        {
            if (!parts.TryGetValue(key, out var src) || src == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            if (inst == null) inst = Object.Instantiate(src);
            inst.name = key;
            inst.transform.SetPositionAndRotation(pos, rot);
        }

        private static void CreateLowPolyRoadMesh(List<Vector3> pts)
        {
            var go = new GameObject("LowPolyRoad_3200m");
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            var mc = go.AddComponent<MeshCollider>();

            var verts = new List<Vector3>();
            var tris = new List<int>();
            const float halfWidth = 3.2f;

            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 fwd = (i < pts.Count - 1) ? (pts[i + 1] - pts[i]).normalized : (pts[i] - pts[i - 1]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                verts.Add(pts[i] - right * halfWidth);
                verts.Add(pts[i] + right * halfWidth);

                if (i > 0)
                {
                    int b = (i - 1) * 2;
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                    tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 3);
                }
            }

            var mesh = new Mesh { name = "Rudraprayag_RoadMesh" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;
            mc.sharedMesh = mesh;

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.22f, 0.23f, 0.25f, 1f));
            mr.sharedMaterial = mat;
        }
    }
}
