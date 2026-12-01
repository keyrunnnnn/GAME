using UnityEngine;

namespace HillDrive.Environment
{
    /// <summary>
    /// Phase 6: Himalayan Stream & River Crossing Volume.
    /// Defines a localized flowing water zone across the road where vehicles can ford the stream.
    /// Provides surface height, flow vector, hydrodynamic forces, splash particles, and audio.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WaterCrossingVolume : MonoBehaviour
    {
        [Header("Water Surface & Elevation")]
        [Tooltip("World Y elevation of the water plane surface.")]
        [SerializeField] private float waterSurfaceY = 225.25f;

        [Tooltip("Safe maximum wading depth in meters before engine intake floods (~0.60m).")]
        [SerializeField] private float maxSafeWadeDepth = 0.60f;

        [Header("River Flow & Hydrodynamics")]
        [Tooltip("World space direction vector of river flow across the road (down towards the valley).")]
        [SerializeField] private Vector3 flowDirection = new Vector3(-0.76f, 0f, -0.65f);

        [Tooltip("River flow velocity in m/s.")]
        [SerializeField] private float flowSpeed = 2.2f;

        [Tooltip("Downstream push force applied to submerged vehicle body (Newtons).")]
        [SerializeField] private float flowPushForce = 2200f;

        [Tooltip("Hydrodynamic drag force per submerged wheel per m/s velocity.")]
        [SerializeField] private float waterDragCoefficient = 480f;

        [Tooltip("Tire grip multiplier on wet slippery riverbed boulders & stones.")]
        [Range(0.2f, 0.9f)]
        [SerializeField] private float wetGripMultiplier = 0.48f;

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource wadingAudioSource;
        [SerializeField] private AudioClip splashClip;
        [SerializeField] private AudioClip wadingLoopClip;
        [SerializeField] private AudioClip engineStallClip;
        [SerializeField] private GameObject splashParticlePrefab;

        private BoxCollider _boxCollider;

        // Public Properties
        public float WaterSurfaceY => waterSurfaceY;
        public float MaxSafeWadeDepth => maxSafeWadeDepth;
        public Vector3 FlowDirection => flowDirection.normalized;
        public float FlowSpeed => flowSpeed;
        public float FlowPushForce => flowPushForce;
        public float WaterDragCoefficient => waterDragCoefficient;
        public float WetGripMultiplier => wetGripMultiplier;
        public AudioClip SplashClip => splashClip;
        public AudioClip WadingLoopClip => wadingLoopClip;
        public AudioClip EngineStallClip => engineStallClip;
        public GameObject SplashParticlePrefab => splashParticlePrefab;

        private void Awake()
        {
            _boxCollider = GetComponent<BoxCollider>();
            _boxCollider.isTrigger = true;

            if (wadingAudioSource == null)
            {
                wadingAudioSource = gameObject.AddComponent<AudioSource>();
                wadingAudioSource.spatialBlend = 0.85f;
                wadingAudioSource.minDistance = 6f;
                wadingAudioSource.maxDistance = 60f;
                wadingAudioSource.loop = true;
                wadingAudioSource.playOnAwake = false;
                wadingAudioSource.volume = 0.65f;
            }

            if (wadingLoopClip != null && wadingAudioSource != null)
            {
                wadingAudioSource.clip = wadingLoopClip;
            }
        }

        public void SetWaterSurfaceY(float y)
        {
            waterSurfaceY = y;
        }

        public void SetAudioAndParticles(AudioClip splash, AudioClip loop, AudioClip stall, GameObject particles)
        {
            splashClip = splash;
            wadingLoopClip = loop;
            engineStallClip = stall;
            splashParticlePrefab = particles;
            if (wadingAudioSource != null && loop != null)
            {
                wadingAudioSource.clip = loop;
            }
        }

        public void PlayWadingSound(bool play)
        {
            if (wadingAudioSource == null) return;
            if (play && !wadingAudioSource.isPlaying)
            {
                wadingAudioSource.Play();
            }
            else if (!play && wadingAudioSource.isPlaying)
            {
                wadingAudioSource.Stop();
            }
        }

        public void SetWadingVolume(float vol)
        {
            if (wadingAudioSource != null)
            {
                wadingAudioSource.volume = Mathf.Clamp01(vol) * 0.75f;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.1f, 0.6f, 0.9f, 0.35f);
            var col = GetComponent<BoxCollider>();
            if (col != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(col.center, col.size);
                Gizmos.matrix = Matrix4x4.identity;
            }

            Gizmos.color = Color.cyan;
            Vector3 center = transform.position;
            center.y = waterSurfaceY;
            Gizmos.DrawRay(center, FlowDirection * 6f);
        }
#endif
    }
}
