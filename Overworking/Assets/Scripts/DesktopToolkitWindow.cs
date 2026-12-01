using UnityEngine;
using UnityEngine.UIElements;

public abstract class DesktopToolkitWindow : MonoBehaviour
{
    public abstract void Setup(DesktopManager owner, WindowData data);

    private UIDocument document;
    private PanelSettings panel;
    protected DesktopManager desktop;
    protected VisualElement window;
    private VisualElement layout;
    private Vector2 dragOffset;
    public string WindowTitle => window?.Q<Label>("title")?.text ?? name;
    public Sprite WindowIcon { get; internal set; }

    private Vector2? initialPosition;
    protected virtual bool CanDismiss => true;

    public void Minimize()
    {
        if (CanDismiss) gameObject.SetActive(false);
    }

    public void Close()
    {
        if (CanDismiss) Destroy(gameObject);
    }

    protected void PlaceInitially(float x, float y)
    {
        initialPosition = new Vector2(x, y);
    }

    public void BringToFront()
    {
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }
    protected const float WheelScrollSize = 360f;

    protected static Button AddReportCopy(VisualElement parent, System.Func<string> report)
    {
        var button = new Button(() =>
        {
            string code = report();
            if (!string.IsNullOrEmpty(code)) GUIUtility.systemCopyBuffer = code;
        }) { name = "copy-report", text = GameText.Choose("Copy code", "Копировать код") };
        parent.Add(button);
        return button;
    }

    protected void Open(DesktopManager owner, string template, string title, float interfaceScale = 1f)
    {
        desktop = owner;
        panel = Instantiate(Resources.Load<PanelSettings>("RetroMail/MailPanel"));

        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(Mathf.RoundToInt(960 / interfaceScale), Mathf.RoundToInt(600 / interfaceScale));
        document = gameObject.AddComponent<UIDocument>();
        document.panelSettings = panel;
        layout = Resources.Load<VisualTreeAsset>(template).Instantiate();
        layout.pickingMode = PickingMode.Ignore;
        layout.style.position = Position.Absolute;
        layout.style.overflow = Overflow.Hidden;
        window = layout.Q("window");
        window.Query<ScrollView>().ForEach(scroll => scroll.mouseWheelScrollSize = WheelScrollSize);
        window.style.left = 24;
        window.style.top = 24;
        window.Q<Label>("title").text = title;
        if (GameText.Russian)
        {
            window.Query<Label>().ForEach(label => label.text = GameText.Get(label.text));
            window.Query<Button>().ForEach(button => button.text = GameText.Get(button.text));
            window.Query<VisualElement>().ForEach(element =>
            {
                if (!string.IsNullOrEmpty(element.tooltip)) element.tooltip = GameText.Get(element.tooltip);
            });
        }
        var close = window.Q<Button>("close");
        close.clicked += Close;
        window.RegisterCallback<PointerDownEvent>(_ => BringToFront(), TrickleDown.TrickleDown);
        var bar = window.Q("titlebar");
        var minimize = new Button(Minimize) { name = "minimize", text = "–", tooltip = GameText.Choose("Minimize", "Свернуть") };
        bar.Insert(bar.IndexOf(close), minimize);
        bar.RegisterCallback<PointerDownEvent>(e => {
            if (e.button != 0 || e.target == close || e.target == minimize) return;
            dragOffset = layout.WorldToLocal(e.position) - window.layout.position;
            bar.CapturePointer(e.pointerId);
        });
        bar.RegisterCallback<PointerMoveEvent>(e => {
            if (bar.HasPointerCapture(e.pointerId)) Place(layout.WorldToLocal(e.position) - dragOffset);
        });
        bar.RegisterCallback<PointerUpEvent>(e => bar.ReleasePointer(e.pointerId));
        layout.RegisterCallback<GeometryChangedEvent>(_ => KeepInBounds());
        window.RegisterCallback<GeometryChangedEvent>(e =>
        {
            if (e.oldRect.size != e.newRect.size) KeepInBounds();
        });
        Attach();
    }

    public void SetOrder(int order) { if (panel) panel.sortingOrder = order; }

    protected void LateUpdate()
    {
        // UIDocument rebuilds its root when the desktop canvas is reactivated.
        if (layout == null) return;
        if (layout.parent != document.rootVisualElement) Attach();
        else UpdateBounds();
        if (initialPosition is Vector2 position && layout.layout.width > 0 && layout.layout.height > 0 &&
            window.layout.width > 0 && window.layout.height > 0)
        {
            initialPosition = null;
            Place(new Vector2(position.x * Mathf.Max(0, layout.layout.width - window.layout.width),
                position.y * Mathf.Max(0, layout.layout.height - window.layout.height)));
        }
    }

    private void Attach()
    {
        var root = document.rootVisualElement;
        if (root == null) return;
        root.pickingMode = PickingMode.Ignore;
        root.Add(layout);
        UpdateBounds();
    }

    private void UpdateBounds()
    {
        if (layout.panel == null) return;
        FitToScreenRect(layout, desktop.WorkArea());
    }

    internal static void FitToScreenRect(VisualElement layout, Rect area)
    {
        Vector2 topLeft = RuntimePanelUtils.ScreenToPanel(layout.panel, new Vector2(area.xMin, Screen.height - area.yMax));
        Vector2 bottomRight = RuntimePanelUtils.ScreenToPanel(layout.panel, new Vector2(area.xMax, Screen.height - area.yMin));
        layout.style.left = topLeft.x;
        layout.style.top = topLeft.y;
        layout.style.width = bottomRight.x - topLeft.x;
        layout.style.height = bottomRight.y - topLeft.y;
    }

    private void KeepInBounds()
    {
        if (!initialPosition.HasValue)
            Place(new Vector2(window.style.left.value.value, window.style.top.value.value));
    }

    private void Place(Vector2 pos)
    {
        window.style.left = Mathf.Clamp(pos.x, 0, Mathf.Max(0, layout.layout.width - window.layout.width));
        window.style.top = Mathf.Clamp(pos.y, 0, Mathf.Max(0, layout.layout.height - window.layout.height));
    }

    protected virtual void OnDestroy()
    {
        if (panel) Destroy(panel);
    }
}
