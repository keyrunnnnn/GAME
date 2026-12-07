using System;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.CameraSystem
{
    /// <summary>
    /// Coordinates modular ICarCameraRig implementations (Chase, Hood, Cockpit/FPV) on the main camera.
    /// </summary>
    public class CameraManager : MonoBehaviour
    {
        [Serializable]
        public struct CameraModeEntry
        {
            public string displayName;
            public MonoBehaviour rigBehaviour;
        }

        [SerializeField] private CarController targetCar;
        [SerializeField] private CameraModeEntry[] modes;
        [SerializeField] private int activeIndex;

        public string CurrentModeName =>
            modes != null && modes.Length > 0 && activeIndex >= 0 && activeIndex < modes.Length
                ? modes[activeIndex].displayName
                : "CHASE";

        private const string CameraPrefKey = "HillDrive_CameraMode";
        private ICarCameraRig _activeRig;

        private void Awake()
        {
            if (modes != null && modes.Length > 0)
            {
                activeIndex = Mathf.Clamp(PlayerPrefs.GetInt(CameraPrefKey, activeIndex), 0, modes.Length - 1);
            }
            ApplyActiveMode();
        }

        public void BindTarget(CarController car)
        {
            targetCar = car;
            if (modes != null)
            {
                for (int i = 0; i < modes.Length; i++)
                {
                    if (modes[i].rigBehaviour is ICarCameraRig rig)
                        rig.SetTarget(car);
                }
            }
            ApplyActiveMode();
        }

        private void LateUpdate()
        {
            _activeRig?.TickCamera(Time.deltaTime);
        }

        public void CycleCamera()
        {
            if (modes == null || modes.Length == 0) return;
            activeIndex = (activeIndex + 1) % modes.Length;
            PlayerPrefs.SetInt(CameraPrefKey, activeIndex);
            ApplyActiveMode();
        }

        public void SetModeIndex(int index)
        {
            if (modes == null || modes.Length == 0) return;
            activeIndex = Mathf.Clamp(index, 0, modes.Length - 1);
            PlayerPrefs.SetInt(CameraPrefKey, activeIndex);
            ApplyActiveMode();
        }

        private void ApplyActiveMode()
        {
            if (modes == null || modes.Length == 0) return;

            for (int i = 0; i < modes.Length; i++)
            {
                MonoBehaviour mb = modes[i].rigBehaviour;
                if (mb == null) continue;

                // Disable MonoBehaviour LateUpdate so only CameraManager ticks the active rig cleanly
                mb.enabled = false;
                if (i == activeIndex && mb is ICarCameraRig rig)
                {
                    _activeRig = rig;
                    if (targetCar != null) _activeRig.SetTarget(targetCar);
                }
            }
        }
    }
}
