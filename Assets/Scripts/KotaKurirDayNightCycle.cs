using System.Linq;
using Borodar.FarlandSkies.LowPoly;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class KotaKurirDayNightCycle : MonoBehaviour
{
    [Header("Farland Skies Low Poly")]
    [SerializeField] private Material skyboxMaterial;
    [SerializeField] private SkyboxController farlandSky;
    [SerializeField] private Light sun;
    [SerializeField] private Light moon;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Transform fogBorder;
    [SerializeField] private Light[] streetLights;
    [SerializeField] private Renderer[] extraFogRenderers;

    [Header("Clock")]
    [SerializeField, Range(0f, 24f)] private float timeOfDay = 10f;
    [SerializeField, Min(60f)] private float cycleDurationSeconds = 1200f;
    [SerializeField] private bool advanceTime = true;

    private Material runtimeSkybox;
    private Renderer[] borderRenderers;
    private MaterialPropertyBlock borderProperties;
    private float nextLightingUpdate;
    private static readonly int FogColorId = Shader.PropertyToID("_BorderFogColor");
    private static readonly int LightingColorId = Shader.PropertyToID("_LightingColor");

    public float TimeOfDay => timeOfDay;
    public float CycleDurationSeconds => cycleDurationSeconds;
    public bool AdvanceTime { get => advanceTime; set => advanceTime = value; }

    private void OnEnable()
    {
        CacheBorder();
        if (Application.isPlaying && skyboxMaterial != null)
            runtimeSkybox = new Material(skyboxMaterial) { name = "Farland City Sky (Runtime)" };
        if (farlandSky != null) farlandSky.SkyboxMaterial = runtimeSkybox != null ? runtimeSkybox : skyboxMaterial;
        ApplyLighting();
    }

    private void OnValidate()
    {
        cycleDurationSeconds = Mathf.Max(60f, cycleDurationSeconds);
        timeOfDay = Mathf.Repeat(timeOfDay, 24f);
        if (!Application.isPlaying)
        {
            CacheBorder();
            ApplyLighting();
        }
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        if (advanceTime)
            timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime * 24f / cycleDurationSeconds, 24f);
        if (Time.unscaledTime < nextLightingUpdate) return;
        nextLightingUpdate = Time.unscaledTime + .1f;
        ApplyLighting();
    }

    private void CacheBorder()
    {
        borderRenderers = fogBorder != null ? fogBorder.GetComponentsInChildren<Renderer>(true) : null;
        if (extraFogRenderers != null)
            borderRenderers = (borderRenderers ?? new Renderer[0]).Concat(extraFogRenderers).Where(r => r != null).Distinct().ToArray();
        borderProperties ??= new MaterialPropertyBlock();
    }

    public void SetTime(float hour)
    {
        timeOfDay = Mathf.Repeat(hour, 24f);
        ApplyLighting();
    }

    public void ApplyLighting()
    {
        if (skyboxMaterial == null) return;
        var sky = runtimeSkybox != null ? runtimeSkybox : skyboxMaterial;
        float elevation = Mathf.Sin((timeOfDay - 6f) * Mathf.PI / 12f);
        float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.12f, .25f, elevation));
        float night = 1f - daylight;
        float twilight = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .45f, Mathf.Abs(elevation)))) * daylight;
        var horizon = Color.Lerp(new Color(.055f, .075f, .12f), new Color(.725f, .812f, .816f), daylight);
        horizon = Color.Lerp(horizon, new Color(.61f, .39f, .32f), twilight * .65f);
        if (farlandSky != null)
        {
            farlandSky.SkyboxMaterial = sky;
            farlandSky.TopColor = Color.Lerp(new Color(.025f, .045f, .13f), new Color(.20f, .52f, .94f), daylight);
            farlandSky.MiddleColor = horizon;
            farlandSky.BottomColor = horizon;
            farlandSky.StarsTint = new Color(.8f, .9f, 1f, night);
            farlandSky.SunTint = new Color(1f, .93f, .70f, daylight);
            farlandSky.MoonTint = new Color(.80f, .88f, 1f, night);
            farlandSky.CloudsTint = Color.Lerp(new Color(.10f, .14f, .24f), new Color(.95f, .97f, 1f), daylight);
        }
        sky.SetColor("_CityHorizonColor", horizon);
        sky.SetFloat("_Exposure", Mathf.Lerp(.8f, 1f, daylight));
        RenderSettings.skybox = sky;
        RenderSettings.fog = false; // The border uses spatial fog; the playable city stays clear.
        RenderSettings.fogColor = horizon;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.reflectionIntensity = Mathf.Lerp(.12f, .7f, daylight);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.25f, .31f, .43f), new Color(.65f, .74f, .85f), daylight);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.18f, .23f, .32f), new Color(.49f, .55f, .61f), daylight);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.12f, .15f, .21f), new Color(.28f, .30f, .32f), daylight);
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(timeOfDay * 15f - 90f, 140f, 0f);
            sun.intensity = 1.25f * daylight;
            sun.color = Color.Lerp(new Color(1f, .58f, .32f), new Color(1f, .97f, .90f), Mathf.Clamp01(elevation * 3f));
            RenderSettings.sun = sun;
            sky.SetMatrix("sunMatrix", sun.transform.worldToLocalMatrix);
        }
        if (moon != null)
        {
            moon.transform.rotation = Quaternion.Euler(timeOfDay * 15f + 90f, 140f, 0f);
            moon.color = new Color(.56f, .68f, 1f);
            moon.intensity = .6f * night;
            sky.SetMatrix("moonMatrix", moon.transform.worldToLocalMatrix);
        }
        if (gameCamera != null)
        {
            gameCamera.clearFlags = CameraClearFlags.Skybox;
            gameCamera.backgroundColor = horizon;
        }
        if (borderRenderers == null) CacheBorder();
        if (borderRenderers != null)
        {
            var tint = Color.Lerp(new Color(.24f, .30f, .46f), Color.white, daylight);
            foreach (var renderer in borderRenderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(borderProperties);
                borderProperties.SetColor(FogColorId, horizon);
                borderProperties.SetColor(LightingColorId, tint);
                renderer.SetPropertyBlock(borderProperties);
            }
        }
        if (streetLights != null)
            foreach (var lamp in streetLights)
                if (lamp != null) { lamp.intensity = 2.2f * night; lamp.enabled = night > .01f; }
    }

    private void OnDisable()
    {
        if (runtimeSkybox == null) return;
        if (RenderSettings.skybox == runtimeSkybox) RenderSettings.skybox = skyboxMaterial;
        if (farlandSky != null) farlandSky.SkyboxMaterial = skyboxMaterial;
        if (Application.isPlaying) Destroy(runtimeSkybox);
        else DestroyImmediate(runtimeSkybox);
        runtimeSkybox = null;
    }
}
