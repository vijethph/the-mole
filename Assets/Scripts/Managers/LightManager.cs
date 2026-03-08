using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightManager: MonoBehaviour
{
    [SerializeField] private Light2D global;

    public void Start()
    {
    }

    public void changeIntensityGlobal(float intesity)
    {
        Debug.Log(intesity);
        global.intensity = intesity;
    }

}