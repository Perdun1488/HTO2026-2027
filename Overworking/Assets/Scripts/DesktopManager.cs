using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DesktopManager : MonoBehaviour
{
    public Transform windowsParent;
    public EndingManager Endings { get; internal set; }
    public ArchiveEvidence Evidence { get; } = new ArchiveEvidence();
    public bool ShiftOver => Endings && Endings.Leaving;

    private readonly WindowData[] archiveDocuments = new WindowData[ArchiveEvidence.Count];
    public string EarnedArchiveHash => archive?.Hash;

    public bool TryDecodeArchiveHash(string enteredHash, out string password)
    {
        string earned = EarnedArchiveHash;
        password = null;
        if (string.IsNullOrEmpty(earned) ||
            !string.Equals(earned, enteredHash?.Trim(), System.StringComparison.OrdinalIgnoreCase)) return false;
        password = ArchiveEvidence.KeyFromHash(earned);
        return true;
    }

    public void OpenArchiveDocument(int id)
    {
        if (ShiftOver || !windowPrefab || !windowsParent) return;
        string content = Evidence.Read(id);
        if (content == null) return;

        var data = archiveDocuments[id];
        if (!data)
        {
            data = ScriptableObject.CreateInstance<WindowData>();
            data.windowTitle = ArchiveEvidence.Filename(id);
            data.windowImage = DesktopIcons.Load("Document");
            archiveDocuments[id] = data;
        }
        data.windowContent = content;
        OpenWindow(data);
    }

    public bool TryUnlockArchive(string key) => !ShiftOver && Evidence.Unlock(archive?.Hash, key);
    public bool TrySendEvidence(string address, IReadOnlyCollection<int> attachments) =>
        !ShiftOver && ArchiveEvidence.IsPress(address) && Evidence.CanSend(attachments) && Endings && Endings.FinishEvidence();
    [SerializeField] private RectTransform desktopArea;
    private readonly Vector3[] corners = new Vector3[4];

    // PCCanvas is an overlay canvas. Its wallpaper defines the usable monitor.
    public Rect VisibleDesktop()
    {
        desktopArea.GetWorldCorners(corners);
        return Rect.MinMaxRect(Mathf.Clamp(corners[0].x, 0, Screen.width),
            Mathf.Clamp(corners[0].y, 0, Screen.height),
            Mathf.Clamp(corners[2].x, 0, Screen.width),
            Mathf.Clamp(corners[2].y, 0, Screen.height));
    }
    private const float TaskbarLogicalHeight = 36f;
    internal static string StartCaption => GameText.Choose("Start", "Пуск");
    internal string TaskbarBalance => GameText.Format("{0:N0} ₽", Balance);
    internal string TaskbarClock => Endings ? Endings.Clock : "00:00";

    public Rect WorkArea()
    {
        Rect area = VisibleDesktop();
        area.yMin = Mathf.Min(area.yMax, area.yMin + TaskbarLogicalHeight * Screen.width / 960f);
        return area;
    }

    public GameObject windowPrefab;
    public GameObject mailPrefab;
    [SerializeField] private EmailData secondAssignment;
    [SerializeField] private WindowData firstWorkDocument;
    private bool firstWorkOpened;
    private enum Assignment { FirstReport, StrangeButton, Archive, FileSorter, Requests, Recovery, Spreadsheet, Redaction, Network, Submission, Complete }
    [SerializeField] private EmailData thirdAssignment;
    [SerializeField] private EmailData fourthAssignment;
    [SerializeField] private EmailData fifthAssignment;
    [SerializeField] private EmailData recoveryMail;
    [SerializeField] private EmailData budgetUpdate;
    [SerializeField] private EmailData spreadsheetMail;
    [SerializeField] private EmailData redactionMail;
    [SerializeField] private EmailData networkMail;
    [SerializeField] private EmailData submissionMail;
    public SubmissionSession Submission { get; private set; }
    public int AcceptedAssignments { get; private set; }
    private RecoverySession recovery;
    private SpreadsheetSession spreadsheet;
    private RedactionSession redaction;
    private NetworkSession network;
    public RecoverySession Recovery => recovery ??= new RecoverySession();
    public SpreadsheetSession Spreadsheet => spreadsheet ??= new SpreadsheetSession();
    public RedactionSession Redaction => redaction ??= new RedactionSession();
    public NetworkSession Network => network ??= new NetworkSession();
    public RequestSession Requests { get; } = new RequestSession();
    [SerializeField] private GameObject storeShortcut;
    public event System.Action BalanceChanged;
    private readonly List<EmailData> generatedLetters = new List<EmailData>();
    private void Start()
    {
        if (GameText.Russian && desktopArea)
        {
            var canvas = desktopArea.GetComponentInParent<Canvas>(true);
            if (canvas)
                foreach (var label in canvas.rootCanvas.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                    label.text = GameText.Get(label.text);
        }
        SpawnIcon(storeShortcut);
        if (Endings)
            DeliverLetter("Probation requirements", "Условия испытательного срока",
                $"Complete all ten assignments. Your final account balance must be at least {Endings.BalanceThreshold:N0} ₽ to pass probation. Software purchases count as spending.",
                $"Завершите все десять заданий. Для прохождения испытательного срока итоговый баланс должен быть не ниже {Endings.BalanceThreshold.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))} ₽. Покупки программ считаются расходами.");
        if (Endings && desktopArea)
        {
            var shell = new GameObject("Desktop Shell");
            shell.transform.SetParent(desktopArea.parent, false);
            shell.AddComponent<DesktopShell>().Setup(this);
        }
    }

    public KasperSession Antivirus { get; } = new KasperSession();
    public bool RAM_Eater => Antivirus.HasThreat(KasperSession.RamEater);
    internal const string OperatingSystem = "CoolOS 98: Turbo Edition";
    internal const int TotalMemory = 128, SystemMemory = 32;
    private const int AppMemory = 6;
    private bool highMemory;
    private SystemMonitorWindow systemMonitor;

    internal int MemoryUsed => Mathf.Min(TotalMemory, SystemMemory + Antivirus.VirusMemory + WindowMemory);

    private int WindowMemory
    {
        get
        {
            int used = 0;
            foreach (var app in taskOrder)
                if (app) used += MemoryDemand(app);
            return used;
        }
    }

    internal int MemoryPercent => Mathf.RoundToInt(MemoryUsed * 100f / TotalMemory);
    internal static bool IsHighMemory(int used) => used * 100 > TotalMemory * 85;
    private static int MemoryDemand(DesktopToolkitWindow app) => app is PopupAdWindow ? 4 : AppMemory;

    internal IEnumerable<(string Process, int Memory, bool Threat)> MemoryProcesses()
    {
        yield return ("CoolOS.exe", SystemMemory - 8, false);
        yield return ("Desktop.exe", 8, false);
        int available = TotalMemory - SystemMemory;
        if (RAM_Eater)
            yield return ("Unknown_Process.exe", Mathf.Clamp(available - WindowMemory, 0, Antivirus.VirusMemory), true);
        foreach (var app in taskOrder)
        {
            if (!app) continue;
            int amount = Mathf.Min(available, MemoryDemand(app));
            available -= amount;
            yield return (app.WindowTitle, amount, false);
        }
    }

    internal void OpenSystemMonitor()
    {
        if (ShiftOver || !windowsParent) return;
        if (systemMonitor)
        {
            systemMonitor.BringToFront();
            return;
        }
        var instance = new GameObject("System Monitor", typeof(RectTransform));
        instance.transform.SetParent(windowsParent, false);
        systemMonitor = instance.AddComponent<SystemMonitorWindow>();
        systemMonitor.WindowIcon = DesktopIcons.Load("Ram");
        RegisterWindow(systemMonitor, null);
    }
    private StoreUtilityWindow freeVirus;
    private double freeVirusCloseAt = double.PositiveInfinity;
    private int lastAd = -1;
    private readonly HashSet<GameObject> installedProducts = new HashSet<GameObject>();
    private readonly Queue<System.Func<string>> notices = new Queue<System.Func<string>>();
    private bool virusAlertPending;

    internal bool IsInstalled(GameObject shortcut) => shortcut && installedProducts.Contains(shortcut);

    internal void Notify(System.Func<string> text)
    {
        if (notices.Count == 4) notices.Dequeue();
        notices.Enqueue(text);
    }

    internal bool TakeVirusAlert()
    {
        if (!virusAlertPending) return false;
        virusAlertPending = false;
        return true;
    }

    internal System.Func<string> TakeNotice() => notices.Count > 0 ? notices.Dequeue() : null;

    internal void StartFreeVirus(StoreUtilityWindow app)
    {
        freeVirus = app;
        Antivirus.StartFreeVirus();
    }

    internal void TickSystem(float seconds)
    {
        if (ShiftOver) return;
        Antivirus.Advance(seconds);
        if (Antivirus.FinishFreeVirus()) freeVirusCloseAt = Antivirus.Clock + 1.15;
        if (Antivirus.Clock >= freeVirusCloseAt)
        {
            freeVirusCloseAt = double.PositiveInfinity;
            if (freeVirus) freeVirus.Close();
            RemoveShortcutForProduct("FreeVirus");
        }

        while (Antivirus.ChargeDue())
        {
            int amount = Mathf.Min(Balance, Random.Range(50, 151));
            if (amount == 0) continue;
            Balance -= amount;
            BalanceChanged?.Invoke();
            Notify(() => GameText.Choose($"Account activity: −{amount} ₽.", $"Операция по счёту: −{amount} ₽."));
        }

        bool visible = desktopArea && desktopArea.gameObject.activeInHierarchy;
        int openAds = 0;
        if (visible && Antivirus.HasThreat(KasperSession.ImmuneAdware))
            foreach (var app in taskOrder)
                if (app && app is PopupAdWindow) openAds++;
        if (Antivirus.AdvanceAdvertising(seconds, visible, openAds)) SpawnAdvertisement();

        bool high = IsHighMemory(MemoryUsed);
        if (high && !highMemory)
            Notify(() => GameText.Choose("Warning: available memory is low.", "Внимание: недостаточно свободной памяти."));
        highMemory = high;
    }

    private void SpawnAdvertisement()
    {
        int count = PopupAdWindow.TemplateCount;
        int next = Random.Range(0, lastAd < 0 ? count : count - 1);
        if (lastAd >= 0 && next >= lastAd) next++;
        lastAd = next;
        var instance = new GameObject("Advertisement", typeof(RectTransform));
        instance.transform.SetParent(windowsParent, false);
        var app = instance.AddComponent<PopupAdWindow>();
        app.Template = next;
        RegisterWindow(app, null);
    }

    private void RemoveShortcutForProduct(string product)
    {
        GameObject prefab = null;
        foreach (var pair in icons)
            if (pair.Key.name == product) { prefab = pair.Key; break; }
        if (!prefab) return;
        var icon = icons[prefab];
        icons.Remove(prefab);
        if (icon)
        {
            var rect = (RectTransform)icon.transform;
            downloadedShortcuts.Remove(rect);
            var label = icon.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (label) shortcutNames.Remove(label);
            icon.SetActive(false);
            Destroy(icon);
        }
        gridDirty = true;
        IconsChanged?.Invoke();
    }

    private int testVirusNumber;

    public void AddTestVirus()
    {
        if (ShiftOver) return;
        Antivirus.AddThreat($"Test.Virus.{++testVirusNumber}");
    }

    public void AddTestMoney()
    {
        if (ShiftOver) return;
        Balance += 1000;
        BalanceChanged?.Invoke();
    }

    public bool TryRenewKasper()
    {
        if (ShiftOver || Balance < KasperSession.LicensePrice || !Antivirus.TryRenew()) return false;
        Balance -= KasperSession.LicensePrice;
        BalanceChanged?.Invoke();
        return true;
    }

    public bool TryInstall(GameObject shortcut, int price)
    {
        if (ShiftOver || !shortcut || !windowsParent || price < 0 || price > Balance || IsInstalled(shortcut) || HasIcon(shortcut)) return false;
        installedProducts.Add(shortcut);
        Balance -= price;
        SpawnIcon(shortcut);
        BalanceChanged?.Invoke();
        return true;
    }

    public int Balance { get; private set; }
    public bool Paid { get; private set; }

    public void DecideRequest(int index, bool approve)
    {
        if (ShiftOver || assignment != Assignment.Requests || !Requests.Decide(index, approve)) return;
        if (Requests.Processed == 5) DeliverEmail(budgetUpdate);
    }

    public int PayReport(string message)
    {
        if (!IsExpectedReply(message)) return -1;
        int reward;
        switch (assignment)
        {
            case Assignment.FirstReport: reward = 100; break;
            case Assignment.StrangeButton: reward = 200; break;
            case Assignment.Archive: reward = 400; break;
            case Assignment.FileSorter: reward = 600; break;
            case Assignment.Requests: reward = Requests.Reward; Paid = true; break;
            case Assignment.Recovery: reward = 800; break;
            case Assignment.Spreadsheet: reward = 1000; break;
            case Assignment.Redaction: reward = 1200; break;
            case Assignment.Network: reward = 1500; break;
            default: return -1;
        }
        Balance += reward;
        AcceptedAssignments++;
        CompleteAssignment();
        BalanceChanged?.Invoke();
        return reward;
    }
    private SortingSession sorter;
    public SortingSession Sorter => sorter ?? (sorter = new SortingSession());
    private ArchivePuzzle archive;
    public ArchivePuzzle Archive => archive ?? (archive = new ArchivePuzzle());
    public bool AwaitingArchiveReport => assignment == Assignment.Archive;
    public int ButtonCatches { get; private set; }
    private Assignment assignment;
    public bool CanCatchButton => assignment == Assignment.StrangeButton;
    public string ButtonPassword { get; private set; }

    public void OpenApplication(GameObject prefab) => SpawnWindow(prefab, null);

    public bool IsExpectedReply(string body)
    {
        if (ShiftOver || !TryGetCurrentReportCode(out string expected)) return false;
        return string.Equals(body, expected, assignment == Assignment.FirstReport
            ? System.StringComparison.OrdinalIgnoreCase : System.StringComparison.Ordinal);
    }

    public bool TryGetCurrentReportCode(out string code)
    {
        code = ShiftOver ? null : CurrentReportCode;
        return !string.IsNullOrEmpty(code);
    }

    public string CurrentReportCode => assignment switch
    {
        Assignment.FirstReport when firstWorkOpened => FirstWorkAnswer,
        Assignment.StrangeButton => ButtonPassword,
        Assignment.Archive => archive?.Hash,
        Assignment.FileSorter => sorter?.Code,
        Assignment.Requests => Requests.Code,
        Assignment.Recovery => recovery?.Code,
        Assignment.Spreadsheet => spreadsheet?.Code,
        Assignment.Redaction => redaction?.Code,
        Assignment.Network => network?.Code,
        _ => null
    };

    private string FirstWorkAnswer => mailPrefab.GetComponent<ToolkitMail>().answer;

    public string ReadFirstWork(WindowData data)
    {
        if (!data || data != firstWorkDocument) return null;
        if (assignment == Assignment.FirstReport) firstWorkOpened = true;
        return FirstWorkAnswer;
    }

    public bool AllAssignmentsComplete => assignment == Assignment.Complete;

    public void CompleteAssignment()
    {
        if (ShiftOver) return;
        if (assignment == Assignment.FirstReport)
        {
            assignment = Assignment.StrangeButton;
            DeliverEmail(secondAssignment);
        }
        else if (assignment == Assignment.StrangeButton)
        {
            assignment = Assignment.Archive;
            DeliverEmail(thirdAssignment);
        }
        else if (AwaitingArchiveReport)
        {
            assignment = Assignment.FileSorter;
            DeliverEmail(fourthAssignment);
        }
        else if (assignment == Assignment.FileSorter)
        {
            assignment = Assignment.Requests;
            DeliverEmail(fifthAssignment);
        }
        else if (assignment == Assignment.Requests && recoveryMail)
        {
            assignment = Assignment.Recovery;
            DeliverEmail(recoveryMail);
            if (Antivirus.AddThreat(KasperSession.ImmuneAdware)) virusAlertPending = true;
        }
        else if (assignment == Assignment.Recovery && Recovery.Code != null && spreadsheetMail)
        {
            assignment = Assignment.Spreadsheet;
            DeliverEmail(spreadsheetMail);
        }
        else if (assignment == Assignment.Spreadsheet && Spreadsheet.Code != null && redactionMail)
        {
            assignment = Assignment.Redaction;
            DeliverEmail(redactionMail);
        }
        else if (assignment == Assignment.Redaction && Redaction.Code != null && networkMail)
        {
            assignment = Assignment.Network;
            DeliverEmail(networkMail);
        }
        else if (assignment == Assignment.Network && Network.Code != null && submissionMail)
        {
            Submission = new SubmissionSession(Recovery, Spreadsheet, Redaction, Network);
            assignment = Assignment.Submission;
            DeliverEmail(submissionMail);
        }
        else if (assignment == Assignment.Requests || assignment >= Assignment.Recovery && CurrentReportCode != null)
            assignment = Assignment.Complete;
    }

    public bool SubmitCampaign()
    {
        if (ShiftOver || assignment != Assignment.Submission || !Submission.Submit()) return false;
        assignment = Assignment.Complete;
        Balance += Submission.Bonus;
        AcceptedAssignments++;
        BalanceChanged?.Invoke();
        if (Endings) Endings.FinishReport();
        return true;
    }

    public string RegisterButtonCatch()
    {
        if (!ShiftOver && ButtonPassword == null && assignment == Assignment.StrangeButton && ++ButtonCatches == 3)
        {
            var digits = new char[Random.Range(3, 9)];
            for (int i = 0; i < digits.Length; i++)
                digits[i] = (char)('0' + Random.Range(0, 10));
            ButtonPassword = new string(digits);
        }
        return ButtonPassword;
    }

    private readonly Dictionary<(GameObject, WindowData), DesktopToolkitWindow> opened
        = new Dictionary<(GameObject, WindowData), DesktopToolkitWindow>();
    private readonly List<DesktopToolkitWindow> taskOrder = new List<DesktopToolkitWindow>();
    private readonly Dictionary<GameObject, GameObject> icons = new Dictionary<GameObject, GameObject>();

    public void OpenWindow(WindowData data) => SpawnWindow(windowPrefab, data);
    public void OpenMailWindow(WindowData data) => SpawnWindow(mailPrefab, data);

    private readonly HashSet<EmailData> deliveredEmails = new HashSet<EmailData>();
    public event System.Action<EmailData> EmailDelivered;
    public event System.Action IconsChanged;
    private readonly HashSet<EmailData> readEmails = new HashSet<EmailData>();
    public void MarkRead(EmailData mail) => readEmails.Add(mail);
    public int UnreadCount
    {
        get
        {
            int count = 0;
            foreach (var mail in mailPrefab.GetComponent<ToolkitMail>().emails)
                if (mail && mail.availableAtStart && !deliveredEmails.Contains(mail) && !readEmails.Contains(mail)) count++;
            foreach (var mail in deliveredEmails)
                if (!readEmails.Contains(mail)) count++;
            return count;
        }
    }

    public bool IsAvailable(EmailData email) => email && (email.availableAtStart || deliveredEmails.Contains(email));

    public void DeliverEmail(EmailData email)
    {
        if (email && deliveredEmails.Add(email)) EmailDelivered?.Invoke(email);
    }

    public void DeliverLetter(string subject, string subjectRu, string body, string bodyRu)
    {
        EmailData Letter(string sender, string caption, string text)
        {
            var data = ScriptableObject.CreateInstance<EmailData>();
            data.senderName = sender;
            data.subject = caption;
            data.bodyText = text;
            generatedLetters.Add(data);
            return data;
        }
        var english = Letter("HR Department", subject, body);
        english.russianVersion = Letter("Отдел кадров", subjectRu, bodyRu);
        DeliverEmail(english);
    }

    private void OnDestroy()
    {
        foreach (var email in generatedLetters) Destroy(email);
        foreach (var document in archiveDocuments)
            if (document) Destroy(document);
    }

    public IEnumerable<EmailData> DeliveredEmails => deliveredEmails;

    [SerializeField] private RectTransform[] initialShortcuts;
    private readonly List<RectTransform> downloadedShortcuts = new List<RectTransform>();
    private Rect lastGridArea;
    private int lastInitialCount = -1;
    private bool gridDirty = true;

    private void LateUpdate()
    {
        if (!desktopArea || !desktopArea.gameObject.activeInHierarchy) return;
        Rect area = WorkArea();
        int initialCount = 0;
        foreach (var shortcut in initialShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) initialCount++;
        if (!gridDirty && area == lastGridArea && initialCount == lastInitialCount) return;
        if (area.width <= 0 || area.height <= 0) return;

        gridDirty = false;
        lastGridArea = area;
        lastInitialCount = initialCount;
        const float cellHeight = 148f;
        float belowCenter = cellHeight * 0.5f;
        foreach (var shortcut in initialShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) belowCenter = Mathf.Max(belowCenter, ShortcutDepth(shortcut));
        foreach (var shortcut in downloadedShortcuts)
            if (shortcut) belowCenter = Mathf.Max(belowCenter, ShortcutDepth(shortcut));
        float firstCenter = area.yMax - cellHeight * 0.5f;
        int rows = Mathf.Max(1, 1 + Mathf.FloorToInt((firstCenter - area.yMin - belowCenter - 4f) / cellHeight));
        int columns = Mathf.Max(1, Mathf.CeilToInt((initialCount + downloadedShortcuts.Count) / (float)rows));
        float cellWidth = Mathf.Min(132f, area.width / columns);
        int slot = 0;
        foreach (var shortcut in initialShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) PlaceShortcut(shortcut, slot++, rows, area, cellWidth, cellHeight);
        foreach (var shortcut in downloadedShortcuts)
            if (shortcut) PlaceShortcut(shortcut, slot++, rows, area, cellWidth, cellHeight);
    }

    private readonly Dictionary<TMPro.TextMeshProUGUI, string> shortcutNames = new Dictionary<TMPro.TextMeshProUGUI, string>();

    private const float CaptionHeightInEm = 3.2f;

    private static float ShortcutDepth(RectTransform shortcut)
    {
        var caption = shortcut.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        float captionHeight = caption ? caption.fontSize * CaptionHeightInEm * Mathf.Abs(caption.rectTransform.lossyScale.y) : 0f;
        return -shortcut.rect.yMin * Mathf.Abs(shortcut.lossyScale.y) + captionHeight;
    }

    private void PlaceShortcut(RectTransform shortcut, int slot, int rows, Rect area, float width, float height)
    {
        var caption = shortcut.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if (caption)
        {
            caption.enableWordWrapping = false;
            caption.enableAutoSizing = false;
            caption.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            caption.alignment = TMPro.TextAlignmentOptions.Top;
            caption.margin = Vector4.zero;
            var label = caption.rectTransform;
            label.anchorMin = label.anchorMax = new Vector2(0.5f, 0);
            label.pivot = new Vector2(0.5f, 1);
            label.anchoredPosition = Vector2.zero;
            label.sizeDelta = new Vector2((width - 8f) / Mathf.Abs(label.lossyScale.x),
                caption.fontSize * CaptionHeightInEm);
            if (!shortcutNames.TryGetValue(caption, out string fullName))
                shortcutNames[caption] = fullName = GameText.Get(caption.text);
            string display = fullName;
            float available = label.sizeDelta.x - 2f;
            if (caption.GetPreferredValues(display).x > available)
            {
                int split = fullName.Length - 1;
                while (split > 1 && caption.GetPreferredValues(fullName.Substring(0, split)).x > available)
                    split--;
                string second = fullName.Substring(split);
                if (caption.GetPreferredValues(second).x > available)
                {
                    int length = second.Length;
                    do { length--; }
                    while (length > 0 && caption.GetPreferredValues(second.Substring(0, length) + "...").x > available);
                    second = second.Substring(0, length) + "...";
                }
                display = fullName.Substring(0, split) + "\n" + second;
            }
            caption.text = display;
        }
        Vector2 center = new Vector2(area.xMin + (slot / rows + 0.5f) * width,
            area.yMax - (slot % rows + 0.5f) * height);
        Vector2 delta = center - (Vector2)shortcut.position;
        Vector3 scale = shortcut.parent.lossyScale;
        shortcut.anchoredPosition += new Vector2(delta.x / scale.x, delta.y / scale.y);
    }

    public bool HasIcon(GameObject prefab) =>
        prefab && icons.TryGetValue(prefab, out var icon) && icon;

    public void SpawnIcon(GameObject iconPrefab)
    {
        if (!ShiftOver && iconPrefab && windowsParent && !HasIcon(iconPrefab))
        {
            var icon = Instantiate(iconPrefab, windowsParent);
            icon.transform.SetAsFirstSibling();
            icons[iconPrefab] = icon;
            downloadedShortcuts.Add((RectTransform)icon.transform);
            gridDirty = true;
            LateUpdate();
            IconsChanged?.Invoke();
        }
    }

    public bool StoreAvailable => HasIcon(storeShortcut);

    public void OpenStore()
    {
        if (!StoreAvailable || ShiftOver) return;
        icons[storeShortcut].GetComponent<Button>().onClick.Invoke();
    }

    internal void OpenStoreProduct(string product)
    {
        OpenStore();
        if (TopWindow is AppStoreWindow store) store.ShowProduct(product);
    }

    public bool TryGetNetworkStatus(out bool online)
    {
        online = network?.Code != null;
        return network != null;
    }

    public IEnumerable<RectTransform> AvailableShortcuts()
    {
        foreach (var shortcut in initialShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) yield return shortcut;
        foreach (var shortcut in downloadedShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) yield return shortcut;
    }

    public string ShortcutTitle(RectTransform shortcut)
    {
        var caption = shortcut.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        return caption && shortcutNames.TryGetValue(caption, out string title) ? title : GameText.Get(shortcut.name);
    }

    public IEnumerable<DesktopToolkitWindow> OpenWindows()
    {
        taskOrder.RemoveAll(app => !app);
        return taskOrder;
    }

    public DesktopToolkitWindow TopWindow
    {
        get
        {
            for (int i = windowsParent.childCount - 1; i >= 0; i--)
            {
                var child = windowsParent.GetChild(i);
                if (child.gameObject.activeSelf && child.TryGetComponent<DesktopToolkitWindow>(out var app))
                    return app;
            }
            return null;
        }
    }

    public void ToggleWindow(DesktopToolkitWindow app)
    {
        if (!app || ShiftOver) return;
        if (TopWindow == app) app.Minimize();
        else app.BringToFront();
    }

    private Sprite ShortcutIcon(GameObject prefab, WindowData data)
    {
        foreach (var shortcut in AvailableShortcuts())
        {
            var file = shortcut.GetComponent<FileInteractable>();
            bool matches = file && (file.application == prefab || data && file.fileData == data);
            if ((matches || prefab == mailPrefab && shortcut.name == "Mail") &&
                shortcut.TryGetComponent<Image>(out var image))
                return image.sprite;
        }
        return data ? data.windowImage : null;
    }

    private void SpawnWindow(GameObject prefab, WindowData data)
    {
        if (ShiftOver || !prefab || !windowsParent) return;
        var key = (prefab, prefab == mailPrefab ? null : data);
        if (opened.TryGetValue(key, out var existing) && existing)
        {
            existing.BringToFront();
            return;
        }
        if (MemoryUsed * 100 > TotalMemory * 95 &&
            prefab.TryGetComponent<StoreUtilityWindow>(out var utility) && utility.RequiresAvailableMemory)
        {
            Notify(() => GameText.Choose("Not enough memory to start this application.", "Недостаточно памяти для запуска приложения."));
            return;
        }
        var instance = Instantiate(prefab, windowsParent);
        var window = instance.GetComponent<DesktopToolkitWindow>();
        window.WindowIcon = ShortcutIcon(prefab, data);
        RegisterWindow(window, data);
        opened[key] = window;
    }

    private void RegisterWindow(DesktopToolkitWindow app, WindowData data)
    {
        app.Setup(this, data);
        app.gameObject.AddComponent<DesktopWindowOrder>();
        taskOrder.Add(app);
    }
}
