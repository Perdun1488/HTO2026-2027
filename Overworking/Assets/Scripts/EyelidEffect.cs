using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class EyelidEffect : MonoBehaviour
{
    [SerializeField] private Shader eyelidShader;
    [SerializeField] private bool playOnStart = true;
    [Tooltip("Key times are in seconds. The final key sets the duration.")]
    [SerializeField] private AnimationCurve wakeUp = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.3f, 0f), new Keyframe(0.9f, 0.35f),
        new Keyframe(1.2f, 0f), new Keyframe(1.8f, 0.7f), new Keyframe(2f, 0f),
        new Keyframe(2.8f, 1f), new Keyframe(3f, 1f));
    [SerializeField, Range(0.5f, 0.7f)] private float upperLidShare = 0.62f;
    [SerializeField, Range(0f, 0.06f)] private float edgeSoftness = 0.018f;

    private static readonly int EyeOpening = Shader.PropertyToID("_EyeOpening");
    private static readonly int UpperLidShare = Shader.PropertyToID("_UpperLidShare");
    private static readonly int EdgeSoftness = Shader.PropertyToID("_EdgeSoftness");

    private Material material;
    private AnimationCurve playing;
    private const float StallThreshold = 0.15f;
    private const float StepAfterStall = 1f / 30f;
    private float elapsed;
    private int firstRenderedFrame;
    private float duration;

    private void Start()
    {
        if (playing != null) return;
        if (playOnStart) PlayWakeUp();
        else gameObject.SetActive(false);
    }

    public void PlayWakeUp() => Play(wakeUp);

    /// <summary>Play a curve in seconds. A closed ending stays visible until the next Play call.</summary>
    public void Play(AnimationCurve opening)
    {
        if (opening == null || opening.length == 0)
            throw new ArgumentException("Supply an eye-opening curve with at least one key.", nameof(opening));

        if (!material)
        {
            if (!eyelidShader)
            {
                Debug.LogError("Assign the eyelid shader before playing the effect.", this);
                gameObject.SetActive(false);
                return;
            }

            material = new Material(eyelidShader);
            GetComponent<Image>().material = material;
        }

        material.SetFloat(UpperLidShare, upperLidShare);
        material.SetFloat(EdgeSoftness, edgeSoftness);
        duration = Mathf.Max(0f, opening[opening.length - 1].time);
        elapsed = 0f;
        firstRenderedFrame = -1;
        playing = opening;
        SetOpening(opening.Evaluate(0f));
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (playing == null || firstRenderedFrame < 0 || firstRenderedFrame == Time.frameCount) return;

        // Loading or switching resolution can stall a frame. Keep that stall from skipping
        // the visible parts of the curve.
        float frameTime = Time.unscaledDeltaTime;
        elapsed += frameTime > StallThreshold ? StepAfterStall : frameTime;
        if (elapsed < duration)
        {
            SetOpening(playing.Evaluate(elapsed));
            return;
        }

        float finalOpening = playing.Evaluate(duration);
        playing = null;
        SetOpening(finalOpening);
        if (finalOpening >= 1f) gameObject.SetActive(false);
    }

    private void SetOpening(float opening) => material.SetFloat(EyeOpening, Mathf.Clamp01(opening));

    private void OnEnable() => Canvas.willRenderCanvases += OnCanvasRender;

    private void OnDisable() => Canvas.willRenderCanvases -= OnCanvasRender;

    private void OnCanvasRender()
    {
        if (playing != null && firstRenderedFrame < 0)
            firstRenderedFrame = Time.frameCount;
    }

    private void OnDestroy()
    {
        if (material) Destroy(material);
    }
}
