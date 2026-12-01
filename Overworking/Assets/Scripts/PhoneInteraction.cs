using UnityEngine;

public sealed class PhoneInteraction : Interactable
{
    [SerializeField] private FirstPersonController player;
    [SerializeField] private EyelidEffect wakeUp;
    [SerializeField] private AudioClip ringtone;
    private enum Call { Ready, Talking, Finished }
    private Call state;
    private AudioSource ringer;
    private DialogueManager dialogue;
    private BoxCollider hitBox;
    private bool focused;
    private const float RingVolume = .7f;

    private static readonly string[] English =
    {
        "Hello? Finally. I hope I didn't wake you up at your desk.",
        "We have a little unscheduled night shift today. Although, for our company, it's practically a tradition.",
        "Human Resources will send you assignments by email. Complete them and send the resulting codes back.",
        "You'll be paid for every completed assignment. Try to keep as much of your earnings as possible.",
        "If your computer starts behaving strangely, use our software store. Everything you need is available there.",
        "One more thing. Don't open files unrelated to your work. It's in your own best interest.",
        "Have a productive shift. The company is counting on you."
    };

    private static readonly string[] Russian =
    {
        "Алло? Наконец-то. Надеюсь, я не разбудил вас на рабочем месте.",
        "Сегодня у нас небольшая внеплановая ночная смена. Впрочем, для нашей компании это уже почти традиция.",
        "Отдел кадров будет присылать вам задания по электронной почте. Выполняйте их и отправляйте полученные коды обратно.",
        "За каждое выполненное задание вы получите оплату. Постарайтесь сохранить как можно больше заработанных денег.",
        "Если компьютер начнёт вести себя странно, воспользуйтесь нашим магазином программ. Все необходимые инструменты там есть.",
        "И ещё кое-что. Не открывайте файлы, которые не относятся к вашей работе. Это в ваших же интересах.",
        "Удачной смены. Компания рассчитывает на вас."
    };

    private bool CanAnswer => state == Call.Ready && (!wakeUp || !wakeUp.gameObject.activeInHierarchy);

    public override void Awake()
    {
        base.Awake();
        ringer = gameObject.AddComponent<AudioSource>();
        ringer.clip = ringtone;
        ringer.spatialBlend = 1f;
        ringer.loop = true;
        ringer.playOnAwake = false;
        ringer.volume = RingVolume;
        ringer.dopplerLevel = 0f;
        ringer.minDistance = .5f;
        ringer.maxDistance = 8f;
        ringer.rolloffMode = AudioRolloffMode.Linear;

        dialogue = gameObject.AddComponent<DialogueManager>();
        SetUpHitBox();
    }

    private void Start() => StartRinging();

    private void SetUpHitBox()
    {
        var meshes = GetComponentsInChildren<MeshFilter>();
        if (meshes.Length == 0) return;
        Bounds box = new Bounds(transform.InverseTransformPoint(meshes[0].transform.position), Vector3.zero);
        foreach (var mesh in meshes)
        {
            if (!mesh.sharedMesh) continue;
            Bounds bounds = mesh.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                box.Encapsulate(transform.InverseTransformPoint(mesh.transform.TransformPoint(p)));
            }
        }
        hitBox = gameObject.AddComponent<BoxCollider>();
        hitBox.center = box.center;
        hitBox.size = Vector3.Max(box.size, Vector3.one * .12f);
    }

    public void StartRinging()
    {
        if (state == Call.Ready && ringer && ringer.clip && !ringer.isPlaying) ringer.Play();
    }

    public void StopRinging()
    {
        if (ringer) ringer.Stop();
    }

    internal void SetEnvironmentVolume(float gain)
    {
        if (ringer) ringer.volume = RingVolume * gain;
    }

    public override void OnFocus() => focused = true;
    public override void OnLoseFocus()
    {
        focused = false;
        dialogue.SetPrompt(false);
    }

    private void Update()
    {
        if (focused && CanAnswer)
        {
            dialogue.SetPrompt(true);
            focused = false;
        }
    }
    public override void OnEscaping() { }
    public override void OnInteract() => AnswerPhone();

    public void AnswerPhone()
    {
        if (!CanAnswer || !player || !player.TryBeginPhoneInteraction()) return;
        state = Call.Talking;
        StopRinging();
        dialogue.SetPrompt(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        dialogue.Play(GameText.Choose("Boss", "Начальник"), GameText.Russian ? Russian : English, FinishDialogue);
    }

    private void FinishDialogue()
    {
        state = Call.Finished;
        if (hitBox) hitBox.enabled = false;
        player.EndPhoneInteraction();
    }

    private void OnDisable() => StopRinging();
}
