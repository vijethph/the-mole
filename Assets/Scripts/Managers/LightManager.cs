using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FalseAlarm.Managers
{
    public class LightManager : MonoBehaviour
    {
        [SerializeField] private Light2D global;

        private void Awake()
        {
            TryResolveGlobalLight();
        }

        public void Start()
        {
            TryResolveGlobalLight();
        }

        public void changeIntensityGlobal(float intesity)
        {
            if (global is null)
                TryResolveGlobalLight();

            if (global is null)
            {
                Debug.LogWarning("[LightManager] No global Light2D found in active scene.");
                return;
            }

            global.intensity = intesity;
        }

        private void TryResolveGlobalLight()
        {
            if (global is not null)
                return;

            Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
            Scene activeScene = SceneManager.GetActiveScene();

            foreach (Light2D light in lights)
            {
                if (light is null)
                    continue;

                if (light.gameObject.scene != activeScene)
                    continue;

                if (light.lightType != Light2D.LightType.Global)
                    continue;

                global = light;
                return;
            }
        }

    }
}