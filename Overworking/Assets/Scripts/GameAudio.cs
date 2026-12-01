using UnityEngine;

public sealed class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioSource rain, computer;
    [SerializeField] private AudioClip mouseClick, thunder;
    [SerializeField] private CameraZooming zoom;
    [SerializeField] private PhoneInteraction phone;
    [SerializeField] private EndingManager endings;
    private AudioSource mouseOutput, thunderOutput;
    private float rainVolume, computerVolume, interfaceGain = 1f, environmentGain = 1f, thunderVolume;

    private void Awake()
    {
        if (rain) rainVolume = rain.volume;
        if (computer) computerVolume = computer.volume;
        mouseOutput = CreateOutput("Mouse click output", mouseClick);
        thunderOutput = CreateOutput("Thunder output", thunder);
    }

    private AudioSource CreateOutput(string name, AudioClip clip)
    {
        var channel = new GameObject(name);
        channel.transform.SetParent(transform, false);
        var source = channel.AddComponent<AudioSource>();
        source.clip = clip;
        source.spatialBlend = 0f;
        source.playOnAwake = false;
        source.loop = false;
        return source;
    }

    public void ApplyLevels(float environment, float ui)
    {
        environmentGain = environment;
        interfaceGain = ui;
        if (rain) rain.volume = rainVolume * environment;
        if (computer) computer.volume = computerVolume * environment;
        if (phone) phone.SetEnvironmentVolume(environment);
        if (thunderOutput) thunderOutput.volume = thunderVolume * environment;
        if (mouseOutput && ui <= 0f) mouseOutput.Stop();
    }

    private void Update()
    {
        if (endings && endings.Leaving)
        {
            if (phone) phone.StopRinging();
            enabled = false;
            return;
        }
        if (!zoom || !zoom.screenCanvas || !zoom.screenCanvas.activeInHierarchy || interfaceGain <= 0f || !mouseOutput.clip) return;
        if (Input.GetMouseButtonDown(0)) PlayClick();
        if (Input.GetMouseButtonDown(1)) PlayClick();
    }

    private void PlayClick()
    {
        mouseOutput.pitch = Random.Range(.92f, 1.08f);
        mouseOutput.PlayOneShot(mouseOutput.clip, Random.Range(.15f, .25f) * interfaceGain);
    }

    internal void PlayThunder()
    {
        if (!thunderOutput.clip || environmentGain <= 0f) return;
        thunderVolume = Random.Range(.4f, .7f);
        thunderOutput.volume = thunderVolume * environmentGain;
        thunderOutput.pitch = Random.Range(.85f, 1.1f);
        thunderOutput.Play();
    }

    internal void StopThunder()
    {
        if (thunderOutput) thunderOutput.Stop();
    }
}
