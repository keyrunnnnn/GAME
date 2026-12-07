#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Core
{
    /// <summary>
    /// Phase 0.7: Logs one [HD/Parity] line 2 seconds after vehicle spawn so Editor and Android APK
    /// physics/spec values can be diffed directly (adb logcat -s Unity | grep Parity).
    /// </summary>
    public class ParityProbe : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return new WaitForSeconds(2.0f);
            LogParitySnapshot();
        }

        public static void LogParitySnapshot()
        {
            CarController car = FindAnyObjectByType<CarController>();
            if (car == null) return;

            CarSpecSO spec = car.Spec;
            Rigidbody rb = car.Rb;
            WheelCollider fl = car.FrontLeft.collider;
            float wheelR = fl != null ? fl.radius : 0f;
            float suspDist = fl != null ? fl.suspensionDistance : 0f;
            float spring = fl != null ? fl.suspensionSpring.spring : 0f;
            float damper = fl != null ? fl.suspensionSpring.damper : 0f;
            float fwdStiff = fl != null ? fl.forwardFriction.stiffness : 0f;
            float sideStiff = fl != null ? fl.sidewaysFriction.stiffness : 0f;

            Debug.Log(
                $"[HD/Parity] car={car.name} spec={(spec != null ? spec.carId : "NULL")} " +
                $"mass={(rb != null ? rb.mass : 0f):F0} com={(rb != null ? rb.centerOfMass.ToString("F2") : "n/a")} " +
                $"wheelR={wheelR:F3} susp=({suspDist:F2},{spring:F0},{damper:F0}) " +
                $"stiff=({fwdStiff:F2},{sideStiff:F2}) quality={QualitySettings.GetQualityLevel()} " +
                $"fixedDt={Time.fixedDeltaTime:F3} maxDt={Time.maximumDeltaTime:F2} " +
                $"ignorePlayerTraffic={Physics.GetIgnoreLayerCollision(8, 9)}");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachIfGameplayScene()
        {
            if (FindAnyObjectByType<CarController>() != null && FindAnyObjectByType<ParityProbe>() == null)
            {
                var go = new GameObject("[ParityProbe]");
                go.AddComponent<ParityProbe>();
            }
        }
    }
}
#endif
