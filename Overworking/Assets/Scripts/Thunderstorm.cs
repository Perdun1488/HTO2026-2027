using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class Thunderstorm : MonoBehaviour
{
    [SerializeField] private EndingManager endings;
    [SerializeField] private GameAudio audioOutput;
    [SerializeField] private Vector3 direction = new Vector3(27f, -55f, 0f);
    private Light lightning;
    private VolumetricLight volume;
    private Coroutine storm;

    private void Awake()
    {
        var flash = new GameObject("Lightning (realtime)");
        flash.transform.SetParent(transform, false);
        flash.transform.rotation = Quaternion.Euler(direction);
        lightning = flash.AddComponent<Light>();
        lightning.type = LightType.Directional;
        lightning.color = new Color(.82f, .9f, 1f);
        lightning.shadows = LightShadows.None;
        lightning.enabled = false;
        if (FindObjectOfType<VolumetricLightRenderer>() && Shader.Find("Sandbox/VolumetricLight"))
        {
            volume = flash.AddComponent<VolumetricLight>();
            volume.ScatteringCoef = .16f;
            volume.MaxRayLength = 30f;
        }
    }

    private void OnEnable() => storm = StartCoroutine(Run());

    private IEnumerator Run()
    {
        double nextFlash = Time.unscaledTimeAsDouble + Random.Range(25f, 60f);
        while (true)
        {
            while (Time.unscaledTimeAsDouble < nextFlash) yield return null;
            double flashAt = Time.unscaledTimeAsDouble;
            double thunderAt = flashAt + Random.Range(1f, 3f);
            nextFlash = flashAt + Random.Range(25f, 60f);
            float peak = Random.Range(1.5f, 3f);
            yield return Flash(peak);
            if (Random.value < .3f)
            {
                yield return new WaitForSecondsRealtime(Random.Range(.24f, .42f));
                yield return Flash(peak * .5f);
            }
            while (Time.unscaledTimeAsDouble < thunderAt) yield return null;
            audioOutput.PlayThunder();
        }
    }

    private IEnumerator Flash(float peak)
    {
        lightning.enabled = true;
        float duration = Random.Range(.08f, .25f);
        float start = Time.unscaledTime;
        float t = 0f;
        while (t < 1f)
        {
            lightning.intensity = peak * (1f - t * t);
            yield return null;
            t = (Time.unscaledTime - start) / duration;
        }
        lightning.enabled = false;
    }

    private void Update()
    {
        if (endings && endings.Leaving) enabled = false;
    }

    private void OnDisable()
    {
        if (storm != null) StopCoroutine(storm);
        storm = null;
        if (lightning) lightning.enabled = false;
        if (audioOutput) audioOutput.StopThunder();
    }

    private void OnDestroy()
    {
        // The plugin owns the effect settings, but does not release these resources on destruction.
        if (!volume || !lightning) return;
        foreach (var evt in new[] { LightEvent.BeforeScreenspaceMask, LightEvent.AfterShadowMap })
        foreach (var buffer in lightning.GetCommandBuffers(evt))
        {
            lightning.RemoveCommandBuffer(evt, buffer);
            buffer.Release();
        }
        if (volume.VolumetricMaterial) Destroy(volume.VolumetricMaterial);
    }
}
