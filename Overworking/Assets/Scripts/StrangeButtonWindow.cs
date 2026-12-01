using UnityEngine;
using UnityEngine.UIElements;

public class StrangeButtonWindow : DesktopToolkitWindow
{
    private const float EscapeRadius = 35f;
    private const float EscapeSpeed = 450f;
    private VisualElement arena;
    private Button confirm;
    private bool trapped;
    private bool pointerInside;
    private bool positioned;
    private Vector2 pointerInPanel, position, corner;
    private int shownCatches = -1;

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/StrangeButton", "StrangeButton.exe");
        arena = window.Q("arena");
        confirm = window.Q<Button>("confirm");
        confirm.focusable = false;
        arena.RegisterCallback<PointerMoveEvent>(e =>
        {
            pointerInPanel = e.position;
            pointerInside = true;
        });
        arena.RegisterCallback<PointerLeaveEvent>(_ => pointerInside = false);
        confirm.clicked += Catch;
        window.Q<Button>("ok").clicked += () => Destroy(gameObject);
        AddReportCopy(window.Q("dialog"), () => desktop.ButtonPassword);
        RefreshProgress();
    }

    private void Update()
    {
        if (confirm == null) return;
        RefreshProgress();
        if (!desktop.CanCatchButton || confirm.style.display == DisplayStyle.None) return;
        Vector2 size = confirm.layout.size;
        Vector2 limit = arena.contentRect.size - size;
        if (float.IsNaN(limit.x) || float.IsNaN(limit.y) || limit.x <= 0 || limit.y <= 0) return;

        if (!positioned)
        {
            position = confirm.layout.position;
            positioned = true;
        }
        if (trapped)
        {
            ApplyPosition(Vector2.Scale(corner, limit));
            return;
        }

        position.x = Mathf.Clamp(position.x, 0, limit.x);
        position.y = Mathf.Clamp(position.y, 0, limit.y);
        if (!pointerInside) return;
        var cursor = arena.WorldToLocal(pointerInPanel);
        Vector2 away = position + size * 0.5f - cursor;
        if (away.sqrMagnitude > EscapeRadius * EscapeRadius) return;
        if (away.sqrMagnitude < 0.01f) away = Vector2.right;

        // Keep movement in continuous panel coordinates. The renderer may round
        // the displayed layout to device pixels on each frame.
        Vector2 target = position + away.normalized * (EscapeSpeed * Mathf.Min(Time.unscaledDeltaTime, 0.04f));
        target.x = Mathf.Clamp(target.x, 0, limit.x);
        target.y = Mathf.Clamp(target.y, 0, limit.y);
        ApplyPosition(target);
        trapped = (target.x == 0 || target.x == limit.x) && (target.y == 0 || target.y == limit.y);
        if (trapped) corner = new Vector2(target.x == 0 ? 0 : 1, target.y == 0 ? 0 : 1);
    }

    private void ApplyPosition(Vector2 target)
    {
        position = target;
        confirm.style.left = target.x;
        confirm.style.top = target.y;
    }

    private void Catch()
    {
        if (!trapped || !desktop.CanCatchButton || desktop.ButtonPassword != null) return;
        desktop.RegisterButtonCatch();
        trapped = false;
        pointerInside = false;
        ApplyPosition((arena.contentRect.size - confirm.layout.size) * 0.5f);
        RefreshProgress();
    }

    private void RefreshProgress()
    {
        if (shownCatches != desktop.ButtonCatches)
        {
            shownCatches = desktop.ButtonCatches;
            window.Q<Label>("title").text = $"StrangeButton.exe  {shownCatches}/3";
        }

        bool complete = desktop.ButtonPassword != null;
        bool available = desktop.CanCatchButton && !complete;
        var display = available ? DisplayStyle.Flex : DisplayStyle.None;
        if (confirm.style.display == display) return;

        confirm.style.display = display;
        var dialog = window.Q("dialog");
        dialog.style.display = available ? DisplayStyle.None : DisplayStyle.Flex;
        var label = dialog.Q<Label>("password");
        label.text = complete ? GameText.Get("Password: ") + desktop.ButtonPassword :
            GameText.Choose("This assignment is no longer active.", "Это задание больше не активно.");
        label.selection.isSelectable = complete;
        dialog.Q<Button>("copy-report").style.display = complete ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
