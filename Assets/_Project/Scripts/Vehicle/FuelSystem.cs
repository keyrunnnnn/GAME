using UnityEngine;

namespace HillDrive.Vehicle
{
    /// <summary>
    /// Simulates fuel consumption based on RPM and 4L load, notifying CarController when empty.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class FuelSystem : MonoBehaviour
    {
        [SerializeField] private float fullTankDurationSeconds = 1650f; // ~27 minutes continuous climb (Task 1.4)
        [SerializeField, Range(0f, 1f)] private float startingFuel = 1f;

        public float Fuel01 { get; private set; }
        public bool IsEmpty => Fuel01 <= 0.001f;

        private CarController _car;

        private void Awake()
        {
            _car = GetComponent<CarController>();
            if (_car != null && _car.Spec != null && _car.Spec.fullTankDurationSeconds > 0f)
            {
                fullTankDurationSeconds = _car.Spec.fullTankDurationSeconds;
            }
            Fuel01 = Mathf.Clamp01(startingFuel);
        }

        private void Update()
        {
            if (_car == null) return;

            if (Fuel01 > 0f)
            {
                float load = 0.15f + _car.NormalizedRpm * 0.85f;
                if (_car.IsLowRange) load *= 1.25f;
                float drain = (load / Mathf.Max(30f, fullTankDurationSeconds)) * Time.deltaTime;
                Fuel01 = Mathf.Max(0f, Fuel01 - drain);
            }

            _car.SetFuelEmpty(IsEmpty);
        }

        public void Refuel(float amount01)
        {
            Fuel01 = Mathf.Clamp01(Fuel01 + amount01);
            if (_car != null) _car.SetFuelEmpty(IsEmpty);
        }

        public void EnsureMinimumFuel(float min01 = 0.25f)
        {
            if (Fuel01 < min01) Refuel(min01 - Fuel01);
        }
    }
}
