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
            lightManager.changeIntensityGlobal(intesityOfGlobal);
        }
        public virtual void block() { }
    }
}