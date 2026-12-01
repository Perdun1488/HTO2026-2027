using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class DesktopShell : MonoBehaviour
{
    private DesktopManager desktop;
    private UIDocument document;
    private PanelSettings panel;
    private VisualElement layout, bar, outside, startMenu, programs, modal, tasks, overflow;
    private Label taskTooltip;
    private Button moreTasks;
    private int visibleTasks = -1;
    // Minimum icon button width plus the two one-pixel margins from the taskbar stylesheet.
    private const float TaskSlotWidth = 26f;
    private Button start, mailBadge, memoryButton;
    private Label memoryLabel;
    private Label balance, clock, mailCount;
    private Image networkStatus;
    private Sprite networkOnline, networkOffline;
    private Sprite documentIcon;
    private DesktopToolkitWindow[] previous = Array.Empty<DesktopToolkitWindow>();
    private readonly Dictionary<DesktopToolkitWindow, Button> tabs = new Dictionary<DesktopToolkitWindow, Button>();
    private double nextRefresh;
    private float toastRemaining, virusAlertRemaining;
    private VisualElement toast;
    private Func<string> toastText;
    private Button toastStore;

    public void Setup(DesktopManager owner)
    {
        desktop = owner;
        panel = Instantiate(Resources.Load<PanelSettings>("RetroMail/MailPanel"));
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(960, 600);
        panel.sortingOrder = 31000;
        document = gameObject.AddComponent<UIDocument>();
        document.panelSettings = panel;
        layout = Resources.Load<VisualTreeAsset>("RetroMail/DesktopShell").Instantiate();
        layout.pickingMode = PickingMode.Ignore;
        bar = layout.Q("taskbar");
        outside = layout.Q("outside");
        startMenu = layout.Q("start-menu");
        programs = layout.Q("program-menu");
        modal = layout.Q("desktop-modal");
        layout.Q<Label>("os-name").text = DesktopManager.OperatingSystem;
        toast = layout.Q("system-toast");
        toast.pickingMode = PickingMode.Ignore;
        toast.Q<Label>("toast-title").text = DesktopManager.OperatingSystem;
        toastStore = toast.Q<Button>("toast-store");
        toastStore.clicked += desktop.OpenStore;
        tasks = layout.Q("running-apps");
        overflow = layout.Q("task-overflow");
        taskTooltip = layout.Q<Label>("task-tooltip");
        taskTooltip.pickingMode = PickingMode.Ignore;
        documentIcon = DesktopIcons.Load("Document");
        start = layout.Q<Button>("start");
        mailBadge = layout.Q<Button>("mail-indicator");
        memoryButton = layout.Q<Button>("memory-indicator");
        memoryButton.Add(DesktopIcons.Element("Ram", "tray-icon"));
        memoryLabel = new Label { pickingMode = PickingMode.Ignore };
        memoryButton.Add(memoryLabel);
        memoryButton.clicked += desktop.OpenSystemMonitor;
        balance = layout.Q<Label>("task-balance");
        clock = layout.Q<Label>("task-clock");
        networkStatus = layout.Q<Image>("task-network");
        networkOnline = DesktopIcons.Load("Network");
        networkOffline = DesktopIcons.Load("NetworkOff");

        start.Add(DesktopIcons.Element("Start", "start-icon"));
        start.Add(new Label(DesktopManager.StartCaption) { pickingMode = PickingMode.Ignore });
        mailBadge.Add(DesktopIcons.Element("Envelope", "tray-icon"));
        mailCount = new Label { name = "mail-count", pickingMode = PickingMode.Ignore };
        mailBadge.Add(mailCount);
        start.clicked += () =>
        {
            if (startMenu.style.display == DisplayStyle.Flex) CloseMenu();
            else { CloseMenu(); Show(outside, true); Show(startMenu, true); }
        };
        outside.RegisterCallback<PointerDownEvent>(_ => CloseMenu());
        mailBadge.clicked += OpenMail;
        Wire("programs", T("Programs >", "Программы >"), TogglePrograms);
        Wire("mail", T("Mail", "Почта"), OpenMail);
        Wire("store", T("Software Store", "Магазин приложений"), () => { CloseMenu(); desktop.OpenStore(); });
        Wire("help", T("Help", "Справка"), () =>
        {
            CloseMenu();
            Prompt(T("Computer help", "Справка по компьютеру") + " · " + DesktopManager.OperatingSystem,
                T("Use Start to open available programs. Click an app on the taskbar to bring it forward, minimize it or restore it. In Mail, use Outgoing to send a report. Insert report code becomes available once your current work is ready.",
                    "Открывайте доступные программы через «Пуск». Кнопка приложения на панели задач выводит его на передний план, сворачивает или восстанавливает. Отправляйте отчёты через «Исходящие» в почте. Кнопка «Вставить код отчёта» доступна после выполнения текущей работы."),
                T("Close", "Закрыть"), null);
        });
        Wire("menu-exit", T("Main Menu", "Главное меню"), () =>
        {
            CloseMenu();
            Prompt(T("Return to Main Menu", "Возврат в главное меню"),
                T("Exit this playthrough? The current shift progress will be lost.", "Выйти из текущего прохождения? Прогресс смены будет потерян."),
                T("Exit to Menu", "Выйти в меню"), desktop.Endings.ReturnToMenu);
        });
        Wire("shutdown", T("Shut Down", "Завершение работы"), () =>
        {
            CloseMenu();
            Prompt(T("Shut Down", "Завершение работы"),
                T("Your shift is not over. Leaving now will terminate your employment. Continue?",
                    "Рабочая смена ещё не завершена. Досрочный уход приведёт к прекращению трудового договора. Продолжить?"),
                T("Shut Down", "Завершить работу"), desktop.Endings.ConfirmShutdown);
        });

        CloseMenu();
        Show(modal, false);
    }

    private void Wire(string id, string text, Action action)
    {
        var button = layout.Q<Button>(id);
        string icon = id switch
        {
            "programs" => "Programs", "mail" => "Envelope", "store" => "Store", "help" => "Help",
            "menu-exit" => "Exit", _ => "Power"
        };
        button.Add(DesktopIcons.Element(icon, "start-icon"));
        button.Add(new Label(text) { pickingMode = PickingMode.Ignore });
        button.tooltip = text;
        button.clicked += () => { if (!desktop.ShiftOver) action(); };
    }

    private void OnDisable()
    {
        if (layout == null) return;
        CloseMenu();
        Show(modal, false);
    }

    private void LateUpdate()
    {
        if (layout == null || desktop.ShiftOver) return;
        var root = document.rootVisualElement;
        if (root == null) return;
        if (layout.parent != root)
        {
            root.pickingMode = PickingMode.Ignore;
            root.Add(layout);
        }
        if (layout.panel == null) return;
        DesktopToolkitWindow.FitToScreenRect(layout, desktop.VisibleDesktop());
        Rect taskbar = desktop.VisibleDesktop();
        float y = desktop.WorkArea().yMin;
        Vector2 top = RuntimePanelUtils.ScreenToPanel(layout.panel, new Vector2(0, Screen.height - y));
        Vector2 bottom = RuntimePanelUtils.ScreenToPanel(layout.panel, new Vector2(0, Screen.height - taskbar.yMin));
        bar.style.height = bottom.y - top.y;
        startMenu.style.bottom = bottom.y - top.y;
        toast.style.bottom = bottom.y - top.y + 7;
        UpdateToast();
        if (programs.style.display == DisplayStyle.Flex && programs.layout.height > 0f)
            programs.style.bottom = bottom.y - top.y + Mathf.Max(0f, startMenu.layout.height - programs.layout.height);
        if (outside.style.display == DisplayStyle.Flex && Input.GetMouseButtonDown(0))
        {
            Vector2 pointer = RuntimePanelUtils.ScreenToPanel(layout.panel,
                new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
            if (!layout.worldBound.Contains(pointer)) CloseMenu();
        }
        if (Time.unscaledTimeAsDouble < nextRefresh) return;
        nextRefresh = Time.unscaledTimeAsDouble + 0.15;
        Refresh();
    }

    private void UpdateToast()
    {
        // Count actual time on the visible desktop. The shell outlives every app window.
        virusAlertRemaining -= Time.unscaledDeltaTime;
        if (desktop.TakeVirusAlert()) virusAlertRemaining = 10f;
        bool virusAlert = virusAlertRemaining > 0f;
        if (!virusAlert)
        {
            toastRemaining -= Time.unscaledDeltaTime;
            if (toastRemaining <= 0f)
            {
                toastText = desktop.TakeNotice();
                if (toastText != null) toastRemaining = 3f;
            }
        }
        Show(toast, virusAlert || toastText != null);
        Show(toastStore, virusAlert);
        if (!virusAlert && toastText == null) return;
        toast.Q<Label>("toast-message").text = virusAlert
            ? T("A threat was detected. Run a system scan.", "Обнаружена угроза. Запустите проверку системы.")
            : toastText();
        toastStore.text = T("Open store", "Открыть магазин");
    }

    private void Refresh()
    {
        var open = desktop.OpenWindows().ToArray();
        float width = tasks.layout.width;
        int slots = width >= TaskSlotWidth ? Mathf.FloorToInt(width / TaskSlotWidth) : 0;
        int shown = open.Length <= slots ? open.Length : Mathf.Max(0, slots - 1);
        if (!open.SequenceEqual(previous) || shown != visibleTasks)
        {
            if (overflow.style.display == DisplayStyle.Flex) CloseMenu();
            Show(taskTooltip, false);
            tabs.Clear();
            tasks.Clear();
            moreTasks = null;
            for (int i = 0; i < shown; i++)
            {
                var app = open[i];
                var item = MakeTaskButton(app, false);
                tasks.Add(item);
                tabs.Add(app, item);
            }
            if (shown < open.Length)
            {
                moreTasks = new Button(ToggleTaskOverflow) { name = "more-tasks", text = "..." };
                moreTasks.AddToClassList("task-app");
                AddTaskTooltip(moreTasks, () => T("More open windows", "Другие открытые окна"));
                tasks.Add(moreTasks);
            }
            visibleTasks = shown;
            previous = open;
        }
        var active = desktop.TopWindow;
        foreach (var pair in tabs)
        {
            pair.Value.tooltip = pair.Key.WindowTitle;
            pair.Value.EnableInClassList("task-active", pair.Key == active);
        }
        moreTasks?.EnableInClassList("task-active", active && !tabs.ContainsKey(active));
        int unread = desktop.UnreadCount;
        mailCount.text = unread.ToString();
        Show(mailCount, unread > 0);
        mailBadge.tooltip = T($"Unread mail: {unread}", $"Непрочитанные письма: {unread}");
        balance.text = desktop.TaskbarBalance;
        clock.text = desktop.TaskbarClock;
        int usedMemory = desktop.MemoryUsed;
        memoryLabel.text = desktop.MemoryPercent + "%";
        memoryButton.tooltip = T($"System Monitor · {usedMemory}/{DesktopManager.TotalMemory} MB",
            $"Системный монитор · {usedMemory}/{DesktopManager.TotalMemory} МБ");
        memoryButton.EnableInClassList("memory-hot", DesktopManager.IsHighMemory(usedMemory));
        bool hasNetwork = desktop.TryGetNetworkStatus(out bool online);
        Show(networkStatus, hasNetwork);
        networkStatus.sprite = online ? networkOnline : networkOffline;
        networkStatus.tooltip = online ? T("Network verified", "Сеть проверена") : T("Network needs repair", "Сеть требует восстановления");
        Show(layout.Q("store"), desktop.StoreAvailable);
    }

    private Button MakeTaskButton(DesktopToolkitWindow app, bool inMenu)
    {
        var item = new Button(() =>
        {
            Show(taskTooltip, false);
            if (inMenu) CloseMenu();
            desktop.ToggleWindow(app);
        }) { tooltip = app.WindowTitle };
        item.AddToClassList(inMenu ? "program-item" : "task-app");
        var icon = new Image { sprite = app.WindowIcon ? app.WindowIcon : documentIcon, pickingMode = PickingMode.Ignore };
        icon.AddToClassList(inMenu ? "program-icon" : "task-icon");
        item.Add(icon);
        if (inMenu)
        {
            item.Add(new Label(app.WindowTitle) { pickingMode = PickingMode.Ignore });
            item.EnableInClassList("task-active", app == desktop.TopWindow);
        }
        else AddTaskTooltip(item, () => app ? app.WindowTitle : "");
        return item;
    }

    private void AddTaskTooltip(Button item, Func<string> title)
    {
        item.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (outside.style.display == DisplayStyle.Flex) return;
            taskTooltip.text = title();
            float width = taskTooltip.MeasureTextSize(taskTooltip.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x + 16;
            Vector2 point = layout.WorldToLocal(item.worldBound.position);
            taskTooltip.style.left = Mathf.Clamp(point.x, 0, Mathf.Max(0, layout.layout.width - width));
            taskTooltip.style.bottom = bar.layout.height + 4;
            Show(taskTooltip, true);
        });
        item.RegisterCallback<PointerLeaveEvent>(_ => Show(taskTooltip, false));
    }

    private void ToggleTaskOverflow()
    {
        bool wasOpen = overflow.style.display == DisplayStyle.Flex;
        CloseMenu();
        if (wasOpen) return;
        var list = overflow.Q<ScrollView>();
        list.Clear();
        for (int i = visibleTasks; i < previous.Length; i++)
            if (previous[i]) list.Add(MakeTaskButton(previous[i], true));
        list.scrollOffset = Vector2.zero;
        float left = layout.WorldToLocal(moreTasks.worldBound.position).x;
        overflow.style.left = Mathf.Clamp(left, 0, Mathf.Max(0, layout.layout.width - 220));
        overflow.style.bottom = bar.layout.height;
        Show(outside, true);
        Show(overflow, true);
    }

    private void OpenMail()
    {
        if (desktop.ShiftOver) return;
        CloseMenu();
        desktop.OpenMailWindow(null);
    }

    private void TogglePrograms()
    {
        if (programs.style.display == DisplayStyle.Flex) { Show(programs, false); return; }
        var list = programs.Q<ScrollView>();
        list.Clear();
        foreach (var shortcut in desktop.AvailableShortcuts())
        {
            var source = shortcut.GetComponent<UnityEngine.UI.Button>();
            if (!source) continue;
            var item = new Button(() => { CloseMenu(); source.onClick.Invoke(); });
            item.AddToClassList("program-item");
            var icon = shortcut.GetComponent<UnityEngine.UI.Image>();
            if (icon && icon.sprite)
            {
                var graphic = new Image { sprite = icon.sprite, pickingMode = PickingMode.Ignore };
                graphic.AddToClassList("program-icon");
                item.Add(graphic);
            }
            item.Add(new Label(desktop.ShortcutTitle(shortcut)));
            list.Add(item);
        }
        Show(programs, true);
    }

    private void CloseMenu()
    {
        Show(outside, false);
        Show(startMenu, false);
        Show(programs, false);
        Show(overflow, false);
        Show(taskTooltip, false);
    }

    private void Prompt(string title, string text, string actionTitle, Action confirm)
    {
        var card = modal.Q("desktop-confirm");
        card.Q<Label>("modal-title").text = title;
        card.Q<Label>("modal-text").text = text;
        var actions = card.Q("modal-actions");
        actions.Clear();
        actions.Add(new Button(() => { Show(modal, false); confirm?.Invoke(); }) { text = actionTitle, name = "confirm-action" });
        if (confirm != null)
            actions.Add(new Button(() => Show(modal, false)) { text = T("Cancel", "Отмена"), name = "cancel-action" });
        Show(modal, true);
    }

    private static string T(string english, string russian) => GameText.Choose(english, russian);
    private static void Show(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    private void OnDestroy() { if (panel) Destroy(panel); }
}
