using UnityEngine;
using FalseAlarm.Managers;

namespace FalseAlarm.Player
{
    public class BasePlayer : MonoBehaviour
    {
        protected float intesityOfGlobal;
        protected LightManager lightManager;

        protected virtual void Awake()
        {
            lightManager = FindAnyObjectByType<LightManager>();
        }

        public virtual void setUp()
        {
            if (lightManager is null)
                lightManager = FindAnyObjectByType<LightManager>();

            if (lightManager is null)
            {
                Debug.LogWarning($"[BasePlayer] LightManager not found for '{name}'.");
                return;
            }

            lightManager.changeIntensityGlobal(intesityOfGlobal);
        }
        public virtual void block() { }
    }
}