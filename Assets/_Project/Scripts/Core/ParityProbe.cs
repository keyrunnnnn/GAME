#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using HillDrive.Environment;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Task 0.7: Logs a single [HD/Parity] snapshot 2s after gameplay start so Editor vs Device
    /// physics, spec, quality, layer, and raycast parity can be diffed in one line.
    /// </summary>
    public class ParityProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachIfGameplay()
        {
            var car = FindAnyObjectByType<CarController>();
            if (car == null) return;
            if (car.GetComponent<ParityProbe>() == null)
                car.gameObject.AddComponent<ParityProbe>();
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(2.0f);
            LogParitySnapshot();
        }

        public static void LogParitySnapshot()
        {
            var car = FindAnyObjectByType<CarController>();
            if (car == null)
            {
                Debug.LogWarning("[HD/Parity] No CarController in scene.");
                return;
            }

            var rb = car.GetComponent<Rigidbody>();
            var spec = car.Spec;
            var wheels = car.AllWheels;
            float wheelR = (wheels != null && wheels.Length > 0 && wheels[0].collider != null)
                ? wheels[0].collider.radius
                : 0f;
            float suspDist = (wheels != null && wheels.Length > 0 && wheels[0].collider != null)
                ? wheels[0].collider.suspensionDistance
                : 0f;
            var spring = (wheels != null && wheels.Length > 0 && wheels[0].collider != null)
                ? wheels[0].collider.suspensionSpring
                : default;

            var q = FindAnyObjectByType<QualityPresetController>();
            int qualityIdx = q != null ? (int)q.CurrentPreset : GameSettings.QualityPreset;

            string gearsStr = spec != null && spec.gearRatios != null
                ? string.Join(",", spec.gearRatios)
                : "none";

            bool rayHit = Physics.Raycast(car.transform.position + Vector3.up, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore);
            string hitLayer = rayHit ? LayerMask.LayerToName(hit.collider.gameObject.layer) : "miss";

            int fps = Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.unscaledDeltaTime));

            Debug.Log(
                $"[HD/Parity] car={car.name} spec={(spec != null ? "OK" : "MISSING")} " +
                $"mass={(rb != null ? rb.mass : 0f):F0} com={(rb != null ? rb.centerOfMass : Vector3.zero)} " +
                $"wheelR={wheelR:F3} susp=(dist {suspDist:F2}, spring {spring.spring:F0}, damper {spring.damper:F0}) " +
                $"fwdStiff={car.ForwardGripStiffness:F2} sideStiff={car.SidewaysGripStiffness:F2} " +
                $"gears=[{gearsStr}] maxBrake={(spec != null ? spec.maxBrakeTorque : 0f):F0} " +
                $"tank={(spec != null ? spec.fuelTankCapacityLiters : 0f):F0} " +
                $"thermal=(fadeStart {(spec != null ? spec.brakeWarmThresholdC : 0f):F0}, engWarn {(spec != null ? spec.engineWarningTempC : 0f):F0}, shutdown {(spec != null ? spec.engineShutdownTempC : 0f):F0}) " +
                $"quality={qualityIdx} fps={fps} fixedDt={Time.fixedDeltaTime:F3} maxDt={Time.maximumDeltaTime:F2} " +
                $"surfaceRaycast={(rayHit ? $"hit({hitLayer})" : "miss")}");
        }
    }
}
#endif
