using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DesktopManager : MonoBehaviour
{
    public Transform windowsParent;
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
    public GameObject windowPrefab;
    public GameObject mailPrefab;
    [SerializeField] private EmailData secondAssignment;
    private enum Assignment { FirstReport, StrangeButton, Archive, FileSorter, Requests, Complete }
    [SerializeField] private EmailData thirdAssignment;
    [SerializeField] private EmailData fourthAssignment;
    [SerializeField] private EmailData fifthAssignment;
    [SerializeField] private EmailData budgetUpdate;
    public RequestSession Requests { get; } = new RequestSession();
    [SerializeField] private GameObject storeShortcut;
    public event System.Action BalanceChanged;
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
    }

    public KasperSession Antivirus { get; } = new KasperSession();
    public bool RAM_Eater => Antivirus.HasThreat(KasperSession.RamEater);

    private int testVirusNumber;

    public void AddTestVirus()
    {
        Antivirus.AddThreat($"Test.Virus.{++testVirusNumber}");
    }

    public void AddTestMoney()
    {
        Balance += 1000;
        BalanceChanged?.Invoke();
    }

    public bool TryRenewKasper()
    {
        if (Balance < KasperSession.LicensePrice || !Antivirus.TryRenew()) return false;
        Balance -= KasperSession.LicensePrice;
        BalanceChanged?.Invoke();
        return true;
    }

    public bool TryInstall(GameObject shortcut, int price, bool consumesRam = false)
    {
        if (!shortcut || !windowsParent || price < 0 || price > Balance || HasIcon(shortcut)) return false;
        SpawnIcon(shortcut);
        Balance -= price;
        if (consumesRam) Antivirus.AddThreat(KasperSession.RamEater);
        BalanceChanged?.Invoke();
        return true;
    }

    public int Balance { get; private set; }
    public bool Paid { get; private set; }

    public void DecideRequest(int index, bool approve)
    {
        if (assignment != Assignment.Requests || !Requests.Decide(index, approve)) return;
        if (Requests.Processed == 5) DeliverEmail(budgetUpdate);
        if (Requests.Processed == 7)
        {
            Antivirus.AddThreat("Office.Trojan");
            ShowVirusAlert();
        }
    }

    private void ShowVirusAlert()
    {
        var alert = new GameObject("Security notification", typeof(RectTransform), typeof(Canvas), typeof(Image));
        var rect = (RectTransform)alert.transform;
        var canvasRoot = (RectTransform)desktopArea.GetComponentInParent<Canvas>().rootCanvas.transform;
        rect.SetParent(canvasRoot, false);
        rect.pivot = Vector2.right;
        Rect visible = VisibleDesktop();
        rect.sizeDelta = new Vector2(Mathf.Min(340, visible.width - 12), 72) / canvasRoot.lossyScale.x;
        rect.position = new Vector3(visible.xMax - 6, visible.yMin + 6, 0);
        var canvas = alert.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 32000;
        var background = alert.GetComponent<Image>();
        background.color = new Color32(53, 35, 36, 255);
        background.raycastTarget = false;
        var label = new GameObject(GameText.Get("Message"), typeof(RectTransform), typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
        label.transform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(5, 2);
        label.rectTransform.offsetMax = new Vector2(-5, -2);
        label.enableAutoSizing = true;
        label.fontSizeMin = 9;
        label.fontSizeMax = 16;
        label.raycastTarget = false;
        label.text = GameText.Get("<b>System security</b>\nA virus was detected on your computer.\nRun a system scan.");
        Destroy(alert, 3f);
    }

    public int PayReport(string message, string firstAnswer)
    {
        if (!IsExpectedReply(message, firstAnswer)) return -1;
        int reward;
        switch (assignment)
        {
            case Assignment.FirstReport: reward = 100; break;
            case Assignment.StrangeButton: reward = 200; break;
            case Assignment.Archive: reward = 400; break;
            case Assignment.FileSorter: reward = 600; break;
            case Assignment.Requests: reward = Requests.Reward; Paid = true; break;
            default: return -1;
        }
        Balance += reward;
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
    public string ButtonPassword { get; private set; }

    public void OpenApplication(GameObject prefab) => SpawnWindow(prefab, null);

    public bool IsExpectedReply(string body, string firstAnswer)
    {
        if (assignment == Assignment.FirstReport)
            return string.Equals(body, firstAnswer, System.StringComparison.OrdinalIgnoreCase);
        if (assignment == Assignment.Requests) return Requests.Code != null && body == Requests.Code;
        if (assignment == Assignment.FileSorter) return Sorter.Code != null && body == Sorter.Code;
        if (AwaitingArchiveReport) return Archive.Hash != null && body == Archive.Hash;
        return assignment == Assignment.StrangeButton && ButtonPassword != null && body == ButtonPassword;
    }

    public bool AllAssignmentsComplete => assignment == Assignment.Complete;

    public void CompleteAssignment()
    {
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
        else if (assignment == Assignment.Requests)
            assignment = Assignment.Complete;
    }

    public string RegisterButtonCatch()
    {
        if (ButtonPassword == null && assignment == Assignment.StrangeButton && ++ButtonCatches == 3)
        {
            var digits = new char[Random.Range(3, 9)];
            for (int i = 0; i < digits.Length; i++)
                digits[i] = (char)('0' + Random.Range(0, 10));
            ButtonPassword = new string(digits);
        }
        return ButtonPassword;
    }

    public int maxWindows = 6;
    private readonly Dictionary<GameObject, GameObject> icons = new Dictionary<GameObject, GameObject>();

    public void OpenWindow(WindowData data) => SpawnWindow(windowPrefab, data);
    public void OpenMailWindow(WindowData data) => SpawnWindow(mailPrefab, data);

    private readonly HashSet<EmailData> deliveredEmails = new HashSet<EmailData>();
    public event System.Action<EmailData> EmailDelivered;
    public event System.Action IconsChanged;

    public bool IsAvailable(EmailData email) => email && (email.availableAtStart || deliveredEmails.Contains(email));

    public void DeliverEmail(EmailData email)
    {
        if (email && deliveredEmails.Add(email)) EmailDelivered?.Invoke(email);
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
        Rect area = VisibleDesktop();
        int initialCount = 0;
        foreach (var shortcut in initialShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) initialCount++;
        if (!gridDirty && area == lastGridArea && initialCount == lastInitialCount) return;
        if (area.width <= 0 || area.height <= 0) return;

        gridDirty = false;
        lastGridArea = area;
        lastInitialCount = initialCount;
        const float cellHeight = 148f;
        // The taskbar occupies the bottom 38 pixels of the 470-pixel wallpaper.
        float taskbarTop = Mathf.Max(area.yMin, Mathf.Lerp(corners[0].y, corners[2].y, 38f / 470f));
        float belowCenter = cellHeight * 0.5f;
        foreach (var shortcut in initialShortcuts)
            if (shortcut && shortcut.gameObject.activeSelf) belowCenter = Mathf.Max(belowCenter, ShortcutDepth(shortcut));
        foreach (var shortcut in downloadedShortcuts)
            if (shortcut) belowCenter = Mathf.Max(belowCenter, ShortcutDepth(shortcut));
        float firstCenter = area.yMax - cellHeight * 0.5f;
        int rows = Mathf.Max(1, 1 + Mathf.FloorToInt((firstCenter - taskbarTop - belowCenter - 4f) / cellHeight));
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
        if (iconPrefab && windowsParent && !HasIcon(iconPrefab))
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

    private void SpawnWindow(GameObject prefab, WindowData data)
    {
        if (!prefab || !windowsParent) return;
        int count = 0;
        Transform oldest = null;
        foreach (Transform child in windowsParent)
        {
            if (!child.gameObject.activeSelf || !child.TryGetComponent<DesktopWindowOrder>(out _)) continue;
            if (!oldest) oldest = child;
            count++;
        }
        if (oldest && count >= Mathf.Max(1, maxWindows))
        {
            oldest.gameObject.SetActive(false);
            Destroy(oldest.gameObject);
        }
        var instance = Instantiate(prefab, windowsParent);
        instance.GetComponent<DesktopToolkitWindow>().Setup(this, data);
        instance.AddComponent<DesktopWindowOrder>();
    }
}
