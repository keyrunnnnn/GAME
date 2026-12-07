using System;
using System.Collections.Generic;
using HillDrive.Environment;
using UnityEngine;

namespace HillDrive.Vehicle
{
    public enum HimalayanSurface
    {
        Tarmac = 0,
        WetTarmac = 1,
        GravelSoil = 2,
        Mud = 3,
        Snow = 4,
        Ice = 5,
        RiverRocks = 6,
        SoftShoulder = 7
    }

    /// <summary>
    /// Stage A3: Advanced Tyre Pressure, Snow Chains, and Multi-Surface Friction System.
    /// - Variable front/rear tyre pressure (15–40 PSI) affecting contact patch & rolling resistance.
    /// - Attachable snow chains on drive wheels (boost on snow/ice/mud; speed penalty & vibration on dry tarmac).
    /// - Comprehensive surface friction table per surface x pressure x chains.
    /// - Real-time surface classification per wheel, modifying WheelCollider friction curves.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class TyreAndSurfaceSystem : MonoBehaviour
    {
        private const string FrontPsiPrefKey = "HillDrive_TyrePsiFront";
        private const string RearPsiPrefKey = "HillDrive_TyrePsiRear";
        private const string ChainsPrefKey = "HillDrive_ChainsEquipped";

        [Header("Vehicle & Component References")]
        [SerializeField] private CarController car;
        [SerializeField] private CarSpecSO spec;
        [SerializeField] private SurfaceDetector surfaceDetector;
        [SerializeField] private WeatherAndAtmosphereController weatherController;

        [Header("Tyre Pressure Settings (PSI)")]
        [SerializeField, Range(15f, 40f)] private float frontPressurePsi = 32f;
        [SerializeField, Range(15f, 40f)] private float rearPressurePsi = 32f;
        [SerializeField] private float optimalTarmacPsi = 34f;
        [SerializeField] private float optimalOffRoadPsi = 20f;

        [Header("Snow Chains")]
        [SerializeField] private bool chainsEquipped = false;
        [SerializeField] private GameObject chainVisualPrefab;
        private List<GameObject> _chainVisualInstances = new List<GameObject>();

        [Header("Live Surface & Grip Readouts")]
        [SerializeField] private HimalayanSurface[] wheelSurfaces = new HimalayanSurface[4];
        [SerializeField] private float[] wheelGripMultipliers = new float[4];
        [SerializeField] private float currentTarmacTopSpeedPenalty = 0f;

        public float FrontPressurePsi => frontPressurePsi;
        public float RearPressurePsi => rearPressurePsi;
        public float OptimalTarmacPsi => optimalTarmacPsi;
        public float OptimalOffRoadPsi => optimalOffRoadPsi;
        public bool ChainsEquipped => chainsEquipped;
        public HimalayanSurface[] WheelSurfaces => wheelSurfaces;
        public float CurrentTarmacTopSpeedPenalty => currentTarmacTopSpeedPenalty;

        private void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            if (spec == null && car != null) spec = car.Spec;
            if (surfaceDetector == null) surfaceDetector = GetComponent<SurfaceDetector>();
            if (weatherController == null) weatherController = FindAnyObjectByType<WeatherAndAtmosphereController>();

            // Load saved settings
            frontPressurePsi = Mathf.Clamp(PlayerPrefs.GetFloat(FrontPsiPrefKey, spec != null ? spec.defaultTyrePressureFrontPsi : 32f), 15f, 40f);
            rearPressurePsi = Mathf.Clamp(PlayerPrefs.GetFloat(RearPsiPrefKey, spec != null ? spec.defaultTyrePressureRearPsi : 32f), 15f, 40f);
            chainsEquipped = PlayerPrefs.GetInt(ChainsPrefKey, 0) == 1;

            for (int i = 0; i < wheelSurfaces.Length; i++)
            {
                wheelSurfaces[i] = HimalayanSurface.Tarmac;
                wheelGripMultipliers[i] = 1.0f;
            }

            UpdateChainsVisuals();
        }

        public void BindSpec(CarSpecSO newSpec)
        {
            spec = newSpec;
        }

        public void SetTyrePressure(float frontPsi, float rearPsi)
        {
            frontPressurePsi = Mathf.Clamp(frontPsi, 15f, 40f);
            rearPressurePsi = Mathf.Clamp(rearPsi, 15f, 40f);

            HillDrive.Core.GameSettings.TyrePsiFront = frontPressurePsi;
            HillDrive.Core.GameSettings.TyrePsiRear = rearPressurePsi;

            CarEvents.FireTyrePressureChanged(frontPressurePsi, rearPressurePsi);
        }

        public void SetChains(bool equipped)
        {
            // Only allow toggling chains when vehicle is stationary / parked
            if (car != null && car.SpeedKmh > 2.0f)
            {
                Debug.LogWarning("[TyreAndSurfaceSystem] Cannot toggle chains while vehicle is moving!");
                return;
            }

            chainsEquipped = equipped;
            HillDrive.Core.GameSettings.ChainsEquipped = chainsEquipped;

            UpdateChainsVisuals();
            CarEvents.FireChainsStateChanged(chainsEquipped);
        }

        public void ToggleChains()
        {
            SetChains(!chainsEquipped);
        }

        private void FixedUpdate()
        {
            if (car == null) return;

            UpdateWheelSurfacesAndFriction();
        }

        private void UpdateWheelSurfacesAndFriction()
        {
            var wheels = car.AllWheels;
            bool isRain = weatherController != null && weatherController.CurrentWeather == HimalayanWeatherPreset.MountainRain;
            bool isSnow = weatherController != null && weatherController.CurrentWeather == HimalayanWeatherPreset.AlpineSnow;

            bool onDryTarmacWithChains = false;

            for (int i = 0; i < 4; i++)
            {
                if (i >= wheels.Length || wheels[i].collider == null) continue;
                WheelCollider wc = wheels[i].collider;
                bool isFront = wheels[i].isFront;
                float currentPsi = isFront ? frontPressurePsi : rearPressurePsi;

                // 1. Detect ground surface
                HimalayanSurface detectedSurface = DetectWheelSurface(wc, i, isRain, isSnow);
                wheelSurfaces[i] = detectedSurface;

                // 2. Compute dynamic friction & drag from friction matrix
                EvaluateFriction(detectedSurface, currentPsi, chainsEquipped, isFront,
                    out float forwardStiffness, out float sidewaysStiffness, out float rollingResistanceDrag);
                EvaluateFriction(detectedSurface, 32f, false, isFront,
                    out float stdFwdStiffness, out float stdSideStiffness, out _);

                // 3. Push real surface base grip (unless SurfaceDetector already flagged SoftShoulder)
                //    and pure tyre modifier (PSI + chains) with 0.15 floor so loose-surface tuning works.
                float stdAvg = Mathf.Max(0.15f, (stdFwdStiffness + stdSideStiffness) * 0.5f);
                float curAvg = (forwardStiffness + sidewaysStiffness) * 0.5f;
                if (detectedSurface != HimalayanSurface.SoftShoulder)
                {
                    float surfaceMul = Mathf.Clamp(stdAvg / 1.50f, 0.15f, 1.05f);
                    car.SetGrip(i, GripSource.Surface, surfaceMul);
                }
                float tyreMul = Mathf.Clamp(curAvg / stdAvg, 0.15f, 1.45f);
                if (detectedSurface == HimalayanSurface.Ice && chainsEquipped)
                {
                    float surfMul = Mathf.Clamp(stdAvg / 1.50f, 0.15f, 1.05f);
                    if (surfMul > 0.01f) tyreMul = Mathf.Min(tyreMul, 0.85f / surfMul);
                }
                car.SetGrip(i, GripSource.Tyre, tyreMul);

                wheelGripMultipliers[i] = curAvg;

                // 4. Apply rolling resistance drag force
                if (wc.isGrounded && rollingResistanceDrag > 10f)
                {
                    car.Rb.AddForceAtPosition(-car.transform.forward * rollingResistanceDrag, wc.transform.position);
                }

                if (detectedSurface == HimalayanSurface.Tarmac && chainsEquipped)
                {
                    onDryTarmacWithChains = true;
                }
            }

            // Chains penalty on dry tarmac: cap top speed and add slight chassis vibration
            if (onDryTarmacWithChains)
            {
                currentTarmacTopSpeedPenalty = 0.22f; // ~22% top speed reduction
                car.ChainsSpeedPenalty = 0.78f;

                if (car.SpeedKmh > 18f)
                {
                    float vibration = Mathf.Sin(Time.time * 28f) * (car.SpeedKmh / 50f) * 120f;
                    car.Rb.AddForce(car.transform.up * vibration);
                }
            }
            else
            {
                currentTarmacTopSpeedPenalty = 0f;
                car.ChainsSpeedPenalty = 1.0f;
            }
        }

        private HimalayanSurface DetectWheelSurface(WheelCollider wc, int wheelIndex, bool isRain, bool isSnow)
        {
            // Check SurfaceDetector first
            if (surfaceDetector != null && wheelIndex < surfaceDetector.Wheels.Length)
            {
                var info = surfaceDetector.Wheels[wheelIndex];
                if (info.surface == WheelSurfaceType.SoftShoulder)
                {
                    return HimalayanSurface.SoftShoulder;
                }
            }

            if (wc.GetGroundHit(out WheelHit hit) && hit.collider != null)
            {
                string colName = hit.collider.name.ToLower();
                string matName = hit.collider.sharedMaterial != null ? hit.collider.sharedMaterial.name.ToLower() : "";

                if (colName.Contains("river") || colName.Contains("water") || colName.Contains("boulder") || colName.Contains("rock"))
                    return HimalayanSurface.RiverRocks;

                if (colName.Contains("mud") || colName.Contains("rut") || matName.Contains("mud"))
                    return HimalayanSurface.Mud;

                if (colName.Contains("ice") || matName.Contains("ice"))
                    return HimalayanSurface.Ice;

                if (colName.Contains("snow") || matName.Contains("snow") || isSnow)
                    return HimalayanSurface.Snow;

                if (colName.Contains("shoulder") || matName.Contains("shoulder") || hit.collider is TerrainCollider)
                    return HimalayanSurface.GravelSoil;

                if (isRain)
                    return HimalayanSurface.WetTarmac;
            }

            return isRain ? HimalayanSurface.WetTarmac : HimalayanSurface.Tarmac;
        }

        private static void EvaluateFriction(
            HimalayanSurface surface,
            float psi,
            bool chains,
            bool isFront,
            out float forwardStiffness,
            out float sidewaysStiffness,
            out float rollingDrag)
        {
            // Base stiffness per surface
            float baseForward = 1.45f;
            float baseSideways = 1.55f;
            rollingDrag = 45f;

            switch (surface)
            {
                case HimalayanSurface.Tarmac:
                    baseForward = 1.45f;
                    baseSideways = 1.55f;
                    rollingDrag = 35f;
                    break;

                case HimalayanSurface.WetTarmac:
                    baseForward = 1.10f;
                    baseSideways = 1.18f;
                    rollingDrag = 50f;
                    break;

                case HimalayanSurface.GravelSoil:
                    baseForward = 0.85f;
                    baseSideways = 0.90f;
                    rollingDrag = 120f;
                    break;

                case HimalayanSurface.SoftShoulder:
                    baseForward = 0.55f;
                    baseSideways = 0.60f;
                    rollingDrag = 280f;
                    break;

                case HimalayanSurface.Mud:
                    baseForward = 0.45f;
                    baseSideways = 0.48f;
                    rollingDrag = 340f;
                    break;

                case HimalayanSurface.RiverRocks:
                    baseForward = 0.68f;
                    baseSideways = 0.72f;
                    rollingDrag = 220f;
                    break;

                case HimalayanSurface.Snow:
                    baseForward = 0.38f;
                    baseSideways = 0.42f;
                    rollingDrag = 180f;
                    break;

                case HimalayanSurface.Ice:
                    baseForward = 0.18f;
                    baseSideways = 0.20f;
                    rollingDrag = 25f;
                    break;
            }

            // Tyre pressure effect:
            // Low PSI (15-22): Expands contact patch.
            // On loose terrain (Mud, Gravel, Snow, Rocks): increases grip up to +25%, increases drag.
            // On Tarmac: slightly reduces max speed and increases rolling resistance.
            // High PSI (34-40): Minimizes drag on Tarmac, but skitters on loose terrain (-20% grip).
            float psiFactor = Mathf.InverseLerp(15f, 40f, psi); // 0 (low) to 1 (high)

            bool isLooseSurface = surface == HimalayanSurface.Mud || surface == HimalayanSurface.Snow
                                || surface == HimalayanSurface.RiverRocks || surface == HimalayanSurface.GravelSoil
                                || surface == HimalayanSurface.SoftShoulder;

            if (isLooseSurface)
            {
                // Low PSI gives grip boost (+25% at 15 PSI, -15% at 40 PSI)
                float gripMod = Mathf.Lerp(1.25f, 0.85f, psiFactor);
                baseForward *= gripMod;
                baseSideways *= gripMod;
                rollingDrag *= Mathf.Lerp(1.4f, 0.9f, psiFactor);
            }
            else
            {
                // On Tarmac: High PSI is efficient, Low PSI has extra drag
                rollingDrag *= Mathf.Lerp(1.35f, 0.85f, psiFactor);
            }

            // Snow Chains effect:
            // Big boost on snow (+75%), ice (+85%), mud (+35%)
            // On dry tarmac: added rolling drag, rough ride
            if (chains)
            {
                if (surface == HimalayanSurface.Snow)
                {
                    baseForward *= 1.75f;
                    baseSideways *= 1.65f;
                }
                else if (surface == HimalayanSurface.Ice)
                {
                    baseForward *= 1.85f;
                    baseSideways *= 1.80f;
                }
                else if (surface == HimalayanSurface.Mud)
                {
                    baseForward *= 1.35f;
                    baseSideways *= 1.30f;
                }
                else if (surface == HimalayanSurface.Tarmac)
                {
                    rollingDrag += 160f;
                    baseForward *= 0.90f; // slightly harsher contact
                }
            }

            if (!isFront)
            {
                baseSideways *= 0.96f; // slightly loose rear for realistic rotation
            }

            forwardStiffness = baseForward;
            sidewaysStiffness = baseSideways;
        }

        private void UpdateChainsVisuals()
        {
            if (chainsEquipped)
            {
                if (_chainVisualInstances.Count == 0)
                {
                    SpawnChainsVisuals();
                }
                else
                {
                    foreach (var go in _chainVisualInstances)
                    {
                        if (go != null) go.SetActive(true);
                    }
                }
            }
            else
            {
                foreach (var go in _chainVisualInstances)
                {
                    if (go != null) go.SetActive(false);
                }
            }
        }

        private void SpawnChainsVisuals()
        {
            _chainVisualInstances.Clear();
            var wheels = car != null ? car.AllWheels : null;
            if (wheels == null) return;

            foreach (var w in wheels)
            {
                if (w.visualTransform == null) continue;

                var chainGo = new GameObject("SnowChainsVisual");
                chainGo.transform.SetParent(w.visualTransform, false);
                chainGo.transform.localPosition = Vector3.zero;
                chainGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                var filter = chainGo.AddComponent<MeshFilter>();
                var renderer = chainGo.AddComponent<MeshRenderer>();
                filter.sharedMesh = ProceduralChainRingMesh();

                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.name = "SnowChain_Mat";
                mat.color = new Color(0.72f, 0.74f, 0.78f);
                mat.SetFloat("_Metallic", 0.85f);
                mat.SetFloat("_Smoothness", 0.65f);
                renderer.sharedMaterial = mat;

                _chainVisualInstances.Add(chainGo);
            }
        }

        private static Mesh ProceduralChainRingMesh()
        {
            var m = new Mesh { name = "ProceduralChainRing" };
            int segments = 16;
            float radius = 0.43f;
            float ringThickness = 0.025f;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float x = Mathf.Cos(angle);
                float y = Mathf.Sin(angle);

                verts.Add(new Vector3(x * (radius - ringThickness), y * (radius - ringThickness), 0f));
                verts.Add(new Vector3(x * (radius + ringThickness), y * (radius + ringThickness), 0f));
                verts.Add(new Vector3(x * (radius - ringThickness), y * (radius - ringThickness), 0.18f));
                verts.Add(new Vector3(x * (radius + ringThickness), y * (radius + ringThickness), 0.18f));

                int idx = i * 4;
                int nextIdx = ((i + 1) % segments) * 4;

                // Front quad
                tris.Add(idx); tris.Add(idx + 1); tris.Add(nextIdx + 1);
                tris.Add(idx); tris.Add(nextIdx + 1); tris.Add(nextIdx);

                // Tread wrap quad
                tris.Add(idx + 1); tris.Add(idx + 3); tris.Add(nextIdx + 3);
                tris.Add(idx + 1); tris.Add(nextIdx + 3); tris.Add(nextIdx + 1);
            }

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
