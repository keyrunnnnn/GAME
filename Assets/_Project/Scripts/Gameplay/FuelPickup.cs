using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Gameplay
{
    /// <summary>
    /// Collectible roadside diesel jerrycan that tops up the Thar's fuel tank.
    /// </summary>
    public class FuelPickup : MonoBehaviour
    {
        [SerializeField] private float refillAmount01 = 0.35f;
        [SerializeField] private float respawnSeconds = 20f;
        [SerializeField] private float spinSpeed = 75f;

        private Collider _col;
        private Renderer[] _renderers;
        private float _respawnTimer;
        private bool _collected;

        private void Awake()
        {
            _col = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        private void Update()
        {
            if (!_collected)
            {
                transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
                return;
            }

            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                SetVisible(true);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            var fuel = other.GetComponentInParent<FuelSystem>();
            if (fuel == null) return;

            fuel.Refuel(refillAmount01);
            _respawnTimer = respawnSeconds;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            _collected = !visible;
            if (_col != null) _col.enabled = visible;
            foreach (var r in _renderers)
            {
                if (r != null) r.enabled = visible;
            }
        }
    }
}
