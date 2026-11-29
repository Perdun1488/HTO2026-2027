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
        window.Q<Button>("close").clicked += () => Destroy(gameObject);
        window.RegisterCallback<PointerDownEvent>(e => transform.SetAsLastSibling(), TrickleDown.TrickleDown);
        var bar = window.Q("titlebar");
        bar.RegisterCallback<PointerDownEvent>(e => {
            if (e.button != 0 || e.target == window.Q<Button>("close")) return;
            dragOffset = layout.WorldToLocal(e.position) - window.layout.position;
            bar.CapturePointer(e.pointerId);
        });
        bar.RegisterCallback<PointerMoveEvent>(e => {
            if (bar.HasPointerCapture(e.pointerId)) Place(layout.WorldToLocal(e.position) - dragOffset);
        });
        bar.RegisterCallback<PointerUpEvent>(e => bar.ReleasePointer(e.pointerId));
        layout.RegisterCallback<GeometryChangedEvent>(e => Place(new Vector2(window.resolvedStyle.left, window.resolvedStyle.top)));
        Attach();
    }

    public void SetOrder(int order) { if (panel) panel.sortingOrder = order; }

    protected void LateUpdate()
    {
        // UIDocument rebuilds its root when the desktop canvas is reactivated.
        if (layout == null) return;
        if (layout.parent != document.rootVisualElement) Attach();
        else UpdateBounds();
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
        Rect area = desktop.VisibleDesktop();
        Vector2 topLeft = RuntimePanelUtils.ScreenToPanel(layout.panel, new Vector2(area.xMin, Screen.height - area.yMax));
        Vector2 bottomRight = RuntimePanelUtils.ScreenToPanel(layout.panel, new Vector2(area.xMax, Screen.height - area.yMin));
        layout.style.left = topLeft.x;
        layout.style.top = topLeft.y;
        layout.style.width = bottomRight.x - topLeft.x;
        layout.style.height = bottomRight.y - topLeft.y;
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
