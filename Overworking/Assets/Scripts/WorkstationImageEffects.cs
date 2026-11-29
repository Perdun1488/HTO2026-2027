using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class WorkstationImageEffects : MonoBehaviour
{
    private Material filter;
    private bool ao, bloom, noise;

    public void Configure(bool ambientOcclusion, bool glow, bool grain)
    {
        ao = ambientOcclusion;
        bloom = glow;
        noise = grain;
        enabled = ao || bloom || noise;
        if (ao) GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!filter)
        {
            var shader = Resources.Load<Shader>("WorkstationFilter");
            if (!shader || !shader.isSupported) { Graphics.Blit(source, destination); return; }
            filter = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        filter.SetVector("_Options", new Vector4(ao ? 1 : 0, bloom ? 1 : 0, noise ? 1 : 0, Time.unscaledTime));
        Graphics.Blit(source, destination, filter);
    }

    private void OnDestroy() { if (filter) Destroy(filter); }
}
