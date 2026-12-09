using System;
using UnityEngine;
using UnityEngine.Rendering;

public enum CampTimeOfDay { Morning, Evening, Night }

[DisallowMultipleComponent]
public sealed class DayNightController : MonoBehaviour
{
    [Serializable]
    private sealed class LightingState
    {
        public Vector3 rotation;
        public float intensity;
        public Color color;
        public float ambient;
        public float skyExposure;
        public bool artificialLights;
    }

    [SerializeField] private Light directionalLight = null;
    [SerializeField] private Volume globalVolume = null;
    [SerializeField] private Light[] campLights = Array.Empty<Light>();
    [SerializeField, Min(0f)] private float transitionSeconds = 2f;
    [SerializeField] private LightingState morning = new LightingState { rotation = new Vector3(50, -30, 0), intensity = 1.2f, color = Color.white, ambient = 1f, skyExposure = 1f };
    [SerializeField] private LightingState evening = new LightingState { rotation = new Vector3(15, -45, 0), intensity = 0.6f, color = new Color(1f, 0.68f, 0.43f), ambient = 0.8f, skyExposure = 0.65f };
    [SerializeField] private LightingState night = new LightingState { rotation = new Vector3(27, 105, 0), intensity = 0.36f, color = new Color(0.55f, 0.68f, 1f), ambient = 0.65f, skyExposure = 0.17f, artificialLights = true };

    private LightingState target;
    private Quaternion startRotation;
    private float startIntensity;
    private Color startColor;
    private float startAmbient;
    private float elapsed;
    private float originalAmbient;
    private Material originalSky;
    private Material runtimeSky;
    private float startSkyExposure;
    private static readonly int Exposure = Shader.PropertyToID("_Exposure");

    private void Awake()
    {
        originalAmbient = RenderSettings.ambientIntensity;
        originalSky = RenderSettings.skybox;
        if (originalSky != null && originalSky.HasProperty(Exposure))
        {
            runtimeSky = new Material(originalSky);
            RenderSettings.skybox = runtimeSky;
        }
    }

    private void OnDestroy()
    {
        RenderSettings.ambientIntensity = originalAmbient;
        if (runtimeSky != null)
        {
            if (RenderSettings.skybox == runtimeSky)
                RenderSettings.skybox = originalSky;

            Destroy(runtimeSky);
        }
    }

    public void SetTime(CampTimeOfDay time, bool immediate = false)
    {
        target = time == CampTimeOfDay.Night ? night : time == CampTimeOfDay.Evening ? evening : morning;
        foreach (Light light in campLights)
            if (light != null) light.enabled = target.artificialLights;

        if (directionalLight == null)
            return;

        startRotation = directionalLight.transform.rotation;
        startIntensity = directionalLight.intensity;
        startColor = directionalLight.color;
        startAmbient = RenderSettings.ambientIntensity;
        if (runtimeSky != null)
            startSkyExposure = runtimeSky.GetFloat(Exposure);
        elapsed = immediate ? transitionSeconds : 0f;
        if (immediate || transitionSeconds <= 0f)
            Apply(1f);
    }

    private void Update()
    {
        if (target == null || directionalLight == null || elapsed >= transitionSeconds)
            return;

        elapsed += Time.deltaTime;
        Apply(Mathf.SmoothStep(0f, 1f, elapsed / transitionSeconds));
    }

    private void Apply(float t)
    {
        directionalLight.transform.rotation = Quaternion.Slerp(startRotation, Quaternion.Euler(target.rotation), t);
        directionalLight.intensity = Mathf.Lerp(startIntensity, target.intensity, t);
        directionalLight.color = Color.Lerp(startColor, target.color, t);
        // Keep the existing volume and its shared profile intact.
        if (globalVolume == null || globalVolume.isGlobal)
            RenderSettings.ambientIntensity = Mathf.Lerp(startAmbient, target.ambient, t);
        if (runtimeSky != null)
            runtimeSky.SetFloat(Exposure, Mathf.Lerp(startSkyExposure, target.skyExposure, t));
    }
}
