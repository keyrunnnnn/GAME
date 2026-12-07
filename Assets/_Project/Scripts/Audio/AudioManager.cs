using System;
using UnityEngine;

namespace HillDrive.Audio
{
    /// <summary>
    /// Centralized AudioManager handling Master, Engine, SFX, Environment, and Music volumes
    /// with PlayerPrefs persistence and clean scene-transition support.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MasterKey = "HillDrive_Vol_Master";
        private const string EngineKey = "HillDrive_Vol_Engine";
        private const string SfxKey = "HillDrive_Vol_SFX";
        private const string EnvKey = "HillDrive_Vol_Env";
        private const string MusicKey = "HillDrive_Vol_Music";

        public static AudioManager Instance { get; private set; }

        public float MasterVolume { get; private set; } = 1f;
        public float EngineVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;
        public float EnvironmentVolume { get; private set; } = 1f;
        public float MusicVolume { get; private set; } = 0.7f;

        public event Action OnVolumesChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null) return;
            var go = new GameObject("[AudioManager]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            LoadVolumes();
        }

        public void LoadVolumes()
        {
            MasterVolume = PlayerPrefs.GetFloat(MasterKey, 1f);
            EngineVolume = PlayerPrefs.GetFloat(EngineKey, 1f);
            SfxVolume = PlayerPrefs.GetFloat(SfxKey, 1f);
            EnvironmentVolume = PlayerPrefs.GetFloat(EnvKey, 1f);
            MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.7f);
            AudioListener.volume = MasterVolume;
            OnVolumesChanged?.Invoke();
        }

        public void SetVolumes(float master, float engine, float sfx, float env, float music)
        {
            MasterVolume = Mathf.Clamp01(master);
            EngineVolume = Mathf.Clamp01(engine);
            SfxVolume = Mathf.Clamp01(sfx);
            EnvironmentVolume = Mathf.Clamp01(env);
            MusicVolume = Mathf.Clamp01(music);

            PlayerPrefs.SetFloat(MasterKey, MasterVolume);
            PlayerPrefs.SetFloat(EngineKey, EngineVolume);
            PlayerPrefs.SetFloat(SfxKey, SfxVolume);
            PlayerPrefs.SetFloat(EnvKey, EnvironmentVolume);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            PlayerPrefs.Save();

            AudioListener.volume = MasterVolume;
            OnVolumesChanged?.Invoke();
        }

        public float EffectiveEngineVolume => MasterVolume * EngineVolume;
        public float EffectiveSfxVolume => MasterVolume * SfxVolume;
        public float EffectiveEnvironmentVolume => MasterVolume * EnvironmentVolume;
        public float EffectiveMusicVolume => MasterVolume * MusicVolume;
    }
}
