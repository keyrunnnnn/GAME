using System;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Gameplay
{
    public enum RoadHazardType
    {
        WaterStream,
        MudSlide
    }

    /// <summary>
    /// Mountain stream crossing or muddy landslide patch that temporarily reduces tire grip
    /// and notifies listeners (HUD hazard banner) + optional splash/mud particle effects.
    /// </summary>
    public class RoadHazardZone : MonoBehaviour
    {
        public static event Action<RoadHazardType> OnAnyHazardEntered;

        [SerializeField] private RoadHazardType hazardType = RoadHazardType.WaterStream;
        [SerializeField] private float gripMultiplier = 0.62f;
        [SerializeField] private ParticleSystem splashParticles;

        public RoadHazardType HazardType => hazardType;

        private void OnTriggerEnter(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car == null) return;
            car.SetGripAllWheels(GripSource.Hazard, gripMultiplier);
            if (splashParticles != null && !splashParticles.isPlaying) splashParticles.Play();
            OnAnyHazardEntered?.Invoke(hazardType);
        }

        private void OnTriggerExit(Collider other)
        {
            var car = other.GetComponentInParent<CarController>();
            if (car == null) return;
            car.SetGripAllWheels(GripSource.Hazard, 1f);
            if (splashParticles != null && splashParticles.isPlaying) splashParticles.Stop();
        }
    }
}
