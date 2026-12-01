using System;
using System.Collections;
using HillDrive.Core;
using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Stage A2: Hill-Start Assist and Physical Wheel Chock (Pathar) System.
    /// - Hill-start assist holds brake for ~1.5s after releasing pedal on steep slopes.
    /// - Wheel chock spawns a physical stone wedge behind downhill wheels to block rollback.
    /// - Shows small UI prompt when stopped on steep mountain gradients.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class HillStartAndChockSystem : MonoBehaviour
    {
        private const string HillStartPrefKey = "HillDrive_HillStartAssist";

        [Header("Vehicle References")]
        [SerializeField] private CarController car;
        [SerializeField] private CarSpecSO spec;

        [Header("Hill-Start Assist Configuration")]
        [SerializeField] private bool hillStartEnabled = true;
        [SerializeField, Tooltip("Hold duration after releasing brake pedal on incline (seconds).")]
        private float holdDuration = 1.5f;
        [SerializeField, Tooltip("Minimum slope angle (degrees) to trigger hill-start assist.")]
        private float minSlopeAngle = 5.0f;
        [SerializeField, Tooltip("Brake torque applied during assist hold (Nm).")]
        private float assistBrakeTorque = 3400f;

        [Header("Wheel Chock (Pathar) Configuration")]
        [SerializeField, Tooltip("Prefab for stone wedge / pathar placed behind wheels.")]
        private GameObject chockPrefab;
        [SerializeField, Tooltip("Slope angle required to prompt the player to place chock when stopped.")]
        private float slopePromptAngle = 6.5f;

        [Header("Live State")]
        [SerializeField] private bool isHoldingHillStart;
        [SerializeField] private float currentHoldTimer;
        [SerializeField] private bool isChockPlaced;
        [SerializeField] private bool isChockPromptActive;

        public bool HillStartEnabled
        {
            get => hillStartEnabled;
            set
            {
                hillStartEnabled = value;
                HillDrive.Core.GameSettings.HillStartAssist = value;
                CarEvents.FireHillStartAssistChanged(value);
            }
        }

        public bool IsHoldingHillStart => isHoldingHillStart;
        public bool IsChockPlaced => isChockPlaced;
        public bool IsChockPromptActive => isChockPromptActive;
        public float HoldDuration => holdDuration;

        private GameObject _activeChockInstance;
        private bool _wasBraking;

        private void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            if (spec == null && car != null) spec = car.Spec;

            if (PlayerPrefs.HasKey(HillStartPrefKey))
            {
                hillStartEnabled = PlayerPrefs.GetInt(HillStartPrefKey, 1) == 1;
            }

            if (spec != null)
            {
                holdDuration = spec.hillStartHoldDuration;
                minSlopeAngle = spec.hillStartMinSlope;
            }
        }

        public void BindSpec(CarSpecSO newSpec)
        {
            spec = newSpec;
            if (spec != null)
            {
                holdDuration = spec.hillStartHoldDuration;
                minSlopeAngle = spec.hillStartMinSlope;
            }
        }

        private void FixedUpdate()
        {
            if (car == null) return;

            UpdateHillStartAssist();
            UpdateSlopeChockPrompt();

            if (isChockPlaced && car.ThrottleNormalized > 0.35f)
            {
                RemoveChock();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                Debug.Log("[HD/Stuck] Auto-removed wheel chock on throttle.");
#endif
            }
        }

        private void UpdateHillStartAssist()
        {
            if (!hillStartEnabled)
            {
                isHoldingHillStart = false;
                car.HillStartBrakeTorque = 0f;
                return;
            }

            float slopeAbs = Mathf.Abs(car.PitchAngle);
            bool onSlope = slopeAbs >= minSlopeAngle && car.IsGrounded;
            bool isBraking = car.BrakeNormalized > 0.15f;
            float speedMs = car.Rb.linearVelocity.magnitude;

            // Trigger assist when releasing brake while stopped on an incline
            if (onSlope && _wasBraking && !isBraking && speedMs < 1.2f)
            {
                isHoldingHillStart = true;
                currentHoldTimer = holdDuration;
            }

            _wasBraking = isBraking;

            // Maintain hold until duration expires or driver applies significant throttle
            if (isHoldingHillStart)
            {
                if (car.ThrottleNormalized > 0.15f || currentHoldTimer <= 0f)
                {
                    isHoldingHillStart = false;
                    car.HillStartBrakeTorque = 0f;
                    CarEvents.FireHillStartAssistChanged(false);
                }
                else
                {
                    currentHoldTimer -= Time.fixedDeltaTime;
                    car.HillStartBrakeTorque = assistBrakeTorque;
                    CarEvents.FireHillStartAssistChanged(true);
                }
            }
            else
            {
                car.HillStartBrakeTorque = 0f;
            }
        }

        private void UpdateSlopeChockPrompt()
        {
            float slopeAbs = Mathf.Abs(car.PitchAngle);
            float speedMs = car.Rb.linearVelocity.magnitude;
            bool shouldPrompt = !isChockPlaced && slopeAbs >= slopePromptAngle && speedMs < 0.4f && car.IsGrounded;

            if (shouldPrompt != isChockPromptActive)
            {
                isChockPromptActive = shouldPrompt;
                CarEvents.FireChockPromptChanged(isChockPromptActive);
            }
        }

        public void ToggleChock()
        {
            if (isChockPlaced) RemoveChock();
            else PlaceChock();
        }

        public void PlaceChock()
        {
            if (isChockPlaced || car == null) return;

            // Determine downhill direction
            Vector3 downhillDir = (car.PitchAngle >= 0f) ? -car.transform.forward : car.transform.forward;
            downhillDir.y = 0f;
            downhillDir.Normalize();

            // Place behind downhill rear wheels
            Vector3 rearPos = (car.RearLeft.collider != null && car.RearRight.collider != null)
                ? (car.RearLeft.collider.transform.position + car.RearRight.collider.transform.position) * 0.5f
                : car.transform.position - car.transform.forward * 1.5f;

            Vector3 spawnPos = rearPos + downhillDir * 0.55f;
            if (Physics.Raycast(spawnPos + Vector3.up * 1f, Vector3.down, out RaycastHit hit, 2.5f))
            {
                spawnPos = hit.point + Vector3.up * 0.12f;
            }

            if (_activeChockInstance != null) Destroy(_activeChockInstance);

            if (chockPrefab != null)
            {
                _activeChockInstance = Instantiate(chockPrefab, spawnPos, Quaternion.LookRotation(downhillDir, Vector3.up));
            }
            else
            {
                _activeChockInstance = CreateDefaultProceduralChock(spawnPos, Quaternion.LookRotation(downhillDir, Vector3.up));
            }

            StartCoroutine(AnimateChockPlacement(_activeChockInstance.transform));
            isChockPlaced = true;
            isChockPromptActive = false;
            CarEvents.FireChockPlaced(spawnPos);
            CarEvents.FireChockPromptChanged(false);
        }

        public void RemoveChock()
        {
            if (!isChockPlaced) return;

            if (_activeChockInstance != null)
            {
                StartCoroutine(AnimateChockRemoval(_activeChockInstance));
                _activeChockInstance = null;
            }

            isChockPlaced = false;
            CarEvents.FireChockRemoved();
        }

        private IEnumerator AnimateChockPlacement(Transform chockT)
        {
            Vector3 targetScale = Vector3.one;
            chockT.localScale = Vector3.zero;
            float elapsed = 0f;
            float duration = 0.22f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                chockT.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, Mathf.Sin(t * Mathf.PI * 0.5f));
                yield return null;
            }
            chockT.localScale = targetScale;
        }

        private IEnumerator AnimateChockRemoval(GameObject chockGo)
        {
            if (chockGo == null) yield break;
            Transform chockT = chockGo.transform;
            Vector3 startScale = chockT.localScale;
            float elapsed = 0f;
            float duration = 0.15f;

            while (elapsed < duration && chockGo != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                chockT.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
                yield return null;
            }

            if (chockGo != null) Destroy(chockGo);
        }

        private GameObject CreateDefaultProceduralChock(Vector3 pos, Quaternion rot)
        {
            var chock = new GameObject("WheelChock_Stone");
            chock.transform.SetPositionAndRotation(pos, rot);

            // Visual stone wedge
            var meshFilter = chock.AddComponent<MeshFilter>();
            var meshRenderer = chock.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = ProceduralWedgeMesh();

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = "ChockStone_Mat";
            mat.color = new Color(0.42f, 0.40f, 0.38f);
            mat.SetFloat("_Smoothness", 0.1f);
            meshRenderer.sharedMaterial = mat;

            // Physical collider
            var col = chock.AddComponent<BoxCollider>();
            col.size = new Vector3(0.55f, 0.32f, 0.40f);
            col.center = new Vector3(0f, 0.16f, 0f);

            var rb = chock.AddComponent<Rigidbody>();
            rb.isKinematic = true; // Static barrier that physically halts rolling wheels

            return chock;
        }

        private static Mesh ProceduralWedgeMesh()
        {
            var m = new Mesh { name = "ProceduralWedge" };
            float w = 0.25f, h = 0.28f, l = 0.38f;

            // Triangular prism wedge
            Vector3[] verts =
            {
                // Bottom quad
                new Vector3(-w, 0, -l * 0.5f), new Vector3(w, 0, -l * 0.5f),
                new Vector3(w, 0, l * 0.5f), new Vector3(-w, 0, l * 0.5f),
                // Top ridge (inclined ramp towards tire)
                new Vector3(-w, h, -l * 0.5f), new Vector3(w, h, -l * 0.5f)
            };

            int[] tris =
            {
                // Bottom
                0, 2, 1, 0, 3, 2,
                // Ramp
                3, 5, 2, 3, 4, 5,
                // Back vertical
                0, 1, 5, 0, 5, 4,
                // Left side
                0, 4, 3,
                // Right side
                1, 2, 5
            };

            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
