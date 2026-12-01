using HillDrive.CameraSystem;
using HillDrive.Environment;
using HillDrive.InputSystem;
using HillDrive.UI;
using HillDrive.Vehicle;
using UnityEngine;

namespace HillDrive.Gameplay
{
    /// <summary>
    /// Ensures mobile runtime runs unlocked at 60 FPS with screen stay-awake enabled,
    /// and swaps in the player's selected garage vehicle prefab from Resources before Start().
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class PlayerVehicleSpawner : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureMobileRuntime()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public static bool HasInitialSpawn { get; private set; }
        public static Vector3 InitialSpawnPosition { get; private set; }
        public static Quaternion InitialSpawnRotation { get; private set; }

        private void Awake()
        {
            int idx = VehicleCatalog.GetSavedIndex();
            CarController existingCar = null;
            foreach (var c in FindObjectsByType<CarController>())
            {
                if (c.CompareTag("Player") || !c.name.StartsWith("AI_"))
                {
                    existingCar = c;
                    break;
                }
            }

            Vector3 spawnPos = existingCar != null ? existingCar.transform.position : new Vector3(277f, 165f, 323f);
            Quaternion spawnRot = existingCar != null ? existingCar.transform.rotation : Quaternion.identity;

            InitialSpawnPosition = spawnPos;
            InitialSpawnRotation = spawnRot;
            HasInitialSpawn = true;

            if (idx == 0 && existingCar != null)
            {
                existingCar.tag = "Player";
                BindAllSystems(existingCar);
                ConfigureCarComponents(existingCar, "TharCar");
                return;
            }

            var spec = VehicleCatalog.Vehicles[idx];
            GameObject prefab = Resources.Load<GameObject>(spec.ResourcePath);
            if (prefab == null) return;

            if (existingCar != null)
            {
                Destroy(existingCar.gameObject);
            }

            GameObject spawnedGo = Instantiate(prefab, spawnPos, spawnRot);
            spawnedGo.name = spec.Id;
            spawnedGo.tag = "Player";
            CarController newCar = spawnedGo.GetComponent<CarController>();
            if (newCar == null) return;

            BindAllSystems(newCar);
            ConfigureCarComponents(newCar, spec.Id);
        }

        private void BindAllSystems(CarController car)
        {
            if (car == null) return;

            var camMgr = FindAnyObjectByType<CameraManager>();
            if (camMgr != null) camMgr.BindTarget(car);

            var inputProv = FindAnyObjectByType<CarInputProvider>();
            if (inputProv != null) inputProv.BindTarget(car);

            var hud = FindAnyObjectByType<DriveHudController>();
            if (hud != null) hud.BindTarget(car);

            var progress = FindAnyObjectByType<RouteProgressManager>();
            if (progress != null) progress.BindCar(car);

            var weather = FindAnyObjectByType<WeatherAndAtmosphereController>();
            if (weather != null) weather.BindCar(car, car.GetComponent<CarLightsController>());

            foreach (var traffic in FindObjectsByType<OncomingTrafficCar>())
            {
                traffic.BindPlayer(car.transform);
            }
        }

        private void ConfigureCarComponents(CarController targetCar, string specId)
        {
            if (targetCar == null) return;

            var detector = targetCar.GetComponent<SurfaceDetector>();
            if (detector == null) detector = targetCar.gameObject.AddComponent<SurfaceDetector>();
            detector.BindCar(targetCar);

            var thermal = targetCar.GetComponent<VehicleThermalSystem>();
            if (thermal == null) thermal = targetCar.gameObject.AddComponent<VehicleThermalSystem>();

            var chock = targetCar.GetComponent<HillStartAndChockSystem>();
            if (chock == null) chock = targetCar.gameObject.AddComponent<HillStartAndChockSystem>();

            var tyres = targetCar.GetComponent<TyreAndSurfaceSystem>();
            if (tyres == null) tyres = targetCar.gameObject.AddComponent<TyreAndSurfaceSystem>();

            var carSpec = VehicleCatalog.LoadCarSpec(specId);
            if (carSpec != null)
            {
                targetCar.ApplyCarSpec(carSpec);
                thermal.BindSpec(carSpec);
                chock.BindSpec(carSpec);
                tyres.BindSpec(carSpec);
            }

            var cliffHud = FindAnyObjectByType<CliffEdgeHudUI>();
            if (cliffHud != null) cliffHud.BindSurfaceDetector(detector);

            var setup = FindAnyObjectByType<VehicleSetupPanel>();
            if (setup != null) setup.BindCar(targetCar);

            var debug = FindAnyObjectByType<DebugPanel>();
            if (debug != null) debug.BindCar(targetCar);
        }
    }
}
