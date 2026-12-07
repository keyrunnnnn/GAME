#if UNITY_EDITOR
using HillDrive.Audio;
using HillDrive.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HillDrive.Editor
{
    public static class Step04AudioSetup
    {
        private const string OutFolder = "Assets/Resources/AudioConfigs";

        [MenuItem("HillDrive/Audio/Generate 13 Vehicle Audio Configs & Wire Scenes")]
        public static void SetupAllAudio()
        {
            if (!AssetDatabase.IsValidFolder(OutFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "AudioConfigs");

            var engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine_Loop_Placeholder.wav");
            var ignClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine_Ignition_Start.wav");
            var skidClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Tire_Skid_Placeholder.wav");
            var dirtClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Dirt_Gravel_Placeholder.wav");
            var hornClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Horn_Pahadi.wav");
            var impactClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Impact_Thud.wav");

            // 13 distinct vehicle audio profiles
            CreateProfile("AltoCar", EngineCharacterType.SmallPetrol, 900f, 6500f, 0.85f, 2.25f, 0.65f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("GypsyCar", EngineCharacterType.SmallPetrol, 850f, 6200f, 0.82f, 2.15f, 0.72f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("JimnyCar", EngineCharacterType.SmallPetrol, 850f, 6200f, 0.80f, 2.10f, 0.70f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);

            CreateProfile("BoleroCar", EngineCharacterType.TurboDiesel, 750f, 4600f, 0.68f, 1.75f, 0.82f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("TharCar", EngineCharacterType.TurboDiesel, 780f, 4800f, 0.70f, 1.82f, 0.80f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("ScorpioNCar", EngineCharacterType.TurboDiesel, 760f, 4800f, 0.72f, 1.85f, 0.78f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("SafariCar", EngineCharacterType.TurboDiesel, 760f, 4800f, 0.71f, 1.84f, 0.78f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("FortunerCar", EngineCharacterType.TurboDiesel, 750f, 4700f, 0.69f, 1.80f, 0.82f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("HiluxCar", EngineCharacterType.TurboDiesel, 750f, 4700f, 0.68f, 1.78f, 0.82f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("DusterCar", EngineCharacterType.TurboDiesel, 800f, 5000f, 0.74f, 1.90f, 0.74f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);

            CreateProfile("G63Car", EngineCharacterType.HeavyV8, 700f, 6400f, 0.62f, 1.95f, 0.88f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("RaptorCar", EngineCharacterType.HeavyV8, 720f, 6200f, 0.64f, 1.92f, 0.86f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);
            CreateProfile("WranglerCar", EngineCharacterType.HeavyV8, 740f, 5800f, 0.66f, 1.88f, 0.84f, engineClip, ignClip, impactClip, skidClip, dirtClip, hornClip);

            // Wire HimalayanAmbienceController into all 5 gameplay scenes
            string[] scenes =
            {
                "Assets/_Project/Scenes/UttarakhandRoute.unity",
                "Assets/_Project/Scenes/JoshimathBugyalRoute.unity",
                "Assets/_Project/Scenes/DevprayagRoute.unity",
                "Assets/_Project/Scenes/HaldwaniNainital.unity",
                "Assets/_Project/Scenes/HillDrive.unity"
            };
            foreach (var sPath in scenes)
            {
                var sc = EditorSceneManager.OpenScene(sPath, OpenSceneMode.Single);
                if (Object.FindAnyObjectByType<HimalayanAmbienceController>() == null)
                {
                    var go = new GameObject("HimalayanAmbienceController");
                    go.AddComponent<HimalayanAmbienceController>();
                    EditorSceneManager.MarkSceneDirty(sc);
                    EditorSceneManager.SaveScene(sc);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step04] Generated 13 VehicleAudioConfigSO profiles and wired HimalayanAmbienceController across all 5 gameplay scenes!");
        }

        private static void CreateProfile(string carId, EngineCharacterType type, float idleRpm, float maxRpm,
            float minPitch, float maxPitch, float vol, AudioClip eng, AudioClip ign, AudioClip shift,
            AudioClip skid, AudioClip dirt, AudioClip horn)
        {
            string path = $"{OutFolder}/AudioConfig_{carId}.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<VehicleAudioConfigSO>(path);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<VehicleAudioConfigSO>();
                AssetDatabase.CreateAsset(cfg, path);
            }
            cfg.carId = carId;
            cfg.characterType = type;
            cfg.usesGenericPlaceholderClip = true;
            cfg.idleRpm = idleRpm;
            cfg.maxRpm = maxRpm;
            cfg.minPitch = minPitch;
            cfg.maxPitch = maxPitch;
            cfg.engineVolume = vol;
            cfg.idleOrLowClip = eng;
            cfg.ignitionClip = ign;
            cfg.gearShiftClip = shift;
            cfg.brakeSkidClip = skid;
            cfg.gravelDirtClip = dirt;
            cfg.hornClip = horn;
            EditorUtility.SetDirty(cfg);
        }
    }
}
#endif
