using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HillDrive.Audio;
using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.Gameplay;
using HillDrive.InputSystem;
using HillDrive.UI;
using HillDrive.Vehicle;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UI;

namespace HillDrive.Editor
{
    public static class MasterUpgradePassEditor
    {
        [MenuItem("HillDrive/Run Master Upgrade Pass (All Phases)")]
        public static void RunAllMenu()
        {
            Debug.Log(RunAll());
        }

        public static string RunAll()
        {
            var sb = new StringBuilder();
            string origScene = SceneManager.GetActiveScene().path;

            sb.AppendLine(GenerateMultiClassEngineAndUiAudio());
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            sb.AppendLine(AssignClassEngineAudioToConfigs());
            sb.AppendLine(FixAll13FpvHeightsStrictlyBelowRoof());
            sb.AppendLine(FixAll5ScenesTouchQualityGradeAndLods());

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(origScene) && File.Exists(origScene))
                EditorSceneManager.OpenScene(origScene, OpenSceneMode.Single);

            return sb.ToString();
        }

        private static string GenerateMultiClassEngineAndUiAudio()
        {
            string projAudioDir = "Assets/_Project/Audio";
            string resAudioDir = "Assets/Resources/Audio";
            Directory.CreateDirectory(projAudioDir);
            Directory.CreateDirectory(resAudioDir);

            // 1. Small 4-cyl Petrol Loop (Alto, Gypsy, Jimny, Duster) — smooth higher-harmonic 68 Hz fundamental
            WriteEngineLoopWav(Path.Combine(projAudioDir, "Engine_Petrol_Small.wav"), 68f, 0.30f, 0.45f, 0.20f, 0.08f, 2.0f);
            // 2. Diesel Ladder-Frame SUV (Bolero, Thar, ScorpioN, Safari, Fortuner, Wrangler) — deep 44 Hz + diesel harmonic
            WriteEngineLoopWav(Path.Combine(projAudioDir, "Engine_Diesel_SUV.wav"), 44f, 0.50f, 0.32f, 0.35f, 0.14f, 2.0f);
            // 3. Heavy Pickup Turbo (Hilux, Raptor) — 40 Hz growl + subtle turbo whine overtone
            WriteEngineLoopWav(Path.Combine(projAudioDir, "Engine_Pickup_Turbo.wav"), 40f, 0.55f, 0.28f, 0.25f, 0.22f, 2.0f);
            // 4. V8 Off-Roader (G63) — 36 Hz cross-plane dual-beat burble
            WriteEngineLoopWav(Path.Combine(projAudioDir, "Engine_V8_Offroad.wav"), 36f, 0.60f, 0.40f, 0.30f, 0.18f, 2.0f);

            // UI Click & Unlock Chime
            WriteUiToneWav(Path.Combine(resAudioDir, "UI_Click.wav"), new[] { 820f }, 0.055f);
            WriteUiToneWav(Path.Combine(resAudioDir, "UI_Unlock.wav"), new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.36f);

            return "[AudioGen] Synthesized 4 class-distinct engine loops + UI_Click & UI_Unlock WAVs";
        }

        private static void WriteEngineLoopWav(string path, float baseFreq, float w1, float w2, float w3, float rumble, float seconds)
        {
            const int sampleRate = 22050;
            int totalSamples = Mathf.RoundToInt(sampleRate * seconds);
            // Snap fundamental so exact integer cycles fit in totalSamples for 100% click-free seamless looping
            float cycles = Mathf.Max(1f, Mathf.Round(baseFreq * seconds));
            float f0 = cycles / seconds;
            var samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)sampleRate;
                float s = w1 * Mathf.Sin(2f * Mathf.PI * f0 * t)
                        + w2 * Mathf.Sin(2f * Mathf.PI * (f0 * 2f) * t + 0.3f)
                        + w3 * Mathf.Sin(2f * Mathf.PI * (f0 * 3f) * t + 0.9f)
                        + (rumble * 0.5f) * Mathf.Sin(2f * Mathf.PI * (f0 * 0.5f) * t)
                        + (rumble * 0.35f) * Mathf.Sin(2f * Mathf.PI * (f0 * 4f) * t);
                // Gentle firing-order amplitude modulation (integer cycle)
                float mod = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * (Mathf.Round(f0 * 0.25f * seconds) / seconds) * t);
                samples[i] = Mathf.Clamp(s * mod * 0.42f, -0.95f, 0.95f);
            }
            WritePcm16MonoWav(path, samples, sampleRate);
        }

        private static void WriteUiToneWav(string path, float[] freqs, float seconds)
        {
            const int sampleRate = 22050;
            int totalSamples = Mathf.RoundToInt(sampleRate * seconds);
            var samples = new float[totalSamples];
            int segLen = totalSamples / Math.Max(1, freqs.Length);

            for (int i = 0; i < totalSamples; i++)
            {
                int seg = Mathf.Min(freqs.Length - 1, i / Math.Max(1, segLen));
                float segT = (i - seg * segLen) / (float)Math.Max(1, segLen);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(segT)) * Mathf.Exp(-segT * 2.5f);
                float t = i / (float)sampleRate;
                samples[i] = Mathf.Sin(2f * Mathf.PI * freqs[seg] * t) * env * 0.45f;
            }
            WritePcm16MonoWav(path, samples, sampleRate);
        }

        private static void WritePcm16MonoWav(string path, float[] samples, int sampleRate)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                int byteRate = sampleRate * 2;
                int dataBytes = samples.Length * 2;
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), -32768, 32767);
                    bw.Write(pcm);
                }
            }
        }

        private static string AssignClassEngineAudioToConfigs()
        {
            var petrol = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine_Petrol_Small.wav");
            var diesel = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine_Diesel_SUV.wav");
            var pickup = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine_Pickup_Turbo.wav");
            var v8 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine_V8_Offroad.wav");

            var configs = Resources.LoadAll<VehicleAudioConfigSO>("AudioConfigs");
            int updated = 0;
            foreach (var cfg in configs)
            {
                if (cfg == null) continue;
                string n = cfg.name.ToLowerInvariant();
                AudioClip chosen = diesel;
                if (n.Contains("alto") || n.Contains("gypsy") || n.Contains("jimny") || n.Contains("duster")) chosen = petrol;
                else if (n.Contains("hilux") || n.Contains("raptor")) chosen = pickup;
                else if (n.Contains("g63")) chosen = v8;

                if (chosen != null)
                {
                    cfg.idleOrLowClip = chosen;
                    cfg.gearShiftClip = null;
                    EditorUtility.SetDirty(cfg);
                    updated++;
                }
            }
            return $"[AudioConfigs] Assigned 4 distinct engine classes across {updated}/{configs.Length} configs";
        }

        private static string FixAll13FpvHeightsStrictlyBelowRoof()
        {
            var sb = new StringBuilder();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Vehicles" });
            int calibrated = 0;

            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                string carId = Path.GetFileNameWithoutExtension(path);

                // Compute bounds strictly from VisualModel active meshes so colliders/lights cannot inflate roof Y
                Transform searchRoot = root.transform.Find("VisualModel") ?? root.transform;
                Bounds b = new Bounds(Vector3.up * 0.8f, new Vector3(1.75f, 1.55f, 4.0f));
                bool hasB = false;
                foreach (var mf in searchRoot.GetComponentsInChildren<MeshFilter>(false))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                    string mn = mf.name.ToLowerInvariant();
                    if (mn.Contains("shadow") || mn.Contains("light") || mn.Contains("beam") || mn.Contains("plate")) continue;
                    Bounds mb = mf.sharedMesh.bounds;
                    Vector3 c = root.transform.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                    Vector3 s = Vector3.Scale(mb.size, mf.transform.lossyScale);
                    Bounds lb = new Bounds(c, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                    if (!hasB) { b = lb; hasB = true; } else b.Encapsulate(lb);
                }

                var spec = VehicleCatalog.LoadCarSpec(carId);
                if (spec != null)
                {
                    float roofY = Mathf.Clamp(b.max.y, 1.38f, 2.15f);
                    float eyeX = Mathf.Clamp(b.extents.x * 0.30f, 0.24f, 0.36f);
                    float eyeY = Mathf.Clamp(roofY * 0.72f, 1.00f, roofY - 0.22f);
                    float eyeZ = Mathf.Clamp(b.max.z * 0.26f, 0.42f, 0.85f);
                    spec.fpvCameraLocalOffset = new Vector3(eyeX, eyeY, eyeZ);
                    spec.fpvCameraLocalEuler = new Vector3(3f, 0f, 0f);
                    spec.cockpitFov = 68f;
                    EditorUtility.SetDirty(spec);
                    calibrated++;
                    sb.AppendLine($"  {carId,-12}: roofY={roofY:F2}m -> fpv=({eyeX:F2}, {eyeY:F2}, {eyeZ:F2})");
                }

                PrefabUtility.UnloadPrefabContents(root);
            }
            return $"[FPV] Calibrated {calibrated} CarSpecSOs strictly below roof:\n{sb}";
        }

        private static string FixAll5ScenesTouchQualityGradeAndLods()
        {
            var sb = new StringBuilder();
            string[] scenes = {
                "Assets/_Project/Scenes/UttarakhandRoute.unity",
                "Assets/_Project/Scenes/JoshimathBugyalRoute.unity",
                "Assets/_Project/Scenes/DevprayagRoute.unity",
                "Assets/_Project/Scenes/HaldwaniNainital.unity",
                "Assets/_Project/Scenes/HillDrive.unity"
            };

            foreach (var sPath in scenes)
            {
                var scene = EditorSceneManager.OpenScene(sPath, OpenSceneMode.Single);
                bool dirty = false;

                // 1. Wire CarInputProvider touch controls & DriveHudController.inputProvider (fixes HaldwaniNainital & HillDrive!)
                var inp = Object.FindAnyObjectByType<CarInputProvider>(FindObjectsInactive.Include);
                var hud = Object.FindAnyObjectByType<DriveHudController>(FindObjectsInactive.Include);
                if (inp != null)
                {
                    var so = new SerializedObject(inp);
                    if (so.FindProperty("steeringWheel")?.objectReferenceValue == null)
                    {
                        var sw = Object.FindAnyObjectByType<TouchSteeringWheel>(FindObjectsInactive.Include);
                        if (sw != null)
                        {
                            so.FindProperty("steeringWheel").objectReferenceValue = sw;
                            so.FindProperty("steeringWheelGraphicRoot").objectReferenceValue = sw.gameObject;
                            if (sw.transform.parent != null)
                                so.FindProperty("steeringSideRoot").objectReferenceValue = sw.transform.parent.GetComponent<RectTransform>();
                            dirty = true;
                        }
                    }

                    foreach (var hb in Object.FindObjectsByType<HoldButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        string propName = hb.name switch
                        {
                            "GasButton" => "gasButton",
                            "BrakeButton" => "brakeButton",
                            "ReverseButton" => "reverseButton",
                            "HandbrakeButton" => "handbrakeButton",
                            "HornButton" => "hornButton",
                            "LeftSteerButton" => "steerLeftButton",
                            "RightSteerButton" => "steerRightButton",
                            _ => null
                        };
                        if (propName != null && so.FindProperty(propName)?.objectReferenceValue == null)
                        {
                            so.FindProperty(propName).objectReferenceValue = hb;
                            dirty = true;
                        }
                        if (hb.name == "GasButton" && hb.transform.parent != null && so.FindProperty("pedalsSideRoot")?.objectReferenceValue == null)
                        {
                            so.FindProperty("pedalsSideRoot").objectReferenceValue = hb.transform.parent.GetComponent<RectTransform>();
                            dirty = true;
                        }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                // 2. Wire DriveHudController.inputProvider & qualityButton across ALL 5 scenes
                if (hud != null)
                {
                    var hSo = new SerializedObject(hud);
                    if (inp != null && hSo.FindProperty("inputProvider")?.objectReferenceValue == null)
                    {
                        hSo.FindProperty("inputProvider").objectReferenceValue = inp;
                        dirty = true;
                    }
                    if (hSo.FindProperty("qualityButton")?.objectReferenceValue == null)
                    {
                        var drawer = hSo.FindProperty("settingsDrawerRoot")?.objectReferenceValue as GameObject;
                        if (drawer != null)
                        {
                            Button qualBtn = null;
                            foreach (var b in drawer.GetComponentsInChildren<Button>(true))
                            {
                                if (b.name.ToLowerInvariant().Contains("qual")) { qualBtn = b; break; }
                            }
                            if (qualBtn == null)
                            {
                                var wBtn = hSo.FindProperty("weatherButton")?.objectReferenceValue as Button;
                                if (wBtn != null && wBtn.transform.parent != null)
                                {
                                    var clone = Object.Instantiate(wBtn.gameObject, wBtn.transform.parent);
                                    clone.name = "QualityToggleButton";
                                    qualBtn = clone.GetComponent<Button>();
                                    var lbl = clone.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                                    if (lbl != null)
                                    {
                                        lbl.text = "QUALITY: BALANCED";
                                        hSo.FindProperty("qualityLabel").objectReferenceValue = lbl;
                                    }
                                }
                            }
                            if (qualBtn != null)
                            {
                                hSo.FindProperty("qualityButton").objectReferenceValue = qualBtn;
                                dirty = true;
                            }
                        }
                    }
                    hSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // 3. Smooth HaldwaniNainital extreme 58.6% spline grade spike safely
                if (scene.name == "HaldwaniNainital")
                {
                    var sc = Object.FindAnyObjectByType<SplineContainer>();
                    if (sc != null && sc.Spline != null && sc.Spline.Count > 2)
                    {
                        var spline = sc.Spline;
                        bool smoothed = false;
                        for (int pass = 0; pass < 4; pass++)
                        {
                            for (int i = 1; i < spline.Count; i++)
                            {
                                var prev = spline[i - 1];
                                var cur = spline[i];
                                float horiz = Vector2.Distance(new Vector2(prev.Position.x, prev.Position.z), new Vector2(cur.Position.x, cur.Position.z));
                                float dy = cur.Position.y - prev.Position.y;
                                float maxDy = Mathf.Max(2f, horiz * 0.22f);
                                if (Mathf.Abs(dy) > maxDy)
                                {
                                    cur.Position = new float3(cur.Position.x, prev.Position.y + Mathf.Sign(dy) * maxDy, cur.Position.z);
                                    spline.SetKnot(i, cur);
                                    smoothed = true;
                                }
                            }
                        }
                        if (smoothed)
                        {
                            dirty = true;
                            sb.AppendLine("  [GradeFixed] Smoothed HaldwaniNainital spline extreme slope to <= 22%");
                        }
                    }
                }

                // 4. Add safe static batching flags & LODGroup culling to decorative roadside props (0 LODs -> > 0 LODs)
                int lodsAdded = 0;
                int staticMarked = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    string rn = root.name.ToLowerInvariant();
                    if (rn.Contains("road") || rn.Contains("sign") || rn.Contains("prop") || rn.Contains("life"))
                    {
                        foreach (Transform ch in root.transform)
                        {
                            if (ch.GetComponent<LODGroup>() != null) continue;
                            if (ch.GetComponent<Rigidbody>() != null || ch.GetComponent<SplineContainer>() != null) continue;
                            string cn = ch.name.ToLowerInvariant();
                            if (cn.Contains("road") || cn.Contains("bridge") || cn.Contains("shoulder") || cn.Contains("curb") || cn.Contains("collider") || cn.Contains("water") || cn.Contains("river")) continue;

                            var mrs = ch.GetComponentsInChildren<MeshRenderer>(false);
                            if (mrs.Length == 0 || mrs.Length > 60) continue;

                            // Mark decorative props static for batching
                            foreach (var mr in mrs)
                            {
                                if (mr.GetComponent<Rigidbody>() == null && !mr.gameObject.isStatic)
                                {
                                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic);
                                    staticMarked++;
                                }
                            }

                            var lg = ch.gameObject.AddComponent<LODGroup>();
                            lg.SetLODs(new[] { new LOD(0.06f, mrs) });
                            lg.RecalculateBounds();
                            lodsAdded++;
                            dirty = true;
                        }
                    }
                }

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveOpenScenes();
                }
                sb.AppendLine($"  [Scene] {scene.name}: saved={dirty}, lodGroupsAdded={lodsAdded}, staticPropsMarked={staticMarked}");
            }

            return "[Scenes]\n" + sb;
        }
    }
}
